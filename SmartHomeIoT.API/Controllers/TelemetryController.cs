// File: SmartHomeIoT.API/Controllers/TelemetryController.cs

namespace SmartHomeIoT.API.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SmartHomeIoT.Core.Interfaces;
using SmartHomeIoT.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SmartHomeIoT.Core.Exceptions;

/// <summary>
/// Controller for telemetry-specific operations
/// 
/// Provides advanced telemetry queries and statistics
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryService _telemetryService;
    private readonly IDeviceService _deviceService;
    private readonly ILogger<TelemetryController> _logger;

    public TelemetryController(
        ITelemetryService telemetryService,
        IDeviceService deviceService,
        ILogger<TelemetryController> logger)
    {
        _telemetryService = telemetryService;
        _deviceService = deviceService;
        _logger = logger;
    }

    /// <summary>
    /// GET: api/telemetry/statistics
    /// Gets statistical summary for a device's metric
    /// 
    /// Query Parameters:
    /// - deviceId: Device identifier
    /// - metric: Metric type (e.g., "temperature")
    /// - days: Number of days to look back (default: 7)
    /// </summary>
    [HttpGet("statistics")]
[ProducesResponseType(typeof(TelemetryStatisticsDto), StatusCodes.Status200OK)]
public async Task<ActionResult<TelemetryStatisticsDto>> GetStatistics(
    [FromQuery] string deviceId,
    [FromQuery] string metric,
    [FromQuery] int days = 7)
{
    try
    {
        _logger.LogInformation($"Getting statistics for {deviceId}, metric: {metric}, days: {days}");
        
        if (string.IsNullOrEmpty(deviceId))
            return BadRequest("Device ID is required");
        
        if (string.IsNullOrEmpty(metric))
            return BadRequest("Metric is required");
        
        if (days <= 0 || days > 30)
            return BadRequest("Days must be between 1 and 30");
        
        var endDate = DateTime.UtcNow;
        var startDate = endDate.AddDays(-days);
        
        // This now returns the correct type
        var stats = await _telemetryService.GetStatisticsAsync(
            deviceId, 
            metric, 
            startDate, 
            endDate);
        
        return Ok(new TelemetryStatisticsDto
        {
            DeviceId = deviceId,
            Metric = metric,
            Count = stats.Count,
            Min = stats.Min,
            Max = stats.Max,
            Average = stats.Average,
            Sum = stats.Sum,
            FirstTimestamp = stats.FirstTimestamp,
            LastTimestamp = stats.LastTimestamp,
            TimeRange = $"{startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}"
        });
    }
    catch (NotFoundException ex)
    {
        return NotFound(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error getting statistics");
        return StatusCode(500, "An error occurred");
    }
}

    /// <summary>
    /// GET: api/telemetry/latest/{deviceId}
    /// Gets the latest reading for each metric from a device
    /// </summary>
    [HttpGet("latest/{deviceId}")]
    [ProducesResponseType(typeof(Dictionary<string, string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Dictionary<string, string>>> GetLatestMetrics(string deviceId)
    {
        try
        {
            _logger.LogInformation($"Getting latest metrics for {deviceId}");

            var latestMetrics = await _telemetryService.GetLatestMetricsAsync(deviceId);

            return Ok(latestMetrics);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting latest metrics for {deviceId}");
            return StatusCode(500, "An error occurred");
        }
    }
}