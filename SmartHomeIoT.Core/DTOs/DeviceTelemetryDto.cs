// File: SmartHomeIoT.Core/DTOs/DeviceTelemetryDto.cs

namespace SmartHomeIoT.Core.DTOs;

// Using statements
using System;
using System.Text.Json.Serialization;

/// <summary>
/// DTO for receiving telemetry data from devices via MQTT
/// Different from entity because we receive data in a specific format
/// </summary>
public class DeviceTelemetryDto
{
    /// <summary>
    /// Gets or sets the device identifier that sent this telemetry
    /// [JsonPropertyName] - Maps JSON property names to C# property names
    /// Example: JSON has "deviceId" but C# property is DeviceId
    /// </summary>
    [JsonPropertyName("deviceId")]
    public string? DeviceId { get; set; }

    /// <summary>
    /// Gets or sets the metric name
    /// [JsonPropertyName] - Maps "metric" in JSON to Metric property
    /// </summary>
    [JsonPropertyName("metric")]
    public string? Metric { get; set; }

    /// <summary>
    /// Gets or sets the metric value
    /// object? - Can hold any type of value (int, double, string, etc.)
    /// This is useful because different metrics have different value types
    /// </summary>
    [JsonPropertyName("value")]
    public object? Value { get; set; }

    /// <summary>
    /// Gets or sets when the reading was taken
    /// DateTime? - Nullable because device might not send timestamp
    /// If null, we'll use current server time
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime? Timestamp { get; set; }
}