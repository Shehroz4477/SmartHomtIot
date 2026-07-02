// File: SmartHomeIoT.Infrastructure/MQTT/MqttMessageProcessor.cs

namespace SmartHomeIoT.Infrastructure.MQTT;

using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartHomeIoT.Core.DTOs;
using SmartHomeIoT.Core.Entities;
using SmartHomeIoT.Core.Interfaces;

public class MqttMessageProcessor : IMqttMessageProcessor
{
    private readonly ILogger<MqttMessageProcessor> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public MqttMessageProcessor(
        ILogger<MqttMessageProcessor> logger,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    public async Task ProcessMessageAsync(string topic, string payload)
    {
        using var scope = _scopeFactory.CreateScope();
        var deviceService = scope.ServiceProvider.GetRequiredService<IDeviceService>();
        var telemetryService = scope.ServiceProvider.GetRequiredService<ITelemetryService>();

        var topicParts = topic.Split('/');
        if (topicParts.Length < 3)
        {
            _logger.LogWarning($"Invalid topic format: {topic}");
            return;
        }

        var deviceId = topicParts[1];
        var messageType = topicParts[2];

        switch (messageType)
        {
            case "telemetry":
                await HandleTelemetryAsync(deviceId, payload, deviceService, telemetryService);
                break;
            case "status":
                await HandleStatusUpdateAsync(deviceId, payload, deviceService);
                break;
            case "response":
                await HandleDeviceResponseAsync(deviceId, payload);
                break;
            default:
                _logger.LogWarning($"Unknown message type: {messageType}");
                break;
        }
    }

    private async Task HandleTelemetryAsync(
        string deviceId,
        string payload,
        IDeviceService deviceService,
        ITelemetryService telemetryService)
    {
        try
        {
            var telemetry = JsonSerializer.Deserialize<DeviceTelemetryDto>(payload);

            if (telemetry == null)
            {
                _logger.LogWarning($"Failed to deserialize telemetry from {deviceId}");
                return;
            }

            await deviceService.UpdateLastSeenAsync(deviceId);

            var device = await deviceService.GetByDeviceIdAsync(deviceId);

            var telemetryEntity = new DeviceTelemetry
            {
                DeviceId = device.Id,
                Metric = telemetry.Metric ?? "unknown",
                Value = telemetry.Value?.ToString() ?? "0",
                Timestamp = telemetry.Timestamp ?? DateTime.UtcNow
            };

            await telemetryService.AddTelemetryAsync(telemetryEntity);

            _logger.LogInformation($"Stored telemetry from {deviceId}: {telemetry.Metric} = {telemetry.Value}");

            await CheckForAlertsAsync(deviceId, telemetry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing telemetry from {deviceId}");
        }
    }

    // UPDATED: Accepts both JSON and plain text status messages
    private async Task HandleStatusUpdateAsync(string deviceId, string payload, IDeviceService deviceService)
    {
        try
        {
            DeviceStatus status = DeviceStatus.Offline; // Default

            // Try to parse as JSON first
            try
            {
                var statusObj = JsonSerializer.Deserialize<DeviceStatusDto>(payload);
                if (statusObj != null)
                {
                    status = statusObj.Status;
                    await deviceService.UpdateStatusAsync(deviceId, status);
                    _logger.LogInformation($"Updated status for {deviceId}: {status} (from JSON)");
                    return;
                }
            }
            catch (JsonException)
            {
                // Not JSON - treat as plain text
                _logger.LogInformation($"Received plain text status from {deviceId}: {payload}");

                // Map common status strings to enum
                status = payload.ToLower().Trim() switch
                {
                    "online" => DeviceStatus.Online,
                    "offline" => DeviceStatus.Offline,
                    "error" => DeviceStatus.Error,
                    "updating" => DeviceStatus.Updating,
                    _ => DeviceStatus.Offline
                };

                await deviceService.UpdateStatusAsync(deviceId, status);
                _logger.LogInformation($"Updated status for {deviceId}: {status} (from plain text)");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing status update from {deviceId}");
        }
    }

    private Task HandleDeviceResponseAsync(string deviceId, string payload)
    {
        _logger.LogInformation($"Device {deviceId} responded: {payload}");
        return Task.CompletedTask;
    }

    private Task CheckForAlertsAsync(string deviceId, DeviceTelemetryDto telemetry)
    {
        if (telemetry.Metric == "temperature" && telemetry.Value is double temp)
        {
            if (temp > 40)
            {
                _logger.LogWarning($"🚨 HIGH TEMPERATURE ALERT from {deviceId}: {temp}°C");
            }
            else if (temp < 0)
            {
                _logger.LogWarning($"❄️ LOW TEMPERATURE ALERT from {deviceId}: {temp}°C");
            }
        }
        else if (telemetry.Metric == "humidity" && telemetry.Value is double humidity)
        {
            if (humidity > 80)
            {
                _logger.LogWarning($"💧 HIGH HUMIDITY ALERT from {deviceId}: {humidity}%");
            }
            else if (humidity < 20)
            {
                _logger.LogWarning($"🏜️ LOW HUMIDITY ALERT from {deviceId}: {humidity}%");
            }
        }

        return Task.CompletedTask;
    }

    private class DeviceStatusDto
    {
        public DeviceStatus Status { get; set; }
    }
}