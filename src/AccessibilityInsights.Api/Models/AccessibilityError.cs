// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace AccessibilityInsights.Api.Models;

/// <summary>
/// Represents an accessibility error or warning
/// </summary>
public sealed class AccessibilityError
{
    /// <summary>
    /// Unique rule ID
    /// </summary>
    [JsonPropertyName("ruleId")]
    public string RuleId { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable rule description
    /// </summary>
    [JsonPropertyName("ruleDescription")]
    public string RuleDescription { get; set; } = string.Empty;

    /// <summary>
    /// Error severity (Error, Warning, etc.)
    /// </summary>
    [JsonPropertyName("severity")]
    public string Severity { get; set; } = string.Empty;

    /// <summary>
    /// Detailed error message
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// How to fix the issue
    /// </summary>
    [JsonPropertyName("howToFix")]
    public string HowToFix { get; set; } = string.Empty;

    /// <summary>
    /// Link to more information
    /// </summary>
    [JsonPropertyName("helpUrl")]
    public string HelpUrl { get; set; } = string.Empty;

    /// <summary>
    /// Element that has the error
    /// </summary>
    [JsonPropertyName("element")]
    public ElementInfo? Element { get; set; }

    /// <summary>
    /// WCAG success criteria violated
    /// </summary>
    [JsonPropertyName("wcagCriteria")]
    public List<string> WcagCriteria { get; set; } = new();

    /// <summary>
    /// Source file location (if available)
    /// </summary>
    [JsonPropertyName("sourceLocation")]
    public string? SourceLocation { get; set; }
}
