using Microsoft.EntityFrameworkCore;
using ModbusTester.Data;
using ModbusTester.Data.Entities;
using ModbusTester.Models;

namespace ModbusTester.Services;

/// <summary>
/// Service implementation for managing signal configurations in SQLite database
/// </summary>
public class SignalConfigService : ISignalConfigService
{
    private readonly ModbusDbContext _dbContext;
    private readonly Dictionary<int, int> _addressToIdMap = new(); // Maps Address -> Database ID

    public SignalConfigService(ModbusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task InitializeDatabaseAsync()
    {
        try
        {
            // Create database and tables if they don't exist
            await _dbContext.Database.EnsureCreatedAsync();

            // Load address to ID mapping
            await RefreshAddressMappingAsync();
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to initialize database: {ex.Message}", ex);
        }
    }

    public async Task<List<ModbusSignal>> LoadSignalsAsync()
    {
        try
        {
            var entities = await _dbContext.SignalConfigs
                .OrderBy(s => s.Address)
                .ToListAsync();

            // Update address mapping
            _addressToIdMap.Clear();
            foreach (var entity in entities)
            {
                _addressToIdMap[entity.Address] = entity.Id;
            }

            return entities.Select(e => e.ToModel()).ToList();
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to load signals: {ex.Message}", ex);
        }
    }

    public async Task<int> SaveSignalAsync(ModbusSignal signal)
    {
        try
        {
            // Check if signal with same address already exists
            var existing = await _dbContext.SignalConfigs
                .FirstOrDefaultAsync(s => s.Address == signal.Address);

            if (existing != null)
            {
                throw new InvalidOperationException(
                    $"Signal with address {signal.Address} already exists. Use UpdateSignalAsync instead.");
            }

            var entity = SignalConfigEntity.FromModel(signal);
            _dbContext.SignalConfigs.Add(entity);
            await _dbContext.SaveChangesAsync();

            // Update mapping
            _addressToIdMap[entity.Address] = entity.Id;

            return entity.Id;
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new Exception($"Failed to save signal: {ex.Message}", ex);
        }
    }

    public async Task UpdateSignalAsync(int id, ModbusSignal signal)
    {
        try
        {
            var entity = await _dbContext.SignalConfigs.FindAsync(id);
            if (entity == null)
            {
                throw new InvalidOperationException($"Signal with ID {id} not found.");
            }

            // Check if new address conflicts with another signal
            if (entity.Address != signal.Address)
            {
                var conflicting = await _dbContext.SignalConfigs
                    .FirstOrDefaultAsync(s => s.Address == signal.Address && s.Id != id);

                if (conflicting != null)
                {
                    throw new InvalidOperationException(
                        $"Another signal with address {signal.Address} already exists.");
                }

                // Remove old address mapping
                _addressToIdMap.Remove(entity.Address);
            }

            entity.UpdateFromModel(signal);
            await _dbContext.SaveChangesAsync();

            // Update mapping
            _addressToIdMap[entity.Address] = entity.Id;
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new Exception($"Failed to update signal: {ex.Message}", ex);
        }
    }

    public async Task DeleteSignalAsync(int id)
    {
        try
        {
            var entity = await _dbContext.SignalConfigs.FindAsync(id);
            if (entity != null)
            {
                _addressToIdMap.Remove(entity.Address);
                _dbContext.SignalConfigs.Remove(entity);
                await _dbContext.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to delete signal: {ex.Message}", ex);
        }
    }

    public async Task DeleteSignalByAddressAsync(int address)
    {
        try
        {
            var entity = await _dbContext.SignalConfigs
                .FirstOrDefaultAsync(s => s.Address == address);

            if (entity != null)
            {
                _addressToIdMap.Remove(entity.Address);
                _dbContext.SignalConfigs.Remove(entity);
                await _dbContext.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to delete signal by address: {ex.Message}", ex);
        }
    }

    public async Task<ModbusSignal?> GetSignalByIdAsync(int id)
    {
        try
        {
            var entity = await _dbContext.SignalConfigs.FindAsync(id);
            return entity?.ToModel();
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to get signal: {ex.Message}", ex);
        }
    }

    public async Task<ModbusSignal?> GetSignalByAddressAsync(int address)
    {
        try
        {
            var entity = await _dbContext.SignalConfigs
                .FirstOrDefaultAsync(s => s.Address == address);
            return entity?.ToModel();
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to get signal by address: {ex.Message}", ex);
        }
    }

    public async Task<bool> SignalExistsAsync(int address)
    {
        try
        {
            return await _dbContext.SignalConfigs
                .AnyAsync(s => s.Address == address);
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to check signal existence: {ex.Message}", ex);
        }
    }

    public async Task ClearAllSignalsAsync()
    {
        try
        {
            _dbContext.SignalConfigs.RemoveRange(_dbContext.SignalConfigs);
            await _dbContext.SaveChangesAsync();
            _addressToIdMap.Clear();
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to clear signals: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get database ID for a given address
    /// </summary>
    public int? GetIdByAddress(int address)
    {
        return _addressToIdMap.TryGetValue(address, out var id) ? id : null;
    }

    private async Task RefreshAddressMappingAsync()
    {
        _addressToIdMap.Clear();
        var signals = await _dbContext.SignalConfigs
            .Select(s => new { s.Id, s.Address })
            .ToListAsync();

        foreach (var signal in signals)
        {
            _addressToIdMap[signal.Address] = signal.Id;
        }
    }
}
