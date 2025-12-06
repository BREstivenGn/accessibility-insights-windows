// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;
using Spectre.Console;
using System.Drawing;
using System.Windows.Automation;
using SpectreColor = Spectre.Console.Color;
using SpectrePanel = Spectre.Console.Panel;

namespace AccessibilityInsights.Console.Services;

/// <summary>
/// Real-time inspector service that monitors mouse position and inspects elements
/// Similar to AgentWind's AccessibilityInspector
/// </summary>
public sealed class RealtimeInspectorService : IDisposable
{
    private CancellationTokenSource? _cts;
    private Task? _monitorTask;
    private ElementInfo? _lastElement;
    private readonly object _lockObject = new();
    private bool _isRunning;

    public bool IsRunning => _isRunning;

    public async Task StartAsync()
    {
        lock (_lockObject)
        {
            if (_isRunning) return;

            _cts = new CancellationTokenSource();
            _isRunning = true;
        }

        // No initialization needed for UI Automation

        _monitorTask = Task.Run(async () => await MonitorLoop(_cts.Token), _cts.Token);

        await Task.Delay(100); // Small delay to ensure task started
    }

    public async Task StopAsync()
    {
        lock (_lockObject)
        {
            if (!_isRunning) return;
            _isRunning = false;
        }

        _cts?.Cancel();

        if (_monitorTask != null)
        {
            try
            {
                await _monitorTask;
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }

        _cts?.Dispose();
        _cts = null;
        _monitorTask = null;
    }

    public async Task InspectFocusedElementAsync()
    {
        await Task.Run(() =>
        {
            try
            {
                var element = AutomationElement.FocusedElement;

                if (element != null)
                {
                    var elementInfo = ConvertAutomationElement(element);
                    DisplayElement(elementInfo, isFocused: true);
                    _lastElement = elementInfo;
                }
                else
                {
                    AnsiConsole.MarkupLine("[yellow]No focused element found[/]");
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
            }
        });
    }

    private async Task MonitorLoop(CancellationToken cancellationToken)
    {
        var consecutiveErrors = 0;
        const int maxConsecutiveErrors = 10;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // Get current mouse position
                var cursorPos = System.Windows.Forms.Cursor.Position;

                // Get element at cursor position using UI Automation
                var element = AutomationElement.FromPoint(new System.Windows.Point(cursorPos.X, cursorPos.Y));

                if (element != null)
                {
                    var elementInfo = ConvertAutomationElement(element);

                    // Check if this is a new element
                    if (!IsSameElement(elementInfo, _lastElement))
                    {
                        DisplayElement(elementInfo);
                        _lastElement = elementInfo;
                    }

                    consecutiveErrors = 0;
                }
                else
                {
                    // Try fallback method
                    var fallbackInfo = GetWindowAtPoint(cursorPos.X, cursorPos.Y);
                    if (fallbackInfo != null && !IsSameElement(fallbackInfo, _lastElement))
                    {
                        DisplayElement(fallbackInfo, isFallback: true);
                        _lastElement = fallbackInfo;
                        consecutiveErrors = 0;
                    }
                }
            }
            catch (ElementNotAvailableException)
            {
                // Element no longer available, skip silently
            }
            catch (Exception ex)
            {
                consecutiveErrors++;
                if (consecutiveErrors <= maxConsecutiveErrors)
                {
                    // Only log first few errors
                    AnsiConsole.MarkupLine($"[dim red]Inspector error: {ex.Message}[/]");
                }
            }

            // Delay to avoid consuming too much CPU
            await Task.Delay(150, cancellationToken);
        }
    }

    private bool IsSameElement(ElementInfo? a, ElementInfo? b)
    {
        if (a == null || b == null) return false;
        
        return a.Name == b.Name &&
               a.ControlType == b.ControlType &&
               a.AutomationId == b.AutomationId &&
               Math.Abs(a.BoundingRectangle.X - b.BoundingRectangle.X) < 1 &&
               Math.Abs(a.BoundingRectangle.Y - b.BoundingRectangle.Y) < 1;
    }

    private void DisplayElement(ElementInfo element, bool isFocused = false, bool isFallback = false)
    {
        var panel = new SpectrePanel(CreateElementTable(element))
        {
            Header = new PanelHeader(isFocused ? "🎯 Focused Element" : (isFallback ? "⚠️  Fallback Mode" : "🔍 Inspected Element")),
            Border = BoxBorder.Rounded,
            BorderStyle = new Style(isFocused ? SpectreColor.Green : (isFallback ? SpectreColor.Yellow : SpectreColor.Blue))
        };

        AnsiConsole.Write(panel);
    }

    private Table CreateElementTable(ElementInfo element)
    {
        var table = new Table()
            .BorderColor(SpectreColor.Grey)
            .HideHeaders()
            .AddColumn(new TableColumn("Property").Width(20))
            .AddColumn(new TableColumn("Value"));

        table.AddRow("[bold]Name[/]", element.Name ?? "[dim](empty)[/]");
        table.AddRow("[bold]Control Type[/]", element.ControlType ?? "[dim](empty)[/]");
        table.AddRow("[bold]Automation ID[/]", element.AutomationId ?? "[dim](empty)[/]");
        table.AddRow("[bold]Class Name[/]", element.ClassName ?? "[dim](empty)[/]");
        table.AddRow("[bold]Framework[/]", element.Framework ?? "[dim](empty)[/]");
        table.AddRow("[bold]Process ID[/]", element.ProcessId.ToString());
        
        var bounds = element.BoundingRectangle;
        table.AddRow("[bold]Bounds[/]", $"({bounds.X:F0}, {bounds.Y:F0}) {bounds.Width:F0}×{bounds.Height:F0}");
        
        table.AddRow("[bold]Enabled[/]", element.IsEnabled ? "[green]Yes[/]" : "[red]No[/]");
        table.AddRow("[bold]Offscreen[/]", element.IsOffscreen ? "[yellow]Yes[/]" : "[green]No[/]");
        table.AddRow("[bold]Focusable[/]", element.IsKeyboardFocusable ? "[green]Yes[/]" : "[dim]No[/]");

        return table;
    }

    private ElementInfo ConvertAutomationElement(AutomationElement element)
    {
        var info = new ElementInfo
        {
            Name = element.Current.Name ?? string.Empty,
            AutomationId = element.Current.AutomationId ?? string.Empty,
            ControlType = element.Current.ControlType.ProgrammaticName.Replace("ControlType.", "") ?? string.Empty,
            LocalizedControlType = element.Current.LocalizedControlType ?? string.Empty,
            ClassName = element.Current.ClassName ?? string.Empty,
            Framework = element.Current.FrameworkId ?? string.Empty,
            ProcessId = element.Current.ProcessId,
            IsEnabled = element.Current.IsEnabled,
            IsOffscreen = element.Current.IsOffscreen,
            IsKeyboardFocusable = element.Current.IsKeyboardFocusable,
            HelpText = element.Current.HelpText ?? string.Empty
        };

        // Bounding rectangle
        var rect = element.Current.BoundingRectangle;
        if (!rect.IsEmpty)
        {
            info.BoundingRectangle = new BoundingRectangle
            {
                X = rect.Left,
                Y = rect.Top,
                Width = rect.Width,
                Height = rect.Height
            };
        }

        // Patterns
        var patterns = element.GetSupportedPatterns();
        info.Patterns = patterns.Select(p => p.ProgrammaticName.Replace("PatternIdentifiers.", "").Replace("Pattern", "")).ToList();

        return info;
    }

    private ElementInfo? GetWindowAtPoint(int x, int y)
    {
        try
        {
            var point = new System.Drawing.Point(x, y);
            var hwnd = WindowFromPoint(point);

            if (hwnd == IntPtr.Zero)
                return null;

            // Get window info using Win32 APIs
            var className = GetWindowClassName(hwnd);
            var windowText = GetWindowText(hwnd);
            GetWindowThreadProcessId(hwnd, out int processId);

            var rect = GetWindowRect(hwnd);

            return new ElementInfo
            {
                Name = windowText,
                ClassName = className,
                ControlType = "Window",
                Framework = "Win32 (Fallback)",
                ProcessId = processId,
                BoundingRectangle = new BoundingRectangle
                {
                    X = rect.Left,
                    Y = rect.Top,
                    Width = rect.Right - rect.Left,
                    Height = rect.Bottom - rect.Top
                },
                IsEnabled = true,
                IsOffscreen = false,
                IsKeyboardFocusable = false
            };
        }
        catch
        {
            return null;
        }
    }

    #region Win32 Interop

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(System.Drawing.Point point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr hwnd, out int processId);

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern int GetWindowText(IntPtr hwnd, System.Text.StringBuilder text, int count);

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder text, int count);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hwnd, out RECT lpRect);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private static string GetWindowText(IntPtr hwnd)
    {
        var text = new System.Text.StringBuilder(256);
        GetWindowText(hwnd, text, 256);
        return text.ToString();
    }

    private static string GetWindowClassName(IntPtr hwnd)
    {
        var className = new System.Text.StringBuilder(256);
        GetClassName(hwnd, className, 256);
        return className.ToString();
    }

    private static RECT GetWindowRect(IntPtr hwnd)
    {
        GetWindowRect(hwnd, out RECT rect);
        return rect;
    }

    #endregion

    public void Dispose()
    {
        StopAsync().Wait();
    }
}
