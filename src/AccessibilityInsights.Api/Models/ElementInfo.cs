// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace AccessibilityInsights.Api.Models;

/// <summary>
/// Information about a UI Automation element
/// </summary>
public sealed class ElementInfo
{
    /// <summary>
    /// UI Automation Runtime ID
    /// </summary>
    [JsonPropertyName("runtimeId")]
    public int[]? RuntimeId { get; set; }

    /// <summary>
    /// Element name (from Name property)
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Automation ID
    /// </summary>
    [JsonPropertyName("automationId")]
    public string AutomationId { get; set; } = string.Empty;

    /// <summary>
    /// Control type (Button, TextBox, etc.)
    /// </summary>
    [JsonPropertyName("controlType")]
    public string ControlType { get; set; } = string.Empty;

    /// <summary>
    /// Localized control type
    /// </summary>
    [JsonPropertyName("localizedControlType")]
    public string LocalizedControlType { get; set; } = string.Empty;

    /// <summary>
    /// Class name
    /// </summary>
    [JsonPropertyName("className")]
    public string ClassName { get; set; } = string.Empty;

    /// <summary>
    /// UI Framework (WPF, WinForms, etc.)
    /// </summary>
    [JsonPropertyName("framework")]
    public string Framework { get; set; } = string.Empty;

    /// <summary>
    /// Process ID of the element
    /// </summary>
    [JsonPropertyName("processId")]
    public int ProcessId { get; set; }

    /// <summary>
    /// Bounding rectangle (X, Y, Width, Height)
    /// </summary>
    [JsonPropertyName("boundingRectangle")]
    public BoundingRectangle BoundingRectangle { get; set; } = new();

    /// <summary>
    /// Is the element enabled
    /// </summary>
    [JsonPropertyName("isEnabled")]
    public bool IsEnabled { get; set; }

    /// <summary>
    /// Is the element visible (not offscreen)
    /// </summary>
    [JsonPropertyName("isOffscreen")]
    public bool IsOffscreen { get; set; }

    /// <summary>
    /// Is the element keyboard focusable
    /// </summary>
    [JsonPropertyName("isKeyboardFocusable")]
    public bool IsKeyboardFocusable { get; set; }

    /// <summary>
    /// Help text
    /// </summary>
    [JsonPropertyName("helpText")]
    public string HelpText { get; set; } = string.Empty;

    /// <summary>
    /// Accessible description
    /// </summary>
    [JsonPropertyName("accessibleDescription")]
    public string AccessibleDescription { get; set; } = string.Empty;

    /// <summary>
    /// All UI Automation properties
    /// </summary>
    [JsonPropertyName("properties")]
    public Dictionary<string, object?> Properties { get; set; } = new();

    /// <summary>
    /// Supported control patterns
    /// </summary>
    [JsonPropertyName("patterns")]
    public List<string> Patterns { get; set; } = new();

    /// <summary>
    /// Children elements (if loaded)
    /// </summary>
    [JsonPropertyName("children")]
    public List<ElementInfo>? Children { get; set; }

    /// <summary>
    /// Accessibility scan results for this element
    /// </summary>
    [JsonPropertyName("scanResults")]
    public ElementScanResult? ScanResults { get; set; }
}

/// <summary>
/// Bounding rectangle information
/// </summary>
public sealed class BoundingRectangle
{
    [JsonPropertyName("x")]
    public double X { get; set; }

    [JsonPropertyName("y")]
    public double Y { get; set; }

    [JsonPropertyName("width")]
    public double Width { get; set; }

    [JsonPropertyName("height")]
    public double Height { get; set; }
}
