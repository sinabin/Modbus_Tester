namespace ModbusTester.Models;

public partial class ModbusConnection : ObservableObject
{
    [ObservableProperty]
    private string serverIp = "127.0.0.1";

    [ObservableProperty]
    private int port = 502;

    [ObservableProperty]
    private byte slaveId = 1;

    [ObservableProperty]
    private int connectionTimeoutMs = 5000;

    [ObservableProperty]
    private int pollingIntervalMs = 1000;

    [ObservableProperty]
    private int maxGapForMerging = 4;

    [ObservableProperty]
    private bool isConnected;

    [ObservableProperty]
    private string? connectionStatus;

    [ObservableProperty]
    private DateTime lastConnectionAttempt;

    public ModbusConnection()
    {
        ConnectionStatus = "Disconnected";
    }
}