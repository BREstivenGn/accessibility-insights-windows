# Element Explorer - Explorador de Elementos UI

Herramienta de consola para explorar y exportar todos los elementos de una aplicación Windows usando UI Automation.

## 🎯 Características

- ✅ **Lista todas las ventanas abiertas** - Muestra proceso, PID y título
- ✅ **Exploración recursiva completa** - Recorre todos los elementos de la ventana seleccionada
- ✅ **Visualización en consola** - Tablas formateadas con Spectre.Console
- ✅ **Información detallada** - Nombre, tipo, ID, coordenadas, tamaño, estado
- ✅ **Exportación JSON** - Guarda todos los datos estructurados
- ✅ **Resumen por tipo** - Estadísticas de controles encontrados

## 📋 Información Capturada

Para cada elemento UI, la herramienta captura:

### Identificación
- **Name**: Nombre del elemento
- **AutomationId**: ID de automatización (si está disponible)
- **ClassName**: Clase CSS/Windows del elemento
- **ControlType**: Tipo de control (Button, TextBox, etc.)

### Posición y Tamaño
- **X, Y**: Coordenadas en pantalla (píxeles)
- **Width, Height**: Ancho y alto (píxeles)

### Estado
- **IsEnabled**: Si el elemento está habilitado
- **IsOffscreen**: Si está fuera de la pantalla visible
- **IsKeyboardFocusable**: Si puede recibir foco por teclado
- **HasKeyboardFocus**: Si tiene el foco actualmente

### Adicional
- **ProcessId**: ID del proceso que contiene el elemento
- **FrameworkId**: Framework UI (WPF, WinForms, etc.)
- **Patterns**: Patrones UI Automation soportados
- **Depth**: Nivel de profundidad en el árbol de elementos

## 🚀 Uso

### Compilar y Ejecutar

```powershell
# Navegar al proyecto
cd src/AccessibilityInsights.ElementExplorer

# Compilar
dotnet build

# Ejecutar
dotnet run
```

### Flujo de Uso

1. **Selección de Ventana**
   ```
   Ventanas disponibles:
   ┌───┬──────────┬──────┬─────────────────────────┐
   │ # │ Proceso  │ PID  │ Título                  │
   ├───┼──────────┼──────┼─────────────────────────┤
   │ 1 │ notepad  │ 1234 │ Sin título - Bloc de... │
   │ 2 │ calc     │ 5678 │ Calculadora             │
   └───┴──────────┴──────┴─────────────────────────┘

   Selecciona el número de ventana a explorar: _
   ```

2. **Exploración Automática**
   ```
   ✓ Ventana seleccionada: Sin título - Bloc de notas

   [Explorando elementos...]
   ✓ Encontrados 47 elementos
   ```

3. **Resumen por Tipo**
   ```
   Total de elementos encontrados: 47

   ┌──────────────┬──────────┐
   │ Tipo Control │ Cantidad │
   ├──────────────┼──────────┤
   │ Text         │ 15       │
   │ Button       │ 12       │
   │ MenuItem     │ 8        │
   │ Menu         │ 5        │
   │ Edit         │ 4        │
   │ Pane         │ 3        │
   └──────────────┴──────────┘
   ```

4. **Detalle de Elementos** (opcional)
   ```
   ¿Deseas ver el detalle de todos los elementos? (y/n): y

   ┌────┬────────┬──────────────┬──────────────┬──────────┬──────────┬────────┐
   │ #  │ Tipo   │ Nombre       │ AutomationId │ Posición │ Tamaño   │ Estado │
   ├────┼────────┼──────────────┼──────────────┼──────────┼──────────┼────────┤
   │ 1  │ Window │ Sin título...│ (Sin ID)     │ 100,50   │ 800x600  │ ✓ ⌨   │
   │ 2  │ Menu   │   Archivo    │ MenuBar      │ 100,70   │ 60x20    │ ✓ ⌨   │
   │ 3  │ MenuItem│    Nuevo    │ FileNew      │ 100,90   │ 120x25   │ ✓ ⌨   │
   └────┴────────┴──────────────┴──────────────┴──────────┴──────────┴────────┘
   ```

5. **Exportación JSON** (opcional)
   ```
   ¿Deseas exportar los resultados a JSON? (y/n): y

   ✓ Exportado a: elements_notepad_20251206_153022.json
   Tamaño: 45 KB
   ```

## 📄 Formato JSON de Exportación

```json
{
  "window": {
    "title": "Sin título - Bloc de notas",
    "processName": "notepad",
    "processId": 1234,
    "exportDate": "2025-12-06T15:30:22.123",
    "totalElements": 47
  },
  "elements": [
    {
      "depth": 0,
      "name": "Sin título - Bloc de notas",
      "automationId": "",
      "className": "Notepad",
      "controlType": "Window",
      "localizedControlType": "ventana",
      "x": 100,
      "y": 50,
      "width": 800,
      "height": 600,
      "isEnabled": true,
      "isOffscreen": false,
      "isKeyboardFocusable": true,
      "hasKeyboardFocus": false,
      "processId": 1234,
      "frameworkId": "Win32",
      "patterns": [
        "Transform",
        "Window"
      ]
    },
    {
      "depth": 1,
      "name": "Archivo",
      "automationId": "MenuBar",
      "className": "MenuBar",
      "controlType": "MenuBar",
      "localizedControlType": "barra de menús",
      "x": 100,
      "y": 70,
      "width": 700,
      "height": 20,
      "isEnabled": true,
      "isOffscreen": false,
      "isKeyboardFocusable": true,
      "hasKeyboardFocus": false,
      "processId": 1234,
      "frameworkId": "Win32",
      "patterns": []
    }
  ]
}
```

## 🎨 Símbolos de Estado

En la columna "Estado" se muestran:
- `✓` - Elemento habilitado
- `✗` - Elemento deshabilitado
- `⌨` - Puede recibir foco por teclado
- `📴` - Está fuera de pantalla (offscreen)

## 🔍 Casos de Uso

### 1. Documentación de Interfaz
Genera un mapa completo de todos los controles de una aplicación para documentación técnica.

### 2. Testing de Accesibilidad
Verifica que todos los elementos tengan IDs de automatización y sean accesibles por teclado.

### 3. Automatización de Pruebas
Obtén los AutomationId y coordenadas exactas para scripts de automatización.

### 4. Análisis de UI
Analiza la estructura jerárquica de la interfaz y tipos de controles utilizados.

### 5. Debugging
Inspecciona la estructura completa de una ventana para entender su organización.

## 📊 Ejemplos de Aplicaciones Recomendadas

### Aplicaciones Simples
```powershell
# Bloc de notas (simple, estable)
notepad.exe

# Calculadora (controles variados)
calc.exe
```

### Aplicaciones Complejas
```powershell
# Paint (muchos controles)
mspaint.exe

# Explorador de archivos (árbol jerárquico)
explorer.exe

# Visual Studio Code
code.exe
```

## 🛠️ Dependencias

- **.NET 8.0** - Framework de ejecución
- **Spectre.Console** - Visualización en consola
- **System.Text.Json** - Serialización JSON
- **Windows UI Automation** - API de accesibilidad

## ⚠️ Notas Importantes

1. **Solo Windows**: Esta herramienta usa UI Automation de Windows
2. **Permisos**: Algunas aplicaciones requieren permisos de administrador
3. **Elementos dinámicos**: Los elementos pueden cambiar después de la captura
4. **Rendimiento**: Aplicaciones con miles de elementos pueden tardar varios segundos

## 🚦 Solución de Problemas

### "No se encontraron ventanas abiertas"
- Asegúrate de tener al menos una ventana abierta
- Ejecuta como administrador para ver todas las ventanas

### "Elemento ya no disponible"
- Normal para elementos que se destruyen rápidamente
- La herramienta continúa automáticamente

### "Acceso denegado al proceso"
- Ejecuta como administrador
- Algunas aplicaciones del sistema están protegidas

## 📝 Comparación con Otras Herramientas

| Característica | Element Explorer | Inspect.exe | Spy++ |
|----------------|------------------|-------------|-------|
| Exploración completa automática | ✅ | ❌ | ❌ |
| Exportación JSON | ✅ | ❌ | ❌ |
| Vista de todos los elementos | ✅ | ❌ | ✅ |
| Interfaz consola | ✅ | ❌ | ❌ |
| Resumen estadístico | ✅ | ❌ | ❌ |
| Coordenadas exactas | ✅ | ✅ | ✅ |
| Patrones UI Automation | ✅ | ✅ | ❌ |

## 🎯 Próximas Mejoras

- [ ] Filtrado por tipo de control
- [ ] Búsqueda de elementos por nombre/ID
- [ ] Exportación a CSV/Excel
- [ ] Modo de comparación (antes/después)
- [ ] Captura de screenshots por elemento
- [ ] Integración con CI/CD

## 📚 Referencias

- [Windows UI Automation](https://docs.microsoft.com/en-us/windows/win32/winauto/entry-uiauto-win32)
- [Spectre.Console](https://spectreconsole.net/)
- [System.Text.Json](https://docs.microsoft.com/en-us/dotnet/standard/serialization/system-text-json-overview)

---

**Autor**: BrayanGn
**Versión**: 1.0.0
**Fecha**: Diciembre 2025
