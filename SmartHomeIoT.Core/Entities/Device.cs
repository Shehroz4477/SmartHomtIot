// File: SmartHomeIoT.Core/Entities/Device.cs

// Namespace declaration - organizes our code into logical groups
// This namespace tells us this file belongs to the Entities folder in Core project
namespace SmartHomeIoT.Core.Entities;

// Using statements - import external namespaces so we can use types from them
// Without these, we'd have to write fully qualified names like System.Collections.Generic.List<T>
using System.Collections.Generic;  // For List<T> collection
using System;                      // For DateTime, Guid, etc.

/// <summary>
/// XML Documentation comment - this generates documentation and provides IntelliSense
/// This tells developers what this class represents in the domain
/// Represents a physical or virtual IoT device in our smart home system
/// </summary>
public class Device
{
    /*
     * PROPERTIES - These define the state/data of our Device entity
     * In C#, properties are special methods that encapsulate fields
     * They have getters and setters that control access to data
     */

    /// <summary>
    /// Gets or sets the unique database identifier (Primary Key)
    /// int - 32-bit integer, enough for most database IDs
    /// { get; set; } - Auto-implemented property, compiler creates a private backing field
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the unique device identifier used in MQTT communication
    /// string? - Nullable reference type (C# 8+ feature)
    /// The ? means this property CAN be null (though we'll prevent that)
    /// = string.Empty; - Initializes with empty string to avoid null reference
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the human-readable name of the device
    /// Example: "Living Room Temperature Sensor"
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of device using our custom enum
    /// Enum - A value type that defines a set of named constants
    /// This provides type safety and IntelliSense for valid device types
    /// </summary>
    public DeviceType Type { get; set; }

    /// <summary>
    /// Gets or sets the current status of the device
    /// Using our DeviceStatus enum - tracks if device is online/offline/etc.
    /// </summary>
    public DeviceStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the firmware version running on the device
    /// string? - Nullable because new devices might not report version yet
    /// </summary>
    public string? FirmwareVersion { get; set; }

    /// <summary>
    /// Gets or sets the last time we received any communication from this device
    /// DateTime - Represents a date and time in C#
    /// UtcNow - Use UTC time for consistency across time zones
    /// This helps us detect offline devices
    /// </summary>
    public DateTime LastSeen { get; set; }

    /// <summary>
    /// Gets or sets when this device was first registered in our system
    /// DateTime - Initialized with current UTC time when object is created
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the collection of telemetry data points for this device
    /// List<DeviceTelemetry> - A strongly-typed collection that can grow dynamically
    /// = new(); - Target-typed new expression (C# 9+ feature)
    /// This initializes the collection to prevent null reference exceptions
    /// Navigation property - Used by Entity Framework for relationships
    /// </summary>
    public List<DeviceTelemetry> Telemetries { get; set; } = new();
}

/// <summary>
/// Enumeration (Enum) - Defines a set of named integral constants
/// By default, values start at 0 (TemperatureSensor = 0, HumiditySensor = 1, etc.)
/// Used to restrict device types to valid options
/// </summary>
public enum DeviceType
{
    TemperatureSensor,  // 0
    HumiditySensor,     // 1
    LightBulb,          // 2
    MotionSensor,       // 3
    DoorLock,           // 4
    Fan                 // 5
}

/// <summary>
/// Enumeration for device operational status
/// Helps track device health and connectivity
/// </summary>
public enum DeviceStatus
{
    Offline,    // 0 - No communication received recently
    Online,     // 1 - Actively communicating
    Error,      // 2 - Device reported an error
    Updating    // 3 - Device is updating firmware
}