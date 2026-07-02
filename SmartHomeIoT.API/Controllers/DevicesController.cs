// File: SmartHomeIoT.API/Controllers/DevicesController.cs

namespace SmartHomeIoT.API.Controllers;

// Using statements - importing required namespaces
using Microsoft.AspNetCore.Mvc;                    // For API controller attributes
using Microsoft.AspNetCore.RateLimiting;           // For rate limiting
using Microsoft.Extensions.Logging;                // For logging
using SmartHomeIoT.Core.DTOs;                      // For DTOs
using SmartHomeIoT.Core.Entities;                  // For entities
using SmartHomeIoT.Core.Exceptions;                // For custom exceptions
using SmartHomeIoT.Core.Interfaces;                // For service interfaces
using System;                                      // For basic types
using System.Collections.Generic;                  // For IEnumerable
using System.Linq;                                 // For LINQ
using System.Threading.Tasks;                      // For async Task

/// <summary>
/// API Controller for managing IoT devices
/// 
/// REST API Concepts:
/// 1. GET - Retrieve resources
/// 2. POST - Create resources
/// 3. PUT - Update resources
/// 4. DELETE - Remove resources
/// 5. HTTP Status Codes - Indicate operation results
/// 6. Route Attributes - Define URL endpoints
/// 
/// [ApiController] - Enables automatic model validation and binding
/// [Route] - Defines the URL path for this controller
/// </summary>
[ApiController]
[Route("api/[controller]")]  // Route: /api/devices
[Produces("application/json")]  // All actions return JSON
public class DevicesController : ControllerBase
{
    // Private fields - dependencies
    private readonly IDeviceService _deviceService;
    private readonly ITelemetryService _telemetryService;
    private readonly ILogger<DevicesController> _logger;

    /// <summary>
    /// Constructor - injects dependencies
    /// </summary>
    public DevicesController(
        IDeviceService deviceService,
        ITelemetryService telemetryService,
        ILogger<DevicesController> logger)
    {
        _deviceService = deviceService;
        _telemetryService = telemetryService;
        _logger = logger;
    }

    /// <summary>
    /// GET: api/devices
    /// Gets all registered devices
    /// 
    /// HTTP GET - Read operation
    /// 200 OK - Success with data
    /// 500 Internal Server Error - Server error
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DeviceResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<DeviceResponseDto>>> GetAllDevices()
    {
        try
        {
            _logger.LogInformation("Getting all devices");

            // Get devices from service
            var devices = await _deviceService.GetAllDevicesAsync();

            // Map entities to DTOs
            // DTOs ensure we don't expose internal entity structure
            var response = devices.Select(device => new DeviceResponseDto
            {
                Id = device.Id,
                DeviceId = device.DeviceId,
                Name = device.Name,
                Type = device.Type.ToString(),
                Status = device.Status.ToString(),
                FirmwareVersion = device.FirmwareVersion,
                LastSeen = device.LastSeen,
                CreatedAt = device.CreatedAt,
                RecentTelemetry = device.Telemetries.Select(t => new TelemetryResponseDto
                {
                    Metric = t.Metric,
                    Value = t.Value,
                    Timestamp = t.Timestamp
                }).ToList()
            });

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all devices");
            return StatusCode(500, "An error occurred while retrieving devices");
        }
    }

    /// <summary>
    /// GET: api/devices/{deviceId}
    /// Gets a specific device by its DeviceId
    /// 
    /// Route Parameter: deviceId from URL
    /// 200 OK - Device found
    /// 404 Not Found - Device doesn't exist
    /// 500 Internal Server Error - Server error
    /// </summary>
    [HttpGet("{deviceId}")]
    [ProducesResponseType(typeof(DeviceResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DeviceResponseDto>> GetDevice(string deviceId)
    {
        try
        {
            _logger.LogInformation($"Getting device: {deviceId}");

            // Get device from service
            var device = await _deviceService.GetByDeviceIdAsync(deviceId);

            // Map to DTO
            var response = new DeviceResponseDto
            {
                Id = device.Id,
                DeviceId = device.DeviceId,
                Name = device.Name,
                Type = device.Type.ToString(),
                Status = device.Status.ToString(),
                FirmwareVersion = device.FirmwareVersion,
                LastSeen = device.LastSeen,
                CreatedAt = device.CreatedAt,
                RecentTelemetry = device.Telemetries.Take(10).Select(t => new TelemetryResponseDto
                {
                    Metric = t.Metric,
                    Value = t.Value,
                    Timestamp = t.Timestamp
                }).ToList()
            };

            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning(ex.Message);
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting device {deviceId}");
            return StatusCode(500, "An error occurred while retrieving the device");
        }
    }

    /// <summary>
    /// POST: api/devices
    /// Registers a new device
    /// 
    /// HTTP POST - Create operation
    /// [FromBody] - Read DTO from request body
    /// 201 Created - Device successfully created
    /// 400 Bad Request - Invalid data
    /// 409 Conflict - Device already exists
    /// 500 Internal Server Error - Server error
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(DeviceResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DeviceResponseDto>> RegisterDevice([FromBody] RegisterDeviceDto dto)
    {
        try
        {
            _logger.LogInformation($"Registering device: {dto.DeviceId ?? "Auto-generated"}");

            // Validate model state (automatic with [ApiController])
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Register device
            var device = await _deviceService.RegisterDeviceAsync(dto);

            // Map to response DTO
            var response = new DeviceResponseDto
            {
                Id = device.Id,
                DeviceId = device.DeviceId,
                Name = device.Name,
                Type = device.Type.ToString(),
                Status = device.Status.ToString(),
                FirmwareVersion = device.FirmwareVersion,
                LastSeen = device.LastSeen,
                CreatedAt = device.CreatedAt
            };

            // Return 201 Created with location header
            return CreatedAtAction(
                nameof(GetDevice),
                new { deviceId = device.DeviceId },
                response);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex.Message);
            return Conflict(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering device");
            return StatusCode(500, "An error occurred while registering the device");
        }
    }

    /// <summary>
    /// POST: api/devices/{deviceId}/command
    /// Sends a command to a specific device
    /// 
    /// 200 OK - Command sent successfully
    /// 404 Not Found - Device doesn't exist
    /// 400 Bad Request - Invalid command
    /// 500 Internal Server Error - Server error
    /// </summary>
    [HttpPost("{deviceId}/command")]
    [ProducesResponseType(typeof(CommandResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [EnableRateLimiting("Fixed")]  // Apply rate limiting
    public async Task<ActionResult<CommandResponseDto>> SendCommand(
        string deviceId,
        [FromBody] DeviceCommandDto commandDto)
    {
        try
        {
            _logger.LogInformation($"Sending command to {deviceId}: {commandDto.Command}");

            // Validate command
            if (string.IsNullOrEmpty(commandDto.Command))
            {
                return BadRequest(new { error = "Command cannot be empty" });
            }

            // Create command object
            var command = new DeviceCommand
            {
                Command = commandDto.Command,
                Parameters = commandDto.Parameters ?? new Dictionary<string, object>()
            };

            // Send command
            var success = await _deviceService.SendCommandAsync(deviceId, command);

            return Ok(new CommandResponseDto
            {
                Success = success,
                Command = commandDto.Command,
                DeviceId = deviceId,
                Timestamp = DateTime.UtcNow,
                Message = success ? "Command sent successfully" : "Failed to send command"
            });
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning(ex.Message);
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error sending command to {deviceId}");
            return StatusCode(500, "An error occurred while sending the command");
        }
    }

    /// <summary>
    /// DELETE: api/devices/{deviceId}
    /// Deletes a device and all its telemetry
    /// 
    /// HTTP DELETE - Delete operation
    /// 204 No Content - Successfully deleted
    /// 404 Not Found - Device doesn't exist
    /// 500 Internal Server Error - Server error
    /// </summary>
    [HttpDelete("{deviceId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteDevice(string deviceId)
    {
        try
        {
            _logger.LogInformation($"Deleting device: {deviceId}");

            // Delete device
            var success = await _deviceService.DeleteDeviceAsync(deviceId);

            if (success)
            {
                // Return 204 No Content - Success but no response body
                return NoContent();
            }

            return NotFound(new { error = $"Device {deviceId} not found" });
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning(ex.Message);
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting device {deviceId}");
            return StatusCode(500, "An error occurred while deleting the device");
        }
    }

    /// <summary>
    /// GET: api/devices/{deviceId}/telemetry
    /// Gets telemetry data for a specific device
    /// 
    /// Query Parameters:
    /// - limit: Number of records to return (default: 100)
    /// - metric: Filter by metric type (optional)
    /// </summary>
    [HttpGet("{deviceId}/telemetry")]
    [ProducesResponseType(typeof(IEnumerable<TelemetryResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<TelemetryResponseDto>>> GetDeviceTelemetry(
        string deviceId,
        [FromQuery] int limit = 100,
        [FromQuery] string? metric = null)
    {
        try
        {
            _logger.LogInformation($"Getting telemetry for {deviceId}, limit: {limit}, metric: {metric ?? "all"}");

            // Get telemetry
            var telemetry = await _telemetryService.GetDeviceTelemetryAsync(deviceId, limit);

            // Filter by metric if specified
            if (!string.IsNullOrEmpty(metric))
            {
                telemetry = telemetry.Where(t => t.Metric == metric);
            }

            // Map to DTOs
            var response = telemetry.Select(t => new TelemetryResponseDto
            {
                Id = t.Id,
                Metric = t.Metric,
                Value = t.Value,
                Timestamp = t.Timestamp
            });

            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning(ex.Message);
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting telemetry for {deviceId}");
            return StatusCode(500, "An error occurred while retrieving telemetry");
        }
    }
}