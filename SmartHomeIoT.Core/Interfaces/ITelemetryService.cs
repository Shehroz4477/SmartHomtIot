// File: SmartHomeIoT.Core/Interfaces/ITelemetryService.cs

namespace SmartHomeIoT.Core.Interfaces;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SmartHomeIoT.Core.Entities;
using SmartHomeIoT.Core.Models;  // Add this using

/// <summary>
/// Interface for telemetry data management
/// </summary>
public interface ITelemetryService
{
    Task<DeviceTelemetry> AddTelemetryAsync(DeviceTelemetry telemetry);
    Task<IEnumerable<DeviceTelemetry>> GetDeviceTelemetryAsync(string deviceId, int limit = 100);
    Task<DeviceTelemetry?> GetLatestTelemetryAsync(string deviceId, string metric);
    Task<IEnumerable<DeviceTelemetry>> GetTelemetryByTimeRangeAsync(
        string deviceId,
        string metric,
        DateTime start,
        DateTime end);
    Task<TelemetryStatistics> GetStatisticsAsync(
        string deviceId,
        string metric,
        DateTime start,
        DateTime end);
    Task<Dictionary<string, string>> GetLatestMetricsAsync(string deviceId);
    Task<int> CleanupOldTelemetryAsync(DateTime olderThan);
    Task<IEnumerable<DeviceTelemetry>> GetTelemetryByDeviceTypeAsync(
        DeviceType deviceType,
        string metric,
        DateTime start,
        DateTime end);
}