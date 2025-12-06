# Accessibility Insights API

A headless, API-first accessibility scanning library for Windows applications. This library provides programmatic access to Microsoft's Accessibility Insights scanning engine without any UI dependencies.

## Features

- ✅ **No GUI Dependencies** - Pure API, no WPF/XAML required
- ✅ **Async/Await Support** - Modern async C# API
- ✅ **NativeAOT Compatible** - Compile to native code for FFI consumption
- ✅ **Event-Driven** - Real-time notifications for UI changes and focus
- ✅ **Cross-Language** - Consume from Rust, Tauri, Node.js, Python, etc.
- ✅ **JSON Serialization** - All data structures are JSON-serializable
- ✅ **Process Scanning** - Scan entire applications for accessibility issues
- ✅ **Element Inspection** - Get detailed info about specific UI elements
- ✅ **Live Monitoring** - Monitor UI changes in real-time

## Quick Start (.NET)

### Installation

```bash
# Add reference to the project
dotnet add reference AccessibilityInsights.Api.csproj
```

### Basic Usage

```csharp
using AccessibilityInsights.Api;
using AccessibilityInsights.Api.Models;

// Create scanner instance
using var scanner = new AccessibilityScanner();

// Configure
scanner.Scope = SelectionScope.Application;
scanner.ShouldTestAllChromiumContent = true;

// Subscribe to events
scanner.ScanCompleted += (s, e) => 
{
    Console.WriteLine($"Scan completed: {e.Result.ErrorCount} errors found");
};

scanner.ErrorOccurred += (s, e) => 
{
    Console.WriteLine($"Error: {e.Message}");
};

// Scan a process
int processId = 12345; // Your target process
ScanResult result = await scanner.ScanProcessAsync(processId);

Console.WriteLine($"Process: {result.ProcessName}");
Console.WriteLine($"Framework: {result.UIFramework}");
Console.WriteLine($"Total Elements: {result.TotalElements}");
Console.WriteLine($"Errors: {result.ErrorCount}");
Console.WriteLine($"Warnings: {result.WarningCount}");

// Print all errors
foreach (var error in result.Errors)
{
    Console.WriteLine($"  [{error.Severity}] {error.RuleId}: {error.Message}");
    Console.WriteLine($"    Element: {error.Element?.Name}");
    Console.WriteLine($"    How to fix: {error.HowToFix}");
}
```

### Get Element at Point

```csharp
using var scanner = new AccessibilityScanner();

// Get element at screen coordinates (100, 200)
ElementInfo? element = await scanner.GetElementAtPointAsync(100, 200);

if (element != null)
{
    Console.WriteLine($"Name: {element.Name}");
    Console.WriteLine($"Type: {element.ControlType}");
    Console.WriteLine($"Automation ID: {element.AutomationId}");
    Console.WriteLine($"Framework: {element.Framework}");
    Console.WriteLine($"Focusable: {element.IsKeyboardFocusable}");
    Console.WriteLine($"Bounds: ({element.BoundingRectangle.X}, {element.BoundingRectangle.Y}) " +
                     $"{element.BoundingRectangle.Width}x{element.BoundingRectangle.Height}");
}
```

### Get Element Tree

```csharp
using var scanner = new AccessibilityScanner();

// Get complete UI tree for a process
ElementTree tree = await scanner.GetElementTreeAsync(processId, maxDepth: 10);

Console.WriteLine($"Total elements: {tree.TotalElements}");
Console.WriteLine($"Max depth: {tree.MaxDepth}");

// Traverse the tree
void PrintTree(ElementInfo? element, int indent = 0)
{
    if (element == null) return;
    
    var prefix = new string(' ', indent * 2);
    Console.WriteLine($"{prefix}{element.ControlType}: {element.Name}");
    
    if (element.Children != null)
    {
        foreach (var child in element.Children)
        {
            PrintTree(child, indent + 1);
        }
    }
}

PrintTree(tree.Root);
```

### Live Monitoring

```csharp
using var scanner = new AccessibilityScanner();

// Subscribe to live events
scanner.ElementChanged += (s, e) => 
{
    Console.WriteLine($"Element {e.ChangeType}: {e.Element.Name}");
};

scanner.FocusChanged += (s, e) => 
{
    Console.WriteLine($"Focus changed to: {e.Element.Name}");
};

// Start monitoring
scanner.StartLiveMonitoring(processId);
Console.WriteLine("Monitoring started. Press Enter to stop...");
Console.ReadLine();

// Stop monitoring
scanner.StopLiveMonitoring();
```

## Quick Start (Rust/Tauri)

See [Interop/README.md](Interop/README.md) for complete Rust FFI examples and Tauri integration.

### Basic Rust Example

```rust
use std::ffi::{CStr, CString};
use std::os::raw::{c_char, c_int};

// Load the library
#[link(name = "AccessibilityInsights.Api")]
extern "C" {
    fn scanner_create() -> *mut std::ffi::c_void;
    fn scanner_scan_process(scanner: *mut std::ffi::c_void, process_id: c_int) -> *mut c_char;
    fn scanner_destroy(scanner: *mut std::ffi::c_void);
    fn free_string(ptr: *mut c_char);
}

fn main() {
    unsafe {
        let scanner = scanner_create();
        let json_ptr = scanner_scan_process(scanner, 12345);
        
        if !json_ptr.is_null() {
            let json = CStr::from_ptr(json_ptr).to_str().unwrap();
            println!("Scan results: {}", json);
            free_string(json_ptr);
        }
        
        scanner_destroy(scanner);
    }
}
```

## Building

### Regular .NET Build

```bash
cd src/AccessibilityInsights.Api
dotnet build
```

### NativeAOT Build (for FFI)

```bash
cd src/AccessibilityInsights.Api
dotnet publish -c Release -r win-x64 /p:PublishAot=true
```

The output will be in `bin/Release/net8.0-windows/win-x64/publish/`:
- `AccessibilityInsights.Api.dll` - Native DLL for FFI
- `AccessibilityInsights.Api.lib` - Import library

## API Reference

### IAccessibilityScanner Interface

#### Methods

- `Task<ScanResult> ScanProcessAsync(int processId, CancellationToken cancellationToken = default)`
  - Scans a complete process for accessibility issues

- `Task<ElementInfo?> GetElementAtPointAsync(int x, int y, CancellationToken cancellationToken = default)`
  - Gets the UI element at specific screen coordinates

- `Task<ElementTree> GetElementTreeAsync(int processId, int maxDepth = 10, CancellationToken cancellationToken = default)`
  - Gets the complete UI Automation element tree

- `Task<ElementScanResult> ScanElementAsync(int[] runtimeId, CancellationToken cancellationToken = default)`
  - Scans a specific element by its runtime ID

- `void StartLiveMonitoring(int processId)`
  - Starts real-time monitoring of UI changes

- `void StopLiveMonitoring()`
  - Stops live monitoring

#### Properties

- `bool IsMonitoring` - Gets whether monitoring is active
- `SelectionScope Scope` - Gets/sets the scanning scope (Element or Application)
- `bool ShouldTestAllChromiumContent` - Gets/sets whether to test Chromium-based apps
- `int MouseSelectionDelayMilliseconds` - Gets/sets mouse selection delay

#### Events

- `event EventHandler<ElementChangedEventArgs> ElementChanged`
- `event EventHandler<FocusChangedEventArgs> FocusChanged`
- `event EventHandler<ScanCompletedEventArgs> ScanCompleted`
- `event EventHandler<ErrorEventArgs> ErrorOccurred`

### Data Models

All models in `AccessibilityInsights.Api.Models` namespace:

- `ScanResult` - Complete scan results
- `ElementInfo` - UI element information
- `ElementTree` - UI Automation tree structure
- `AccessibilityError` - Accessibility violation details
- `ElementScanResult` - Scan results for a specific element
- `SelectionScope` - Enum for scope selection

## Architecture

```
┌─────────────────────────────────────────────┐
│     Your Application (C#, Rust, Tauri)     │
└─────────────────┬───────────────────────────┘
                  │
                  ▼
┌─────────────────────────────────────────────┐
│    AccessibilityInsights.Api (This lib)    │
│  ┌────────────────────────────────────┐    │
│  │   AccessibilityScanner            │    │
│  │   - Async API                     │    │
│  │   - Event handling                │    │
│  │   - Configuration                 │    │
│  └────────────────────────────────────┘    │
│  ┌────────────────────────────────────┐    │
│  │   NativeExports (FFI Layer)       │    │
│  │   - C exports                     │    │
│  │   - Memory management             │    │
│  └────────────────────────────────────┘    │
└─────────────────┬───────────────────────────┘
                  │
                  ▼
┌─────────────────────────────────────────────┐
│      Axe.Windows (NuGet Package)           │
│  - Core scanning engine                    │
│  - UI Automation interaction               │
│  - Accessibility rules                     │
└─────────────────┬───────────────────────────┘
                  │
                  ▼
┌─────────────────────────────────────────────┐
│   Windows UI Automation API (UIA)          │
│   - Native Windows accessibility layer     │
└─────────────────────────────────────────────┘
```

## License

Licensed under the MIT License. See LICENSE file in the project root.

## Contributing

Contributions are welcome! This library is designed to be a clean, headless API wrapper around Microsoft's Axe.Windows scanning engine.

## Credits

Built on top of [Axe.Windows](https://github.com/microsoft/axe-windows) by Microsoft.
