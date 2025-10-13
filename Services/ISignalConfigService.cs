using ModbusTester.Models;

namespace ModbusTester.Services;

/// <summary>
/// Service interface for managing signal configurations in database
/// </summary>
public interface ISignalConfigService
{
    /// <summary>
    /// Initialize database (create tables if not exist)
    /// </summary>
    Task InitializeDatabaseAsync();

    /// <summary>
    /// Load all signal configurations from database
    /// </summary>
    Task<List<ModbusSignal>> LoadSignalsAsync();

    /// <summary>
    /// Save a new signal configuration
    /// </summary>
    Task<int> SaveSignalAsync(ModbusSignal signal);

    /// <summary>
    /// Update an existing signal configuration
    /// </summary>
    Task UpdateSignalAsync(int id, ModbusSignal signal);

    /// <summary>
    /// Delete a signal configuration
    /// </summary>
    Task DeleteSignalAsync(int id);

    /// <summary>
    /// Delete a signal configuration by address
    /// </summary>
    Task DeleteSignalByAddressAsync(int address);

    /// <summary>
    /// Get signal by ID
    /// </summary>
    Task<ModbusSignal?> GetSignalByIdAsync(int id);

    /// <summary>
    /// Get signal by address
    /// </summary>
    Task<ModbusSignal?> GetSignalByAddressAsync(int address);

    /// <summary>
    /// Check if a signal with the given address exists
    /// </summary>
    Task<bool> SignalExistsAsync(int address);

    /// <summary>
    /// Clear all signal configurations
    /// </summary>
    Task ClearAllSignalsAsync();
}
