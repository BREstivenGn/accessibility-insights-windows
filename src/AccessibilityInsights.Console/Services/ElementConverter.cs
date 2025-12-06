// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;
using Axe.Windows.Core.Bases;

namespace AccessibilityInsights.Console.Services;

/// <summary>
/// Converts between Axe.Windows elements and API models
/// </summary>
public static class ElementConverter
{
    public static ElementInfo Convert(A11yElement element)
    {
        var info = new ElementInfo
        {
            Name = element.Name ?? string.Empty,
            AutomationId = element.AutomationId ?? string.Empty,
            ControlType = element.ControlTypeId.ToString(),
            LocalizedControlType = element.LocalizedControlType ?? string.Empty,
            ClassName = element.ClassName ?? string.Empty,
            Framework = element.Framework?.ToString() ?? string.Empty,
            ProcessId = element.ProcessId,
            IsEnabled = element.IsEnabled,
            IsOffscreen = element.IsOffScreen,
            IsKeyboardFocusable = element.IsKeyboardFocusable
        };

        // Bounding rectangle
        if (element.BoundingRectangle.IsEmpty == false)
        {
            info.BoundingRectangle = new BoundingRectangle
            {
                X = element.BoundingRectangle.Left,
                Y = element.BoundingRectangle.Top,
                Width = element.BoundingRectangle.Width,
                Height = element.BoundingRectangle.Height
            };
        }

        // Add patterns
        if (element.Patterns != null)
        {
            info.Patterns = element.Patterns
                .Select(p => p.Name ?? "Unknown")
                .ToList();
        }

        // Add properties
        if (element.Properties != null)
        {
            foreach (var prop in element.Properties)
            {
                try
                {
                    info.Properties[prop.Value.Name ?? "Unknown"] = prop.Value.TextValue;
                }
                catch
                {
                    // Ignore property conversion errors
                }
            }
        }

        return info;
    }
}
