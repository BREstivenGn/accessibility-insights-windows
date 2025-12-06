// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace AccessibilityInsights.Api.Models;

/// <summary>
/// Scan results for a specific element
/// </summary>
public sealed class ElementScanResult
{
    /// <summary>
    /// Element that was scanned
    /// </summary>
    [JsonPropertyName("element")]
    public ElementInfo? Element { get; set; }

    /// <summary>
    /// List of errors found for this element
    /// </summary>
    [JsonPropertyName("errors")]
    public List<AccessibilityError> Errors { get; set; } = new();

    /// <summary>
    /// List of warnings found for this element
    /// </summary>
    [JsonPropertyName("warnings")]
    public List<AccessibilityError> Warnings { get; set; } = new();

    /// <summary>
    /// List of rules that passed
    /// </summary>
    [JsonPropertyName("passedRules")]
    public List<string> PassedRules { get; set; } = new();

    /// <summary>
    /// Overall status (Pass, Fail, Warning)
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}
