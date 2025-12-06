# Próximos Pasos - Implementación API

## 🎯 Estado Actual

✅ **Completado:**
- Estructura de proyecto creada
- Interfaz pública definida
- Modelos de datos implementados
- Sistema de eventos diseñado
- Exports FFI para NativeAOT
- Documentación completa

⚠️ **Requiere:**
- .NET 8 SDK instalado
- Compilación y verificación
- Ajustes según errores de compilación
- Pruebas funcionales

## 📋 Plan de Implementación

### Fase 1: Compilación Inicial (30 min - 1 hora)

#### 1.1 Instalar .NET 8 SDK

```bash
# Descargar de: https://dotnet.microsoft.com/download
# O con Chocolatey:
choco install dotnet-8.0-sdk

# Verificar instalación:
dotnet --version  # Debe mostrar 8.0.x
```

#### 1.2 Primera Compilación

```bash
cd src/AccessibilityInsights.Api
dotnet restore
dotnet build
```

**Errores esperados:**
- ❌ Tipos de `Axe.Windows` no encontrados
- ❌ Namespaces incorrectos
- ❌ Métodos que no existen en la versión 2.4.2

**Solución:**
- Abrir el paquete NuGet `Axe.Windows` en un decompilador (ILSpy, dnSpy)
- Verificar tipos exactos disponibles
- Ajustar referencias en `AccessibilityScanner.cs`

#### 1.3 Explorar Axe.Windows

```bash
# Ver qué contiene el paquete
dotnet add package Axe.Windows
# Buscar en: ~/.nuget/packages/axe.windows/2.4.2/lib/

# Usar ILSpy para explorar:
# https://github.com/icsharpcode/ILSpy/releases
```

**Buscar:**
- `Axe.Windows.Actions.SelectAction`
- `Axe.Windows.Actions.GetDataAction`
- `Axe.Windows.Actions.CaptureAction`
- `Axe.Windows.Core.Bases.A11yElement`
- `Axe.Windows.Core.Results.ScanResult`

### Fase 2: Correcciones (1-2 horas)

#### 2.1 Ajustar AccessibilityScanner.cs

Problemas potenciales:

**a) Namespace de SelectAction**
```csharp
// Si falla:
using Axe.Windows.Actions;
var sa = SelectAction.GetDefaultInstance();

// Probar:
using Axe.Windows.Actions.Contexts;
using Axe.Windows.Desktop.UIAutomation;
```

**b) Método CaptureAction**
```csharp
// Si no existe SetTestModeDataContext:
var ecId = CaptureAction.SetTestModeDataContext(...);

// Buscar alternativas:
// - CaptureAction.Capture()
// - CaptureAction.CaptureScreenshot()
// O usar SelectAction directamente
```

**c) Conversión de A11yElement**
```csharp
// Verificar propiedades disponibles:
element.RuntimeId
element.Name
element.ControlTypeId  // Puede ser .ControlType
element.BoundingRectangle
element.ScanResults
```

#### 2.2 Simplificar Implementación Inicial

Si hay muchos errores, crear versión mínima primero:

```csharp
public async Task<ScanResult> ScanProcessAsync(int processId, CancellationToken ct = default)
{
    return await Task.Run(() =>
    {
        var result = new ScanResult
        {
            ProcessId = processId,
            ProcessName = Process.GetProcessById(processId).ProcessName,
            ScanStartTime = DateTime.UtcNow
        };

        try
        {
            // TODO: Implementar escaneo real con Axe.Windows
            // Por ahora, retornar resultado vacío
        }
        catch (Exception ex)
        {
            OnErrorOccurred(new ErrorEventArgs(ex));
        }
        finally
        {
            result.ScanEndTime = DateTime.UtcNow;
        }

        return result;
    }, ct);
}
```

### Fase 3: Implementación Completa (2-4 horas)

#### 3.1 Estudiar código existente

Revisar cómo la app WPF usa Axe.Windows:

```bash
# Buscar ejemplos de uso:
grep -r "SelectAction" src/AccessibilityInsights/
grep -r "GetDataAction" src/AccessibilityInsights.SharedUx/
grep -r "CaptureAction" src/AccessibilityInsights/
```

**Archivos clave:**
- `src/AccessibilityInsights/MainWindowHelpers/TestMode.cs`
- `src/AccessibilityInsights/MainWindowHelpers/Initialize.cs`
- `src/AccessibilityInsights.SharedUx/Controls/ScannerResultControl.xaml.cs`

#### 3.2 Implementar método por método

**Prioridad:**

1. **GetElementAtPointAsync** (más simple)
   ```csharp
   var element = _selectAction.GetElementAtPoint(x, y);
   return ConvertToElementInfo(element);
   ```

2. **GetElementTreeAsync** (medio)
   ```csharp
   var ecId = CaptureAction.Capture(...);
   var elementContext = GetDataAction.GetElementContext(ecId);
   // Recorrer árbol recursivamente
   ```

3. **ScanProcessAsync** (complejo)
   ```csharp
   // Capturar árbol completo
   // Ejecutar reglas de accesibilidad
   // Recolectar resultados
   ```

4. **StartLiveMonitoring** (más complejo)
   ```csharp
   // Subscribir a eventos de UI Automation
   // Requiere investigar EventRecording en Axe.Windows
   ```

### Fase 4: Tests (1-2 horas)

#### 4.1 Crear proyecto de tests

```bash
cd src
dotnet new xunit -n AccessibilityInsights.Api.Tests
cd AccessibilityInsights.Api.Tests
dotnet add reference ../AccessibilityInsights.Api/AccessibilityInsights.Api.csproj
dotnet add package Moq
```

#### 4.2 Tests básicos

```csharp
[Fact]
public void Scanner_CanBeCreated()
{
    using var scanner = new AccessibilityScanner();
    Assert.NotNull(scanner);
}

[Fact]
public async Task ScanProcess_WithInvalidPid_ThrowsException()
{
    using var scanner = new AccessibilityScanner();
    await Assert.ThrowsAsync<ArgumentException>(
        () => scanner.ScanProcessAsync(-1)
    );
}

[Fact]
public async Task GetElementAtPoint_ReturnsElement()
{
    using var scanner = new AccessibilityScanner();
    // Necesitas una app de prueba corriendo
    var element = await scanner.GetElementAtPointAsync(100, 100);
    // Assert...
}
```

#### 4.3 App de prueba

Usar WildlifeManager incluido:

```bash
cd tools/WildlifeManager
./WildlifeManager.exe
# Obtener PID y usarlo en tests
```

### Fase 5: NativeAOT (2-3 horas)

#### 5.1 Compilar con AOT

```bash
cd src/AccessibilityInsights.Api
dotnet publish -c Release -r win-x64 /p:PublishAot=true
```

**Errores comunes de AOT:**

❌ **Reflection no soportado**
```
Error: MakeGenericMethod is not compatible with NativeAOT
```
Solución: Usar atributos `[DynamicDependency]`

❌ **JSON Serialization issues**
```
Error: JsonSerializer requires reflection
```
Solución: Usar source generators:
```csharp
[JsonSerializable(typeof(ScanResult))]
[JsonSerializable(typeof(ElementInfo))]
public partial class ApiJsonContext : JsonSerializerContext { }
```

❌ **Assembly loading**
```
Error: Assembly.Load not supported
```
Solución: Evitar carga dinámica

#### 5.2 Probar DLL desde Rust

Ver `src/AccessibilityInsights.Api/Interop/README.md`

### Fase 6: Limpieza (1 hora)

#### 6.1 Eliminar proyectos UI

Solo después de verificar que la API funciona:

```bash
git rm -rf src/AccessibilityInsights/
git rm -rf src/AccessibilityInsights.SharedUx/
git rm -rf src/AccessibilityInsights.CommonUxComponents/
# ... etc (ver API_MIGRATION_SUMMARY.md)

git commit -m "Remove UI projects, keep API only"
```

#### 6.2 Actualizar documentación raíz

Actualizar `README.md` principal para reflejar que ahora es una biblioteca API.

## 🐛 Troubleshooting

### Problema: No encuentra tipos de Axe.Windows

```bash
# Ver qué ensamblados incluye el paquete:
cd ~/.nuget/packages/axe.windows/2.4.2/lib/net472/
ls -la

# Explorar con ILSpy o:
dotnet list package --include-transitive
```

### Problema: Errores de UI Automation

```csharp
// Verificar que UIAutomation está disponible:
[DllImport("UIAutomationCore.dll")]
private static extern int UiaClientsAreListening();
```

### Problema: NativeAOT falla

```xml
<!-- En .csproj, agregar: -->
<PropertyGroup>
  <IlcDisableReflection>false</IlcDisableReflection>
  <IlcGenerateStackTraceData>true</IlcGenerateStackTraceData>
</PropertyGroup>
```

## 📞 Ayuda

Si encuentras errores específicos:

1. **Compilación**: Compartir el error completo de `dotnet build`
2. **Runtime**: Compartir stack trace y contexto
3. **NativeAOT**: Compartir warning de trimming

## ✅ Checklist de Validación

Antes de considerar completada la implementación:

- [ ] Compila sin errores
- [ ] `ScanProcessAsync` retorna datos reales
- [ ] `GetElementAtPointAsync` encuentra elementos
- [ ] `GetElementTreeAsync` construye árbol
- [ ] Eventos se disparan correctamente
- [ ] Tests unitarios pasan
- [ ] Compila con NativeAOT
- [ ] Se puede llamar desde Rust
- [ ] Documentación actualizada
- [ ] Ejemplos funcionan

## 🎯 Resultado Esperado

Al completar estos pasos, tendrás:

```
✅ Biblioteca .NET funcional
✅ API limpia y moderna
✅ DLL nativa para FFI
✅ Documentación completa
✅ Ejemplos funcionando
✅ Tests pasando
✅ Lista para integración con Rust/Tauri
```

---

**Tiempo estimado total**: 8-14 horas  
**Dificultad**: Media-Alta (requiere familiaridad con Axe.Windows)  
**Próximo comando**: `dotnet build` en `src/AccessibilityInsights.Api/`
