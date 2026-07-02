// File: SmartHomeIoT.Core/Interfaces/IMqttService.cs

namespace SmartHomeIoT.Core.Interfaces;

/// <summary>
/// Interface for MQTT (Message Queuing Telemetry Transport) communication
/// MQTT is a lightweight IoT messaging protocol using Publish/Subscribe pattern
/// 
/// Key MQTT Concepts:
/// 1. Broker - Server that handles message routing (like Mosquitto)
/// 2. Client - Any device/application that connects to broker
/// 3. Topic - Hierarchical channel for messages (e.g., "devices/temp/room1")
/// 4. Publish - Send a message to a topic
/// 5. Subscribe - Listen for messages on a topic
/// 6. QoS - Quality of Service (0=At most once, 1=At least once, 2=Exactly once)
/// </summary>
public interface IMqttService
{
    /// <summary>
    /// Establishes connection to the MQTT broker
    /// This is an asynchronous operation that may take time
    /// </summary>
    Task ConnectAsync();

    /// <summary>
    /// Publishes a message to a specific topic
    /// </summary>
    /// <param name="topic">Channel to publish to (e.g., "devices/device1/command")</param>
    /// <param name="payload">The actual message content (usually JSON)</param>
    /// <param name="retain">Keep last message on broker for new subscribers</param>
    Task PublishAsync(string topic, string payload, bool retain = false);

    /// <summary>
    /// Subscribes to receive messages from a topic
    /// Wildcards: 
    /// - "+" matches single level (e.g., "devices/+/status")
    /// - "#" matches multiple levels (e.g., "devices/#")
    /// </summary>
    /// <param name="topic">Topic pattern to subscribe to</param>
    Task SubscribeAsync(string topic);
}