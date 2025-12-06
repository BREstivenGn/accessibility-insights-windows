// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace AccessibilityInsights.Api.Events;

/// <summary>
/// Event arguments for error events
/// </summary>
public sealed class ErrorEventArgs : EventArgs
{
    /// <summary>
    /// The exception that occurred
    /// </summary>
    public Exception Exception { get; }

    /// <summary>
    /// Error message
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Timestamp of the error
    /// </summary>
    public DateTime Timestamp { get; }

    public ErrorEventArgs(Exception exception, string? message = null)
    {
        Exception = exception;
        Message = message ?? exception.Message;
        Timestamp = DateTime.UtcNow;
    }
}
