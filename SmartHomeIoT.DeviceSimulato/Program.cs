// File: SmartHomeIoT.DeviceSimulator/Program.cs

using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using System.Text;
using System.Text.Json;

namespace SmartHomeIoT.DeviceSimulator;

class Program
{
    private static IMqttClient? _mqttClient;
    private static string? _deviceId;
    private static readonly Random _random = new();
    private static bool _running = true;
    private static readonly CancellationTokenSource _cts = new();

    static async Task Main(string[] args)
    {
        Console.Title = "IoT Device Simulator";
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╔═══════════════════════════════════════════╗");
        Console.WriteLine("║     IoT Device Simulator - ESP32 v1.0    ║");
        Console.WriteLine("╚═══════════════════════════════════════════╝");
        Console.ResetColor();
        Console.WriteLine();

        Console.Write("Enter device ID (or press Enter for auto-generated): ");
        _deviceId = Console.ReadLine();

        if (string.IsNullOrEmpty(_deviceId))
        {
            _deviceId = $"ESP32_{DateTime.Now.Ticks.ToString().Substring(10, 6)}_{_random.Next(100, 999)}";
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✅ Device ID: {_deviceId}");
        Console.ResetColor();
        Console.WriteLine();

        try
        {
            await ConnectToBroker();
            await SimulateDevice();

            Console.WriteLine("\nPress any key to stop the simulator...");
            Console.ReadKey();

            _running = false;
            _cts.Cancel();

            if (_mqttClient != null && _mqttClient.IsConnected)
            {
                await _mqttClient.DisconnectAsync();
                Console.WriteLine("Disconnected from MQTT broker");
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"❌ Error: {ex.Message}");
            Console.ResetColor();
        }
    }

    static async Task ConnectToBroker()
    {
        Console.WriteLine("🔌 Connecting to MQTT broker...");

        var factory = new MqttFactory();
        _mqttClient = factory.CreateMqttClient();

        // Create will message as JSON
        var willPayload = JsonSerializer.Serialize(new
        {
            status = "offline",
            timestamp = DateTime.UtcNow
        });

        var options = new MqttClientOptionsBuilder()
            .WithTcpServer("localhost", 1883)
            .WithClientId(_deviceId)
            .WithCleanSession()
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(30))
            .WithWillTopic($"devices/{_deviceId}/status")
            .WithWillPayload(willPayload)  // ← FIXED: sends JSON
            .WithWillQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .WithWillRetain(true)
            .Build();

        _mqttClient.ConnectedAsync += async e =>
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"✅ Connected to MQTT broker as {_deviceId}");
            Console.ResetColor();

            if (_mqttClient != null)
            {
                await _mqttClient.SubscribeAsync($"devices/{_deviceId}/command");
                await _mqttClient.SubscribeAsync($"devices/{_deviceId}/config");
                Console.WriteLine($"📡 Subscribed to devices/{_deviceId}/command and /config");
            }

            await PublishStatusAsync("online");
        };

        _mqttClient.DisconnectedAsync += e =>
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"⚠️ Disconnected from MQTT broker");
            Console.ResetColor();
            return Task.CompletedTask;
        };

        _mqttClient.ApplicationMessageReceivedAsync += e =>
        {
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
            var topic = e.ApplicationMessage.Topic;

            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine($"📨 Received on {topic}: {payload}");
            Console.ResetColor();

            HandleMessage(topic, payload);

            return Task.CompletedTask;
        };

        await _mqttClient.ConnectAsync(options);
    }

    static void HandleMessage(string topic, string payload)
    {
        if (topic.Contains("/command"))
        {
            try
            {
                var command = JsonSerializer.Deserialize<DeviceCommand>(payload);

                if (command != null)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"⚡ Executing command: {command.Command}");
                    Console.ResetColor();

                    switch (command.Command?.ToLower())
                    {
                        case "turn_on":
                            Console.WriteLine("💡 Device turned ON");
                            break;
                        case "turn_off":
                            Console.WriteLine("💡 Device turned OFF");
                            break;
                        case "reboot":
                            Console.WriteLine("🔄 Rebooting device...");
                            Task.Delay(2000).Wait();
                            Console.WriteLine("✅ Device rebooted");
                            break;
                        case "set_brightness":
                            if (command.Parameters?.TryGetValue("level", out var levelObj) == true)
                            {
                                Console.WriteLine($"💡 Brightness set to {levelObj}%");
                            }
                            break;
                        default:
                            Console.WriteLine($"❓ Unknown command: {command.Command}");
                            break;
                    }

                    _ = SendCommandResponse(command.Command ?? "unknown", "success");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error executing command: {ex.Message}");
            }
        }
        else if (topic.Contains("/config"))
        {
            Console.WriteLine($"📝 Configuration updated: {payload}");
        }
        else
        {
            Console.WriteLine($"❓ Unknown message type on {topic}");
        }
    }

    static async Task SimulateDevice()
    {
        Console.WriteLine("🔄 Starting device simulation...");
        Console.WriteLine();

        double temperature = 22.0;
        double humidity = 55.0;
        double pressure = 1013.0;

        while (_running)
        {
            try
            {
                temperature += (_random.NextDouble() - 0.5) * 0.5;
                temperature = Math.Clamp(temperature, 18, 32);

                humidity += (_random.NextDouble() - 0.5) * 1.0;
                humidity = Math.Clamp(humidity, 30, 80);

                pressure += (_random.NextDouble() - 0.5) * 1.0;
                pressure = Math.Clamp(pressure, 980, 1040);

                if (_random.NextDouble() < 0.05)
                {
                    temperature += _random.NextDouble() * 5;
                }

                var telemetry = new
                {
                    deviceId = _deviceId,
                    timestamp = DateTime.UtcNow,
                    metrics = new[]
                    {
                        new { metric = "temperature", value = Math.Round(temperature, 1) },
                        new { metric = "humidity", value = Math.Round(humidity, 1) },
                        new { metric = "pressure", value = Math.Round(pressure, 1) },
                        new { metric = "battery", value = Math.Round(85 + (_random.NextDouble() * 10), 1) },
                        new { metric = "rssi", value = Math.Round(-60 - (_random.NextDouble() * 20), 1) }
                    }
                };

                var payload = JsonSerializer.Serialize(telemetry);
                await PublishTelemetryAsync(payload);

                Console.ForegroundColor = ConsoleColor.Gray;
                Console.Write($"📊 Telemetry: ");
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.Write($"🌡️ {telemetry.metrics[0].value}°C, ");
                Console.ForegroundColor = ConsoleColor.DarkBlue;
                Console.Write($"💧 {telemetry.metrics[1].value}%, ");
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"📊 {telemetry.metrics[2].value}hPa");
                Console.ResetColor();

                await Task.Delay(5000, _cts.Token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"❌ Error in simulation: {ex.Message}");
                Console.ResetColor();
                await Task.Delay(5000);
            }
        }
    }

    static async Task PublishTelemetryAsync(string payload)
    {
        if (_mqttClient == null || !_mqttClient.IsConnected)
        {
            Console.WriteLine("⚠️ Not connected, cannot publish telemetry");
            return;
        }

        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"devices/{_deviceId}/telemetry")
            .WithPayload(payload)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();

        await _mqttClient.PublishAsync(message);
    }

    static async Task PublishStatusAsync(string status)
    {
        if (_mqttClient == null) return;

        var statusPayload = JsonSerializer.Serialize(new { status = status, timestamp = DateTime.UtcNow });

        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"devices/{_deviceId}/status")
            .WithPayload(statusPayload)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .WithRetainFlag(true)
            .Build();

        await _mqttClient.PublishAsync(message);
    }

    static async Task SendCommandResponse(string command, string result)
    {
        if (_mqttClient == null) return;

        var response = new
        {
            command = command,
            result = result,
            timestamp = DateTime.UtcNow,
            deviceId = _deviceId
        };

        var payload = JsonSerializer.Serialize(response);

        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"devices/{_deviceId}/response")
            .WithPayload(payload)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();

        await _mqttClient.PublishAsync(message);
    }

    private class DeviceCommand
    {
        public string Command { get; set; } = string.Empty;
        public Dictionary<string, object>? Parameters { get; set; }
    }
}