using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Text.Json;
using System.Text.Json.Serialization;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;

AnsiConsole.Write(
    new FigletText("Element Explorer")
        .Centered()
        .Color(Color.Cyan1));

AnsiConsole.MarkupLine("[cyan]═══════════════════════════════════════════════════════[/]");
AnsiConsole.MarkupLine("[yellow]Herramienta de exploración de elementos UI Automation[/]");
AnsiConsole.MarkupLine("[cyan]═══════════════════════════════════════════════════════[/]");
AnsiConsole.WriteLine();

try
{
    // Paso 1: Listar todas las ventanas abiertas
    var windows = GetAllWindows();

    if (windows.Count == 0)
    {
        AnsiConsole.MarkupLine("[red]No se encontraron ventanas abiertas.[/]");
        return;
    }

    AnsiConsole.MarkupLine("[green]Ventanas disponibles:[/]");
    AnsiConsole.WriteLine();

    var table = new Table();
    table.Border(TableBorder.Rounded);
    table.AddColumn("[cyan]#[/]");
    table.AddColumn("[cyan]Proceso[/]");
    table.AddColumn("[cyan]PID[/]");
    table.AddColumn("[cyan]Título[/]");

    for (int i = 0; i < windows.Count; i++)
    {
        var window = windows[i];
        table.AddRow(
            $"[yellow]{i + 1}[/]",
            $"[white]{window.ProcessName.EscapeMarkup()}[/]",
            $"[gray]{window.ProcessId}[/]",
            $"[white]{window.Title.Truncate(50).EscapeMarkup()}[/]"
        );
    }

    AnsiConsole.Write(table);
    AnsiConsole.WriteLine();

    // Paso 2: Seleccionar ventana
    var selection = AnsiConsole.Prompt(
        new TextPrompt<int>("[green]Selecciona el número de ventana a explorar:[/]")
            .ValidationErrorMessage("[red]Por favor ingresa un número válido[/]")
            .Validate(num =>
            {
                if (num < 1 || num > windows.Count)
                    return ValidationResult.Error($"[red]Ingresa un número entre 1 y {windows.Count}[/]");
                return ValidationResult.Success();
            }));

    var selectedWindow = windows[selection - 1];

    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine($"[green]✓[/] Ventana seleccionada: [cyan]{selectedWindow.Title.EscapeMarkup()}[/]");
    AnsiConsole.WriteLine();

    // Paso 3: Explorar todos los elementos
    ElementData? rootElement = null;
    var elements = new List<ElementData>();

    AnsiConsole.Status()
        .Start("[yellow]Explorando elementos...[/]", ctx =>
        {
            rootElement = ExploreElementTree(selectedWindow.RootElement, depth: 0);
            FlattenTree(rootElement, elements);
            ctx.Status($"[green]✓ Encontrados {elements.Count} elementos[/]");
        });

    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine($"[green]Total de elementos encontrados:[/] [cyan]{elements.Count}[/]");
    AnsiConsole.WriteLine();

    // Paso 4: Mostrar resumen por tipo
    var summary = elements
        .GroupBy(e => e.ControlType)
        .OrderByDescending(g => g.Count())
        .ToList();

    var summaryTable = new Table();
    summaryTable.Border(TableBorder.Rounded);
    summaryTable.AddColumn("[cyan]Tipo de Control[/]");
    summaryTable.AddColumn("[cyan]Cantidad[/]");

    foreach (var group in summary)
    {
        summaryTable.AddRow(
            $"[white]{group.Key.EscapeMarkup()}[/]",
            $"[yellow]{group.Count()}[/]"
        );
    }

    AnsiConsole.Write(summaryTable);
    AnsiConsole.WriteLine();

    // Paso 5: Mostrar todos los elementos
    if (AnsiConsole.Confirm("[green]¿Deseas ver el detalle de todos los elementos?[/]"))
    {
        DisplayAllElements(elements);
    }

    // Paso 6: Exportar a JSON
    if (AnsiConsole.Confirm("[green]¿Deseas exportar los resultados a JSON?[/]"))
    {
        AnsiConsole.WriteLine();
        var exportChoice = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[yellow]¿Qué formato de JSON deseas exportar?[/]")
                .AddChoices(new[] {
                    "Optimizado (Recomendado para AutoHotkey)",
                    "Completo (Estructura jerárquica original)",
                    "Ambos formatos"
                }));

        switch (exportChoice)
        {
            case "Optimizado (Recomendado para AutoHotkey)":
                ExportToJsonOptimized(rootElement, elements, selectedWindow);
                break;
            case "Completo (Estructura jerárquica original)":
                ExportToJson(rootElement, selectedWindow, elements.Count);
                break;
            case "Ambos formatos":
                ExportToJsonOptimized(rootElement, elements, selectedWindow);
                ExportToJson(rootElement, selectedWindow, elements.Count);
                break;
        }
    }

    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine("[green]✓ Exploración completada[/]");
}
catch (Exception ex)
{
    AnsiConsole.WriteException(ex);
}

// ============================================================================
// FUNCIONES
// ============================================================================

List<WindowInfo> GetAllWindows()
{
    var windows = new List<WindowInfo>();
    var rootElement = AutomationElement.RootElement;

    var condition = new PropertyCondition(
        AutomationElement.ControlTypeProperty,
        ControlType.Window);

    var windowElements = rootElement.FindAll(TreeScope.Children, condition);

    foreach (AutomationElement window in windowElements)
    {
        try
        {
            var title = window.Current.Name;
            var processId = window.Current.ProcessId;

            // Filtrar ventanas sin título o invisibles
            if (string.IsNullOrWhiteSpace(title))
                continue;

            // Filtrar ventanas del sistema que no son útiles
            if (title == "Program Manager" || title == "MSCTFIME UI")
                continue;

            var process = Process.GetProcessById(processId);

            windows.Add(new WindowInfo
            {
                Title = title,
                ProcessId = processId,
                ProcessName = process.ProcessName,
                RootElement = window
            });
        }
        catch (Exception)
        {
            // Ignorar ventanas que ya no existen
            continue;
        }
    }

    return windows.OrderBy(w => w.ProcessName).ToList();
}

string CleanClassName(string className)
{
    if (string.IsNullOrEmpty(className))
        return "";

    // Detectar si es una clase CSS (contiene espacios, saltos de línea, o palabras típicas de CSS)
    var cssKeywords = new[] { "px-", "py-", "bg-", "text-", "hover:", "rounded", "flex", "grid", "transition" };
    var isCssClass = className.Contains('\n') || 
                     className.Contains("  ") || 
                     cssKeywords.Any(keyword => className.Contains(keyword));

    if (isCssClass)
    {
        // Es una clase CSS, extraer solo el primer token o reducir significativamente
        var firstLine = className.Split('\n')[0].Trim();
        var firstToken = firstLine.Split(' ')[0].Trim();
        return string.IsNullOrEmpty(firstToken) ? "[CSS]" : $"[CSS:{firstToken.Truncate(20)}]";
    }

    // No es CSS, retornar como está
    return className;
}

ElementData? ExploreElementTree(AutomationElement element, int depth, string parentPath = "")
{
    try
    {
        var name = element.Current.Name ?? "";
        var className = element.Current.ClassName ?? "";
        var controlType = element.Current.ControlType.ProgrammaticName.Replace("ControlType.", "");

        // Limpiar className si contiene clases CSS (Tauri/Electron apps)
        var cleanClassName = CleanClassName(className);

        // Construir path: usar name si existe, sino className limpia, sino controlType
        var pathSegment = !string.IsNullOrEmpty(name) ? name.Truncate(50) :
                         !string.IsNullOrEmpty(cleanClassName) ? cleanClassName.Truncate(30) :
                         controlType;

        var currentPath = string.IsNullOrEmpty(parentPath)
            ? pathSegment
            : $"{parentPath} > {pathSegment}";

        var data = new ElementData
        {
            Depth = depth,
            Path = currentPath,
            Name = !string.IsNullOrEmpty(name) ? name : "(Sin nombre)",
            AutomationId = element.Current.AutomationId ?? "",
            ClassName = !string.IsNullOrEmpty(cleanClassName) ? cleanClassName : "",
            ControlType = controlType,
            LocalizedControlType = element.Current.LocalizedControlType ?? "",
            IsEnabled = element.Current.IsEnabled,
            IsOffscreen = element.Current.IsOffscreen,
            IsKeyboardFocusable = element.Current.IsKeyboardFocusable,
            HasKeyboardFocus = element.Current.HasKeyboardFocus,
            ProcessId = element.Current.ProcessId,
            FrameworkId = element.Current.FrameworkId ?? "Unknown"
        };

        var rect = element.Current.BoundingRectangle;
        if (!rect.IsEmpty)
        {
            data.X = (int)rect.Left;
            data.Y = (int)rect.Top;
            data.Width = (int)rect.Width;
            data.Height = (int)rect.Height;
        }

        // Obtener patrones soportados
        var patterns = element.GetSupportedPatterns();
        data.Patterns = patterns
            .Select(p => p.ProgrammaticName.Replace("PatternIdentifiers.", "").Replace("Pattern", ""))
            .ToList();

        // Explorar hijos recursivamente
        var walker = TreeWalker.ControlViewWalker;
        var child = walker.GetFirstChild(element);
        var children = new List<ElementData>();

        while (child != null)
        {
            var childData = ExploreElementTree(child, depth + 1, currentPath);
            if (childData != null)
            {
                children.Add(childData);
            }
            child = walker.GetNextSibling(child);
        }

        if (children.Count > 0)
        {
            data.Children = children;
        }

        return data;
    }
    catch (ElementNotAvailableException)
    {
        // Elemento ya no disponible
        return null;
    }
    catch (Exception)
    {
        // Ignorar otros errores
        return null;
    }
}

void FlattenTree(ElementData? node, List<ElementData> flatList)
{
    if (node == null) return;

    flatList.Add(node);

    if (node.Children != null)
    {
        foreach (var child in node.Children)
        {
            FlattenTree(child, flatList);
        }
    }
}

void FlattenTreeWithParents(ElementData? node, List<(ElementData element, int? parentIndex)> flatList, int? parentIndex = null)
{
    if (node == null) return;

    // Índice del nodo actual
    int currentIndex = flatList.Count;

    // Agregar el nodo actual con su índice de padre
    flatList.Add((node, parentIndex));

    // Procesar hijos recursivamente, pasando el índice actual como padre
    if (node.Children != null)
    {
        foreach (var child in node.Children)
        {
            FlattenTreeWithParents(child, flatList, currentIndex);
        }
    }
}

void DisplayAllElements(List<ElementData> elements)
{
    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine("[cyan]═══════════════════════════════════════════════════════[/]");
    AnsiConsole.MarkupLine("[yellow]DETALLE DE TODOS LOS ELEMENTOS[/]");
    AnsiConsole.MarkupLine("[cyan]═══════════════════════════════════════════════════════[/]");
    AnsiConsole.WriteLine();

    var elementsTable = new Table();
    elementsTable.Border(TableBorder.Rounded);
    elementsTable.AddColumn("[cyan]#[/]");
    elementsTable.AddColumn("[cyan]Tipo[/]");
    elementsTable.AddColumn("[cyan]Nombre[/]");
    elementsTable.AddColumn("[cyan]AutomationId[/]");
    elementsTable.AddColumn("[cyan]Posición[/]");
    elementsTable.AddColumn("[cyan]Tamaño[/]");
    elementsTable.AddColumn("[cyan]Estado[/]");

    for (int i = 0; i < elements.Count; i++)
    {
        var elem = elements[i];
        var indent = new string(' ', elem.Depth * 2);

        var estado = new List<string>();
        if (elem.IsEnabled) estado.Add("✓");
        else estado.Add("✗");
        if (elem.IsKeyboardFocusable) estado.Add("⌨");
        if (elem.IsOffscreen) estado.Add("📴");

        elementsTable.AddRow(
            $"[gray]{i + 1}[/]",
            $"[yellow]{elem.ControlType.EscapeMarkup()}[/]",
            $"[white]{indent}{elem.Name.Truncate(30).EscapeMarkup()}[/]",
            $"[gray]{elem.AutomationId.Truncate(20).EscapeMarkup()}[/]",
            $"[cyan]{elem.X},{elem.Y}[/]",
            $"[cyan]{elem.Width}x{elem.Height}[/]",
            $"[white]{string.Join(" ", estado)}[/]"
        );
    }

    AnsiConsole.Write(elementsTable);
}

void ExportToJson(ElementData? rootElement, WindowInfo window, int totalElements)
{
    var fileName = $"elements_{window.ProcessName}_{DateTime.Now:yyyyMMdd_HHmmss}.json";

    var data = new
    {
        Window = new
        {
            window.Title,
            window.ProcessName,
            window.ProcessId,
            ExportDate = DateTime.Now,
            TotalElements = totalElements
        },
        RootElement = rootElement
    };

    var options = new JsonSerializerOptions
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    var json = JsonSerializer.Serialize(data, options);
    File.WriteAllText(fileName, json);

    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine($"[green]✓ Exportado a:[/] [cyan]{fileName}[/]");
    AnsiConsole.MarkupLine($"[gray]Tamaño:[/] [white]{new FileInfo(fileName).Length / 1024} KB[/]");
}

string CalculatePositionDescription(ElementData element, List<ElementData> allElements, int windowWidth, int windowHeight)
{
    // Detectar elementos inválidos (fuera de pantalla, dimensiones 0, coordenadas imposibles)
    if (element.IsOffscreen || 
        (element.Width == 0 && element.Height == 0) ||
        (element.X == 0 && element.Y == 0 && element.Width == 0) ||
        element.X < -1000 || element.Y < -1000 ||
        element.X > 10000 || element.Y > 10000)
    {
        return "Fuera de pantalla o elemento oculto";
    }

    var centerX = element.X + (element.Width / 2);
    var centerY = element.Y + (element.Height / 2);

    // Determinar región en cuadrícula 3x3
    string vertical, horizontal;

    // Vertical (dividir en 3 partes)
    if (centerY < windowHeight / 3)
        vertical = "Superior";
    else if (centerY < (windowHeight * 2) / 3)
        vertical = "Centro";
    else
        vertical = "Inferior";

    // Horizontal (dividir en 3 partes)
    if (centerX < windowWidth / 3)
        horizontal = "izquierda";
    else if (centerX < (windowWidth * 2) / 3)
        horizontal = "centro";
    else
        horizontal = "derecha";

    var basePosition = vertical == "Centro" && horizontal == "centro"
        ? "Centro de la pantalla"
        : $"{vertical} {horizontal}";

    // Buscar elementos cercanos (radio de 100 píxeles) con nombre válido
    var nearbyElements = allElements
        .Where(e => e != element &&
                    !string.IsNullOrEmpty(e.Name) &&
                    e.Name != "(Sin nombre)" &&
                    !e.IsOffscreen &&
                    e.Width > 0 && e.Height > 0 &&
                    Math.Abs((e.X + e.Width / 2) - centerX) < 100 &&
                    Math.Abs((e.Y + e.Height / 2) - centerY) < 100)
        .OrderBy(e => Math.Sqrt(Math.Pow((e.X + e.Width / 2) - centerX, 2) +
                               Math.Pow((e.Y + e.Height / 2) - centerY, 2)))
        .Take(1)
        .ToList();

    if (nearbyElements.Any())
    {
        var nearby = nearbyElements.First();
        var nearbyCenterX = nearby.X + (nearby.Width / 2);
        var nearbyCenterY = nearby.Y + (nearby.Height / 2);

        string relation = "";

        // Determinar relación espacial
        if (centerY < nearbyCenterY - 20)
            relation = "arriba de";
        else if (centerY > nearbyCenterY + 20)
            relation = "debajo de";
        else if (centerX < nearbyCenterX - 20)
            relation = "a la izquierda de";
        else if (centerX > nearbyCenterX + 20)
            relation = "a la derecha de";
        else
            relation = "junto a";

        return $"{basePosition} - {relation} '{nearby.Name.Truncate(20)}'";
    }

    return basePosition;
}

void ExportToJsonOptimized(ElementData? rootElement, List<ElementData> elements, WindowInfo window)
{
    var fileName = $"elements_{window.ProcessName}_{DateTime.Now:yyyyMMdd_HHmmss}_optimized.json";

    // Obtener dimensiones de la ventana (primer elemento = Window)
    var windowElement = elements.FirstOrDefault();
    int windowWidth = windowElement?.Width ?? 1920;
    int windowHeight = windowElement?.Height ?? 1080;

    // Aplanar árbol con información de padres
    var elementsWithParents = new List<(ElementData element, int? parentIndex)>();
    FlattenTreeWithParents(rootElement, elementsWithParents, null);

    // Crear mapeo de índice original a índice filtrado
    var originalToFilteredIndex = new Dictionary<int, int>();
    var filteredList = new List<(ElementData element, int? parentIndex, int originalIndex)>();

    for (int i = 0; i < elementsWithParents.Count; i++)
    {
        var (elem, parentIdx) = elementsWithParents[i];

        // Filtrar: SOLO incluir los que tienen nombre válido
        if (!string.IsNullOrEmpty(elem.Name) && elem.Name != "(Sin nombre)")
        {
            int newIndex = filteredList.Count;
            originalToFilteredIndex[i] = newIndex;
            filteredList.Add((elem, parentIdx, i));
        }
    }

    // Crear diccionario de elementos optimizados con índices como claves
    var optimizedElements = new Dictionary<string, OptimizedElementData>();

    for (int i = 0; i < filteredList.Count; i++)
    {
        var (elem, originalParentIdx, originalIdx) = filteredList[i];

        // Calcular el índice del padre en la lista filtrada
        int? fatherIndex = null;
        if (originalParentIdx.HasValue && originalToFilteredIndex.ContainsKey(originalParentIdx.Value))
        {
            fatherIndex = originalToFilteredIndex[originalParentIdx.Value];
        }

        optimizedElements[i.ToString()] = new OptimizedElementData
        {
            Father = fatherIndex,
            Path = elem.Path,
            PositionDescription = CalculatePositionDescription(elem, elements, windowWidth, windowHeight),
            Name = elem.Name,
            AutomationId = string.IsNullOrEmpty(elem.AutomationId) ? null : elem.AutomationId,
            ClassName = string.IsNullOrEmpty(elem.ClassName) ? null : elem.ClassName,
            ControlType = elem.ControlType,
            X = elem.X,
            Y = elem.Y,
            Width = elem.Width,
            Height = elem.Height,
            IsEnabled = elem.IsEnabled,
            IsOffscreen = elem.IsOffscreen,
            Patterns = elem.Patterns
        };
    }

    var data = new
    {
        Window = new
        {
            window.Title,
            window.ProcessName,
            ExportDate = DateTime.Now,
            TotalElements = optimizedElements.Count,
            Format = "Optimized for AutoHotkey - Dictionary with numeric keys and father references"
        },
        Elements = optimizedElements
    };

    var options = new JsonSerializerOptions
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    var json = JsonSerializer.Serialize(data, options);
    File.WriteAllText(fileName, json);

    var fileSize = new FileInfo(fileName).Length;
    var totalOriginal = elementsWithParents.Count;
    var totalFiltered = optimizedElements.Count;
    var elementsRemoved = totalOriginal - totalFiltered;

    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine($"[green]✓ Exportado (OPTIMIZADO) a:[/] [cyan]{fileName}[/]");
    AnsiConsole.MarkupLine($"[gray]Elementos exportados:[/] [white]{totalFiltered}[/] de [gray]{totalOriginal}[/] [yellow]({elementsRemoved} sin nombre eliminados)[/]");
    AnsiConsole.MarkupLine($"[gray]Tamaño:[/] [white]{fileSize / 1024} KB[/]");
    AnsiConsole.MarkupLine($"[yellow]Características:[/]");
    AnsiConsole.MarkupLine($"  • [white]Solo elementos CON nombre (sin elementos basura)[/]");
    AnsiConsole.MarkupLine($"  • [white]Estructura 100% plana (sin children anidados)[/]");
    AnsiConsole.MarkupLine($"  • [white]Campo 'path' para búsqueda rápida con Ctrl+F[/]");
    AnsiConsole.MarkupLine($"  • [white]Descripción de posición (mapa de calor textual)[/]");
    AnsiConsole.MarkupLine($"  • [white]Campos vacíos omitidos automáticamente[/]");
    AnsiConsole.MarkupLine($"  • [white]Índice numérico para cada elemento[/]");
}

// ============================================================================
// CLASES DE DATOS
// ============================================================================

class WindowInfo
{
    public string Title { get; set; } = "";
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = "";
    public AutomationElement RootElement { get; set; } = null!;
}

class ElementData
{
    public int Depth { get; set; }
    public string Path { get; set; } = "";
    public string Name { get; set; } = "";
    public string AutomationId { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string ControlType { get; set; } = "";
    public string LocalizedControlType { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsOffscreen { get; set; }
    public bool IsKeyboardFocusable { get; set; }
    public bool HasKeyboardFocus { get; set; }
    public int ProcessId { get; set; }
    public string FrameworkId { get; set; } = "";
    public List<string> Patterns { get; set; } = new();

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ElementData>? Children { get; set; }
}

// Clase optimizada para AutoHotkey (solo propiedades útiles)
class OptimizedElementData
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Father { get; set; }

    public string Path { get; set; } = "";
    public string PositionDescription { get; set; } = "";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? AutomationId { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ClassName { get; set; }

    public string ControlType { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsOffscreen { get; set; }
    public List<string> Patterns { get; set; } = new();
}

// Extension para truncar strings
static class StringExtensions
{
    public static string Truncate(this string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return value.Length <= maxLength ? value : value.Substring(0, maxLength - 3) + "...";
    }

    public static string EscapeMarkup(this string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return value.Replace("[", "[[").Replace("]", "]]");
    }
}
