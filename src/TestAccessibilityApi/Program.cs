using AccessibilityInsights.Api;
using System.Diagnostics;

Console.WriteLine("╔═══════════════════════════════════════════════════════╗");
Console.WriteLine("║   Accessibility Insights API - Prueba Automática     ║");
Console.WriteLine("╚═══════════════════════════════════════════════════════╝");
Console.WriteLine();

try
{
    // Paso 1: Crear el scanner
    Console.WriteLine("✓ Creando scanner...");
    using var scanner = new AccessibilityScanner();
    Console.WriteLine("✓ Scanner creado exitosamente!");
    Console.WriteLine();

    // Paso 2: Configurar
    Console.WriteLine("✓ Configurando scanner...");
    scanner.Scope = AccessibilityInsights.Api.Models.SelectionScope.Application;
    Console.WriteLine("  • Scope: Application");
    Console.WriteLine();

    // Paso 3: Obtener el proceso actual
    var currentProcess = Process.GetCurrentProcess();
    Console.WriteLine($"📋 Escaneando proceso actual:");
    Console.WriteLine($"   PID:    {currentProcess.Id}");
    Console.WriteLine($"   Nombre: {currentProcess.ProcessName}");
    Console.WriteLine();

    // Paso 4: Subscribir a eventos
    scanner.ScanCompleted += (s, e) =>
    {
        Console.WriteLine($"  [Evento] Escaneo completado en {e.Result.ScanDuration.TotalSeconds:F2}s");
    };

    // Paso 5: Escanear
    Console.WriteLine("🔍 Iniciando escaneo...");
    Console.WriteLine();

    var stopwatch = Stopwatch.StartNew();
    var result = await scanner.ScanProcessAsync(currentProcess.Id);
    stopwatch.Stop();

    // Paso 6: Mostrar resultados
    Console.WriteLine("╔═══════════════════════════════════════════════════════╗");
    Console.WriteLine("║              RESULTADOS DEL ESCANEO                   ║");
    Console.WriteLine("╚═══════════════════════════════════════════════════════╝");
    Console.WriteLine();
    
    Console.WriteLine($"📊 Información General:");
    Console.WriteLine($"  • Proceso:         {result.ProcessName}");
    Console.WriteLine($"  • PID:             {result.ProcessId}");
    Console.WriteLine($"  • Framework UI:    {result.UIFramework}");
    Console.WriteLine($"  • Total Elementos: {result.TotalElements}");
    Console.WriteLine($"  • Duración:        {stopwatch.Elapsed.TotalSeconds:F2}s");
    Console.WriteLine();

    Console.WriteLine($"📈 Estadísticas:");
    Console.WriteLine($"  ✓ Pasaron:  {result.PassCount,6}");
    Console.WriteLine($"  ⚠ Warnings: {result.WarningCount,6}");
    Console.WriteLine($"  ✗ Errores:  {result.ErrorCount,6}");
    Console.WriteLine();

    if (result.RootElement != null)
    {
        Console.WriteLine($"🌳 Elemento Raíz:");
        Console.WriteLine($"  • Nombre:       {result.RootElement.Name}");
        Console.WriteLine($"  • Tipo:         {result.RootElement.ControlType}");
        Console.WriteLine($"  • AutomationID: {result.RootElement.AutomationId}");
        Console.WriteLine($"  • Framework:    {result.RootElement.Framework}");
        Console.WriteLine();
    }

    if (result.ErrorCount > 0)
    {
        Console.WriteLine($"❌ Primeros 3 Errores:");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        
        foreach (var error in result.Errors.Take(3))
        {
            Console.WriteLine($"  • Regla:     {error.RuleId}");
            Console.WriteLine($"    Severidad: {error.Severity}");
            Console.WriteLine($"    Elemento:  {error.Element?.Name ?? "N/A"}");
            Console.WriteLine($"    Tipo:      {error.Element?.ControlType ?? "N/A"}");
            Console.WriteLine();
        }
        
        if (result.ErrorCount > 3)
        {
            Console.WriteLine($"  ... y {result.ErrorCount - 3} errores más");
            Console.WriteLine();
        }
    }
    else
    {
        Console.WriteLine("✅ ¡No se encontraron errores de accesibilidad!");
        Console.WriteLine();
    }

    Console.WriteLine("═══════════════════════════════════════════════════════");
    Console.WriteLine("✅ ¡Prueba completada exitosamente!");
    Console.WriteLine("═══════════════════════════════════════════════════════");
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.WriteLine("❌ ERROR durante la prueba:");
    Console.WriteLine($"   Tipo:    {ex.GetType().Name}");
    Console.WriteLine($"   Mensaje: {ex.Message}");
    Console.WriteLine();
    
    if (ex.InnerException != null)
    {
        Console.WriteLine($"   Inner Exception: {ex.InnerException.Message}");
        Console.WriteLine();
    }
    
    Console.WriteLine("Stack Trace:");
    Console.WriteLine(ex.StackTrace);
    Console.WriteLine();
    
    Console.WriteLine("Posibles causas:");
    Console.WriteLine("  • SelectAction no tiene un elemento seleccionado");
    Console.WriteLine("  • El proceso no tiene UI accesible");
    Console.WriteLine("  • Axe.Windows necesita inicialización adicional");
    
    Environment.Exit(1);
}
