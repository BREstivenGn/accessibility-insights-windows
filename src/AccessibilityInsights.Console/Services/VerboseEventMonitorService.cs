// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api;
using AccessibilityInsights.Api.Events;
using System.Text.Json;

namespace AccessibilityInsights.Console.Services;

/// <summary>
/// Monitor de eventos verboso que narra cada evento capturado
/// </summary>
public sealed class VerboseEventMonitorService : IDisposable
{
    private IAccessibilityScanner? _scanner;
    private readonly List<VerboseEventRecord> _events = new();
    private readonly object _lockObject = new();
    private bool _isMonitoring;
    private readonly bool _verbose;
    private readonly bool _audioCues;

    public bool IsMonitoring => _isMonitoring;
    public int EventCount => _events.Count;

    public event EventHandler? EventCaptured;

    public VerboseEventMonitorService(bool verbose = true, bool audioCues = true)
    {
        _verbose = verbose;
        _audioCues = audioCues;
    }

    public async Task StartAsync(int processId = 0)
    {
        lock (_lockObject)
        {
            if (_isMonitoring) return;
            _isMonitoring = true;
        }

        _scanner = new AccessibilityScanner();

        _scanner.FocusChanged += OnFocusChanged;
        _scanner.ElementChanged += OnElementChanged;
        _scanner.ScanCompleted += OnScanCompleted;
        _scanner.ErrorOccurred += OnErrorOccurred;

        if (processId > 0)
        {
            await Task.Run(() => _scanner.StartLiveMonitoring(processId));
        }

        Narrate($"📢 MONITOR DE EVENTOS INICIADO{(processId > 0 ? $" - Proceso {processId}" : " - Todos los procesos")}");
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
            
            _scanner.FocusChanged -= OnFocusChanged;
            _scanner.ElementChanged -= OnElementChanged;
            _scanner.ScanCompleted -= OnScanCompleted;
            _scanner.ErrorOccurred -= OnErrorOccurred;
        }

        Narrate($"📢 MONITOR DETENIDO - Total de eventos capturados: {_events.Count}");
    }

    public async Task ExportEventsAsync(string filename)
    {
        var json = JsonSerializer.Serialize(_events, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        await File.WriteAllTextAsync(filename, json);
    }

    private void OnFocusChanged(object? sender, FocusChangedEventArgs e)
    {
        var eventRecord = new VerboseEventRecord
        {
            Timestamp = e.Timestamp,
            EventType = "FocusChanged",
            ElementName = e.Element.Name,
            ControlType = e.Element.ControlType,
            ProcessId = e.Element.ProcessId,
            Description = $"El foco cambió a: {e.Element.Name ?? "(sin nombre)"}"
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
        }

        NarrateEvent(eventRecord, "🎯", ConsoleColor.Blue);
        EventCaptured?.Invoke(this, EventArgs.Empty);
        
        if (_audioCues) System.Console.Beep(900, 50);
    }

    private void OnElementChanged(object? sender, ElementChangedEventArgs e)
    {
        var eventRecord = new VerboseEventRecord
        {
            Timestamp = DateTime.UtcNow,
            EventType = $"ElementChanged",
            ChangeType = e.ChangeType.ToString(),
            ElementName = e.Element.Name,
            ControlType = e.Element.ControlType,
            ProcessId = e.Element.ProcessId,
            Description = $"Elemento modificado ({e.ChangeType}): {e.Element.Name ?? "(sin nombre)"}"
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
        }

        NarrateEvent(eventRecord, "🔄", ConsoleColor.Green);
        EventCaptured?.Invoke(this, EventArgs.Empty);
        
        if (_audioCues) System.Console.Beep(850, 50);
    }

    private void OnScanCompleted(object? sender, ScanCompletedEventArgs e)
    {
        var eventRecord = new VerboseEventRecord
        {
            Timestamp = DateTime.UtcNow,
            EventType = "ScanCompleted",
            ElementName = $"Process {e.Result.ProcessId}",
            ControlType = "Scan",
            ProcessId = e.Result.ProcessId,
            Description = $"Escaneo completado: {e.Result.TotalElements} elementos, {e.Result.ErrorCount} errores"
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
        }

        NarrateEvent(eventRecord, "✅", ConsoleColor.Cyan);
        EventCaptured?.Invoke(this, EventArgs.Empty);
        
        if (_audioCues) System.Console.Beep(1000, 100);
    }

    private void OnErrorOccurred(object? sender, Api.Events.ErrorEventArgs e)
    {
        var eventRecord = new VerboseEventRecord
        {
            Timestamp = DateTime.UtcNow,
            EventType = "Error",
            ElementName = e.Message,
            ControlType = "Error",
            ProcessId = 0,
            Description = $"Error: {e.Message}"
        };

        lock (_lockObject)
        {
            _events.Add(eventRecord);
        }

        NarrateEvent(eventRecord, "❌", ConsoleColor.Red);
        EventCaptured?.Invoke(this, EventArgs.Empty);
        
        if (_audioCues) System.Console.Beep(400, 150);
    }

    private void NarrateEvent(VerboseEventRecord eventRecord, string icon, ConsoleColor color)
    {
        System.Console.WriteLine();
        System.Console.WriteLine("┌─────────────────────────────────────────────────────────────────");
        System.Console.ForegroundColor = color;
        System.Console.WriteLine($"│ {icon} EVENTO CAPTURADO #{_events.Count}");
        System.Console.ResetColor();
        System.Console.WriteLine("├─────────────────────────────────────────────────────────────────");
        System.Console.WriteLine($"   Tipo:         {eventRecord.EventType}");
        System.Console.WriteLine($"   Timestamp:    {eventRecord.Timestamp:HH:mm:ss.fff}");
        System.Console.WriteLine($"   Elemento:     {eventRecord.ElementName ?? "(sin nombre)"}");
        System.Console.WriteLine($"   Control:      {eventRecord.ControlType}");
        System.Console.WriteLine($"   Process ID:   {eventRecord.ProcessId}");
        
        if (!string.IsNullOrEmpty(eventRecord.ChangeType))
        {
            System.Console.WriteLine($"   Tipo cambio:  {eventRecord.ChangeType}");
        }
        
        System.Console.WriteLine($"   Descripción:  {eventRecord.Description}");
        System.Console.WriteLine("└─────────────────────────────────────────────────────────────────");
        System.Console.WriteLine();
    }

    private void Narrate(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        System.Console.WriteLine($"[{timestamp}] {message}");
    }

    public void Dispose()
    {
        StopAsync().Wait();
        _scanner?.Dispose();
    }

    private class VerboseEventRecord
    {
        public DateTime Timestamp { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string? ChangeType { get; set; }
        public string? ElementName { get; set; }
        public string ControlType { get; set; } = string.Empty;
        public int ProcessId { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}
