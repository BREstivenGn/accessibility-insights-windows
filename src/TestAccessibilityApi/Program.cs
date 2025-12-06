using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;

Console.WriteLine("╔═══════════════════════════════════════════════════════╗");
Console.WriteLine("║   Accessibility Inspector - Hover sobre elementos    ║");
Console.WriteLine("╚═══════════════════════════════════════════════════════╝");
Console.WriteLine();

try
{
    Console.WriteLine("✓ Iniciando inspector...");
    Console.WriteLine();
    Console.WriteLine("🎯 Modo Inspector Activado");
    Console.WriteLine("═══════════════════════════════════════════════════════");
    Console.WriteLine("Mueve el mouse sobre cualquier elemento de la UI");
    Console.WriteLine("Presiona Ctrl+C para salir");
    Console.WriteLine("═══════════════════════════════════════════════════════");
    Console.WriteLine();

    var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (s, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    AutomationElement? lastElement = null;
    int updateCount = 0;

    while (!cts.Token.IsCancellationRequested)
    {
        try
        {
            // Obtener posición del cursor
            if (NativeMethods.GetCursorPos(out var point))
            {
                // Obtener elemento en la posición del cursor usando UI Automation
                var element = AutomationElement.FromPoint(new System.Windows.Point(point.X, point.Y));

                if (element != null && (lastElement == null || !Automation.Compare(element, lastElement)))
                {
                    lastElement = element;
                    updateCount++;

                    // Limpiar consola y mostrar info
                    Console.Clear();
                    Console.WriteLine("╔═══════════════════════════════════════════════════════╗");
                    Console.WriteLine("║   Accessibility Inspector - Hover sobre elementos    ║");
                    Console.WriteLine("╚═══════════════════════════════════════════════════════╝");
                    Console.WriteLine();
                    Console.WriteLine($"📍 Cursor: ({point.X}, {point.Y}) • Actualización #{updateCount}");
                    Console.WriteLine();

                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("═══════════════════════════════════════════════════════");
                    Console.WriteLine("              PROPIEDADES DEL ELEMENTO                 ");
                    Console.WriteLine("═══════════════════════════════════════════════════════");
                    Console.ResetColor();
                    Console.WriteLine();

                    // Información básica
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("📋 Información General:");
                    Console.ResetColor();

                    try
                    {
                        var name = element.Current.Name;
                        var controlType = element.Current.ControlType.ProgrammaticName.Replace("ControlType.", "");
                        var automationId = element.Current.AutomationId;
                        var className = element.Current.ClassName;
                        var frameworkId = element.Current.FrameworkId;

                        Console.WriteLine($"   • Nombre:          {(string.IsNullOrEmpty(name) ? "(Sin nombre)" : name)}");
                        Console.WriteLine($"   • Tipo:            {element.Current.LocalizedControlType} ({controlType})");
                        Console.WriteLine($"   • AutomationId:    {(string.IsNullOrEmpty(automationId) ? "(Ninguno)" : automationId)}");
                        Console.WriteLine($"   • ClassName:       {(string.IsNullOrEmpty(className) ? "(Ninguno)" : className)}");
                        Console.WriteLine($"   • Framework:       {(string.IsNullOrEmpty(frameworkId) ? "Desconocido" : frameworkId)}");
                        Console.WriteLine();

                        // Estado
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("⚙️ Estado:");
                        Console.ResetColor();
                        Console.WriteLine($"   • Habilitado:      {(element.Current.IsEnabled ? "✓ Sí" : "✗ No")}");
                        Console.WriteLine($"   • Offscreen:       {(element.Current.IsOffscreen ? "✗ Sí" : "✓ No")}");
                        Console.WriteLine($"   • Focusable:       {(element.Current.IsKeyboardFocusable ? "✓ Sí" : "✗ No")}");
                        Console.WriteLine($"   • Tiene Foco:      {(element.Current.HasKeyboardFocus ? "✓ Sí" : "✗ No")}");
                        Console.WriteLine();

                        // Posición y tamaño
                        var rect = element.Current.BoundingRectangle;
                        if (!rect.IsEmpty)
                        {
                            Console.ForegroundColor = ConsoleColor.Yellow;
                            Console.WriteLine("📐 Dimensiones:");
                            Console.ResetColor();
                            Console.WriteLine($"   • Posición:        X={rect.Left:F0}, Y={rect.Top:F0}");
                            Console.WriteLine($"   • Tamaño:          {rect.Width:F0} x {rect.Height:F0} px");
                            Console.WriteLine();
                        }

                        // Proceso
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("🖥️ Proceso:");
                        Console.ResetColor();
                        Console.WriteLine($"   • PID:             {element.Current.ProcessId}");

                        try
                        {
                            var proc = Process.GetProcessById(element.Current.ProcessId);
                            Console.WriteLine($"   • Nombre:          {proc.ProcessName}");
                            try
                            {
                                Console.WriteLine($"   • Ejecutable:      {proc.MainModule?.FileName ?? "N/A"}");
                            }
                            catch { }
                        }
                        catch
                        {
                            Console.WriteLine($"   • Nombre:          (No accesible)");
                        }
                        Console.WriteLine();

                        // Patrones soportados
                        var patterns = element.GetSupportedPatterns();
                        if (patterns.Length > 0)
                        {
                            Console.ForegroundColor = ConsoleColor.Yellow;
                            Console.WriteLine("🔧 Patrones UI Automation:");
                            Console.ResetColor();
                            foreach (var pattern in patterns.Take(10))
                            {
                                var patternName = pattern.ProgrammaticName.Replace("PatternIdentifiers.", "").Replace("Pattern", "");
                                Console.WriteLine($"   • {patternName}");
                            }
                            if (patterns.Length > 10)
                            {
                                Console.WriteLine($"   ... y {patterns.Length - 10} más");
                            }
                            Console.WriteLine();
                        }

                        // Propiedades adicionales útiles
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("📊 Propiedades Adicionales:");
                        Console.ResetColor();

                        if (!string.IsNullOrEmpty(element.Current.AcceleratorKey))
                            Console.WriteLine($"   • Tecla Acelerador: {element.Current.AcceleratorKey}");

                        if (!string.IsNullOrEmpty(element.Current.AccessKey))
                            Console.WriteLine($"   • Access Key:       {element.Current.AccessKey}");

                        if (!string.IsNullOrEmpty(element.Current.HelpText))
                        {
                            var helpText = element.Current.HelpText;
                            if (helpText.Length > 50)
                                helpText = helpText.Substring(0, 47) + "...";
                            Console.WriteLine($"   • Texto de Ayuda:  {helpText}");
                        }

                        Console.WriteLine($"   • Orientación:      {element.Current.Orientation}");

                        Console.WriteLine();
                    }
                    catch (ElementNotAvailableException)
                    {
                        Console.WriteLine("   ⚠ Elemento ya no disponible");
                    }

                    Console.WriteLine("═══════════════════════════════════════════════════════");
                    Console.WriteLine();
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine("💡 Mueve el mouse sobre otros elementos • Ctrl+C para salir");
                    Console.ResetColor();
                }
            }

            // Pausa de 100ms para no saturar
            await Task.Delay(100, cts.Token);
        }
        catch (OperationCanceledException)
        {
            break;
        }
        catch (Exception ex)
        {
            // Silenciar errores individuales para que siga corriendo
            if (updateCount % 100 == 0) // Mostrar error ocasionalmente
            {
                Console.WriteLine($"[Debug] Error: {ex.Message}");
            }
            await Task.Delay(100);
        }
    }

    Console.WriteLine();
    Console.WriteLine("═══════════════════════════════════════════════════════");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Inspector detenido");
    Console.ResetColor();
    Console.WriteLine($"   Total de actualizaciones: {updateCount}");
    Console.WriteLine("═══════════════════════════════════════════════════════");
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("❌ ERROR CRÍTICO:");
    Console.ResetColor();
    Console.WriteLine($"   Tipo: {ex.GetType().Name}");
    Console.WriteLine($"   Mensaje: {ex.Message}");
    Console.WriteLine();
    Console.WriteLine("Stack Trace:");
    Console.WriteLine(ex.StackTrace);

    Environment.Exit(1);
}

// Clase para P/Invoke
static class NativeMethods
{
    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out POINT lpPoint);
}

struct POINT
{
    public int X;
    public int Y;
}
