# Native FFI Exports for Rust/Tauri

This directory contains the native exports for consuming the Accessibility Insights API from Rust, Tauri, or other native languages.

## Building for NativeAOT

```bash
dotnet publish -c Release -r win-x64 /p:PublishAot=true
```

This will produce a native DLL that can be consumed via FFI.

## Rust FFI Example

```rust
use std::ffi::{CStr, CString};
use std::os::raw::{c_char, c_int};

#[repr(C)]
type ScannerHandle = *mut std::ffi::c_void;

extern "C" {
    fn scanner_create() -> ScannerHandle;
    fn scanner_destroy(scanner: ScannerHandle);
    fn scanner_scan_process(scanner: ScannerHandle, process_id: c_int) -> *mut c_char;
    fn scanner_get_element_at_point(scanner: ScannerHandle, x: c_int, y: c_int) -> *mut c_char;
    fn scanner_get_tree(scanner: ScannerHandle, process_id: c_int, max_depth: c_int) -> *mut c_char;
    fn scanner_start_monitoring(scanner: ScannerHandle, process_id: c_int) -> c_int;
    fn scanner_stop_monitoring(scanner: ScannerHandle);
    fn scanner_is_monitoring(scanner: ScannerHandle) -> c_int;
    fn scanner_set_scope(scanner: ScannerHandle, scope: c_int);
    fn scanner_set_test_chromium(scanner: ScannerHandle, enable: c_int);
    fn scanner_set_mouse_delay(scanner: ScannerHandle, delay_ms: c_int);
    fn scanner_set_callback(scanner: ScannerHandle, callback: extern "C" fn(c_int, *const c_char));
    fn free_string(ptr: *mut c_char);
    fn get_version() -> *mut c_char;
}

// Helper to convert C string to Rust String
unsafe fn c_str_to_string(ptr: *mut c_char) -> Option<String> {
    if ptr.is_null() {
        return None;
    }
    let c_str = CStr::from_ptr(ptr);
    let result = c_str.to_str().ok().map(|s| s.to_string());
    free_string(ptr);
    result
}

// Example usage
fn main() {
    unsafe {
        // Create scanner
        let scanner = scanner_create();
        
        // Configure
        scanner_set_scope(scanner, 0); // Element scope
        scanner_set_test_chromium(scanner, 1); // Enable Chromium testing
        
        // Scan a process
        let json_ptr = scanner_scan_process(scanner, 1234);
        if let Some(json) = c_str_to_string(json_ptr) {
            println!("Scan results: {}", json);
        }
        
        // Get element at point
        let elem_ptr = scanner_get_element_at_point(scanner, 100, 200);
        if let Some(json) = c_str_to_string(elem_ptr) {
            println!("Element: {}", json);
        }
        
        // Start monitoring
        if scanner_start_monitoring(scanner, 1234) == 1 {
            println!("Monitoring started");
        }
        
        // Clean up
        scanner_stop_monitoring(scanner);
        scanner_destroy(scanner);
    }
}
```

## Tauri Integration Example

```rust
// src-tauri/src/main.rs

#[tauri::command]
async fn scan_process(process_id: i32) -> Result<String, String> {
    unsafe {
        let scanner = scanner_create();
        if scanner.is_null() {
            return Err("Failed to create scanner".to_string());
        }
        
        let json_ptr = scanner_scan_process(scanner, process_id);
        let result = c_str_to_string(json_ptr)
            .ok_or_else(|| "Failed to scan process".to_string());
        
        scanner_destroy(scanner);
        result
    }
}

#[tauri::command]
async fn get_element_at_point(x: i32, y: i32) -> Result<String, String> {
    unsafe {
        let scanner = scanner_create();
        if scanner.is_null() {
            return Err("Failed to create scanner".to_string());
        }
        
        let json_ptr = scanner_get_element_at_point(scanner, x, y);
        let result = c_str_to_string(json_ptr)
            .ok_or_else(|| "Failed to get element".to_string());
        
        scanner_destroy(scanner);
        result
    }
}

fn main() {
    tauri::Builder::default()
        .invoke_handler(tauri::generate_handler![
            scan_process,
            get_element_at_point
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
```

## TypeScript/JavaScript Usage (via Tauri)

```typescript
// src/accessibility.ts
import { invoke } from '@tauri-apps/api/tauri';

export interface ScanResult {
  processId: number;
  processName: string;
  uiFramework: string;
  totalElements: number;
  errorCount: number;
  warningCount: number;
  errors: AccessibilityError[];
}

export interface ElementInfo {
  runtimeId: number[];
  name: string;
  controlType: string;
  boundingRectangle: {
    x: number;
    y: number;
    width: number;
    height: number;
  };
}

export async function scanProcess(processId: number): Promise<ScanResult> {
  const json = await invoke<string>('scan_process', { processId });
  return JSON.parse(json);
}

export async function getElementAtPoint(x: number, y: number): Promise<ElementInfo | null> {
  const json = await invoke<string>('get_element_at_point', { x, y });
  return json === 'null' ? null : JSON.parse(json);
}

// Usage in React component
function AccessibilityScanner() {
  const [results, setResults] = useState<ScanResult | null>(null);
  
  const handleScan = async () => {
    const result = await scanProcess(12345);
    setResults(result);
  };
  
  return (
    <div>
      <button onClick={handleScan}>Scan Process</button>
      {results && (
        <div>
          <h3>Errors: {results.errorCount}</h3>
          {results.errors.map((error, i) => (
            <div key={i}>{error.message}</div>
          ))}
        </div>
      )}
    </div>
  );
}
```

## Event Callbacks

```rust
extern "C" fn event_callback(event_type: c_int, json_data: *const c_char) {
    unsafe {
        if json_data.is_null() {
            return;
        }
        
        let json = CStr::from_ptr(json_data).to_str().unwrap();
        
        match event_type {
            0 => println!("Element Changed: {}", json),
            1 => println!("Focus Changed: {}", json),
            2 => println!("Scan Completed: {}", json),
            3 => println!("Error: {}", json),
            _ => {}
        }
    }
}

// Set callback
unsafe {
    scanner_set_callback(scanner, event_callback);
}
```

## Memory Management

**IMPORTANT**: All string pointers returned by the API must be freed using `free_string()`:

```rust
let json_ptr = scanner_scan_process(scanner, 1234);
// ... use the string ...
free_string(json_ptr); // Always free!
```

The helper function `c_str_to_string()` shown above handles this automatically.
