// File: SmartHomeIoT.Core/Entities/DeviceTelemetry.cs

namespace SmartHomeIoT.Core.Entities;

// Using statements - importing necessary namespaces
using System;                      // For DateTime
using System.Text.Json.Serialization;  // For JSON serialization attributes

/// <summary>
/// Represents a single data point/measurement from a device
/// This is an entity - it will be stored in our database
/// Each instance is one reading from a sensor or device
/// </summary>
public class DeviceTelemetry
{
    /// <summary>
    /// Primary key - unique identifier for this telemetry record
    /// int - 32-bit integer, auto-increment in database
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Foreign key - references the Device this telemetry belongs to
    /// int - matches the Device.Id type
    /// This creates a relationship between Telemetry and Device
    /// </summary>
    public int DeviceId { get; set; }

    /// <summary>
    /// Navigation property - The Device this telemetry belongs to
    /// Device type - references the parent Device entity
    /// = null! - The null-forgiving operator (!) tells compiler this won't be null at runtime
    /// This is used for Entity Framework navigation
    /// </summary>
    public Device Device { get; set; } = null!;

    /// <summary>
    /// Gets or sets the type/name of the metric being measured
    /// Examples: "temperature", "humidity", "battery_level"
    /// string - A sequence of Unicode characters
    /// = string.Empty - Initialize to empty to avoid null
    /// </summary>
    public string Metric { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the actual measurement value
    /// string - Stored as string for flexibility (can handle numbers, JSON, etc.)
    /// We'll parse this to appropriate types when reading
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when this telemetry data was recorded
    /// DateTime - Stores both date and time with precision
    /// [JsonPropertyName("timestamp")] - Tells JSON serializer to use "timestamp" in JSON
    /// This is useful when communicating with external systems
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }
}