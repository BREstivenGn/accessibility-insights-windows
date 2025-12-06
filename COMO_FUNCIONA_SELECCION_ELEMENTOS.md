# Cómo funciona la selección de elementos en Accessibility Insights for Windows

## Resumen General

Accessibility Insights for Windows utiliza **UI Automation (UIA)** de Windows para inspeccionar y detectar elementos de interfaz de usuario. El sistema permite seleccionar elementos de dos formas:
1. **Por Mouse (Hover)** - Pasando el mouse sobre elementos
2. **Por Teclado (Focus)** - Usando el foco del teclado

## Arquitectura Principal

### 1. Biblioteca Externa: Axe.Windows
La aplicación usa la biblioteca **Axe.Windows.Actions** (disponible en NuGet) que proporciona:
- `SelectAction` - Clase principal para selección de elementos
- Acceso a propiedades UIA de elementos
- Información sobre patrones de control

### 2. Componentes Clave

#### A. **SelectAction** (de Axe.Windows.Actions)
Clase singleton que gestiona la selección de elementos:
- `Start()` - Inicia el rastreo de elementos
- `Stop()` - Detiene el rastreo
- `Select()` - Selecciona el elemento actual bajo el cursor/foco
- `SelectedElementContextId` - ID del elemento seleccionado
- `IsFocusSelectOn` - Habilita selección por foco de teclado
- `IsMouseSelectOn` - Habilita selección por mouse
- `IntervalMouseSelector` - Intervalo de detección del mouse

#### B. **Timer de Selección** (Timers.cs)
- Timer que se ejecuta cada 200ms
- Llama a `SelectAction.Select()` para detectar elementos
- Ubicado en: `MainWindowHelpers/Timers.cs`

```csharp
// Cada 200ms este timer verifica si hay un nuevo elemento
private void OntimerSelectorElapsedEvent(object sender, ElapsedEventArgs e)
{
    var sa = SelectAction.GetDefaultInstance();
    if (sa.Select()) // Detecta elemento bajo cursor/foco
    {
        var ec = GetDataAction.GetElementContext(sa.SelectedElementContextId.Value);
        // Procesa el elemento detectado
        HandleTargetSelectionChanged();
    }
}
```

#### C. **EnableElementSelector / DisableElementSelector** (ControlHelper.cs)
Controla cuándo se permite la selección:

```csharp
internal void EnableElementSelector()
{
    var sa = SelectAction.GetDefaultInstance();
    if (!sa.IsPaused)
    {
        sa.Start(); // Inicia el tracking de elementos
        this.timerSelector?.Start(); // Inicia el timer
    }
}

internal void DisableElementSelector()
{
    var sa = SelectAction.GetDefaultInstance();
    this.timerSelector?.Stop(); // Detiene el timer
    sa.Stop(); // Detiene el tracking
}
```

#### D. **Highlighter** (SharedUx/Highlighting/)
Sistema de resaltado visual que muestra:
- **LineBorder** - Borde alrededor del elemento
- **TextTip** - Tooltip con información del elemento
- **Win32SnapshotButton** - Botón "beaker" para captura

### 3. Flujo de Selección de Elementos

```
1. Usuario activa Live Mode
   ↓
2. EnableElementSelector() se llama
   ↓
3. SelectAction.Start() inicia rastreo
   ↓
4. Timer ejecuta cada 200ms
   ↓
5. SelectAction.Select() detecta elemento bajo cursor
   ↓
6. UI Automation proporciona información del elemento:
   - Tipo (Button, TextBox, etc.)
   - Propiedades (Name, AutomationId, etc.)
   - Patrones (Invoke, Value, etc.)
   ↓
7. HandleTargetSelectionChanged() procesa el cambio
   ↓
8. Highlighter muestra borde + tooltip
   ↓
9. UI muestra detalles del elemento
```

## Detección de Tipo de Control

UI Automation proporciona la información del elemento a través de propiedades:

```csharp
// El elemento tiene propiedades como:
element.ControlType // Ej: Button, Edit, Window, etc.
element.Name        // Nombre del elemento
element.ClassName   // Clase Windows
element.LocalizedControlType // "botón", "cuadro de texto", etc.
```

### Tipos de Control Comunes:
- `Button` - Botón
- `Edit` - Cuadro de texto
- `Window` - Ventana
- `ComboBox` - Lista desplegable
- `CheckBox` - Casilla de verificación
- `RadioButton` - Botón de opción
- `List` - Lista
- `MenuItem` - Elemento de menú
- Y muchos más...

## Archivos Clave

### Selección y Control:
1. **MainWindowHelpers/ControlHelper.cs** - Enable/Disable selector
2. **MainWindowHelpers/Timers.cs** - Timer de selección
3. **MainWindowHelpers/InspectMode.cs** - Modo de inspección
4. **MainWindowHelpers/StateMachine.cs** - Gestión de estados

### Resaltado Visual:
1. **SharedUx/Highlighting/Highlighter.cs** - Sistema de resaltado
2. **SharedUx/Highlighting/HollowHighlightDriver.cs** - Driver principal
3. **SharedUx/Highlighting/LineBorder.cs** - Bordes visuales
4. **SharedUx/Highlighting/TextTip.cs** - Tooltips

### UI y Controles:
1. **Modes/LiveModeControl.xaml.cs** - Modo Live (inspección en vivo)
2. **SharedUx/Controls/HierarchyControl.xaml.cs** - Árbol de jerarquía
3. **SharedUx/Controls/InspectTabsControl.xaml** - Tabs de inspección

## Configuración

La configuración se almacena en `ConfigurationModel`:
- `SelectionByMouse` - Habilitar selección por mouse
- `SelectionByFocus` - Habilitar selección por foco
- `MouseSelectionDelayMilliSeconds` - Intervalo de detección
- `HighlighterMode` - Modo de resaltado visual

## Uso de UI Automation

La aplicación usa la API de UI Automation de Windows:
```csharp
// Axe.Windows encapsula estas llamadas:
IUIAutomationElement element = ...; // Elemento UIA
element.CurrentControlType; // Tipo de control
element.CurrentName; // Nombre
element.GetCurrentPattern(...); // Patrones disponibles
```

## Implementación en Tu Proyecto

Para implementar algo similar necesitarías:

1. **Usar UI Automation API** de Windows
2. **Timer o Hook de Mouse** para detectar posición
3. **GetElementFromPoint()** para obtener elemento en coordenadas
4. **Leer propiedades UIA** del elemento
5. **Ventanas overlay** para resaltado visual

### Ejemplo Conceptual:
```csharp
// Pseudo-código de cómo funciona
Timer selectionTimer = new Timer(200); // 200ms
selectionTimer.Tick += () => {
    Point mousePos = GetMousePosition();
    UIElement element = UIAutomation.ElementFromPoint(mousePos);
    
    if (element != null) {
        string controlType = element.ControlType; // "Button", "Edit", etc.
        string name = element.Name;
        
        // Mostrar información
        ShowTooltip($"{controlType}: {name}");
        ShowHighlightBorder(element.BoundingRectangle);
    }
};
```

## Referencias Útiles

- **UI Automation Overview**: https://docs.microsoft.com/en-us/windows/win32/winauto/entry-uiauto-win32
- **Axe.Windows en NuGet**: https://www.nuget.org/packages/Axe.Windows
- **Control Types**: https://docs.microsoft.com/en-us/windows/win32/winauto/uiauto-controltypes

## Conclusión

El sistema funciona mediante:
1. **Timer constante** (200ms) que verifica posición del mouse
2. **UI Automation** para obtener elemento en esa posición
3. **Propiedades UIA** para identificar tipo y características
4. **Overlay Windows** para mostrar resaltado visual
5. **Axe.Windows** como biblioteca que abstrae la complejidad de UIA
