// File: SmartHomeIoT.Infrastructure/Data/ApplicationDbContext.cs

namespace SmartHomeIoT.Infrastructure.Data;

// Using statements - importing required namespaces
using Microsoft.EntityFrameworkCore;              // Main EF Core functionality
using Microsoft.EntityFrameworkCore.ChangeTracking; // For entity tracking
using SmartHomeIoT.Core.Entities;                // Our entity models
using System;                                    // For DateTime
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Threading;                          // For CancellationToken
using System.Threading.Tasks;                    // For async Task

/// <summary>
/// ApplicationDbContext - Represents our database session
/// 
/// Entity Framework Core Concepts:
/// 1. DbContext: The main class that coordinates Entity Framework functionality
/// 2. DbSet<T>: Represents a table in the database
/// 3. DbContextOptions: Configuration for the context
/// 4. Migrations: Manages database schema changes
/// 5. Change Tracking: Tracks changes to entities
/// 
/// This is the bridge between our C# code and the database
/// </summary>
public class ApplicationDbContext : DbContext
{
    /// <summary>
    /// Constructor - passes options to base DbContext class
    /// 
    /// Options include:
    /// - Connection string
    /// - Logging configuration
    /// - Query behavior
    /// - Model configuration
    /// </summary>
    /// <param name="options">Configuration options for the context</param>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
        // Empty constructor - all configuration is in OnModelCreating
    }

    /// <summary>
    /// DbSet for Devices - represents the Devices table
    /// 
    /// DbSet<T> Properties:
    /// 1. Provide access to database tables
    /// 2. Support LINQ queries
    /// 3. Enable CRUD operations
    /// 4. Track entity changes
    /// </summary>
    public DbSet<Device> Devices { get; set; }

    /// <summary>
    /// DbSet for DeviceTelemetries - represents the Telemetries table
    /// </summary>
    public DbSet<DeviceTelemetry> DeviceTelemetries { get; set; }

    /// <summary>
    /// Overrides OnModelCreating to configure entity mappings
    /// 
    /// Fluent API Configuration:
    /// - Configure table names and schemas
    /// - Set primary keys
    /// - Configure relationships (foreign keys)
    /// - Set column types and constraints
    /// - Configure indexes
    /// - Define data seeding
    /// 
    /// This is called when the model is being built
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Call base method first (good practice)
        base.OnModelCreating(modelBuilder);

        // Configure the Device entity
        modelBuilder.Entity<Device>(entity =>
        {
            // Set the table name (optional - defaults to class name pluralized)
            entity.ToTable("Devices");

            // Configure primary key
            entity.HasKey(d => d.Id);  // Id property is the primary key

            // Configure properties
            // IsRequired() = NOT NULL in database
            entity.Property(d => d.DeviceId)
                .IsRequired()
                .HasMaxLength(100)      // Max length in database
                .HasColumnName("DeviceIdentifier"); // Custom column name

            entity.Property(d => d.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(d => d.Type)
                .IsRequired()
                .HasConversion<string>()  // Store enum as string in database
                .HasMaxLength(50);

            entity.Property(d => d.Status)
                .IsRequired()
                .HasConversion<string>()  // Store enum as string
                .HasMaxLength(20);

            entity.Property(d => d.FirmwareVersion)
                .HasMaxLength(50);

            entity.Property(d => d.LastSeen)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()"); // SQL default value

            entity.Property(d => d.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            // Configure unique constraint on DeviceId
            // Prevents duplicate device IDs
            entity.HasIndex(d => d.DeviceId)
                .IsUnique()
                .HasDatabaseName("IX_Devices_DeviceId");

            // Configure index on Status for faster queries
            entity.HasIndex(d => d.Status)
                .HasDatabaseName("IX_Devices_Status");

            // Configure index on LastSeen for status checks
            entity.HasIndex(d => d.LastSeen)
                .HasDatabaseName("IX_Devices_LastSeen");

            // Configure relationship with Telemetries
            // One Device has many Telemetries
            entity.HasMany(d => d.Telemetries)
                .WithOne(t => t.Device)  // One Telemetry has one Device
                .HasForeignKey(t => t.DeviceId)  // Foreign key property
                .OnDelete(DeleteBehavior.Cascade)  // Delete telemetry when device is deleted
                .IsRequired();  // DeviceId is required
        });

        // Configure the DeviceTelemetry entity
        modelBuilder.Entity<DeviceTelemetry>(entity =>
        {
            // Set table name
            entity.ToTable("DeviceTelemetries");

            // Configure primary key
            entity.HasKey(t => t.Id);

            // Configure properties
            entity.Property(t => t.Metric)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(t => t.Value)
                .IsRequired()
                .HasMaxLength(100);  // Values can be long

            entity.Property(t => t.Timestamp)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            // Configure composite index on DeviceId and Timestamp
            // This is useful for querying recent data
            entity.HasIndex(t => new { t.DeviceId, t.Timestamp })
                .HasDatabaseName("IX_DeviceTelemetries_DeviceId_Timestamp");

            // Configure index on Metric for filtering
            entity.HasIndex(t => t.Metric)
                .HasDatabaseName("IX_DeviceTelemetries_Metric");

            // Configure index on Timestamp for time-based queries
            entity.HasIndex(t => t.Timestamp)
                .HasDatabaseName("IX_DeviceTelemetries_Timestamp");
        });
    }

    /// <summary>
    /// Overrides SaveChangesAsync to add audit functionality
    /// 
    /// Audit Features:
    /// 1. Automatically set CreatedAt for new entities
    /// 2. Update LastSeen for devices
    /// 3. Can be extended for more audit fields
    /// 
    /// This is called before changes are saved to the database
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Get all entities that are being added or modified
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is Device || e.Entity is DeviceTelemetry);

        foreach (var entry in entries)
        {
            // Handle Device entities
            if (entry.Entity is Device device)
            {
                if (entry.State == EntityState.Added)
                {
                    // Set creation date for new devices
                    device.CreatedAt = DateTime.UtcNow;
                    device.LastSeen = DateTime.UtcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    // Update last seen when device properties change
                    device.LastSeen = DateTime.UtcNow;
                }
            }

            // Handle Telemetry entities
            if (entry.Entity is DeviceTelemetry telemetry)
            {
                if (entry.State == EntityState.Added)
                {
                    // Set timestamp for new telemetry if not provided
                    if (telemetry.Timestamp == default)
                    {
                        telemetry.Timestamp = DateTime.UtcNow;
                    }
                }
            }
        }

        // Call base SaveChangesAsync to actually save to database
        return await base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Synchronous version of SaveChanges
    /// </summary>
    public override int SaveChanges()
    {
        // Use async version but synchronously wait
        return SaveChangesAsync().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Ensures the database is created and migrations are applied
    /// Called during application startup
    /// </summary>
    public async Task EnsureDatabaseCreatedAsync()
    {
        // Apply any pending migrations and create database if it doesn't exist
        await Database.MigrateAsync();
    }
}