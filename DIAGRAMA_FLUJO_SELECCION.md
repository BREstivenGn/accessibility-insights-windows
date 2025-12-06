# Diagrama de Flujo - Sistema de Selección de Elementos

## Flujo Completo del Sistema

```
┌─────────────────────────────────────────────────────────────────┐
│                    USUARIO INICIA APLICACIÓN                     │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│            MainWindow.Initialize()                               │
│  • Inicializa configuración                                      │
│  • Carga extensiones                                             │
│  • Configura UI Automation                                       │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│         InitSelectActionMode()                                   │
│  • Crea instancia de SelectAction                                │
│  • Configura Mouse/Keyboard tracking                             │
│  • SelectAction.IsFocusSelectOn = true/false                     │
│  • SelectAction.IsMouseSelectOn = true/false                     │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│         InitTimerSelector()                                      │
│  • Crea Timer con intervalo de 200ms                             │
│  • Registra evento OntimerSelectorElapsedEvent                   │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│    USUARIO SELECCIONA "LIVE MODE" (Modo Inspección)              │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│         EnableElementSelector()                                  │
│  • SelectAction.Start() → Inicia tracking                        │
│  • timerSelector.Start() → Activa timer                          │
│  • AllowFurtherAction = true                                     │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
        ┌────────────────┴────────────────┐
        │    CICLO DE DETECCIÓN (200ms)    │
        └────────────────┬────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│   OntimerSelectorElapsedEvent() - Se ejecuta cada 200ms         │
│                                                                   │
│   1. Obtiene posición actual del mouse/foco                      │
│   2. Llama a SelectAction.Select()                               │
│   3. ¿Elemento encontrado?                                       │
└────────────────────────┬────────────────────────────────────────┘
                         │
            ┌────────────┴────────────┐
            │                          │
         SÍ │                          │ NO
            ▼                          ▼
┌──────────────────────┐    ┌──────────────────────┐
│ Elemento Detectado    │    │ No hay elemento      │
│                       │    │ Timer continúa       │
└──────┬───────────────┘    └──────────────────────┘
       │
       ▼
┌─────────────────────────────────────────────────────────────────┐
│         SelectAction.Select() internamente hace:                 │
│                                                                   │
│   1. IUIAutomation.ElementFromPoint(x, y)                        │
│      → Obtiene elemento en coordenadas del mouse                 │
│                                                                   │
│   2. O usa IUIAutomation.GetFocusedElement()                     │
│      → Obtiene elemento con foco de teclado                      │
│                                                                   │
│   3. Crea ElementContext con el elemento                         │
│   4. Almacena en SelectedElementContextId                        │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│   ¿Es diferente al elemento anterior?                            │
└────────────────────────┬────────────────────────────────────────┘
                         │
            ┌────────────┴────────────┐
            │                          │
         SÍ │                          │ NO
            ▼                          ▼
┌──────────────────────┐    ┌──────────────────────┐
│ Nuevo elemento        │    │ Mismo elemento       │
│                       │    │ No hacer nada        │
└──────┬───────────────┘    └──────────────────────┘
       │
       ▼
┌─────────────────────────────────────────────────────────────────┐
│   HandleTargetSelectionChanged()                                 │
│   • Notifica cambio de selección                                 │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│   GetDataAction.GetElementContext()                              │
│   • Obtiene contexto completo del elemento                       │
│   • Lee todas las propiedades UIA                                │
└────────────────────────┬────────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────────┐
│   PROPIEDADES UIA DEL ELEMENTO                                   │
│   ┌─────────────────────────────────────────────┐               │
│   │ • ControlType (Button, Edit, Window, etc.)  │               │
│   │ • Name (nombre visible)                      │               │
│   │ • AutomationId (ID único)                    │               │
│   │ • ClassName (clase Windows)                  │               │
│   │ • LocalizedControlType ("botón", "cuadro")   │               │
│   │ • BoundingRectangle (coordenadas)            │               │
│   │ • IsEnabled, IsVisible, etc.                 │               │
│   │ • Patterns (Invoke, Value, Toggle, etc.)     │               │
│   └─────────────────────────────────────────────┘               │
└────────────────────────┬────────────────────────────────────────┘
                         │
            ┌────────────┴────────────┐
            │                          │
            ▼                          ▼
┌──────────────────────┐    ┌──────────────────────┐
│  HIGHLIGHTER         │    │  UI UPDATE           │
└──────┬───────────────┘    └──────┬───────────────┘
       │                            │
       ▼                            ▼
┌──────────────────────┐    ┌──────────────────────┐
│ HollowHighlightDriver│    │ LiveModeControl      │
│ • SetElement()       │    │ • SetElement()       │
│ • Muestra borde      │    │ • Actualiza tabs     │
│ • Muestra tooltip    │    │ • Muestra propiedades│
│ • Muestra beaker     │    │ • Muestra jerarquía  │
└──────────────────────┘    └──────────────────────┘
```

## Estructura de Clases Principales

```
┌─────────────────────────────────────────────────────────────────┐
│                      Axe.Windows.Actions                         │
│                     (Biblioteca Externa)                         │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              SelectAction (Singleton)                       │ │
│  │  • Start() / Stop()                                         │ │
│  │  • Select() → bool                                          │ │
│  │  • SelectedElementContextId → Guid?                         │ │
│  │  • IsFocusSelectOn / IsMouseSelectOn                        │ │
│  │  • IntervalMouseSelector                                    │ │
│  │  • Scope (Element / App)                                    │ │
│  │  • TreeViewMode                                             │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              GetDataAction                                  │ │
│  │  • GetElementContext(Guid) → ElementContext                 │ │
│  │  • GetDataContextMode() → DataContextMode                   │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              ElementContext                                 │ │
│  │  • Element → A11yElement                                    │ │
│  │  • DataContext → ElementDataContext                         │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              A11yElement                                    │ │
│  │  • ControlType                                              │ │
│  │  • Name, AutomationId, ClassName                            │ │
│  │  • BoundingRectangle                                        │ │
│  │  • Properties, Patterns                                     │ │
│  │  • Parent, Children                                         │ │
│  └────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│               AccessibilityInsights (Aplicación)                 │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              MainWindow                                     │ │
│  │  • EnableElementSelector()                                  │ │
│  │  • DisableElementSelector()                                 │ │
│  │  • HandleTargetSelectionChanged()                           │ │
│  │  • timerSelector (Timer 200ms)                              │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │         HollowHighlightDriver (Singleton)                   │ │
│  │  • SetElement(ElementContext)                               │ │
│  │  • HighlighterMode                                          │ │
│  │  • IsEnabled                                                │ │
│  │  • Clear()                                                  │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              Highlighter                                    │ │
│  │  • Border[] (4 LineBorder para rectángulo)                  │ │
│  │  • TextTip (tooltip)                                        │ │
│  │  • Win32SnapshotButton (beaker)                             │ │
│  │  • IsVisible                                                │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              LiveModeControl                                │ │
│  │  • SetElement(Guid)                                         │ │
│  │  • ctrlHierarchy (HierarchyControl)                         │ │
│  │  • ctrlTabs (InspectTabsControl)                            │ │
│  └────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│                  Windows UI Automation                           │
│                    (API del Sistema)                             │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │           IUIAutomation (COM Interface)                     │ │
│  │  • ElementFromPoint(x, y) → IUIAutomationElement            │ │
│  │  • GetFocusedElement() → IUIAutomationElement               │ │
│  │  • GetRootElement() → IUIAutomationElement                  │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │         IUIAutomationElement (COM Interface)                │ │
│  │  • CurrentControlType                                       │ │
│  │  • CurrentName                                              │ │
│  │  • CurrentAutomationId                                      │ │
│  │  • CurrentBoundingRectangle                                 │ │
│  │  • GetCurrentPattern(patternId)                             │ │
│  │  • FindAll() / FindFirst()                                  │ │
│  └────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## Tipos de Control UI Automation

```
Control Type ID | Nombre           | Ejemplo
----------------|------------------|----------------------------------
50000          | Button           | Botón normal
50001          | Calendar         | Control de calendario
50002          | CheckBox         | Casilla de verificación
50003          | ComboBox         | Lista desplegable
50004          | Edit             | Cuadro de texto
50005          | Hyperlink        | Enlace/hipervínculo
50006          | Image            | Imagen
50007          | ListItem         | Elemento de lista
50008          | List             | Lista
50009          | Menu             | Menú
50010          | MenuBar          | Barra de menú
50011          | MenuItem         | Elemento de menú
50012          | ProgressBar      | Barra de progreso
50013          | RadioButton      | Botón de opción
50014          | ScrollBar        | Barra de desplazamiento
50015          | Slider           | Control deslizante
50016          | Spinner          | Control de número
50017          | StatusBar        | Barra de estado
50018          | Tab              | Pestaña
50019          | TabItem          | Elemento de pestaña
50020          | Text             | Texto estático
50021          | ToolBar          | Barra de herramientas
50022          | ToolTip          | Información sobre herramienta
50023          | Tree             | Árbol
50024          | TreeItem         | Elemento de árbol
50025          | Custom           | Control personalizado
50026          | Group            | Grupo
50027          | Thumb            | Miniatura/control de arrastre
50028          | DataGrid         | Cuadrícula de datos
50029          | DataItem         | Elemento de datos
50030          | Document         | Documento
50031          | SplitButton      | Botón dividido
50032          | Window           | Ventana
50033          | Pane             | Panel
50034          | Header           | Encabezado
50035          | HeaderItem       | Elemento de encabezado
50036          | Table            | Tabla
50037          | TitleBar         | Barra de título
50038          | Separator        | Separador
```

## Patrones de Control UI Automation

Los patrones definen funcionalidad específica de los controles:

```
Patrón          | Descripción                      | Controles típicos
----------------|----------------------------------|-------------------
Invoke          | Puede invocarse (hacer clic)     | Button
Value           | Tiene un valor editable          | Edit, Slider
Toggle          | Tiene estado on/off              | CheckBox
Selection       | Puede seleccionar elementos      | ListBox, ComboBox
Expand/Collapse | Se puede expandir/contraer       | TreeItem, Menu
Grid            | Tiene estructura de cuadrícula   | DataGrid, Table
Window          | Puede minimizar/maximizar        | Window
Transform       | Puede mover/redimensionar        | Window
Scroll          | Puede desplazarse               | ScrollBar
RangeValue      | Tiene rango de valores           | Slider, ProgressBar
Text            | Contiene texto editable          | Edit
```

## Ejemplo de Detección

```
Usuario mueve mouse sobre un botón "Guardar"
    ↓
Timer (200ms) detecta cambio de posición
    ↓
SelectAction.Select() llama a:
    IUIAutomation.ElementFromPoint(x, y)
    ↓
Retorna IUIAutomationElement
    ↓
Lee propiedades:
    • ControlType = 50000 (Button)
    • Name = "Guardar"
    • AutomationId = "btnSave"
    • LocalizedControlType = "botón"
    • BoundingRectangle = {X=100, Y=200, Width=80, Height=30}
    • IsEnabled = true
    • HasKeyboardFocus = false
    ↓
Highlighter muestra:
    • Borde azul alrededor del botón
    • Tooltip: "botón: Guardar"
    • Beaker (ícono de test)
    ↓
UI actualiza panel lateral:
    • Pestaña "Details" muestra todas las propiedades
    • Pestaña "Patterns" muestra patrón "Invoke"
    • Árbol de jerarquía muestra posición en la UI
```
