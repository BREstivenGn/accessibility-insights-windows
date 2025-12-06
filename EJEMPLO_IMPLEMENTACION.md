# Ejemplo de Implementación - Sistema de Selección de Elementos

## Código Simplificado para Entender el Concepto

### 1. Ejemplo Básico con UI Automation (C#)

```csharp
using System;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Drawing;

public class ElementSelector
{
    private Timer selectionTimer;
    private AutomationElement lastElement;
    private Form highlightWindow;
    
    public ElementSelector()
    {
        // Timer que se ejecuta cada 200ms
        selectionTimer = new Timer();
        selectionTimer.Interval = 200;
        selectionTimer.Tick += OnTimerTick;
    }
    
    public void Start()
    {
        selectionTimer.Start();
    }
    
    public void Stop()
    {
        selectionTimer.Stop();
        HideHighlight();
    }
    
    private void OnTimerTick(object sender, EventArgs e)
    {
        // Obtener posición del mouse
        Point mousePos = Cursor.Position;
        
        // Obtener elemento UI en esa posición
        AutomationElement element = AutomationElement.FromPoint(mousePos);
        
        if (element != null && !IsSameElement(element, lastElement))
        {
            lastElement = element;
            ProcessElement(element);
        }
    }
    
    private void ProcessElement(AutomationElement element)
    {
        // Obtener información del elemento
        string controlType = element.Current.ControlType.ProgrammaticName;
        string name = element.Current.Name;
        string automationId = element.Current.AutomationId;
        Rect boundingRect = element.Current.BoundingRectangle;
        
        // Mostrar información
        Console.WriteLine($"Tipo: {controlType}");
        Console.WriteLine($"Nombre: {name}");
        Console.WriteLine($"AutomationId: {automationId}");
        
        // Mostrar resaltado visual
        ShowHighlight(boundingRect);
        
        // Mostrar tooltip
        ShowTooltip($"{GetLocalizedControlType(controlType)}: {name}", mousePos);
    }
    
    private bool IsSameElement(AutomationElement e1, AutomationElement e2)
    {
        if (e1 == null || e2 == null) return false;
        return e1.Current.AutomationId == e2.Current.AutomationId &&
               e1.Current.Name == e2.Current.Name;
    }
    
    private void ShowHighlight(Rect bounds)
    {
        // Crear ventana transparente con borde para resaltar
        if (highlightWindow == null)
        {
            highlightWindow = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                BackColor = Color.Blue,
                Opacity = 0.3,
                TopMost = true,
                ShowInTaskbar = false
            };
        }
        
        highlightWindow.Bounds = new Rectangle(
            (int)bounds.X, (int)bounds.Y,
            (int)bounds.Width, (int)bounds.Height);
        highlightWindow.Show();
    }
    
    private void HideHighlight()
    {
        highlightWindow?.Hide();
    }
    
    private string GetLocalizedControlType(string controlType)
    {
        // Convertir tipo de control a texto legible
        return controlType switch
        {
            "ControlType.Button" => "botón",
            "ControlType.Edit" => "cuadro de texto",
            "ControlType.Window" => "ventana",
            "ControlType.ComboBox" => "lista desplegable",
            "ControlType.CheckBox" => "casilla de verificación",
            _ => controlType.Replace("ControlType.", "")
        };
    }
    
    private void ShowTooltip(string text, Point position)
    {
        // Implementar tooltip aquí
        Console.WriteLine($"Tooltip: {text} en {position}");
    }
}

// Uso:
// var selector = new ElementSelector();
// selector.Start();
```

### 2. Ejemplo con Patrones de Control

```csharp
public class ElementAnalyzer
{
    public static void AnalyzeElement(AutomationElement element)
    {
        Console.WriteLine("=== Análisis de Elemento ===");
        
        // Propiedades básicas
        Console.WriteLine($"Nombre: {element.Current.Name}");
        Console.WriteLine($"Tipo: {element.Current.ControlType.LocalizedControlType}");
        Console.WriteLine($"AutomationId: {element.Current.AutomationId}");
        Console.WriteLine($"ClassName: {element.Current.ClassName}");
        Console.WriteLine($"IsEnabled: {element.Current.IsEnabled}");
        Console.WriteLine($"IsOffscreen: {element.Current.IsOffscreen}");
        
        // Analizar patrones disponibles
        Console.WriteLine("\nPatrones disponibles:");
        
        // Patrón Invoke (para botones)
        if (element.TryGetCurrentPattern(InvokePattern.Pattern, out object invokePattern))
        {
            Console.WriteLine("  ✓ Invoke - Puede hacer clic");
        }
        
        // Patrón Value (para cuadros de texto)
        if (element.TryGetCurrentPattern(ValuePattern.Pattern, out object valuePattern))
        {
            ValuePattern value = (ValuePattern)valuePattern;
            Console.WriteLine($"  ✓ Value - Valor: '{value.Current.Value}'");
            Console.WriteLine($"    IsReadOnly: {value.Current.IsReadOnly}");
        }
        
        // Patrón Toggle (para checkboxes)
        if (element.TryGetCurrentPattern(TogglePattern.Pattern, out object togglePattern))
        {
            TogglePattern toggle = (TogglePattern)togglePattern;
            Console.WriteLine($"  ✓ Toggle - Estado: {toggle.Current.ToggleState}");
        }
        
        // Patrón Selection (para listas)
        if (element.TryGetCurrentPattern(SelectionPattern.Pattern, out object selectionPattern))
        {
            SelectionPattern selection = (SelectionPattern)selectionPattern;
            Console.WriteLine($"  ✓ Selection - Puede seleccionar múltiples: {selection.Current.CanSelectMultiple}");
        }
        
        // Patrón ExpandCollapse (para menús, árboles)
        if (element.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out object expandPattern))
        {
            ExpandCollapsePattern expand = (ExpandCollapsePattern)expandPattern;
            Console.WriteLine($"  ✓ ExpandCollapse - Estado: {expand.Current.ExpandCollapseState}");
        }
        
        // Patrón Window (para ventanas)
        if (element.TryGetCurrentPattern(WindowPattern.Pattern, out object windowPattern))
        {
            WindowPattern window = (WindowPattern)windowPattern;
            Console.WriteLine($"  ✓ Window - Estado: {window.Current.WindowVisualState}");
            Console.WriteLine($"    Puede maximizar: {window.Current.CanMaximize}");
            Console.WriteLine($"    Puede minimizar: {window.Current.CanMinimize}");
        }
        
        // Obtener jerarquía
        Console.WriteLine("\nJerarquía:");
        AutomationElement parent = TreeWalker.ControlViewWalker.GetParent(element);
        if (parent != null)
        {
            Console.WriteLine($"  Padre: {parent.Current.Name} ({parent.Current.ControlType.LocalizedControlType})");
        }
        
        AutomationElementCollection children = element.FindAll(
            TreeScope.Children,
            Condition.TrueCondition);
        Console.WriteLine($"  Hijos: {children.Count}");
    }
}
```

### 3. Ejemplo de Resaltado con Bordes

```csharp
using System.Drawing;
using System.Windows.Forms;

public class VisualHighlighter : IDisposable
{
    private Form topBorder, bottomBorder, leftBorder, rightBorder;
    private Form tooltip;
    private const int BORDER_WIDTH = 4;
    private const int BORDER_GAP = 2;
    
    public VisualHighlighter()
    {
        // Crear 4 ventanas para los bordes
        topBorder = CreateBorderWindow();
        bottomBorder = CreateBorderWindow();
        leftBorder = CreateBorderWindow();
        rightBorder = CreateBorderWindow();
        
        tooltip = CreateTooltipWindow();
    }
    
    private Form CreateBorderWindow()
    {
        return new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            BackColor = Color.Blue,
            Opacity = 1.0,
            TopMost = true,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual
        };
    }
    
    private Form CreateTooltipWindow()
    {
        return new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            BackColor = Color.Yellow,
            TopMost = true,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            AutoSize = true,
            Padding = new Padding(5)
        };
    }
    
    public void Highlight(Rectangle bounds, string tooltipText)
    {
        // Borde superior
        topBorder.Bounds = new Rectangle(
            bounds.X - BORDER_GAP,
            bounds.Y - BORDER_GAP - BORDER_WIDTH,
            bounds.Width + BORDER_GAP * 2,
            BORDER_WIDTH);
        
        // Borde inferior
        bottomBorder.Bounds = new Rectangle(
            bounds.X - BORDER_GAP,
            bounds.Bottom + BORDER_GAP,
            bounds.Width + BORDER_GAP * 2,
            BORDER_WIDTH);
        
        // Borde izquierdo
        leftBorder.Bounds = new Rectangle(
            bounds.X - BORDER_GAP - BORDER_WIDTH,
            bounds.Y - BORDER_GAP,
            BORDER_WIDTH,
            bounds.Height + BORDER_GAP * 2);
        
        // Borde derecho
        rightBorder.Bounds = new Rectangle(
            bounds.Right + BORDER_GAP,
            bounds.Y - BORDER_GAP,
            BORDER_WIDTH,
            bounds.Height + BORDER_GAP * 2);
        
        // Mostrar todos los bordes
        topBorder.Show();
        bottomBorder.Show();
        leftBorder.Show();
        rightBorder.Show();
        
        // Tooltip
        Label label = new Label { Text = tooltipText, AutoSize = true };
        tooltip.Controls.Clear();
        tooltip.Controls.Add(label);
        tooltip.Location = new Point(bounds.X, bounds.Bottom + BORDER_GAP + BORDER_WIDTH + 5);
        tooltip.Show();
    }
    
    public void Clear()
    {
        topBorder?.Hide();
        bottomBorder?.Hide();
        leftBorder?.Hide();
        rightBorder?.Hide();
        tooltip?.Hide();
    }
    
    public void Dispose()
    {
        topBorder?.Dispose();
        bottomBorder?.Dispose();
        leftBorder?.Dispose();
        rightBorder?.Dispose();
        tooltip?.Dispose();
    }
}
```

### 4. Ejemplo Completo de Aplicación

```csharp
using System;
using System.Windows.Forms;
using System.Windows.Automation;

public class InspectorApp : Form
{
    private ElementSelector selector;
    private VisualHighlighter highlighter;
    private Button btnStart, btnStop;
    private TextBox txtInfo;
    
    public InspectorApp()
    {
        InitializeComponents();
        selector = new ElementSelector();
        highlighter = new VisualHighlighter();
        
        selector.OnElementSelected += Selector_OnElementSelected;
    }
    
    private void InitializeComponents()
    {
        this.Text = "Inspector de Elementos UI";
        this.Size = new System.Drawing.Size(600, 400);
        
        btnStart = new Button { Text = "Iniciar", Location = new System.Drawing.Point(10, 10) };
        btnStop = new Button { Text = "Detener", Location = new System.Drawing.Point(100, 10) };
        txtInfo = new TextBox 
        { 
            Multiline = true, 
            ScrollBars = ScrollBars.Vertical,
            Location = new System.Drawing.Point(10, 50),
            Size = new System.Drawing.Size(560, 300)
        };
        
        btnStart.Click += (s, e) => selector.Start();
        btnStop.Click += (s, e) => 
        {
            selector.Stop();
            highlighter.Clear();
        };
        
        this.Controls.AddRange(new Control[] { btnStart, btnStop, txtInfo });
    }
    
    private void Selector_OnElementSelected(object sender, ElementSelectedEventArgs e)
    {
        AutomationElement element = e.Element;
        
        // Actualizar información en el cuadro de texto
        string info = $"=== Elemento Detectado ===\n" +
                     $"Nombre: {element.Current.Name}\n" +
                     $"Tipo: {element.Current.ControlType.LocalizedControlType}\n" +
                     $"AutomationId: {element.Current.AutomationId}\n" +
                     $"ClassName: {element.Current.ClassName}\n" +
                     $"IsEnabled: {element.Current.IsEnabled}\n" +
                     $"Bounds: {element.Current.BoundingRectangle}\n\n";
        
        txtInfo.Text = info + txtInfo.Text;
        
        // Mostrar resaltado visual
        System.Drawing.Rectangle bounds = new System.Drawing.Rectangle(
            (int)element.Current.BoundingRectangle.X,
            (int)element.Current.BoundingRectangle.Y,
            (int)element.Current.BoundingRectangle.Width,
            (int)element.Current.BoundingRectangle.Height);
        
        string tooltipText = $"{element.Current.ControlType.LocalizedControlType}: {element.Current.Name}";
        highlighter.Highlight(bounds, tooltipText);
    }
    
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new InspectorApp());
    }
}

public class ElementSelectedEventArgs : EventArgs
{
    public AutomationElement Element { get; set; }
}
```

### 5. Ejemplo en Python (con pywinauto)

```python
import time
import win32gui
import win32api
from pywinauto import Desktop
from pywinauto.controls.uiawrapper import UIAWrapper

class ElementInspector:
    def __init__(self):
        self.running = False
        self.last_element = None
    
    def start(self):
        self.running = True
        print("Inspector iniciado. Mueve el mouse sobre elementos...")
        
        while self.running:
            # Obtener posición del mouse
            x, y = win32api.GetCursorPos()
            
            try:
                # Obtener elemento en esa posición
                element = Desktop(backend='uia').from_point(x, y)
                
                if element and not self.is_same_element(element):
                    self.last_element = element
                    self.process_element(element)
            
            except Exception as e:
                pass
            
            time.sleep(0.2)  # 200ms
    
    def stop(self):
        self.running = False
        print("Inspector detenido.")
    
    def is_same_element(self, element):
        if not self.last_element:
            return False
        return (element.element_info.name == self.last_element.element_info.name and
                element.element_info.control_type == self.last_element.element_info.control_type)
    
    def process_element(self, element):
        info = element.element_info
        
        print(f"\n{'='*50}")
        print(f"Tipo: {info.control_type}")
        print(f"Nombre: {info.name}")
        print(f"AutomationId: {info.automation_id}")
        print(f"ClassName: {info.class_name}")
        print(f"Bounds: {info.rectangle}")
        print(f"Enabled: {info.enabled}")
        print(f"Visible: {info.visible}")
        
        # Obtener propiedades adicionales
        try:
            if hasattr(element, 'get_value'):
                print(f"Valor: {element.get_value()}")
        except:
            pass

# Uso
if __name__ == "__main__":
    inspector = ElementInspector()
    try:
        inspector.start()
    except KeyboardInterrupt:
        inspector.stop()
```

### 6. Ejemplo con AutoHotkey v2

```autohotkey
#Requires AutoHotkey v2.0

; Inicializar UI Automation
UIA := UIA_Interface()

; Timer que se ejecuta cada 200ms
SetTimer(CheckElement, 200)

CheckElement() {
    ; Obtener posición del mouse
    MouseGetPos(&x, &y)
    
    ; Obtener elemento en esa posición
    try {
        element := UIA.ElementFromPoint(x, y)
        
        if (element) {
            ; Obtener información
            name := element.CurrentName
            controlType := element.CurrentControlType
            automationId := element.CurrentAutomationId
            
            ; Obtener tipo legible
            typeName := GetControlTypeName(controlType)
            
            ; Mostrar en tooltip
            ToolTip(typeName . ": " . name)
            
            ; Dibujar borde (simplificado)
            rect := element.CurrentBoundingRectangle
            ; Aquí iría código para dibujar borde
        }
    }
}

GetControlTypeName(typeId) {
    types := Map(
        50000, "Botón",
        50004, "Cuadro de texto",
        50032, "Ventana",
        50003, "Lista desplegable",
        50002, "Casilla de verificación"
    )
    return types.Has(typeId) ? types[typeId] : "Control"
}

; Presiona Esc para salir
Esc::ExitApp
```

## Conceptos Clave para Tu Implementación

### 1. **Timer/Loop de Detección**
- Ejecutar cada 200-500ms
- No más rápido para no consumir recursos

### 2. **Obtener Elemento en Punto**
- Windows: `AutomationElement.FromPoint(x, y)`
- Retorna elemento UI Automation

### 3. **Comparar Elementos**
- Comparar AutomationId + Name + ControlType
- Evitar procesar el mismo elemento múltiples veces

### 4. **Propiedades Importantes**
- `ControlType` - Tipo de control
- `Name` - Nombre visible
- `AutomationId` - ID único
- `BoundingRectangle` - Coordenadas
- `IsEnabled`, `IsVisible` - Estado

### 5. **Resaltado Visual**
- Crear ventanas transparentes sin borde
- Usar 4 ventanas rectangulares para el borde
- Establecer `TopMost = true` para que se vea encima

### 6. **Performance**
- Cachear información del elemento
- No actualizar si es el mismo elemento
- Liberar recursos correctamente

## Dependencias Necesarias

### C# / .NET
```xml
<!-- Incluir en .csproj -->
<ItemGroup>
  <Reference Include="UIAutomationClient" />
  <Reference Include="UIAutomationTypes" />
</ItemGroup>
```

### Python
```bash
pip install pywinauto
pip install comtypes
```

### AutoHotkey
```
; Descargar biblioteca UIA v2
; https://github.com/Descolada/UIA-v2
```

## Referencias

- **Microsoft UI Automation**: https://docs.microsoft.com/en-us/windows/win32/winauto/entry-uiauto-win32
- **Axe.Windows (usado por Accessibility Insights)**: https://github.com/microsoft/axe-windows
- **pywinauto**: https://pywinauto.readthedocs.io/
