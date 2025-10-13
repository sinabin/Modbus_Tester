using Microsoft.EntityFrameworkCore;
using ModbusTester.Data.Entities;

namespace ModbusTester.Data;

/// <summary>
/// Database context for Modbus Tester application
/// </summary>
public class ModbusDbContext : DbContext
{
    public DbSet<SignalConfigEntity> SignalConfigs { get; set; } = null!;

    public ModbusDbContext(DbContextOptions<ModbusDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure SignalConfig entity
        modelBuilder.Entity<SignalConfigEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SignalName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Address).IsRequired();
            entity.Property(e => e.DataType).IsRequired();
            entity.Property(e => e.Scale).HasDefaultValue(1.0);
            entity.Property(e => e.Unit).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("datetime('now')");

            // Create index on SignalName for faster lookups
            entity.HasIndex(e => e.SignalName);

            // Create index on Address for faster lookups
            entity.HasIndex(e => e.Address);
        });
    }
}
