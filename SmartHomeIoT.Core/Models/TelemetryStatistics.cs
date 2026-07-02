// File: SmartHomeIoT.Core/Models/TelemetryStatistics.cs

namespace SmartHomeIoT.Core.Models;

using System;

/// <summary>
/// Statistics class for telemetry data
/// Represents aggregated statistical information from telemetry readings
/// </summary>
public class TelemetryStatistics
{
    /// <summary>
    /// Total number of data points
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// Minimum value in the dataset
    /// </summary>
    public double Min { get; set; }

    /// <summary>
    /// Maximum value in the dataset
    /// </summary>
    public double Max { get; set; }

    /// <summary>
    /// Average (mean) value
    /// </summary>
    public double Average { get; set; }

    /// <summary>
    /// Sum of all values
    /// </summary>
    public double Sum { get; set; }

    /// <summary>
    /// Timestamp of the first reading
    /// </summary>
    public DateTime FirstTimestamp { get; set; }

    /// <summary>
    /// Timestamp of the last reading
    /// </summary>
    public DateTime LastTimestamp { get; set; }
}