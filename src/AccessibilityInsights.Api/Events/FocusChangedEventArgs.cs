// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;

namespace AccessibilityInsights.Api.Events;

/// <summary>
/// Event arguments for focus changed events
/// </summary>
public sealed class FocusChangedEventArgs : EventArgs
{
    /// <summary>
    /// The element that received focus
    /// </summary>
    public ElementInfo Element { get; }

    /// <summary>
    /// Timestamp of the focus change
    /// </summary>
    public DateTime Timestamp { get; }

    public FocusChangedEventArgs(ElementInfo element)
    {
        Element = element;
        Timestamp = DateTime.UtcNow;
    }
}
