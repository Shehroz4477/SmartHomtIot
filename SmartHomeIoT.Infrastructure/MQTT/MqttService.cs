// File: SmartHomeIoT.Infrastructure/MQTT/MqttService.cs

namespace SmartHomeIoT.Infrastructure.MQTT;

using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using SmartHomeIoT.Core.Interfaces;

public class MqttService : IMqttService, IDisposable
{
    private readonly IMqttClient _mqttClient;
    private readonly MqttClientOptions _options;
    private readonly ILogger<MqttService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private bool _isConnected;

    public MqttService(
        IOptions<MqttSettings> settings,
        ILogger<MqttService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;

        var factory = new MqttFactory();
        _mqttClient = factory.CreateMqttClient();

        var optionsBuilder = new MqttClientOptionsBuilder()
            .WithTcpServer(settings.Value.BrokerHost, settings.Value.BrokerPort)
            .WithClientId(settings.Value.ClientId ?? Guid.NewGuid().ToString())
            .WithCleanSession()
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(settings.Value.KeepAliveSeconds))
            .WithWillTopic("devices/status")
            .WithWillPayload("offline")
            .WithWillQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .WithWillRetain(true);

        // Add authentication if provided
        if (!string.IsNullOrEmpty(settings.Value.Username))
        {
            optionsBuilder.WithCredentials(settings.Value.Username, settings.Value.Password);
        }

        _options = optionsBuilder.Build();

        _mqttClient.ConnectedAsync += OnConnectedAsync;
        _mqttClient.DisconnectedAsync += OnDisconnectedAsync;
        _mqttClient.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
    }

    public async Task ConnectAsync()
    {
        try
        {
            await _mqttClient.ConnectAsync(_options, CancellationToken.None);
            _isConnected = true;
            _logger.LogInformation("MQTT Client connected successfully");

            await SubscribeAsync("devices/+/telemetry");
            await SubscribeAsync("devices/+/status");
            await SubscribeAsync("devices/+/response");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to MQTT broker");
            throw;
        }
    }

    public async Task PublishAsync(string topic, string payload, bool retain = false)
    {
        if (!_isConnected)
        {
            _logger.LogWarning("MQTT client not connected, attempting to reconnect...");
            await ConnectAsync();
        }

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .WithRetainFlag(retain)
            .Build();

        await _mqttClient.PublishAsync(message, CancellationToken.None);
        _logger.LogInformation($"Published to {topic}: {payload}");
    }

    public async Task SubscribeAsync(string topic)
    {
        var topicFilter = new MqttTopicFilterBuilder()
            .WithTopic(topic)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();

        await _mqttClient.SubscribeAsync(topicFilter);
        _logger.LogInformation($"Subscribed to: {topic}");
    }

    private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
    {
        try
        {
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
            var topic = e.ApplicationMessage.Topic;

            _logger.LogInformation($"Message received on {topic}: {payload}");

            using var scope = _serviceProvider.CreateScope();
            var messageProcessor = scope.ServiceProvider.GetRequiredService<IMqttMessageProcessor>();
            await messageProcessor.ProcessMessageAsync(topic, payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing MQTT message");
        }
    }

    private Task OnConnectedAsync(MqttClientConnectedEventArgs e)
    {
        _isConnected = true;
        _logger.LogInformation("MQTT Client connected");
        return Task.CompletedTask;
    }

    private async Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs e)
    {
        _isConnected = false;
        _logger.LogWarning("MQTT Client disconnected. Attempting to reconnect...");
        await Task.Delay(5000);
        await ConnectAsync();
    }

    public void Dispose()
    {
        _mqttClient?.Dispose();
    }
}