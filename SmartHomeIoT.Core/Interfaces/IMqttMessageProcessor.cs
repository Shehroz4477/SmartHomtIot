// File: SmartHomeIoT.Core/Interfaces/IMqttMessageProcessor.cs

namespace SmartHomeIoT.Core.Interfaces;

/// <summary>
/// Interface for processing incoming MQTT messages
/// This handles the business logic for different message types
/// </summary>
public interface IMqttMessageProcessor
{
    /// <summary>
    /// Processes an incoming MQTT message
    /// </summary>
    /// <param name="topic">The MQTT topic the message was published to</param>
    /// <param name="payload">The message content as JSON string</param>
    /// <returns>Task representing the async operation</returns>
    Task ProcessMessageAsync(string topic, string payload);
}