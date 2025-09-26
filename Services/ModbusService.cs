using System.Collections.Concurrent;
using System.Net.Sockets;
using ModbusTester.Models;
using NModbus;

namespace ModbusTester.Services;

public class ModbusService : IModbusService, IDisposable
{
    private readonly object _lockObject = new();
    private readonly ConcurrentDictionary<int, ModbusSignal> _signals = new();
    private readonly List<PollingGroup> _pollingGroups = new();
    private readonly Dictionary<int, Timer> _individualTimers = new();

    private TcpClient? _tcpClient;
    private IModbusMaster? _modbusMaster;
    private ModbusConnection? _currentConnection;
    private Timer? _mainPollingTimer;
    private bool _isPolling;
    private bool _disposed;

    public event EventHandler<ModbusSignal>? SignalUpdated;
    public event EventHandler<string>? ConnectionStatusChanged;
    public event EventHandler<string>? ErrorOccurred;

    public bool IsConnected => _tcpClient?.Connected ?? false;
    public ModbusConnection? CurrentConnection => _currentConnection;

    public async Task<bool> ConnectAsync(ModbusConnection connection)
    {
        try
        {
            await DisconnectAsync();

            _tcpClient = new TcpClient();
            _tcpClient.ReceiveTimeout = connection.ConnectionTimeoutMs;
            _tcpClient.SendTimeout = connection.ConnectionTimeoutMs;

            await _tcpClient.ConnectAsync(connection.ServerIp, connection.Port);
            var factory = new ModbusFactory();
            _modbusMaster = factory.CreateMaster(_tcpClient);

            _currentConnection = connection;
            _currentConnection.IsConnected = true;
            _currentConnection.ConnectionStatus = "Connected";
            _currentConnection.LastConnectionAttempt = DateTime.Now;

            ConnectionStatusChanged?.Invoke(this, "Connected");
            return true;
        }
        catch (Exception ex)
        {
            if (_currentConnection != null)
            {
                _currentConnection.IsConnected = false;
                _currentConnection.ConnectionStatus = $"Failed: {ex.Message}";
                _currentConnection.LastConnectionAttempt = DateTime.Now;
            }

            ConnectionStatusChanged?.Invoke(this, $"Connection failed: {ex.Message}");
            ErrorOccurred?.Invoke(this, ex.Message);
            return false;
        }
    }

    public async Task DisconnectAsync()
    {
        await StopPollingAsync();

        lock (_lockObject)
        {
            _modbusMaster?.Dispose();
            _modbusMaster = null;

            _tcpClient?.Close();
            _tcpClient?.Dispose();
            _tcpClient = null;

            if (_currentConnection != null)
            {
                _currentConnection.IsConnected = false;
                _currentConnection.ConnectionStatus = "Disconnected";
            }
        }

        ConnectionStatusChanged?.Invoke(this, "Disconnected");
        await Task.CompletedTask;
    }

    public async Task<bool> TestConnectionAsync(ModbusConnection connection)
    {
        try
        {
            using var testClient = new TcpClient();
            testClient.ReceiveTimeout = connection.ConnectionTimeoutMs;
            testClient.SendTimeout = connection.ConnectionTimeoutMs;

            await testClient.ConnectAsync(connection.ServerIp, connection.Port);

            var factory = new ModbusFactory();
            using var testMaster = factory.CreateMaster(testClient);

            await Task.Run(() => testMaster.ReadHoldingRegisters(connection.SlaveId, 0, 1));

            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Connection test failed: {ex.Message}");
            return false;
        }
    }

    public async Task StartPollingAsync()
    {
        if (_isPolling || !IsConnected || _currentConnection == null)
            return;

        _isPolling = true;
        await Task.Run(() => RecalculatePollingGroups());

        // Start main polling timer
        if (_pollingGroups.Any())
        {
            _mainPollingTimer = new Timer(MainPollingCallback, null,
                TimeSpan.Zero, TimeSpan.FromMilliseconds(_currentConnection.PollingIntervalMs));
        }

        // Start individual timers for signals with custom polling intervals
        foreach (var signal in _signals.Values.Where(s => s.PollingOverrideMs.HasValue))
        {
            var timer = new Timer(IndividualPollingCallback, signal,
                TimeSpan.Zero, TimeSpan.FromMilliseconds(signal.PollingOverrideMs.Value));
            _individualTimers[signal.Address] = timer;
        }
    }

    public async Task StopPollingAsync()
    {
        _isPolling = false;

        _mainPollingTimer?.Dispose();
        _mainPollingTimer = null;

        foreach (var timer in _individualTimers.Values)
        {
            timer.Dispose();
        }
        _individualTimers.Clear();

        await Task.CompletedTask;
    }

    public void AddSignal(ModbusSignal signal)
    {
        _signals[signal.Address] = signal;
        if (_isPolling)
        {
            RecalculatePollingGroups();
        }
    }

    public void RemoveSignal(ModbusSignal signal)
    {
        _signals.TryRemove(signal.Address, out _);

        if (_individualTimers.TryGetValue(signal.Address, out var timer))
        {
            timer.Dispose();
            _individualTimers.Remove(signal.Address);
        }

        if (_isPolling)
        {
            RecalculatePollingGroups();
        }
    }

    public void UpdateSignal(ModbusSignal signal)
    {
        if (_signals.ContainsKey(signal.Address))
        {
            _signals[signal.Address] = signal;

            // Handle polling override changes
            if (signal.PollingOverrideMs.HasValue)
            {
                if (_individualTimers.TryGetValue(signal.Address, out var existingTimer))
                {
                    existingTimer.Dispose();
                }

                if (_isPolling)
                {
                    var timer = new Timer(IndividualPollingCallback, signal,
                        TimeSpan.Zero, TimeSpan.FromMilliseconds(signal.PollingOverrideMs.Value));
                    _individualTimers[signal.Address] = timer;
                }
            }
            else
            {
                if (_individualTimers.TryGetValue(signal.Address, out var timer))
                {
                    timer.Dispose();
                    _individualTimers.Remove(signal.Address);
                }
            }

            if (_isPolling)
            {
                RecalculatePollingGroups();
            }
        }
    }

    public List<ModbusSignal> GetSignals()
    {
        return _signals.Values.ToList();
    }

    public void UpdatePollingConfiguration(int pollingIntervalMs, int maxGapForMerging)
    {
        if (_currentConnection != null)
        {
            _currentConnection.PollingIntervalMs = pollingIntervalMs;
            _currentConnection.MaxGapForMerging = maxGapForMerging;

            if (_isPolling)
            {
                RecalculatePollingGroups();

                // Restart main timer with new interval
                _mainPollingTimer?.Dispose();
                _mainPollingTimer = new Timer(MainPollingCallback, null,
                    TimeSpan.Zero, TimeSpan.FromMilliseconds(pollingIntervalMs));
            }
        }
    }

    private void RecalculatePollingGroups()
    {
        lock (_lockObject)
        {
            _pollingGroups.Clear();

            if (_currentConnection == null) return;

            // Group signals by data type, excluding those with individual polling
            var signalsByType = _signals.Values
                .Where(s => !s.PollingOverrideMs.HasValue)
                .GroupBy(s => s.DataType);

            foreach (var typeGroup in signalsByType)
            {
                var sortedSignals = typeGroup.OrderBy(s => s.Address).ToList();
                CreateOptimizedPollingGroups(sortedSignals, typeGroup.Key);
            }
        }
    }

    private void CreateOptimizedPollingGroups(List<ModbusSignal> signals, ModbusDataType dataType)
    {
        if (!signals.Any() || _currentConnection == null) return;

        var currentGroup = new List<ModbusSignal> { signals[0] };
        int groupStartAddress = signals[0].Address;

        for (int i = 1; i < signals.Count; i++)
        {
            var currentSignal = signals[i];
            var lastSignal = currentGroup.Last();

            // Check if we should continue the current group or start a new one
            if (currentSignal.Address - lastSignal.Address <= _currentConnection.MaxGapForMerging)
            {
                currentGroup.Add(currentSignal);
            }
            else
            {
                // Finalize current group
                CreatePollingGroup(currentGroup, groupStartAddress, dataType);

                // Start new group
                currentGroup = new List<ModbusSignal> { currentSignal };
                groupStartAddress = currentSignal.Address;
            }
        }

        // Finalize last group
        if (currentGroup.Any())
        {
            CreatePollingGroup(currentGroup, groupStartAddress, dataType);
        }
    }

    private void CreatePollingGroup(List<ModbusSignal> signals, int startAddress, ModbusDataType dataType)
    {
        if (!signals.Any() || _currentConnection == null) return;

        var lastAddress = signals.Max(s => s.Address);
        int count = lastAddress - startAddress + 1;

        var pollingGroup = new PollingGroup(startAddress, count, dataType, _currentConnection.PollingIntervalMs);

        foreach (var signal in signals)
        {
            pollingGroup.AddSignal(signal);
        }

        _pollingGroups.Add(pollingGroup);
    }

    private async void MainPollingCallback(object? state)
    {
        if (!IsConnected || _modbusMaster == null || _currentConnection == null)
            return;

        foreach (var group in _pollingGroups.ToList())
        {
            try
            {
                await PollGroup(group);
            }
            catch (Exception ex)
            {
                // Update all signals in the failed group with error status
                foreach (var signal in group.Signals)
                {
                    signal.UpdateError($"Group polling failed: {ex.Message}");
                }

                ErrorOccurred?.Invoke(this, $"Polling error for group {group.StartAddress}: {ex.Message}");

                // Try to split failed group into individual addresses
                await HandleGroupPollingFailure(group);
            }
        }
    }

    private async void IndividualPollingCallback(object? state)
    {
        if (state is not ModbusSignal signal || !IsConnected || _modbusMaster == null || _currentConnection == null)
            return;

        try
        {
            await PollIndividualSignal(signal);
        }
        catch (Exception ex)
        {
            signal.UpdateError($"Individual polling failed: {ex.Message}");
            ErrorOccurred?.Invoke(this, $"Individual polling error for {signal.SignalName}: {ex.Message}");
        }
    }

    private async Task PollGroup(PollingGroup group)
    {
        if (_modbusMaster == null || _currentConnection == null) return;

        ushort[] values;

        values = group.DataType switch
        {
            ModbusDataType.HoldingRegister => await Task.Run(() =>
                _modbusMaster.ReadHoldingRegisters(_currentConnection.SlaveId, (ushort)group.StartAddress, (ushort)group.Count)),
            ModbusDataType.InputRegister => await Task.Run(() =>
                _modbusMaster.ReadInputRegisters(_currentConnection.SlaveId, (ushort)group.StartAddress, (ushort)group.Count)),
            _ => throw new NotSupportedException($"Data type {group.DataType} not supported in group polling")
        };

        group.LastPolled = DateTime.Now;
        group.ErrorMessage = null;

        // Update individual signals
        foreach (var signal in group.Signals)
        {
            int index = signal.Address - group.StartAddress;
            if (index >= 0 && index < values.Length)
            {
                UpdateSignalValue(signal, values[index]);
            }
        }
    }

    private async Task PollIndividualSignal(ModbusSignal signal)
    {
        if (_modbusMaster == null || _currentConnection == null) return;

        object value = signal.DataType switch
        {
            ModbusDataType.Coil => await Task.Run(() =>
                _modbusMaster.ReadCoils(_currentConnection.SlaveId, (ushort)signal.Address, 1)[0]),
            ModbusDataType.DiscreteInput => await Task.Run(() =>
                _modbusMaster.ReadInputs(_currentConnection.SlaveId, (ushort)signal.Address, 1)[0]),
            ModbusDataType.HoldingRegister => await Task.Run(() =>
                _modbusMaster.ReadHoldingRegisters(_currentConnection.SlaveId, (ushort)signal.Address, 1)[0]),
            ModbusDataType.InputRegister => await Task.Run(() =>
                _modbusMaster.ReadInputRegisters(_currentConnection.SlaveId, (ushort)signal.Address, 1)[0]),
            _ => throw new NotSupportedException($"Data type {signal.DataType} not supported")
        };

        UpdateSignalValue(signal, value);
    }

    private void UpdateSignalValue(ModbusSignal signal, object rawValue)
    {
        try
        {
            signal.UpdateValue(rawValue);
            SignalUpdated?.Invoke(this, signal);
        }
        catch (Exception ex)
        {
            signal.UpdateError($"Value update error: {ex.Message}");
            ErrorOccurred?.Invoke(this, $"Error updating signal {signal.SignalName}: {ex.Message}");
        }
    }

    private async Task HandleGroupPollingFailure(PollingGroup failedGroup)
    {
        // Remove failed group
        _pollingGroups.Remove(failedGroup);

        // Try to poll each signal individually to identify problematic addresses
        foreach (var signal in failedGroup.Signals)
        {
            try
            {
                await PollIndividualSignal(signal);

                // If successful, create individual polling group
                var individualGroup = new PollingGroup(signal.Address, 1, signal.DataType, failedGroup.PollingIntervalMs);
                individualGroup.AddSignal(signal);
                _pollingGroups.Add(individualGroup);
            }
            catch (Exception ex)
            {
                signal.UpdateError($"Individual poll failed: {ex.Message}");
                ErrorOccurred?.Invoke(this, $"Signal {signal.SignalName} failed individual poll: {ex.Message}");
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        DisconnectAsync().Wait();
        _disposed = true;
    }
}