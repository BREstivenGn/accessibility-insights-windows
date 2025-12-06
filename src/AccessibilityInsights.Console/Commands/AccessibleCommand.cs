// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Console.Services;
using Spectre.Console;
using System.CommandLine;

namespace AccessibilityInsights.Console.Commands;

/// <summary>
/// Modo accesible con máxima información textual para usuarios que solo pueden ver terminal
/// </summary>
public static class AccessibleCommand
{
    public static Command Create()
    {
        var command = new Command("accessible", "Modo accesible con narración completa de eventos (para usuarios de terminal)")
        {
            new Option<int>(
                aliases: new[] { "--process", "-p" },
                description: "Process ID to monitor (optional)"),
            new Option<bool>(
                aliases: new[] { "--verbose", "-v" },
                getDefaultValue: () => true,
                description: "Modo verboso con máxima información"),
            new Option<bool>(
                aliases: new[] { "--audio-cues", "-a" },
                getDefaultValue: () => true,
                description: "Señales de audio (beeps) para eventos")
        };

        command.SetHandler(async (int processId, bool verbose, bool audioCues) =>
        {
            await RunAccessibleMode(processId, verbose, audioCues);
        }, 
        command.Options.OfType<Option<int>>().First(),
        command.Options.OfType<Option<bool>>().ElementAt(0),
        command.Options.OfType<Option<bool>>().ElementAt(1));

        return command;
    }

    private static async Task RunAccessibleMode(int processId, bool verbose, bool audioCues)
    {
        System.Console.Clear();
        
        // Narración inicial
        NarrateAction("INICIANDO MODO ACCESIBLE");
        System.Console.WriteLine();
        System.Console.WriteLine("═══════════════════════════════════════════════════════════════");
        System.Console.WriteLine("  ACCESSIBILITY INSIGHTS - MODO TERMINAL ACCESIBLE");
        System.Console.WriteLine("  Inspector de accesibilidad con narración completa");
        System.Console.WriteLine("═══════════════════════════════════════════════════════════════");
        System.Console.WriteLine();
        
        if (audioCues)
        {
            System.Console.WriteLine("🔊 Señales de audio: ACTIVADAS");
            System.Console.Beep(800, 100);
        }
        
        System.Console.WriteLine($"📊 Modo verboso: {(verbose ? "ACTIVADO" : "DESACTIVADO")}");
        
        if (processId > 0)
        {
            System.Console.WriteLine($"🎯 Monitoreando proceso ID: {processId}");
        }
        else
        {
            System.Console.WriteLine("🌐 Monitoreando TODOS los procesos");
        }
        
        System.Console.WriteLine();
        System.Console.WriteLine("───────────────────────────────────────────────────────────────");
        System.Console.WriteLine("CONTROLES DISPONIBLES:");
        System.Console.WriteLine("───────────────────────────────────────────────────────────────");
        System.Console.WriteLine("  [I] - INICIAR/DETENER inspector (detecta elemento bajo mouse)");
        System.Console.WriteLine("  [E] - INICIAR/DETENER monitor de eventos");
        System.Console.WriteLine("  [F] - INSPECCIONAR elemento con foco de teclado actual");
        System.Console.WriteLine("  [P] - LISTAR procesos activos");
        System.Console.WriteLine("  [S] - ESTADÍSTICAS del sistema");
        System.Console.WriteLine("  [X] - EXPORTAR eventos capturados a JSON");
        System.Console.WriteLine("  [H] - REPETIR esta ayuda");
        System.Console.WriteLine("  [Q] - SALIR del programa");
        System.Console.WriteLine("───────────────────────────────────────────────────────────────");
        System.Console.WriteLine();
        System.Console.WriteLine("▶️  Presiona una tecla para comenzar...");
        System.Console.WriteLine();

        using var inspector = new VerboseInspectorService(verbose, audioCues);
        using var monitor = new VerboseEventMonitorService(verbose, audioCues);

        var shouldExit = false;
        var inspectorActive = false;
        var monitorActive = false;
        var eventCount = 0;

        while (!shouldExit)
        {
            if (!System.Console.KeyAvailable)
            {
                await Task.Delay(10);
                continue;
            }

            var key = System.Console.ReadKey(intercept: true);
            System.Console.WriteLine();

            switch (key.Key)
            {
                case ConsoleKey.I:
                    if (inspectorActive)
                    {
                        NarrateAction("DETENIENDO INSPECTOR");
                        await inspector.StopAsync();
                        inspectorActive = false;
                        System.Console.WriteLine("⏹️  Inspector DETENIDO");
                        System.Console.WriteLine("   Ya no se detectarán elementos bajo el mouse");
                        if (audioCues) System.Console.Beep(600, 100);
                    }
                    else
                    {
                        NarrateAction("INICIANDO INSPECTOR");
                        await inspector.StartAsync();
                        inspectorActive = true;
                        System.Console.WriteLine("▶️  Inspector INICIADO");
                        System.Console.WriteLine("   Mueve el mouse sobre elementos de la UI");
                        System.Console.WriteLine("   Se mostrará información detallada automáticamente");
                        if (audioCues) System.Console.Beep(800, 100);
                    }
                    System.Console.WriteLine();
                    break;

                case ConsoleKey.E:
                    if (monitorActive)
                    {
                        NarrateAction("DETENIENDO MONITOR DE EVENTOS");
                        await monitor.StopAsync();
                        monitorActive = false;
                        System.Console.WriteLine($"⏹️  Monitor DETENIDO - {eventCount} eventos capturados");
                        if (audioCues) System.Console.Beep(600, 100);
                    }
                    else
                    {
                        NarrateAction("INICIANDO MONITOR DE EVENTOS");
                        monitor.EventCaptured += (s, e) => { eventCount++; };
                        await monitor.StartAsync(processId);
                        monitorActive = true;
                        System.Console.WriteLine("▶️  Monitor de eventos INICIADO");
                        System.Console.WriteLine("   Capturando: Cambios de foco, modificaciones de UI, eventos del sistema");
                        if (audioCues) System.Console.Beep(800, 100);
                    }
                    System.Console.WriteLine();
                    break;

                case ConsoleKey.F:
                    NarrateAction("INSPECCIONANDO ELEMENTO CON FOCO");
                    System.Console.WriteLine("🎯 Buscando elemento con foco de teclado...");
                    await inspector.InspectFocusedElementAsync();
                    if (audioCues) System.Console.Beep(1000, 150);
                    System.Console.WriteLine();
                    break;

                case ConsoleKey.P:
                    NarrateAction("LISTANDO PROCESOS ACTIVOS");
                    ListProcesses();
                    if (audioCues) System.Console.Beep(900, 100);
                    System.Console.WriteLine();
                    break;

                case ConsoleKey.S:
                    NarrateAction("MOSTRANDO ESTADÍSTICAS");
                    ShowStatistics(inspectorActive, monitorActive, eventCount);
                    if (audioCues) System.Console.Beep(900, 100);
                    System.Console.WriteLine();
                    break;

                case ConsoleKey.X:
                    NarrateAction("EXPORTANDO EVENTOS");
                    if (monitorActive || eventCount > 0)
                    {
                        var filename = $"accessibility_events_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                        await monitor.ExportEventsAsync(filename);
                        System.Console.WriteLine($"✅ EXPORTACIÓN COMPLETADA");
                        System.Console.WriteLine($"   Archivo: {filename}");
                        System.Console.WriteLine($"   Ubicación: {Path.GetFullPath(filename)}");
                        System.Console.WriteLine($"   Eventos guardados: {eventCount}");
                        if (audioCues) System.Console.Beep(1200, 200);
                    }
                    else
                    {
                        System.Console.WriteLine("⚠️  NO HAY EVENTOS PARA EXPORTAR");
                        System.Console.WriteLine("   Inicia el monitor de eventos presionando [E]");
                        if (audioCues) System.Console.Beep(400, 200);
                    }
                    System.Console.WriteLine();
                    break;

                case ConsoleKey.H:
                    ShowHelp();
                    if (audioCues) System.Console.Beep(800, 100);
                    break;

                case ConsoleKey.Q:
                case ConsoleKey.Escape:
                    NarrateAction("SALIENDO DEL PROGRAMA");
                    shouldExit = true;
                    if (audioCues) System.Console.Beep(600, 300);
                    break;

                default:
                    System.Console.WriteLine($"⚠️  Tecla '{key.KeyChar}' no reconocida. Presiona [H] para ver ayuda.");
                    if (audioCues) System.Console.Beep(400, 100);
                    System.Console.WriteLine();
                    break;
            }
        }

        // Limpieza
        if (inspectorActive)
        {
            System.Console.WriteLine("⏹️  Deteniendo inspector...");
            await inspector.StopAsync();
        }
        if (monitorActive)
        {
            System.Console.WriteLine("⏹️  Deteniendo monitor...");
            await monitor.StopAsync();
        }

        System.Console.WriteLine();
        System.Console.WriteLine("═══════════════════════════════════════════════════════════════");
        System.Console.WriteLine($"  SESIÓN FINALIZADA - {eventCount} eventos capturados");
        System.Console.WriteLine("═══════════════════════════════════════════════════════════════");
        System.Console.WriteLine();
    }

    private static void NarrateAction(string action)
    {
        System.Console.WriteLine();
        System.Console.WriteLine($"═══ {action} ═══");
        System.Console.WriteLine();
    }

    private static void ListProcesses()
    {
        System.Console.WriteLine("📋 PROCESOS CON INTERFAZ GRÁFICA ACTIVOS:");
        System.Console.WriteLine("───────────────────────────────────────────────────────────────");
        
        var processes = System.Diagnostics.Process.GetProcesses()
            .Where(p => !string.IsNullOrEmpty(p.MainWindowTitle))
            .OrderBy(p => p.ProcessName)
            .Take(20);

        int count = 0;
        foreach (var proc in processes)
        {
            try
            {
                count++;
                System.Console.WriteLine($"{count,3}. PID: {proc.Id,8} | {proc.ProcessName,-30} | {proc.MainWindowTitle}");
            }
            catch
            {
                // Proceso terminado, ignorar
            }
        }

        if (count == 0)
        {
            System.Console.WriteLine("   (No se encontraron procesos con ventanas)");
        }
        else
        {
            System.Console.WriteLine("───────────────────────────────────────────────────────────────");
            System.Console.WriteLine($"Total: {count} procesos listados");
        }
    }

    private static void ShowStatistics(bool inspectorActive, bool monitorActive, int eventCount)
    {
        System.Console.WriteLine("📊 ESTADÍSTICAS DEL SISTEMA:");
        System.Console.WriteLine("───────────────────────────────────────────────────────────────");
        System.Console.WriteLine($"  Inspector:          {(inspectorActive ? "✅ ACTIVO" : "⏹️  INACTIVO")}");
        System.Console.WriteLine($"  Monitor de eventos: {(monitorActive ? "✅ ACTIVO" : "⏹️  INACTIVO")}");
        System.Console.WriteLine($"  Eventos capturados: {eventCount}");
        System.Console.WriteLine($"  Memoria en uso:     {GC.GetTotalMemory(false) / 1024 / 1024:N2} MB");
        System.Console.WriteLine($"  Hora actual:        {DateTime.Now:HH:mm:ss}");
        System.Console.WriteLine("───────────────────────────────────────────────────────────────");
    }

    private static void ShowHelp()
    {
        System.Console.WriteLine();
        System.Console.WriteLine("═══════════════════════════════════════════════════════════════");
        System.Console.WriteLine("  AYUDA - CONTROLES DISPONIBLES");
        System.Console.WriteLine("═══════════════════════════════════════════════════════════════");
        System.Console.WriteLine();
        System.Console.WriteLine("INSPECTOR DE ELEMENTOS:");
        System.Console.WriteLine("  [I] - INICIAR/DETENER inspector en tiempo real");
        System.Console.WriteLine("        Detecta automáticamente el elemento bajo el cursor");
        System.Console.WriteLine("        Muestra: nombre, tipo, propiedades, posición, estado");
        System.Console.WriteLine();
        System.Console.WriteLine("  [F] - INSPECCIONAR elemento con foco de teclado");
        System.Console.WriteLine("        Inspecciona el elemento que tiene el foco actualmente");
        System.Console.WriteLine("        Útil para controles que no se pueden alcanzar con mouse");
        System.Console.WriteLine();
        System.Console.WriteLine("MONITOR DE EVENTOS:");
        System.Console.WriteLine("  [E] - INICIAR/DETENER captura de eventos");
        System.Console.WriteLine("        Captura: Cambios de foco, modificaciones de UI, eventos");
        System.Console.WriteLine("        Cada evento se narra con detalles completos");
        System.Console.WriteLine();
        System.Console.WriteLine("INFORMACIÓN DEL SISTEMA:");
        System.Console.WriteLine("  [P] - LISTAR procesos activos con ventanas");
        System.Console.WriteLine("        Muestra PID, nombre y título de ventana");
        System.Console.WriteLine();
        System.Console.WriteLine("  [S] - ESTADÍSTICAS del sistema");
        System.Console.WriteLine("        Estado actual, eventos capturados, memoria");
        System.Console.WriteLine();
        System.Console.WriteLine("EXPORTACIÓN Y SALIDA:");
        System.Console.WriteLine("  [X] - EXPORTAR eventos a archivo JSON");
        System.Console.WriteLine("        Guarda todos los eventos capturados");
        System.Console.WriteLine();
        System.Console.WriteLine("  [Q] - SALIR del programa");
        System.Console.WriteLine();
        System.Console.WriteLine("═══════════════════════════════════════════════════════════════");
        System.Console.WriteLine();
    }
}
