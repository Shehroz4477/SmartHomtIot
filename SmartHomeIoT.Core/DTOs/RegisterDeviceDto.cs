// File: SmartHomeIoT.Core/DTOs/RegisterDeviceDto.cs

namespace SmartHomeIoT.Core.DTOs;

// Using statements
using System.ComponentModel.DataAnnotations;  // For validation attributes
using SmartHomeIoT.Core.Entities;           // For DeviceType enum

/// <summary>
/// DTO = Data Transfer Object
/// Purpose: Transfers data between layers (API -> Service -> Database)
/// Why DTO? 
/// 1. Security - Expose only what's needed
/// 2. Validation - Separate validation rules for input
/// 3. Flexibility - Change internal model without breaking API
/// 4. Avoid over-posting attacks
/// </summary>
public class RegisterDeviceDto
{
    /// <summary>
    /// Gets or sets the device identifier
    /// [Required] - Validation attribute - ensures this field is provided
    /// ErrorMessage - Custom error message if validation fails
    /// string? - Can be null in DTO (we'll validate)
    /// </summary>
    [Required(ErrorMessage = "Device ID is required")]
    public string? DeviceId { get; set; }

    /// <summary>
    /// Gets or sets the device name
    /// [Required] - Must be provided
    /// [StringLength] - Validates string length (min 2, max 100)
    /// This is called "Fluent Validation" using attributes
    /// </summary>
    [Required(ErrorMessage = "Device name is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of device
    /// [Required] - Must be a valid DeviceType enum value
    /// </summary>
    [Required(ErrorMessage = "Device type is required")]
    public DeviceType Type { get; set; }

    /// <summary>
    /// Gets or sets the firmware version
    /// [StringLength] - Optional validation, max 50 characters
    /// string? - Optional field (can be null)
    /// </summary>
    [StringLength(50, ErrorMessage = "Firmware version cannot exceed 50 characters")]
    public string? FirmwareVersion { get; set; }
}