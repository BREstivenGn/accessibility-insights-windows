// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace AccessibilityInsights.Api.Models;

/// <summary>
/// Represents a UI Automation element tree
/// </summary>
public sealed class ElementTree
{
    /// <summary>
    /// Process ID of the tree
    /// </summary>
    [JsonPropertyName("processId")]
    public int ProcessId { get; set; }

    /// <summary>
    /// Root element of the tree
    /// </summary>
    [JsonPropertyName("root")]
    public ElementInfo? Root { get; set; }

    /// <summary>
    /// Total number of elements in the tree
    /// </summary>
    [JsonPropertyName("totalElements")]
    public int TotalElements { get; set; }

    /// <summary>
    /// Maximum depth reached
    /// </summary>
    [JsonPropertyName("maxDepth")]
    public int MaxDepth { get; set; }

    /// <summary>
    /// Timestamp when tree was captured
    /// </summary>
    [JsonPropertyName("captureTime")]
    public DateTime CaptureTime { get; set; }
}
