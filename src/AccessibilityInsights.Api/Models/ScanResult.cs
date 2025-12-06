// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace AccessibilityInsights.Api.Models;

/// <summary>
/// Results from a complete accessibility scan
/// </summary>
public sealed class ScanResult
{
    /// <summary>
    /// Process ID that was scanned
    /// </summary>
    [JsonPropertyName("processId")]
    public int ProcessId { get; set; }

    /// <summary>
    /// Process name
    /// </summary>
    [JsonPropertyName("processName")]
    public string ProcessName { get; set; } = string.Empty;

    /// <summary>
    /// UI Framework detected (WPF, WinForms, UWP, etc.)
    /// </summary>
    [JsonPropertyName("uiFramework")]
    public string UIFramework { get; set; } = string.Empty;

    /// <summary>
    /// Total number of elements scanned
    /// </summary>
    [JsonPropertyName("totalElements")]
    public int TotalElements { get; set; }

    /// <summary>
    /// Total number of errors found
    /// </summary>
    [JsonPropertyName("errorCount")]
    public int ErrorCount { get; set; }

    /// <summary>
    /// Total number of warnings found
    /// </summary>
    [JsonPropertyName("warningCount")]
    public int WarningCount { get; set; }

    /// <summary>
    /// Number of elements that passed all checks
    /// </summary>
    [JsonPropertyName("passCount")]
    public int PassCount { get; set; }

    /// <summary>
    /// List of all accessibility errors found
    /// </summary>
    [JsonPropertyName("errors")]
    public List<AccessibilityError> Errors { get; set; } = new();

    /// <summary>
    /// List of all warnings found
    /// </summary>
    [JsonPropertyName("warnings")]
    public List<AccessibilityError> Warnings { get; set; } = new();

    /// <summary>
    /// Timestamp when scan started
    /// </summary>
    [JsonPropertyName("scanStartTime")]
    public DateTime ScanStartTime { get; set; }

    /// <summary>
    /// Timestamp when scan completed
    /// </summary>
    [JsonPropertyName("scanEndTime")]
    public DateTime ScanEndTime { get; set; }

    /// <summary>
    /// Duration of the scan
    /// </summary>
    [JsonPropertyName("scanDuration")]
    public TimeSpan ScanDuration => ScanEndTime - ScanStartTime;

    /// <summary>
    /// Root element of the scan
    /// </summary>
    [JsonPropertyName("rootElement")]
    public ElementInfo? RootElement { get; set; }
}
