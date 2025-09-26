namespace ModbusTester.Models;

public partial class ModbusSignal : ObservableObject
{
    [ObservableProperty]
    private string signalName = string.Empty;

    [ObservableProperty]
    private int address;

    [ObservableProperty]
    private ModbusDataType dataType = ModbusDataType.HoldingRegister;

    [ObservableProperty]
    private int? pollingOverrideMs;

    [ObservableProperty]
    private double scale = 1.0;

    [ObservableProperty]
    private string unit = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private object? currentValue;

    [ObservableProperty]
    private string formattedValue = "No Data";

    [ObservableProperty]
    private DateTime lastUpdated;

    [ObservableProperty]
    private string lastUpdatedText = "Never";

    [ObservableProperty]
    private bool isConnected;

    [ObservableProperty]
    private string connectionStatus = "Disconnected";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private int successCount;

    [ObservableProperty]
    private int failureCount;

    [ObservableProperty]
    private double successRate;

    public ModbusSignal()
    {
    }

    public ModbusSignal(string signalName, int address, ModbusDataType dataType = ModbusDataType.HoldingRegister)
    {
        SignalName = signalName;
        Address = address;
        DataType = dataType;
    }

    public void UpdateValue(object value)
    {
        CurrentValue = value;
        LastUpdated = DateTime.Now;
        LastUpdatedText = LastUpdated.ToString("HH:mm:ss");

        FormattedValue = FormatValue(value);

        SuccessCount++;
        UpdateConnectionStatus(true);
        ErrorMessage = null;
    }

    public void UpdateError(string error)
    {
        ErrorMessage = error;
        FailureCount++;
        UpdateConnectionStatus(false);
        LastUpdated = DateTime.Now;
        LastUpdatedText = $"Error at {LastUpdated:HH:mm:ss}";
    }

    private void UpdateConnectionStatus(bool success)
    {
        IsConnected = success;

        if (success)
        {
            ConnectionStatus = "Connected";
        }
        else
        {
            ConnectionStatus = "Error";
        }

        var total = SuccessCount + FailureCount;
        if (total > 0)
        {
            SuccessRate = (double)SuccessCount / total * 100;
        }
    }

    private string FormatValue(object value)
    {
        if (value == null) return "null";

        try
        {
            if (value is ushort uintVal && Scale != 1.0)
            {
                var scaledValue = uintVal * Scale;
                return $"{scaledValue:F2} {Unit}".Trim();
            }

            if (value is bool boolVal)
            {
                return boolVal ? "TRUE" : "FALSE";
            }

            return $"{value} {Unit}".Trim();
        }
        catch
        {
            return value.ToString() ?? "Invalid";
        }
    }
}

public enum ModbusDataType
{
    Coil,
    DiscreteInput,
    InputRegister,
    HoldingRegister
}