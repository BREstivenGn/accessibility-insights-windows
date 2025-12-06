// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;
using System.Windows.Automation;

namespace AccessibilityInsights.Console.Services;

/// <summary>
/// Inspector verboso que narra todo lo que detecta para usuarios de terminal
/// </summary>
public sealed class VerboseInspectorService : IDisposable
{
    private CancellationTokenSource? _cts;
    private Task? _monitorTask;
    private ElementInfo? _lastElement;
    private readonly object _lockObject = new();
    private bool _isRunning;
    private readonly bool _verbose;
    private readonly bool _audioCues;
    private int _elementCount;

    public bool IsRunning => _isRunning;

    public VerboseInspectorService(bool verbose = true, bool audioCues = true)
    {
        _verbose = verbose;
        _audioCues = audioCues;
        _elementCount = 0;
    }

    public async Task StartAsync()
    {
        lock (_lockObject)
        {
            if (_isRunning) return;
            _cts = new CancellationTokenSource();
            _isRunning = true;
        }

        Narrate("🔍 INSPECTOR INICIADO - Detectando elementos bajo el cursor...");
        
        _monitorTask = Task.Run(async () => await MonitorLoop(_cts.Token), _cts.Token);
        await Task.Delay(100);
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
        
        Narrate($"🔍 INSPECTOR DETENIDO - {_elementCount} elementos inspeccionados en esta sesión");
    }

    public async Task InspectFocusedElementAsync()
    {
        await Task.Run(() =>
        {
            try
            {
                Narrate("🎯 BUSCANDO ELEMENTO CON FOCO...");
                
                var element = AutomationElement.FocusedElement;

                if (element != null)
                {
                    var elementInfo = ConvertAutomationElement(element);
                    _elementCount++;
                    
                    Narrate($"✅ ELEMENTO CON FOCO ENCONTRADO (#{_elementCount})");
                    DisplayElementVerbose(elementInfo, isFocused: true);
                    _lastElement = elementInfo;
                    
                    if (_audioCues) System.Console.Beep(1000, 150);
                }
                else
                {
                    Narrate("⚠️  NO SE ENCONTRÓ ELEMENTO CON FOCO");
                    System.Console.WriteLine("   Posibles causas:");
                    System.Console.WriteLine("   - Ningún elemento tiene el foco actualmente");
                    System.Console.WriteLine("   - El foco está en un elemento del sistema");
                    System.Console.WriteLine("   Solución: Haz click en un control (botón, caja de texto, etc.)");
                    
                    if (_audioCues) System.Console.Beep(400, 200);
                }
            }
            catch (Exception ex)
            {
                Narrate($"❌ ERROR AL BUSCAR ELEMENTO CON FOCO: {ex.Message}");
                if (_audioCues) System.Console.Beep(300, 300);
            }
        });
    }

    private async Task MonitorLoop(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var cursorPos = System.Windows.Forms.Cursor.Position;
                var element = AutomationElement.FromPoint(new System.Windows.Point(cursorPos.X, cursorPos.Y));

                if (element != null)
                {
                    var elementInfo = ConvertAutomationElement(element);

                    if (!IsSameElement(elementInfo, _lastElement))
                    {
                        _elementCount++;
                        Narrate($"🔍 NUEVO ELEMENTO DETECTADO (#{_elementCount})");
                        DisplayElementVerbose(elementInfo);
                        _lastElement = elementInfo;
                        
                        if (_audioCues) System.Console.Beep(800, 50);
                    }
                }
                else
                {
                    var fallbackInfo = GetWindowAtPoint(cursorPos.X, cursorPos.Y);
                    if (fallbackInfo != null && !IsSameElement(fallbackInfo, _lastElement))
                    {
                        _elementCount++;
                        Narrate($"⚠️  USANDO MODO FALLBACK - ELEMENTO #{_elementCount}");
                        System.Console.WriteLine("   (UI Automation no disponible, usando Win32 API)");
                        DisplayElementVerbose(fallbackInfo, isFallback: true);
                        _lastElement = fallbackInfo;
                        
                        if (_audioCues) System.Console.Beep(700, 50);
                    }
                }
            }
            catch (ElementNotAvailableException)
            {
                // Elemento ya no disponible, continuar silenciosamente
            }
            catch (Exception ex)
            {
                // Log error silently to avoid spam
                if (_verbose)
                {
                    Narrate($"⚠️  Error temporal: {ex.Message}");
                }
            }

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

    private void DisplayElementVerbose(ElementInfo element, bool isFocused = false, bool isFallback = false)
    {
        System.Console.WriteLine();
        System.Console.WriteLine("┌─────────────────────────────────────────────────────────────────");
        
        if (isFocused)
            System.Console.WriteLine("│ 🎯 ELEMENTO CON FOCO DE TECLADO");
        else if (isFallback)
            System.Console.WriteLine("│ ⚠️  ELEMENTO (MODO FALLBACK - Información limitada)");
        else
            System.Console.WriteLine("│ 🔍 ELEMENTO BAJO EL CURSOR");
            
        System.Console.WriteLine("├─────────────────────────────────────────────────────────────────");
        System.Console.WriteLine();

        // Información básica
        System.Console.WriteLine("📝 INFORMACIÓN BÁSICA:");
        System.Console.WriteLine($"   Nombre:           {element.Name ?? "(sin nombre)"}");
        System.Console.WriteLine($"   Tipo de control:  {element.ControlType ?? "(desconocido)"}");
        System.Console.WriteLine($"   Tipo localizado:  {element.LocalizedControlType ?? "(no disponible)"}");
        System.Console.WriteLine();

        // Identificadores
        System.Console.WriteLine("🔖 IDENTIFICADORES:");
        System.Console.WriteLine($"   Automation ID:    {element.AutomationId ?? "(sin ID)"}");
        System.Console.WriteLine($"   Nombre de clase:  {element.ClassName ?? "(sin clase)"}");
        System.Console.WriteLine($"   Framework:        {element.Framework ?? "(desconocido)"}");
        System.Console.WriteLine($"   Process ID:       {element.ProcessId}");
        System.Console.WriteLine();

        // Posición y tamaño
        System.Console.WriteLine("📍 POSICIÓN Y TAMAÑO:");
        var bounds = element.BoundingRectangle;
        System.Console.WriteLine($"   Posición X:       {bounds.X:F0} píxeles");
        System.Console.WriteLine($"   Posición Y:       {bounds.Y:F0} píxeles");
        System.Console.WriteLine($"   Ancho:            {bounds.Width:F0} píxeles");
        System.Console.WriteLine($"   Alto:             {bounds.Height:F0} píxeles");
        System.Console.WriteLine($"   Área total:       {(bounds.Width * bounds.Height):F0} píxeles cuadrados");
        System.Console.WriteLine();

        // Estado
        System.Console.WriteLine("⚙️  ESTADO:");
        System.Console.WriteLine($"   Habilitado:       {(element.IsEnabled ? "✅ SÍ" : "❌ NO")}");
        System.Console.WriteLine($"   Visible:          {(element.IsOffscreen ? "❌ NO (fuera de pantalla)" : "✅ SÍ")}");
        System.Console.WriteLine($"   Puede tener foco: {(element.IsKeyboardFocusable ? "✅ SÍ" : "❌ NO")}");
        System.Console.WriteLine();

        // Texto de ayuda
        if (!string.IsNullOrEmpty(element.HelpText))
        {
            System.Console.WriteLine("💡 AYUDA:");
            System.Console.WriteLine($"   {element.HelpText}");
            System.Console.WriteLine();
        }

        // Patrones soportados
        if (element.Patterns != null && element.Patterns.Count > 0)
        {
            System.Console.WriteLine($"🔧 PATRONES SOPORTADOS ({element.Patterns.Count}):");
            foreach (var pattern in element.Patterns)
            {
                System.Console.WriteLine($"   • {pattern}");
            }
            System.Console.WriteLine();
        }

        // Propiedades adicionales
        if (element.Properties != null && element.Properties.Count > 0)
        {
            System.Console.WriteLine($"📋 PROPIEDADES ADICIONALES ({element.Properties.Count}):");
            int propCount = 0;
            foreach (var prop in element.Properties.Take(10))
            {
                propCount++;
                var value = prop.Value?.ToString() ?? "(vacío)";
                if (value.Length > 50) value = value.Substring(0, 47) + "...";
                System.Console.WriteLine($"   {propCount,2}. {prop.Key}: {value}");
            }
            
            if (element.Properties.Count > 10)
            {
                System.Console.WriteLine($"   ... y {element.Properties.Count - 10} propiedades más");
            }
            System.Console.WriteLine();
        }

        // Información de accesibilidad
        System.Console.WriteLine("♿ EVALUACIÓN DE ACCESIBILIDAD:");
        var issues = new List<string>();
        
        if (string.IsNullOrWhiteSpace(element.Name))
            issues.Add("⚠️  Sin nombre - puede dificultar el uso con lectores de pantalla");
            
        if (string.IsNullOrWhiteSpace(element.AutomationId))
            issues.Add("⚠️  Sin Automation ID - dificulta las pruebas automatizadas");
            
        if (!element.IsKeyboardFocusable && element.ControlType != "Window" && element.ControlType != "Pane")
            issues.Add("⚠️  No puede recibir foco - puede no ser accesible por teclado");
            
        if (element.IsOffscreen)
            issues.Add("⚠️  Fuera de pantalla - no visible para el usuario");

        if (issues.Count > 0)
        {
            foreach (var issue in issues)
            {
                System.Console.WriteLine($"   {issue}");
            }
        }
        else
        {
            System.Console.WriteLine("   ✅ No se detectaron problemas obvios de accesibilidad");
        }

        System.Console.WriteLine();
        System.Console.WriteLine("└─────────────────────────────────────────────────────────────────");
        System.Console.WriteLine();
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

    private void Narrate(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        System.Console.WriteLine($"[{timestamp}] {message}");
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
