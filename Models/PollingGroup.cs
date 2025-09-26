namespace ModbusTester.Models;

public partial class PollingGroup : ObservableObject
{
    [ObservableProperty]
    private int startAddress;

    [ObservableProperty]
    private int count;

    [ObservableProperty]
    private ModbusDataType dataType;

    [ObservableProperty]
    private List<ModbusSignal> signals = new();

    [ObservableProperty]
    private int pollingIntervalMs;

    [ObservableProperty]
    private DateTime lastPolled;

    [ObservableProperty]
    private bool isPolling;

    [ObservableProperty]
    private string? errorMessage;

    public PollingGroup(int startAddress, int count, ModbusDataType dataType, int pollingIntervalMs = 1000)
    {
        StartAddress = startAddress;
        Count = count;
        DataType = dataType;
        PollingIntervalMs = pollingIntervalMs;
    }

    public void AddSignal(ModbusSignal signal)
    {
        if (!Signals.Contains(signal))
        {
            Signals.Add(signal);
        }
    }

    public void RemoveSignal(ModbusSignal signal)
    {
        Signals.Remove(signal);
    }

    public bool ContainsAddress(int address)
    {
        return address >= StartAddress && address < StartAddress + Count;
    }
}