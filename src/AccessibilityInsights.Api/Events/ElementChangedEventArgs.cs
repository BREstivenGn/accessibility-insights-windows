// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;

namespace AccessibilityInsights.Api.Events;

/// <summary>
/// Event arguments for element changed events
/// </summary>
public sealed class ElementChangedEventArgs : EventArgs
{
    /// <summary>
    /// The element that changed
    /// </summary>
    public ElementInfo Element { get; }

    /// <summary>
    /// Type of change that occurred
    /// </summary>
    public ElementChangeType ChangeType { get; }

    public ElementChangedEventArgs(ElementInfo element, ElementChangeType changeType)
    {
        Element = element;
        ChangeType = changeType;
    }
}

/// <summary>
/// Type of element change
/// </summary>
public enum ElementChangeType
{
    Added,
    Removed,
    Modified,
    PropertyChanged
}
