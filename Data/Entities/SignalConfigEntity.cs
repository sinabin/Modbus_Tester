using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ModbusTester.Models;

namespace ModbusTester.Data.Entities;

/// <summary>
/// Entity class for storing Modbus signal configuration in database
/// </summary>
[Table("SignalConfigs")]
public class SignalConfigEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string SignalName { get; set; } = string.Empty;

    [Required]
    public int Address { get; set; }

    [Required]
    public ModbusDataType DataType { get; set; } = ModbusDataType.HoldingRegister;

    public int? PollingOverrideMs { get; set; }

    public double Scale { get; set; } = 1.0;

    [MaxLength(50)]
    public string Unit { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Convert entity to domain model
    /// </summary>
    public ModbusSignal ToModel()
    {
        return new ModbusSignal(SignalName, Address, DataType)
        {
            PollingOverrideMs = PollingOverrideMs,
            Scale = Scale,
            Unit = Unit,
            Description = Description
        };
    }

    /// <summary>
    /// Create entity from domain model
    /// </summary>
    public static SignalConfigEntity FromModel(ModbusSignal signal)
    {
        return new SignalConfigEntity
        {
            SignalName = signal.SignalName,
            Address = signal.Address,
            DataType = signal.DataType,
            PollingOverrideMs = signal.PollingOverrideMs,
            Scale = signal.Scale,
            Unit = signal.Unit,
            Description = signal.Description,
            UpdatedAt = DateTime.Now
        };
    }

    /// <summary>
    /// Update entity from domain model
    /// </summary>
    public void UpdateFromModel(ModbusSignal signal)
    {
        SignalName = signal.SignalName;
        Address = signal.Address;
        DataType = signal.DataType;
        PollingOverrideMs = signal.PollingOverrideMs;
        Scale = signal.Scale;
        Unit = signal.Unit;
        Description = signal.Description;
        UpdatedAt = DateTime.Now;
    }
}
