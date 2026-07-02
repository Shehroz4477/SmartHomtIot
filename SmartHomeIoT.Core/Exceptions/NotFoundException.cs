// File: SmartHomeIoT.Core/Exceptions/NotFoundException.cs

namespace SmartHomeIoT.Core.Exceptions;

// Using statements
using System;  // For Exception base class

/// <summary>
/// Custom exception for when a requested entity is not found
/// 
/// Exception Handling Concepts:
/// 1. Custom exceptions provide better error context
/// 2. Inherit from Exception base class
/// 3. Use different constructors for different scenarios
/// 4. Can be caught specifically in catch blocks
/// </summary>
public class NotFoundException : Exception
{
    /// <summary>
    /// Default constructor - calls base Exception constructor
    /// </summary>
    public NotFoundException() : base() { }

    /// <summary>
    /// Constructor with custom message
    /// </summary>
    /// <param name="message">The error message</param>
    public NotFoundException(string message) : base(message) { }

    /// <summary>
    /// Constructor with message and inner exception
    /// </summary>
    /// <param name="message">The error message</param>
    /// <param name="innerException">The original exception</param>
    public NotFoundException(string message, Exception innerException)
        : base(message, innerException) { }
}