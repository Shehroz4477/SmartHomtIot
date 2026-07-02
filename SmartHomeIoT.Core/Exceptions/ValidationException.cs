// File: SmartHomeIoT.Core/Exceptions/ValidationException.cs

namespace SmartHomeIoT.Core.Exceptions;

using System;
using System.Collections.Generic;  // For Dictionary

/// <summary>
/// Custom exception for validation errors
/// 
/// This exception:
/// 1. Captures validation errors as a dictionary
/// 2. Allows returning multiple validation errors at once
/// 3. Useful for API validation responses
/// </summary>
public class ValidationException : Exception
{
    /// <summary>
    /// Gets the collection of validation errors
    /// Dictionary: Key = property name, Value = error message
    /// </summary>
    public Dictionary<string, string> Errors { get; } = new();

    /// <summary>
    /// Constructor with validation errors dictionary
    /// </summary>
    /// <param name="errors">Dictionary of validation errors</param>
    public ValidationException(Dictionary<string, string> errors)
        : base("Validation failed")
    {
        Errors = errors;
    }

    /// <summary>
    /// Constructor with single error message
    /// </summary>
    /// <param name="message">Error message</param>
    public ValidationException(string message) : base(message) { }
}