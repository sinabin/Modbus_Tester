using ModbusTester.Models;

namespace ModbusTester.Services;

public interface IModbusService
{
    event EventHandler<ModbusSignal>? SignalUpdated;
    event EventHandler<string>? ConnectionStatusChanged;
    event EventHandler<string>? ErrorOccurred;

    Task<bool> ConnectAsync(ModbusConnection connection);
    Task DisconnectAsync();
    Task<bool> TestConnectionAsync(ModbusConnection connection);

    Task StartPollingAsync();
    Task StopPollingAsync();

    void AddSignal(ModbusSignal signal);
    void RemoveSignal(ModbusSignal signal);
    void UpdateSignal(ModbusSignal signal);
    List<ModbusSignal> GetSignals();

    void UpdatePollingConfiguration(int pollingIntervalMs, int maxGapForMerging);

    bool IsConnected { get; }
    ModbusConnection? CurrentConnection { get; }
}