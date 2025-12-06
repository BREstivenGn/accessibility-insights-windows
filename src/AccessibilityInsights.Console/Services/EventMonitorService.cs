// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api;
using AccessibilityInsights.Api.Events;
using AccessibilityInsights.Api.Models;
using Spectre.Console;
using System.Text.Json;
using SpectreColor = Spectre.Console.Color;

namespace AccessibilityInsights.Console.Services;

/// <summary>
/// Service for monitoring accessibility events in real-time
/// Similar to AgentWind's AccessibilityEventMonitor
/// </summary>
public sealed class EventMonitorService : IDisposable
{
    private IAccessibilityScanner? _scanner;
    private readonly List<EventRecord> _events = new();
    private readonly object _lockObject = new();
    private bool _isMonitoring;

    public bool IsMonitoring => _isMonitoring;
    public int EventCount => _events.Count;

    public async Task StartAsync(int processId = 0)
    {
        lock (_lockObject)
        {
            if (_isMonitoring) return;
            _isMonitoring = true;
        }

        _scanner = new AccessibilityScanner();

        // Subscribe to events
        _scanner.FocusChanged += OnFocusChanged;
        _scanner.ElementChanged += OnElementChanged;
        _scanner.ScanCompleted += OnScanCompleted;
        _scanner.ErrorOccurred += OnErrorOccurred;

        if (processId > 0)
        {
            await Task.Run(() => _scanner.StartLiveMonitoring(processId));
        }

        DisplayMonitorStatus(true);
    }

    public async Task StopAsync()
    {
        lock (_lockObject)
        {
            if (!_isMonitoring) return;
            _isMonitoring = false;
        }

        if (_scanner != null)
        {
            await Task.Run(() => _scanner.StopLiveMonitoring());
            
            // Unsubscribe from events
            _scanner.FocusChanged -= OnFocusChanged;
            _scanner.ElementChanged -= OnElementChanged;
            _scanner.ScanCompleted -= OnScanCompleted;
            _scanner.ErrorOccurred -= OnErrorOccurred;
        }

        DisplayMonitorStatus(false);
    }

    public async Task ExportEventsAsync(string filename)
    {
        var json = JsonSerializer.Serialize(_events, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        await File.WriteAllTextAsync(filename, json);
    }

    public void ClearEvents()
    {
        lock (_lockObject)
        {
            _events.Clear();
        }
    }

    private void OnFocusChanged(object? sender, FocusChangedEventArgs e)
    {
        var eventRecord = new EventRecord
        {
            Timestamp = e.Timestamp,
            EventType = "FocusChanged",
            ElementName = e.Element.Name,
            ControlType = e.Element.ControlType,
            ProcessId = e.Element.ProcessId
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
            // Keep only last 100 events
            if (_events.Count > 100)
            {
                _events.RemoveAt(0);
            }
        }

        DisplayEvent(eventRecord, SpectreColor.Blue);
    }

    private void OnElementChanged(object? sender, ElementChangedEventArgs e)
    {
        var eventRecord = new EventRecord
        {
            Timestamp = DateTime.UtcNow,
            EventType = $"ElementChanged ({e.ChangeType})",
            ElementName = e.Element.Name,
            ControlType = e.Element.ControlType,
            ProcessId = e.Element.ProcessId
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
            if (_events.Count > 100)
            {
                _events.RemoveAt(0);
            }
        }

        DisplayEvent(eventRecord, SpectreColor.Green);
    }

    private void OnScanCompleted(object? sender, ScanCompletedEventArgs e)
    {
        var eventRecord = new EventRecord
        {
            Timestamp = DateTime.UtcNow,
            EventType = "ScanCompleted",
            ElementName = $"Process {e.Result.ProcessId}",
            ControlType = "Scan",
            ProcessId = e.Result.ProcessId
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
            if (_events.Count > 100)
            {
                _events.RemoveAt(0);
            }
        }

        DisplayEvent(eventRecord, SpectreColor.Purple);
    }

    private void OnErrorOccurred(object? sender, Api.Events.ErrorEventArgs e)
    {
        var eventRecord = new EventRecord
        {
            Timestamp = DateTime.UtcNow,
            EventType = "Error",
            ElementName = e.Message,
            ControlType = "Error",
            ProcessId = 0
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
            if (_events.Count > 100)
            {
                _events.RemoveAt(0);
            }
        }

        DisplayEvent(eventRecord, SpectreColor.Red);
    }

    private void DisplayEvent(EventRecord eventRecord, SpectreColor color)
    {
        var style = new Style(color);
        
        AnsiConsole.MarkupLine(
            $"[{color.ToMarkup()}]📢 {eventRecord.Timestamp:HH:mm:ss.fff}[/] " +
            $"[bold {color.ToMarkup()}]{eventRecord.EventType}[/]: " +
            $"{eventRecord.ElementName ?? "(no name)"} " +
            $"[dim]({eventRecord.ControlType})[/]");
    }

    private void DisplayMonitorStatus(bool started)
    {
        if (started)
        {
            AnsiConsole.MarkupLine("[green]✓ Event monitor started[/]");
        }
        else
        {
            AnsiConsole.MarkupLine("[yellow]⏸ Event monitor stopped[/]");
            AnsiConsole.MarkupLine($"[dim]Total events captured: {_events.Count}[/]");
        }
    }

    public void Dispose()
    {
        StopAsync().Wait();
        _scanner?.Dispose();
    }

    private class EventRecord
    {
        public DateTime Timestamp { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string? ElementName { get; set; }
        public string ControlType { get; set; } = string.Empty;
        public int ProcessId { get; set; }
    }
}

// Extension method for Color to markup string
internal static class ColorExtensions
{
    public static string ToMarkup(this SpectreColor color)
    {
        return color.ToString().ToLowerInvariant();
    }
}
