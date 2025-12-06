// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using AccessibilityInsights.Api.Models;
using AccessibilityInsights.Api.Events;

namespace AccessibilityInsights.Api.Interop;

/// <summary>
/// Native exports for FFI consumption from Rust/Tauri
/// All strings are UTF-8 encoded and must be freed by caller using free_string
/// </summary>
public static class NativeExports
{
    private static readonly Dictionary<IntPtr, IAccessibilityScanner> _scanners = new();
    private static readonly Dictionary<IntPtr, NativeCallbackDelegate> _callbacks = new();
    private static IntPtr _nextHandle = new(1);
    private static readonly object _lock = new();

    #region Scanner Lifecycle

    /// <summary>
    /// Creates a new scanner instance
    /// </summary>
    /// <returns>Handle to the scanner (must be freed with scanner_destroy)</returns>
    [UnmanagedCallersOnly(EntryPoint = "scanner_create")]
    public static IntPtr CreateScanner()
    {
        try
        {
            var scanner = new AccessibilityScanner();
            
            lock (_lock)
            {
                var handle = _nextHandle;
                _nextHandle = new IntPtr(_nextHandle.ToInt64() + 1);
                _scanners[handle] = scanner;
                return handle;
            }
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    /// <summary>
    /// Destroys a scanner instance and frees resources
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    [UnmanagedCallersOnly(EntryPoint = "scanner_destroy")]
    public static void DestroyScanner(IntPtr scanner)
    {
        try
        {
            lock (_lock)
            {
                if (_scanners.TryGetValue(scanner, out var instance))
                {
                    instance.Dispose();
                    _scanners.Remove(scanner);
                }

                if (_callbacks.ContainsKey(scanner))
                {
                    _callbacks.Remove(scanner);
                }
            }
        }
        catch
        {
            // Ignore errors during cleanup
        }
    }

    #endregion

    #region Scanning Operations

    /// <summary>
    /// Scans a process for accessibility issues
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="processId">Process ID to scan</param>
    /// <returns>JSON string with scan results (must be freed with free_string)</returns>
    [UnmanagedCallersOnly(EntryPoint = "scanner_scan_process")]
    public static IntPtr ScanProcess(IntPtr scanner, int processId)
    {
        try
        {
            if (!_scanners.TryGetValue(scanner, out var instance))
                return IntPtr.Zero;

            var result = instance.ScanProcessAsync(processId).GetAwaiter().GetResult();
            var json = JsonSerializer.Serialize(result, new JsonSerializerOptions 
            { 
                WriteIndented = false 
            });
            
            return StringToUtf8(json);
        }
        catch (Exception ex)
        {
            return StringToUtf8(JsonSerializer.Serialize(new { error = ex.Message }));
        }
    }

    /// <summary>
    /// Gets element at specific screen coordinates
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="x">Screen X coordinate</param>
    /// <param name="y">Screen Y coordinate</param>
    /// <returns>JSON string with element info (must be freed with free_string)</returns>
    [UnmanagedCallersOnly(EntryPoint = "scanner_get_element_at_point")]
    public static IntPtr GetElementAtPoint(IntPtr scanner, int x, int y)
    {
        try
        {
            if (!_scanners.TryGetValue(scanner, out var instance))
                return IntPtr.Zero;

            var element = instance.GetElementAtPointAsync(x, y).GetAwaiter().GetResult();
            
            if (element == null)
                return StringToUtf8("null");

            var json = JsonSerializer.Serialize(element);
            return StringToUtf8(json);
        }
        catch (Exception ex)
        {
            return StringToUtf8(JsonSerializer.Serialize(new { error = ex.Message }));
        }
    }

    /// <summary>
    /// Gets UI Automation element tree for a process
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="processId">Process ID</param>
    /// <param name="maxDepth">Maximum tree depth to traverse</param>
    /// <returns>JSON string with element tree (must be freed with free_string)</returns>
    [UnmanagedCallersOnly(EntryPoint = "scanner_get_tree")]
    public static IntPtr GetElementTree(IntPtr scanner, int processId, int maxDepth)
    {
        try
        {
            if (!_scanners.TryGetValue(scanner, out var instance))
                return IntPtr.Zero;

            var tree = instance.GetElementTreeAsync(processId, maxDepth).GetAwaiter().GetResult();
            var json = JsonSerializer.Serialize(tree);
            return StringToUtf8(json);
        }
        catch (Exception ex)
        {
            return StringToUtf8(JsonSerializer.Serialize(new { error = ex.Message }));
        }
    }

    #endregion

    #region Live Monitoring

    /// <summary>
    /// Starts live monitoring of a process
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="processId">Process ID to monitor</param>
    /// <returns>1 on success, 0 on failure</returns>
    [UnmanagedCallersOnly(EntryPoint = "scanner_start_monitoring")]
    public static int StartMonitoring(IntPtr scanner, int processId)
    {
        try
        {
            if (!_scanners.TryGetValue(scanner, out var instance))
                return 0;

            instance.StartLiveMonitoring(processId);
            return 1;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Stops live monitoring
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    [UnmanagedCallersOnly(EntryPoint = "scanner_stop_monitoring")]
    public static void StopMonitoring(IntPtr scanner)
    {
        try
        {
            if (_scanners.TryGetValue(scanner, out var instance))
            {
                instance.StopLiveMonitoring();
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    /// <summary>
    /// Checks if scanner is currently monitoring
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <returns>1 if monitoring, 0 otherwise</returns>
    [UnmanagedCallersOnly(EntryPoint = "scanner_is_monitoring")]
    public static int IsMonitoring(IntPtr scanner)
    {
        try
        {
            if (_scanners.TryGetValue(scanner, out var instance))
            {
                return instance.IsMonitoring ? 1 : 0;
            }
            return 0;
        }
        catch
        {
            return 0;
        }
    }

    #endregion

    #region Configuration

    /// <summary>
    /// Sets the selection scope
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="scope">0 = Element, 1 = Application</param>
    [UnmanagedCallersOnly(EntryPoint = "scanner_set_scope")]
    public static void SetScope(IntPtr scanner, int scope)
    {
        try
        {
            if (_scanners.TryGetValue(scanner, out var instance))
            {
                instance.Scope = scope == 0 ? SelectionScope.Element : SelectionScope.Application;
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    /// <summary>
    /// Sets whether to test all Chromium content
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="enable">1 to enable, 0 to disable</param>
    [UnmanagedCallersOnly(EntryPoint = "scanner_set_test_chromium")]
    public static void SetTestChromium(IntPtr scanner, int enable)
    {
        try
        {
            if (_scanners.TryGetValue(scanner, out var instance))
            {
                instance.ShouldTestAllChromiumContent = enable != 0;
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    /// <summary>
    /// Sets mouse selection delay in milliseconds
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="delayMs">Delay in milliseconds</param>
    [UnmanagedCallersOnly(EntryPoint = "scanner_set_mouse_delay")]
    public static void SetMouseDelay(IntPtr scanner, int delayMs)
    {
        try
        {
            if (_scanners.TryGetValue(scanner, out var instance))
            {
                instance.MouseSelectionDelayMilliseconds = delayMs;
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    #endregion

    #region Callbacks

    /// <summary>
    /// Delegate for native callbacks
    /// </summary>
    /// <param name="eventType">Type of event (0=ElementChanged, 1=FocusChanged, 2=ScanCompleted, 3=Error)</param>
    /// <param name="jsonData">JSON data for the event</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void NativeCallbackDelegate(int eventType, IntPtr jsonData);

    /// <summary>
    /// Sets a callback function for events
    /// </summary>
    /// <param name="scanner">Scanner handle</param>
    /// <param name="callback">Function pointer to callback</param>
    [UnmanagedCallersOnly(EntryPoint = "scanner_set_callback")]
    public static void SetEventCallback(IntPtr scanner, IntPtr callback)
    {
        try
        {
            if (!_scanners.TryGetValue(scanner, out var instance))
                return;

            var callbackDelegate = Marshal.GetDelegateForFunctionPointer<NativeCallbackDelegate>(callback);

            lock (_lock)
            {
                // Unsubscribe old handlers if any
                if (_callbacks.ContainsKey(scanner))
                {
                    UnsubscribeEvents(scanner, instance);
                }

                // Store callback
                _callbacks[scanner] = callbackDelegate;

                // Subscribe to events
                instance.ElementChanged += (s, e) => 
                {
                    var json = JsonSerializer.Serialize(new { element = e.Element, changeType = e.ChangeType.ToString() });
                    var ptr = StringToUtf8(json);
                    callbackDelegate(0, ptr);
                    // Note: Caller must free the string
                };

                instance.FocusChanged += (s, e) => 
                {
                    var json = JsonSerializer.Serialize(new { element = e.Element, timestamp = e.Timestamp });
                    var ptr = StringToUtf8(json);
                    callbackDelegate(1, ptr);
                    // Note: Caller must free the string
                };

                instance.ScanCompleted += (s, e) => 
                {
                    var json = JsonSerializer.Serialize(new { result = e.Result, success = e.Success, errorMessage = e.ErrorMessage });
                    var ptr = StringToUtf8(json);
                    callbackDelegate(2, ptr);
                    // Note: Caller must free the string
                };

                ((IAccessibilityScanner)instance).ErrorOccurred += (s, e) => 
                {
                    var json = JsonSerializer.Serialize(new { message = e.Message, timestamp = e.Timestamp });
                    var ptr = StringToUtf8(json);
                    callbackDelegate(3, ptr);
                    // Note: Caller must free the string
                };
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    private static void UnsubscribeEvents(IntPtr scanner, IAccessibilityScanner instance)
    {
        // In production, you'd need to store event handler references to unsubscribe properly
        // For now, creating new instance would be cleaner approach
    }

    #endregion

    #region Memory Management

    /// <summary>
    /// Frees a string returned by any scanner function
    /// </summary>
    /// <param name="ptr">Pointer to string</param>
    [UnmanagedCallersOnly(EntryPoint = "free_string")]
    public static void FreeString(IntPtr ptr)
    {
        if (ptr != IntPtr.Zero)
        {
            Marshal.FreeCoTaskMem(ptr);
        }
    }

    private static IntPtr StringToUtf8(string str)
    {
        if (str == null)
            return IntPtr.Zero;

        var bytes = Encoding.UTF8.GetBytes(str);
        var ptr = Marshal.AllocCoTaskMem(bytes.Length + 1);
        Marshal.Copy(bytes, 0, ptr, bytes.Length);
        Marshal.WriteByte(ptr, bytes.Length, 0); // Null terminator
        return ptr;
    }

    #endregion

    #region Version Info

    /// <summary>
    /// Gets the library version
    /// </summary>
    /// <returns>Version string (must be freed with free_string)</returns>
    [UnmanagedCallersOnly(EntryPoint = "get_version")]
    public static IntPtr GetVersion()
    {
        return StringToUtf8("1.0.0");
    }

    #endregion
}
