using System.Collections.ObjectModel;
using ModbusTester.Models;
using ModbusTester.Services;

namespace ModbusTester.ViewModels.Pages;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IModbusService _modbusService;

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

    public DashboardViewModel(IModbusService modbusService)
    {
        _modbusService = modbusService;

        // Subscribe to service events
        _modbusService.SignalUpdated += OnSignalUpdated;
        _modbusService.ConnectionStatusChanged += OnConnectionStatusChanged;
        _modbusService.ErrorOccurred += OnErrorOccurred;

        // Initialize with sample data for testing
        InitializeSampleData();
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
    private void AddSignal()
    {
        var newSignal = new ModbusSignal($"Signal_{Signals.Count + 1}", Signals.Count);
        Signals.Add(newSignal);

        if (IsConnected)
        {
            _modbusService.AddSignal(newSignal);
        }
    }

    [RelayCommand]
    private void RemoveSignal()
    {
        if (SelectedSignal != null)
        {
            if (IsConnected)
            {
                _modbusService.RemoveSignal(SelectedSignal);
            }

            Signals.Remove(SelectedSignal);
            SelectedSignal = null;
        }
    }

    [RelayCommand]
    private void UpdateSignal()
    {
        if (SelectedSignal != null && IsConnected)
        {
            _modbusService.UpdateSignal(SelectedSignal);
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

    private void InitializeSampleData()
    {
        // Add some sample signals for testing
        Signals.Add(new ModbusSignal("Temperature", 100, ModbusDataType.HoldingRegister)
        {
            Scale = 0.1,
            Unit = "°C",
            Description = "Temperature sensor reading"
        });

        Signals.Add(new ModbusSignal("Pressure", 101, ModbusDataType.HoldingRegister)
        {
            Scale = 0.01,
            Unit = "bar",
            Description = "Pressure sensor reading"
        });

        Signals.Add(new ModbusSignal("Status", 200, ModbusDataType.Coil)
        {
            Description = "System status"
        });
    }

}
