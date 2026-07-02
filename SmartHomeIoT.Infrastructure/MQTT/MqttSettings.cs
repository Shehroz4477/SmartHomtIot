// File: SmartHomeIoT.Infrastructure/MQTT/MqttSettings.cs

namespace SmartHomeIoT.Infrastructure.MQTT;

public class MqttSettings
{
    public string BrokerHost { get; set; } = "localhost";
    public int BrokerPort { get; set; } = 1883;
    public string? ClientId { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool UseTls { get; set; } = false;
    public int KeepAliveSeconds { get; set; } = 60;
}