// File: SmartHomeIoT.Core/DTOs/DeviceCommand.cs

namespace SmartHomeIoT.Core.DTOs;

using System.Collections.Generic;

/// <summary>
/// Represents a command to be sent to a device
/// </summary>
public class DeviceCommand
{
    /// <summary>
    /// Gets or sets the command name
    /// Examples: "turn_on", "turn_off", "reboot", "set_brightness"
    /// </summary>
    public string Command { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the command parameters
    /// Example for "set_brightness": { "level": 75 }
    /// </summary>
    public Dictionary<string, object> Parameters { get; set; } = new();
}