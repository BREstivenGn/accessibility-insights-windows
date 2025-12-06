# Accessibility Insights Console - Real-time Inspector

Console application for real-time accessibility inspection and monitoring, similar to the AgentWind Tauri implementation.

## Features

### 🔍 Interactive Mode (Main Feature)
Real-time inspection with live updates similar to AgentWind's accessibility inspector:
- **Live Inspector**: Hover over UI elements to see detailed information in real-time
- **Event Monitor**: Capture focus changes, structure modifications, and other accessibility events
- **Keyboard Controls**: Interactive commands for inspection and monitoring
- **Export Events**: Save captured events to JSON files

### 📊 Inspection Modes

1. **Interactive Mode** (`interactive`)
   - Live inspector with mouse hover detection
   - Real-time event monitoring
   - Keyboard-driven interface
   - Combined inspector + event monitor

2. **Inspector Mode** (`inspect`)
   - Dedicated live element inspection
   - Shows element properties as you hover
   - Timed or manual stop

3. **Monitor Mode** (`monitor`)
   - Focus change detection
   - Structure change events
   - Export events to JSON

4. **Scan Mode** (`scan`)
   - Full accessibility scan of a process
   - Detailed error reporting
   - JSON export support

## Installation

```bash
cd src/AccessibilityInsights.Console
dotnet build
```

## Usage

### Interactive Mode (Recommended)

```bash
# Start interactive mode with all features
dotnet run -- interactive

# Monitor specific process
dotnet run -- interactive --process 12345
```

**Keyboard Controls:**
- `I` - Toggle live inspector (hover over elements)
- `E` - Toggle event monitor
- `F` - Inspect currently focused element
- `C` - Clear console display
- `X` - Export events to JSON
- `H` - Show help
- `Q` or `ESC` - Quit

### Live Inspector

```bash
# Inspect elements for 30 seconds
dotnet run -- inspect

# Custom duration
dotnet run -- inspect --duration 60
```

### Event Monitoring

```bash
# Monitor events for 60 seconds
dotnet run -- monitor

# Monitor specific process
dotnet run -- monitor --process 12345 --duration 120

# Export events to file
dotnet run -- monitor --output events.json
```

### Process Scanning

```bash
# Scan a process for accessibility issues
dotnet run -- scan --process 12345

# Export results
dotnet run -- scan --process 12345 --output results.json
```

## Comparison with AgentWind

This console application replicates the functionality of AgentWind's accessibility inspector:

| Feature | AgentWind (Tauri/Rust) | This Console App (C#) |
|---------|------------------------|----------------------|
| Live element inspection | ✅ React + Rust backend | ✅ Console with Spectre.Console |
| Mouse hover detection | ✅ UI Automation | ✅ UI Automation |
| Event monitoring | ✅ Focus, Structure, Property | ✅ Focus, Element, Scan |
| Real-time display | ✅ React components | ✅ Colored console output |
| Event export | ✅ JSON download | ✅ JSON file export |
| Fallback mode | ✅ Win32 API fallback | ✅ Win32 API fallback |
| Multiple tabs | ✅ Inspector + Events | ✅ Interactive mode |

## Architecture

### Services

- **RealtimeInspectorService**: Monitors mouse position and inspects elements in real-time
  - Polls mouse position every 150ms
  - Uses UI Automation to get element at cursor
  - Falls back to Win32 APIs when UI Automation fails
  - Similar to AgentWind's `inspector.rs`

- **EventMonitorService**: Captures and displays accessibility events
  - Subscribes to Focus, ElementChanged, ScanCompleted events
  - Maintains event history (last 100 events)
  - Exports to JSON
  - Similar to AgentWind's `event_monitor.rs`

- **ElementConverter**: Converts between Axe.Windows and API models
  - Maps A11yElement to ElementInfo
  - Similar to AgentWind's `models.rs`

### Commands

- **InteractiveCommand**: Main interactive mode with keyboard controls
- **InspectorCommand**: Dedicated inspection mode
- **MonitorCommand**: Event monitoring mode
- **ScanCommand**: Full process scanning

## Dependencies

- **Spectre.Console**: Rich console UI with colors, tables, and progress bars
- **System.CommandLine**: Command-line parsing
- **AccessibilityInsights.Api**: Core accessibility scanning API
- **Axe.Windows**: UI Automation wrapper

## Examples

### Example 1: Interactive Mode

```bash
dotnet run -- interactive
```

Press `I` to start inspector, hover over UI elements to see details.
Press `E` to monitor events, press `X` to export.

### Example 2: Monitor Calculator App

```bash
# Find calculator process ID
tasklist | findstr "Calculator"

# Monitor calculator (e.g., PID 12345)
dotnet run -- monitor --process 12345 --duration 60 --output calc_events.json
```

### Example 3: Scan and Report

```bash
# Scan notepad
dotnet run -- scan --process 8765 --output notepad_scan.json
```

## Output Format

### Inspector Display
```
╭─────────────────────────────────────────────────────╮
│            🔍 Inspected Element                     │
├─────────────────────────────────────────────────────┤
│ Name              OK Button                         │
│ Control Type      Button                            │
│ Automation ID     btnOk                             │
│ Class Name        Button                            │
│ Framework         WPF                               │
│ Process ID        12345                             │
│ Bounds            (100, 200) 80×30                  │
│ Enabled           Yes                               │
│ Offscreen         No                                │
│ Focusable         Yes                               │
╰─────────────────────────────────────────────────────╯
```

### Event Display
```
📢 14:23:45.123 FocusChanged: OK Button (Button)
📢 14:23:46.456 ElementChanged (Modified): Text Box (Edit)
📢 14:23:47.789 ScanCompleted: Process 12345 (Scan)
```

## Performance

- Inspector polling: 150ms interval (6-7 FPS)
- Event monitoring: Real-time with UI Automation events
- Memory: Keeps last 100 events in memory
- Fallback: Win32 APIs when UI Automation unavailable

## Known Limitations

1. **Electron/Chromium Apps**: Limited UI Automation support
   - Fallback to Win32 window information
   - Similar to AgentWind's fallback behavior

2. **Elevated Processes**: Requires admin rights to inspect
   - Run console as administrator if needed

3. **Console Performance**: Not as smooth as GUI
   - Uses console clearing and redrawing
   - Consider reducing inspector frequency if needed

## Future Enhancements

- [ ] Web API mode (expose as REST API)
- [ ] gRPC server for language interop
- [ ] Real-time WebSocket streaming
- [ ] GUI overlay option
- [ ] Recording and playback
- [ ] Diff mode for before/after comparison

## Contributing

This project follows the same patterns as AccessibilityInsights.Api and integrates with the existing codebase.

## License

MIT License - See LICENSE file in project root
