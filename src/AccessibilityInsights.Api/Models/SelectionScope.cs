// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace AccessibilityInsights.Api.Models;

/// <summary>
/// Selection scope for scanning
/// </summary>
public enum SelectionScope
{
    /// <summary>
    /// Scan only the selected element
    /// </summary>
    Element = 0,

    /// <summary>
    /// Scan the entire application/process
    /// </summary>
    Application = 1
}
