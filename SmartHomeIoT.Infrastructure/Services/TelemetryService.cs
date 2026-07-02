// File: SmartHomeIoT.Infrastructure/Services/TelemetryService.cs

namespace SmartHomeIoT.Infrastructure.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartHomeIoT.Core.Entities;
using SmartHomeIoT.Core.Interfaces;
using SmartHomeIoT.Core.Models;
using SmartHomeIoT.Infrastructure.Data;

/// <summary>
/// Implementation of ITelemetryService
/// Handles all telemetry data operations including storage, retrieval, and statistics
/// </summary>
public class TelemetryService : ITelemetryService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<TelemetryService> _logger;
    private readonly IDeviceService _deviceService;

    /// <summary>
    /// Constructor - injects dependencies
    /// </summary>
    public TelemetryService(
        ApplicationDbContext context,
        ILogger<TelemetryService> logger,
        IDeviceService deviceService)
    {
        _context = context;
        _logger = logger;
        _deviceService = deviceService;
    }

    /// <summary>
    /// Adds a new telemetry record to the database
    /// </summary>
    public async Task<DeviceTelemetry> AddTelemetryAsync(DeviceTelemetry telemetry)
    {
        // Validate required fields
        if (string.IsNullOrEmpty(telemetry.Metric))
        {
            throw new ArgumentException("Metric cannot be empty");
        }

        if (string.IsNullOrEmpty(telemetry.Value))
        {
            throw new ArgumentException("Value cannot be empty");
        }

        // Set timestamp if not provided
        if (telemetry.Timestamp == default)
        {
            telemetry.Timestamp = DateTime.UtcNow;
        }

        // Add to database
        await _context.DeviceTelemetries.AddAsync(telemetry);
        await _context.SaveChangesAsync();

        _logger.LogDebug($"Added telemetry: Device={telemetry.DeviceId}, Metric={telemetry.Metric}, Value={telemetry.Value}");

        return telemetry;
    }

    /// <summary>
    /// Gets recent telemetry for a specific device
    /// </summary>
    public async Task<IEnumerable<DeviceTelemetry>> GetDeviceTelemetryAsync(string deviceId, int limit = 100)
    {
        // Get the device first to get its database ID
        var device = await _deviceService.GetByDeviceIdAsync(deviceId);

        // Query telemetry using the device's database ID
        return await _context.DeviceTelemetries
            .Where(t => t.DeviceId == device.Id)
            .OrderByDescending(t => t.Timestamp)
            .Take(limit)
            .ToListAsync();
    }

    /// <summary>
    /// Gets the latest telemetry reading for a specific metric
    /// </summary>
    public async Task<DeviceTelemetry?> GetLatestTelemetryAsync(string deviceId, string metric)
    {
        var device = await _deviceService.GetByDeviceIdAsync(deviceId);

        return await _context.DeviceTelemetries
            .Where(t => t.DeviceId == device.Id && t.Metric == metric)
            .OrderByDescending(t => t.Timestamp)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Gets telemetry data within a time range
    /// </summary>
    public async Task<IEnumerable<DeviceTelemetry>> GetTelemetryByTimeRangeAsync(
        string deviceId,
        string metric,
        DateTime start,
        DateTime end)
    {
        var device = await _deviceService.GetByDeviceIdAsync(deviceId);

        return await _context.DeviceTelemetries
            .Where(t => t.DeviceId == device.Id &&
                       t.Metric == metric &&
                       t.Timestamp >= start &&
                       t.Timestamp <= end)
            .OrderBy(t => t.Timestamp)
            .ToListAsync();
    }

    /// <summary>
    /// Gets aggregated statistics for a metric
    /// FIXED: CS8629 warning at line 157 resolved
    /// </summary>
    public async Task<TelemetryStatistics> GetStatisticsAsync(
        string deviceId,
        string metric,
        DateTime start,
        DateTime end)
    {
        var device = await _deviceService.GetByDeviceIdAsync(deviceId);

        // Get all telemetry data for the specified time range
        var telemetry = await _context.DeviceTelemetries
            .Where(t => t.DeviceId == device.Id &&
                       t.Metric == metric &&
                       t.Timestamp >= start &&
                       t.Timestamp <= end)
            .ToListAsync();

        // If no data, return empty statistics
        if (!telemetry.Any())
        {
            return new TelemetryStatistics
            {
                Count = 0,
                Min = 0,
                Max = 0,
                Average = 0,
                Sum = 0,
                FirstTimestamp = DateTime.UtcNow,
                LastTimestamp = DateTime.UtcNow
            };
        }

        // FIX: Use .GetValueOrDefault() or cast with null-forgiving operator
        // Option 1: Using GetValueOrDefault() - safest
        var values = telemetry
            .Select(t => double.TryParse(t.Value, out var val) ? val : (double?)null)
            .Where(v => v.HasValue)
            .Select(v => v.GetValueOrDefault())  // ← FIXED: No CS8629 warning
            .ToList();

        // Alternative fix (Option 2): Use null-forgiving operator
        // .Select(v => v!.Value)  

        // If no valid numeric values, return basic stats
        if (!values.Any())
        {
            return new TelemetryStatistics
            {
                Count = telemetry.Count,
                Min = 0,
                Max = 0,
                Average = 0,
                Sum = 0,
                FirstTimestamp = telemetry.Min(t => t.Timestamp),
                LastTimestamp = telemetry.Max(t => t.Timestamp)
            };
        }

        // Calculate statistics
        return new TelemetryStatistics
        {
            Count = values.Count,
            Min = values.Min(),
            Max = values.Max(),
            Average = values.Average(),
            Sum = values.Sum(),
            FirstTimestamp = telemetry.Min(t => t.Timestamp),
            LastTimestamp = telemetry.Max(t => t.Timestamp)
        };
    }

    /// <summary>
    /// Gets the latest reading for each metric for a device
    /// </summary>
    public async Task<Dictionary<string, string>> GetLatestMetricsAsync(string deviceId)
    {
        var device = await _deviceService.GetByDeviceIdAsync(deviceId);

        // Get all metrics with their latest values
        var metrics = await _context.DeviceTelemetries
            .Where(t => t.DeviceId == device.Id)
            .GroupBy(t => t.Metric)
            .Select(g => new
            {
                Metric = g.Key,
                Latest = g.OrderByDescending(t => t.Timestamp).FirstOrDefault()
            })
            .ToListAsync();

        // Build dictionary with safe null handling
        var result = new Dictionary<string, string>();
        foreach (var item in metrics)
        {
            if (item.Latest != null)
            {
                if (!string.IsNullOrEmpty(item.Latest.Value))
                {
                    result[item.Metric] = item.Latest.Value;
                }
                else
                {
                    result[item.Metric] = "N/A";
                }
            }
            else
            {
                result[item.Metric] = "N/A";
            }
        }

        return result;
    }

    /// <summary>
    /// Cleans up old telemetry data (data retention)
    /// </summary>
    public async Task<int> CleanupOldTelemetryAsync(DateTime olderThan)
    {
        // Find old telemetry records
        var oldTelemetry = _context.DeviceTelemetries
            .Where(t => t.Timestamp < olderThan);

        // Count items to be deleted
        var count = await oldTelemetry.CountAsync();

        if (count > 0)
        {
            // Delete old telemetry
            _context.DeviceTelemetries.RemoveRange(oldTelemetry);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Cleaned up {count} old telemetry records older than {olderThan}");
        }

        return count;
    }

    /// <summary>
    /// Gets telemetry for all devices of a specific type
    /// </summary>
    public async Task<IEnumerable<DeviceTelemetry>> GetTelemetryByDeviceTypeAsync(
        DeviceType deviceType,
        string metric,
        DateTime start,
        DateTime end)
    {
        // Get all device IDs of the specified type
        var deviceIds = await _context.Devices
            .Where(d => d.Type == deviceType)
            .Select(d => d.Id)
            .ToListAsync();

        // Get telemetry for these devices
        return await _context.DeviceTelemetries
            .Where(t => deviceIds.Contains(t.DeviceId) &&
                       t.Metric == metric &&
                       t.Timestamp >= start &&
                       t.Timestamp <= end)
            .OrderBy(t => t.Timestamp)
            .ToListAsync();
    }
}