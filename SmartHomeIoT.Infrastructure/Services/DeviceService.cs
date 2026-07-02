// File: SmartHomeIoT.Infrastructure/Services/DeviceService.cs

namespace SmartHomeIoT.Infrastructure.Services;

// Using statements
using System;                                    // For basic types
using System.Collections.Generic;                // For IEnumerable
using System.Linq;                               // For LINQ queries
using System.Text.Json;                          // For JSON serialization
using System.Threading.Tasks;                    // For async Task
using Microsoft.EntityFrameworkCore;             // For EF Core operations
using Microsoft.Extensions.Logging;              // For logging
using SmartHomeIoT.Core.DTOs;                    // For DTOs
using SmartHomeIoT.Core.Entities;                // For entities
using SmartHomeIoT.Core.Exceptions;              // For custom exceptions
using SmartHomeIoT.Core.Interfaces;              // For interfaces
using SmartHomeIoT.Infrastructure.Data;           // For DbContext

/// <summary>
/// Implementation of IDeviceService
/// 
/// Service Layer Pattern:
/// 1. Contains business logic
/// 2. Coordinates between controllers and repositories
/// 3. Implements use cases
/// 4. Handles transactions and validation
/// 5. Integrates with external services
/// </summary>
public class DeviceService : IDeviceService
{
    // Private fields - dependencies
    private readonly ApplicationDbContext _context;
    private readonly IMqttService _mqttService;
    private readonly ILogger<DeviceService> _logger;

    /// <summary>
    /// Constructor - injects dependencies
    /// </summary>
    public DeviceService(
        ApplicationDbContext context,
        IMqttService mqttService,
        ILogger<DeviceService> logger)
    {
        _context = context;
        _mqttService = mqttService;
        _logger = logger;
    }

    /// <summary>
    /// Registers a new device in the system
    /// 
    /// Process:
    /// 1. Validate input
    /// 2. Check if device already exists
    /// 3. Create device entity
    /// 4. Save to database
    /// 5. Send configuration to device
    /// 6. Return created device
    /// </summary>
    public async Task<Device> RegisterDeviceAsync(RegisterDeviceDto dto)
    {
        // Validate: Check if DeviceId is provided
        if (string.IsNullOrEmpty(dto.DeviceId))
        {
            // Generate a DeviceId if not provided
            dto.DeviceId = $"DEV_{Guid.NewGuid():N}";
            // Guid.NewGuid():N format - removes dashes for cleaner ID
        }

        // Validate: Check for duplicate DeviceId
        var existingDevice = await _context.Devices
            .FirstOrDefaultAsync(d => d.DeviceId == dto.DeviceId);

        if (existingDevice != null)
        {
            // Throw custom exception with clear message
            throw new ValidationException($"Device with ID {dto.DeviceId} already exists");
        }

        // Create new device entity from DTO
        // This is manual mapping - we could use AutoMapper for complex scenarios
        var device = new Device
        {
            DeviceId = dto.DeviceId,
            Name = dto.Name,
            Type = dto.Type,
            Status = DeviceStatus.Offline,  // New devices start offline
            FirmwareVersion = dto.FirmwareVersion,
            CreatedAt = DateTime.UtcNow,
            LastSeen = DateTime.UtcNow,
            Telemetries = new List<DeviceTelemetry>()  // Initialize empty collection
        };

        // Add device to database
        _context.Devices.Add(device);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Registered device: {device.DeviceId} - {device.Name}");

        // Send initial configuration to device via MQTT
        try
        {
            await SendDeviceConfigurationAsync(device.DeviceId);
            _logger.LogInformation($"Configuration sent to {device.DeviceId}");
        }
        catch (Exception ex)
        {
            // Log error but don't fail registration
            _logger.LogError(ex, $"Failed to send config to {device.DeviceId}");
        }

        return device;
    }

    /// <summary>
    /// Gets a device by its DeviceId
    /// 
    /// Includes related telemetry data for completeness
    /// </summary>
    public async Task<Device> GetByDeviceIdAsync(string deviceId)
    {
        // Query database with LINQ
        // Include() - Eager loading of related data
        var device = await _context.Devices
            .Include(d => d.Telemetries)  // Include telemetry data
            .FirstOrDefaultAsync(d => d.DeviceId == deviceId);

        // Check if device exists
        if (device == null)
        {
            // Throw custom not found exception
            throw new NotFoundException($"Device with ID {deviceId} not found");
        }

        return device;
    }

    /// <summary>
    /// Updates device status
    /// 
    /// Used when:
    /// - Device connects/disconnects
    /// - Device reports an error
    /// - Device enters update mode
    /// </summary>
    public async Task UpdateStatusAsync(string deviceId, DeviceStatus status)
    {
        // Get the device
        var device = await GetByDeviceIdAsync(deviceId);

        // Update status
        device.Status = status;
        device.LastSeen = DateTime.UtcNow;

        // Save changes
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Device {deviceId} status updated to {status}");
    }

    /// <summary>
    /// Updates the last seen timestamp
    /// 
    /// Called when:
    /// - Device sends telemetry
    /// - Device sends status update
    /// - Device responds to command
    /// 
    /// This helps determine if a device is still active
    /// </summary>
    public async Task UpdateLastSeenAsync(string deviceId)
    {
        // Get device
        var device = await GetByDeviceIdAsync(deviceId);

        // Update last seen
        device.LastSeen = DateTime.UtcNow;

        // If device was offline, mark it as online
        if (device.Status == DeviceStatus.Offline)
        {
            device.Status = DeviceStatus.Online;
        }

        // Save changes
        await _context.SaveChangesAsync();

        _logger.LogDebug($"Updated last seen for {deviceId}");
    }

    /// <summary>
    /// Sends a command to a device
    /// 
    /// Commands are sent via MQTT
    /// Examples:
    /// - "turn_on" - Turn on device
    /// - "turn_off" - Turn off device
    /// - "update_firmware" - Start firmware update
    /// - "reboot" - Reboot device
    /// - "set_brightness" - Set brightness level
    /// </summary>
    public async Task<bool> SendCommandAsync(string deviceId, DeviceCommand command)
    {
        try
        {
            // Build the MQTT topic
            var topic = $"devices/{deviceId}/command";

            // Serialize command to JSON
            var payload = JsonSerializer.Serialize(command);

            // Publish command to device
            await _mqttService.PublishAsync(topic, payload, retain: false);

            _logger.LogInformation($"Command sent to {deviceId}: {command.Command} with params: {command.Parameters}");

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send command to {deviceId}");
            return false;
        }
    }

    /// <summary>
    /// Gets all devices in the system
    /// 
    /// Includes recent telemetry for each device
    /// </summary>
    public async Task<IEnumerable<Device>> GetAllDevicesAsync()
    {
        // Query all devices with their telemetry
        // Order by creation date
        return await _context.Devices
            .Include(d => d.Telemetries
                .OrderByDescending(t => t.Timestamp)
                .Take(10))  // Only take 10 most recent telemetry records
            .OrderBy(d => d.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Sends configuration to a device
    /// 
    /// Configuration includes:
    /// - Reporting interval
    /// - Sensor settings
    /// - Thresholds
    /// - Feature flags
    /// </summary>
    private async Task SendDeviceConfigurationAsync(string deviceId)
    {
        // Build configuration object
        var config = new
        {
            reportingInterval = 30,  // seconds
            sensors = new[] { "temperature", "humidity", "pressure" },
            thresholds = new
            {
                temperature = new { min = 15.0, max = 35.0 },
                humidity = new { min = 30.0, max = 70.0 },
                pressure = new { min = 960.0, max = 1020.0 }
            },
            features = new
            {
                led = true,
                buzzer = true,
                oled = false
            },
            configVersion = "1.0.0"
        };

        // Serialize to JSON
        var payload = JsonSerializer.Serialize(config);

        // Publish to device's config topic
        var topic = $"devices/{deviceId}/config";
        await _mqttService.PublishAsync(topic, payload, retain: true);  // Retain = true so device can get config when it connects

        _logger.LogInformation($"Configuration sent to {deviceId}");
    }

    /// <summary>
    /// Gets online devices (devices seen in the last 5 minutes)
    /// </summary>
    public async Task<IEnumerable<Device>> GetOnlineDevicesAsync()
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-5);  // 5 minutes ago

        return await _context.Devices
            .Where(d => d.LastSeen >= cutoff && d.Status == DeviceStatus.Online)
            .OrderByDescending(d => d.LastSeen)
            .ToListAsync();
    }

    /// <summary>
    /// Gets devices by type
    /// </summary>
    public async Task<IEnumerable<Device>> GetDevicesByTypeAsync(DeviceType type)
    {
        return await _context.Devices
            .Where(d => d.Type == type)
            .Include(d => d.Telemetries.OrderByDescending(t => t.Timestamp).Take(1))  // Latest telemetry
            .ToListAsync();
    }

    /// <summary>
    /// Deletes a device
    /// 
    /// Cascade delete will remove all telemetry data as well
    /// </summary>
    public async Task<bool> DeleteDeviceAsync(string deviceId)
    {
        // Get device
        var device = await GetByDeviceIdAsync(deviceId);

        // Remove from database
        _context.Devices.Remove(device);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Device {deviceId} deleted");

        // Send delete notification
        try
        {
            await _mqttService.PublishAsync($"devices/{deviceId}/delete", "Device deleted");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Failed to send delete notification to {deviceId}");
        }

        return true;
    }
}