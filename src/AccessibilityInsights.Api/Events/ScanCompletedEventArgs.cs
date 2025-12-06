// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;

namespace AccessibilityInsights.Api.Events;

/// <summary>
/// Event arguments for scan completed events
/// </summary>
public sealed class ScanCompletedEventArgs : EventArgs
{
    /// <summary>
    /// The scan result
    /// </summary>
    public ScanResult Result { get; }

    /// <summary>
    /// Whether the scan completed successfully
    /// </summary>
    public bool Success { get; }

    /// <summary>
    /// Error message if scan failed
    /// </summary>
    public string? ErrorMessage { get; }

    public ScanCompletedEventArgs(ScanResult result, bool success = true, string? errorMessage = null)
    {
        Result = result;
        Success = success;
        ErrorMessage = errorMessage;
    }
}
