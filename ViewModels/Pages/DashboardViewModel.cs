using System.Collections.ObjectModel;
using ModbusTester.Models;
using ModbusTester.Services;

namespace ModbusTester.ViewModels.Pages;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IModbusService _modbusService;
    private readonly ISignalConfigService _signalConfigService;
    private readonly Dictionary<int, int> _addressToIdMap = new(); // Maps signal address to database ID

    [ObservableProperty]
    private ModbusConnection connection = new();

    [ObservableProperty]
    private ObservableCollection<ModbusSignal> signals = new();

    [ObservableProperty]
    private ModbusSignal? selectedSignal;

    [ObservableProperty]
    private string connectionStatusMessage = "Disconnected";

    [ObservableProperty]
    private bool isConnected;

    [ObservableProperty]
    private bool isPolling;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public DashboardViewModel(IModbusService modbusService, ISignalConfigService signalConfigService)
    {
        _modbusService = modbusService;
        _signalConfigService = signalConfigService;

        // Subscribe to service events
        _modbusService.SignalUpdated += OnSignalUpdated;
        _modbusService.ConnectionStatusChanged += OnConnectionStatusChanged;
        _modbusService.ErrorOccurred += OnErrorOccurred;

        // Initialize database and load signals
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            // Initialize database
            await _signalConfigService.InitializeDatabaseAsync();

            // Load signals from database
            var savedSignals = await _signalConfigService.LoadSignalsAsync();

            if (savedSignals.Any())
            {
                // Load signals from database
                foreach (var signal in savedSignals)
                {
                    Signals.Add(signal);
                    var id = ((SignalConfigService)_signalConfigService).GetIdByAddress(signal.Address);
                    if (id.HasValue)
                    {
                        _addressToIdMap[signal.Address] = id.Value;
                    }
                }
            }
            else
            {
                // If no signals in database, add sample data and save them
                await InitializeSampleDataAsync();
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to initialize: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ConnectAsync()
    {
        try
        {
            ErrorMessage = string.Empty;
            var success = await _modbusService.ConnectAsync(Connection);
            IsConnected = success;

            if (success)
            {
                // Add all signals to the service
                foreach (var signal in Signals)
                {
                    _modbusService.AddSignal(signal);
                }
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task DisconnectAsync()
    {
        try
        {
            await _modbusService.DisconnectAsync();
            IsConnected = false;
            IsPolling = false;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        try
        {
            ErrorMessage = string.Empty;
            var success = await _modbusService.TestConnectionAsync(Connection);
            MessageBox.Show(success ? "Connection test successful!" : "Connection test failed!",
                "Connection Test", MessageBoxButton.OK,
                success ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            MessageBox.Show($"Connection test failed: {ex.Message}", "Connection Test",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task StartPollingAsync()
    {
        try
        {
            if (!IsConnected)
            {
                MessageBox.Show("Please connect to PLC first.", "Not Connected",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await _modbusService.StartPollingAsync();
            IsPolling = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task StopPollingAsync()
    {
        try
        {
            await _modbusService.StopPollingAsync();
            IsPolling = false;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }


    [RelayCommand]
    private async Task AddSignalAsync()
    {
        try
        {
            var newSignal = new ModbusSignal($"Signal_{Signals.Count + 1}", Signals.Count);

            // Save to database
            var id = await _signalConfigService.SaveSignalAsync(newSignal);
            _addressToIdMap[newSignal.Address] = id;

            // Add to collection
            Signals.Add(newSignal);

            if (IsConnected)
            {
                _modbusService.AddSignal(newSignal);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to add signal: {ex.Message}";
            MessageBox.Show($"Failed to add signal: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task RemoveSignalAsync()
    {
        if (SelectedSignal != null)
        {
            try
            {
                // Remove from Modbus service if connected
                if (IsConnected)
                {
                    _modbusService.RemoveSignal(SelectedSignal);
                }

                // Remove from database
                if (_addressToIdMap.TryGetValue(SelectedSignal.Address, out var id))
                {
                    await _signalConfigService.DeleteSignalAsync(id);
                    _addressToIdMap.Remove(SelectedSignal.Address);
                }

                // Remove from collection
                Signals.Remove(SelectedSignal);
                SelectedSignal = null;
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Failed to remove signal: {ex.Message}";
                MessageBox.Show($"Failed to remove signal: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    [RelayCommand]
    private async Task UpdateSignalAsync()
    {
        if (SelectedSignal != null)
        {
            await SaveSignalChangesAsync(SelectedSignal);
        }
    }

    /// <summary>
    /// Save changes to a specific signal to the database
    /// </summary>
    public async Task SaveSignalChangesAsync(ModbusSignal signal)
    {
        if (signal == null) return;

        try
        {
            // Update in database
            if (_addressToIdMap.TryGetValue(signal.Address, out var id))
            {
                await _signalConfigService.UpdateSignalAsync(id, signal);
            }

            // Update in Modbus service if connected
            if (IsConnected)
            {
                _modbusService.UpdateSignal(signal);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to save signal changes: {ex.Message}";
            MessageBox.Show($"Failed to save signal changes: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnSignalUpdated(object? sender, ModbusSignal signal)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            // The signal object is already updated via data binding
            // This event can be used for additional processing if needed
        });
    }

    private void OnConnectionStatusChanged(object? sender, string status)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ConnectionStatusMessage = status;
            IsConnected = _modbusService.IsConnected;
        });
    }

    private void OnErrorOccurred(object? sender, string error)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            ErrorMessage = error;
        });
    }

    private async Task InitializeSampleDataAsync()
    {
        try
        {
            // Add some sample signals for testing
            var sampleSignals = new[]
            {
                new ModbusSignal("Temperature", 100, ModbusDataType.HoldingRegister)
                {
                    Scale = 0.1,
                    Unit = "°C",
                    Description = "Temperature sensor reading"
                },
                new ModbusSignal("Pressure", 101, ModbusDataType.HoldingRegister)
                {
                    Scale = 0.01,
                    Unit = "bar",
                    Description = "Pressure sensor reading"
                },
                new ModbusSignal("Status", 200, ModbusDataType.Coil)
                {
                    Description = "System status"
                }
            };

            foreach (var signal in sampleSignals)
            {
                var id = await _signalConfigService.SaveSignalAsync(signal);
                _addressToIdMap[signal.Address] = id;
                Signals.Add(signal);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to initialize sample data: {ex.Message}";
        }
    }

}
