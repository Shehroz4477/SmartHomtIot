// File: SmartHomeIoT.API/DTOs/DeviceResponseDto.cs

namespace SmartHomeIoT.Core.DTOs;

using System;
using System.Collections.Generic;

/// <summary>
/// DTO for returning device information in API responses
/// 
/// Why separate from entity?
/// 1. Control what data is exposed
/// 2. Flatten complex relationships
/// 3. Format data for API consumers
/// 4. Versioning support
/// </summary>
public class DeviceResponseDto
{
    /// <summary>
    /// Database ID
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Device identifier (used in MQTT)
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable name
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Device type (as string)
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Current status (as string)
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Firmware version
    /// </summary>
    public string? FirmwareVersion { get; set; }

    /// <summary>
    /// Last communication time
    /// </summary>
    public DateTime LastSeen { get; set; }

    /// <summary>
    /// Registration date
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Recent telemetry data (last 10 readings)
    /// </summary>
    public List<TelemetryResponseDto> RecentTelemetry { get; set; } = new();
}

/// <summary>
/// DTO for telemetry data in API responses
/// </summary>
public class TelemetryResponseDto
{
    public int Id { get; set; }
    public string Metric { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// DTO for sending commands
/// </summary>
public class DeviceCommandDto
{
    public string Command { get; set; } = string.Empty;
    public Dictionary<string, object>? Parameters { get; set; }
}

/// <summary>
/// DTO for command responses
/// </summary>
public class CommandResponseDto
{
    public bool Success { get; set; }
    public string Command { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// DTO for telemetry statistics
/// </summary>
public class TelemetryStatisticsDto
{
    public string DeviceId { get; set; } = string.Empty;
    public string Metric { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Min { get; set; }
    public double Max { get; set; }
    public double Average { get; set; }
    public double Sum { get; set; }
    public DateTime FirstTimestamp { get; set; }
    public DateTime LastTimestamp { get; set; }
    public string TimeRange { get; set; } = string.Empty;
}