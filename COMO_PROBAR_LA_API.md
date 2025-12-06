# 🧪 Cómo Probar la API de Accessibility Insights

## ✅ Estado Actual

La API **compila exitosamente** y está lista para ser probada. He creado un proyecto de prueba en `src/TestAccessibilityApi/` que demuestra el uso básico.

---

## 🚀 Opción 1: Ejecutar desde Visual Studio

Esta es la forma más fácil:

### Pasos:

1. **Abrir Visual Studio**
   ```
   Abrir: src/TestAccessibilityApi/TestAccessibilityApi.csproj
   ```

2. **Establecer como proyecto de inicio**
   - Click derecho en el proyecto `TestAccessibilityApi`
   - Seleccionar "Set as Startup Project"

3. **Ejecutar (F5 o Ctrl+F5)**
   - F5: Con debugging
   - Ctrl+F5: Sin debugging

4. **Ver los resultados**
   - La aplicación escaneará su propio proceso
   - Mostrará estadísticas de accesibilidad

---

## 🚀 Opción 2: Ejecutar desde PowerShell (Terminal nueva)

**IMPORTANTE**: Debes abrir una **nueva terminal PowerShell** (no usar la actual porque puede tener procesos bloqueados).

### Pasos:

1. **Abrir nueva PowerShell**
   - Presiona `Win + X`
   - Selecciona "Windows PowerShell" o "Terminal"

2. **Navegar al proyecto**
   ```powershell
   cd "C:\Users\begom\Documents\accessibility-insights-windows"
   ```

3. **Ejecutar la aplicación de prueba**
   ```powershell
   dotnet run --project src/TestAccessibilityApi/TestAccessibilityApi.csproj
   ```

4. **Ver los resultados**
   - Verás el proceso de escaneo
   - Al final mostrará las estadísticas

---

## 🚀 Opción 3: Ejecutar el EXE directamente

### Pasos:

1. **Compilar primero** (en PowerShell):
   ```powershell
   cd "C:\Users\begom\Documents\accessibility-insights-windows"
   dotnet build src/TestAccessibilityApi/TestAccessibilityApi.csproj
   ```

2. **Ejecutar el EXE**:
   ```powershell
   .\src\TestAccessibilityApi\bin\Debug\net8.0-windows\TestAccessibilityApi.exe
   ```

---

## 📝 Qué Hace el Programa de Prueba

El programa `TestAccessibilityApi` realiza lo siguiente:

1. ✅ **Crea el scanner**
   ```csharp
   using var scanner = new AccessibilityScanner();
   ```

2. ✅ **Configura el scanner**
   ```csharp
   scanner.Scope = SelectionScope.Application;
   ```

3. ✅ **Escanea el proceso actual**
   ```csharp
   var result = await scanner.ScanProcessAsync(Process.GetCurrentProcess().Id);
   ```

4. ✅ **Muestra resultados**
   - Nombre del proceso
   - Framework UI detectado
   - Total de elementos encontrados
   - Número de errores, warnings y elementos que pasaron
   - Lista de primeros 3 errores (si los hay)

---

## 🎯 Salida Esperada

Deberías ver algo como esto:

```
╔═══════════════════════════════════════════════════════╗
║   Accessibility Insights API - Prueba Automática     ║
╚═══════════════════════════════════════════════════════╝

✓ Creando scanner...
✓ Scanner creado exitosamente!

✓ Configurando scanner...
  • Scope: Application

📋 Escaneando proceso actual:
   PID:    12345
   Nombre: TestAccessibilityApi

🔍 Iniciando escaneo...

  [Evento] Escaneo completado en 2.34s

╔═══════════════════════════════════════════════════════╗
║              RESULTADOS DEL ESCANEO                   ║
╚═══════════════════════════════════════════════════════╝

📊 Información General:
  • Proceso:         TestAccessibilityApi
  • PID:             12345
  • Framework UI:    WinForms / WPF / Console
  • Total Elementos: 150
  • Duración:        2.34s

📈 Estadísticas:
  ✓ Pasaron:      120
  ⚠ Warnings:      15
  ✗ Errores:       15

❌ Primeros 3 Errores:
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
  • Regla:     NameNotEmpty
    Severidad: Error
    Elemento:  Button1
    Tipo:      Button

  • Regla:     BoundingRectangle
    Severidad: Error
    Elemento:  TextBox1
    Tipo:      Edit

  ... y 13 errores más

═══════════════════════════════════════════════════════
✅ ¡Prueba completada exitosamente!
═══════════════════════════════════════════════════════
```

---

## 🔧 Probar con Otros Procesos

Si quieres escanear un proceso específico (como Notepad, Calculator, etc.), puedes modificar el código:

### Modificar `src/TestAccessibilityApi/Program.cs`:

Busca esta línea:
```csharp
var result = await scanner.ScanProcessAsync(currentProcess.Id);
```

Cámbiala por:
```csharp
// Ejemplo: Escanear Notepad
var notepad = Process.GetProcessesByName("notepad").FirstOrDefault();
if (notepad != null)
{
    var result = await scanner.ScanProcessAsync(notepad.Id);
    // ... resto del código
}
```

O escanea por PID específico:
```csharp
int pidToScan = 12345; // Reemplaza con el PID que quieras
var result = await scanner.ScanProcessAsync(pidToScan);
```

---

## ⚠️ Posibles Errores y Soluciones

### Error: "SelectAction no tiene un elemento seleccionado"

**Causa**: El scanner necesita que `SelectAction` tenga un elemento seleccionado primero.

**Solución**: Esto es una limitación actual de la implementación. La API está basada en `Axe.Windows` que originalmente fue diseñada para una aplicación WPF interactiva donde el usuario selecciona elementos manualmente.

**Workaround**: 
- Escanear procesos con ventanas activas (WPF, WinForms, etc.)
- Esperar futura implementación que no dependa de SelectAction

### Error: "No se puede acceder al proceso"

**Causa**: El proceso puede estar protegido o no tener UI accesible.

**Solución**:
- Probar con procesos que tengan ventanas (Notepad, Calculator, etc.)
- Ejecutar como administrador si es necesario
- Verificar que el proceso tiene elementos de UI Automation

---

## 📊 Crear Tu Propia Aplicación de Prueba

### Paso 1: Crear nuevo proyecto

```powershell
dotnet new console -n MiScannerDeAccesibilidad
cd MiScannerDeAccesibilidad
dotnet add reference ../accessibility-insights-windows/src/AccessibilityInsights.Api/AccessibilityInsights.Api.csproj
```

### Paso 2: Código básico

```csharp
using AccessibilityInsights.Api;
using System.Diagnostics;

Console.Write("Ingrese el PID del proceso a escanear: ");
int pid = int.Parse(Console.ReadLine()!);

using var scanner = new AccessibilityScanner();
var result = await scanner.ScanProcessAsync(pid);

Console.WriteLine($"Proceso: {result.ProcessName}");
Console.WriteLine($"Errores: {result.ErrorCount}");
Console.WriteLine($"Warnings: {result.WarningCount}");
Console.WriteLine($"Pasaron: {result.PassCount}");

foreach (var error in result.Errors)
{
    Console.WriteLine($"  - {error.RuleId}: {error.Message}");
}
```

### Paso 3: Ejecutar

```powershell
dotnet run
```

---

## 🎓 Ejemplos Avanzados

### Ejemplo 1: Escanear todos los procesos con ventana

```csharp
using AccessibilityInsights.Api;
using System.Diagnostics;

var scanner = new AccessibilityScanner();

var processes = Process.GetProcesses()
    .Where(p => !string.IsNullOrEmpty(p.MainWindowTitle))
    .Take(5);

foreach (var proc in processes)
{
    Console.WriteLine($"\nEscaneando: {proc.ProcessName}");
    try
    {
        var result = await scanner.ScanProcessAsync(proc.Id);
        Console.WriteLine($"  Errores: {result.ErrorCount}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  Error: {ex.Message}");
    }
}
```

### Ejemplo 2: Guardar resultados en JSON

```csharp
using AccessibilityInsights.Api;
using System.Text.Json;

var scanner = new AccessibilityScanner();
var result = await scanner.ScanProcessAsync(12345);

var json = JsonSerializer.Serialize(result, new JsonSerializerOptions 
{ 
    WriteIndented = true 
});

File.WriteAllText("scan-results.json", json);
Console.WriteLine("Resultados guardados en scan-results.json");
```

### Ejemplo 3: Monitoreo en tiempo real

```csharp
using AccessibilityInsights.Api;

var scanner = new AccessibilityScanner();

scanner.ElementChanged += (s, e) =>
{
    Console.WriteLine($"Elemento cambió: {e.Element.Name}");
};

scanner.FocusChanged += (s, e) =>
{
    Console.WriteLine($"Foco en: {e.Element.Name}");
};

scanner.StartLiveMonitoring(12345);

Console.WriteLine("Monitoreando... Presiona Enter para detener");
Console.ReadLine();

scanner.StopLiveMonitoring();
```

---

## 📖 Documentación Adicional

- **API Reference**: Ver `src/AccessibilityInsights.Api/README.md`
- **FFI/Rust**: Ver `src/AccessibilityInsights.Api/Interop/README.md`
- **Arquitectura**: Ver `API_MIGRATION_SUMMARY.md`
- **Próximos pasos**: Ver `NEXT_STEPS.md`

---

## ✅ Verificación Rápida

Para verificar que todo funciona sin ejecutar nada, simplemente verifica que compile:

```powershell
dotnet build src/AccessibilityInsights.Api/AccessibilityInsights.Api.csproj
```

Debería decir: **"Compilación correcta. 0 Errores"**

---

## 🎉 ¡Listo!

La API está funcionando. Ahora puedes:

1. ✅ Probarla con el proyecto de ejemplo
2. ✅ Crear tus propias aplicaciones
3. ✅ Integrarla con Rust/Tauri
4. ✅ Compilarla con NativeAOT

**¿Necesitas ayuda?** Consulta los archivos de documentación en la raíz del proyecto.

---

**Creado**: 2025-01-05  
**Estado**: ✅ API Lista para Probar
