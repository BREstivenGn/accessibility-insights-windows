// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api;
using AccessibilityInsights.Api.Models;
using System.Diagnostics;

namespace AccessibilityInsights.Api.Examples;

/// <summary>
/// Basic usage examples of the Accessibility Scanner API
/// </summary>
public static class BasicExample
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Accessibility Insights API - Basic Examples");
        Console.WriteLine("==========================================\n");

        if (args.Length == 0)
        {
            Console.WriteLine("Usage: BasicExample <processId|processName>");
            Console.WriteLine("\nExamples:");
            Console.WriteLine("  BasicExample 12345");
            Console.WriteLine("  BasicExample notepad");
            return;
        }

        int processId;
        if (!int.TryParse(args[0], out processId))
        {
            // Try to find process by name
            var processes = Process.GetProcessesByName(args[0]);
            if (processes.Length == 0)
            {
                Console.WriteLine($"Process '{args[0]}' not found.");
                return;
            }
            processId = processes[0].Id;
            Console.WriteLine($"Found process: {args[0]} (PID: {processId})");
        }

        await RunExamples(processId);
    }

    private static async Task RunExamples(int processId)
    {
        // Example 1: Basic Scan
        await Example1_BasicScan(processId);

        // Example 2: Get Element at Point
        await Example2_GetElementAtPoint();

        // Example 3: Get Element Tree
        await Example3_GetElementTree(processId);

        // Example 4: Live Monitoring
        await Example4_LiveMonitoring(processId);

        // Example 5: With Events
        await Example5_WithEvents(processId);
    }

    /// <summary>
    /// Example 1: Perform a basic accessibility scan
    /// </summary>
    private static async Task Example1_BasicScan(int processId)
    {
        Console.WriteLine("\n=== Example 1: Basic Scan ===\n");

        using var scanner = new AccessibilityScanner();
        
        // Configure scanner
        scanner.Scope = SelectionScope.Application;
        scanner.ShouldTestAllChromiumContent = true;

        Console.WriteLine($"Scanning process {processId}...");
        
        var result = await scanner.ScanProcessAsync(processId);

        Console.WriteLine($"\nScan Results:");
        Console.WriteLine($"  Process: {result.ProcessName}");
        Console.WriteLine($"  UI Framework: {result.UIFramework}");
        Console.WriteLine($"  Total Elements: {result.TotalElements}");
        Console.WriteLine($"  Duration: {result.ScanDuration.TotalSeconds:F2}s");
        Console.WriteLine($"\n  ✓ Passed: {result.PassCount}");
        Console.WriteLine($"  ⚠ Warnings: {result.WarningCount}");
        Console.WriteLine($"  ✗ Errors: {result.ErrorCount}");

        if (result.Errors.Count > 0)
        {
            Console.WriteLine($"\nTop 5 Errors:");
            foreach (var error in result.Errors.Take(5))
            {
                Console.WriteLine($"  [{error.Severity}] {error.RuleId}");
                Console.WriteLine($"    Element: {error.Element?.Name ?? "Unknown"}");
                Console.WriteLine($"    Message: {error.Message}");
                Console.WriteLine($"    Fix: {error.HowToFix}\n");
            }
        }
    }

    /// <summary>
    /// Example 2: Get element at specific screen coordinates
    /// </summary>
    private static async Task Example2_GetElementAtPoint()
    {
        Console.WriteLine("\n=== Example 2: Get Element at Point ===\n");

        using var scanner = new AccessibilityScanner();

        Console.WriteLine("Enter screen coordinates (x y):");
        var input = Console.ReadLine()?.Split(' ');
        
        if (input == null || input.Length != 2 || 
            !int.TryParse(input[0], out int x) || 
            !int.TryParse(input[1], out int y))
        {
            Console.WriteLine("Invalid input. Using default coordinates (100, 100)");
            x = 100;
            y = 100;
        }
        
        Console.WriteLine($"Getting element at ({x}, {y})...");

        var element = await scanner.GetElementAtPointAsync(x, y);

        if (element != null)
        {
            Console.WriteLine($"\nElement Information:");
            Console.WriteLine($"  Name: {element.Name}");
            Console.WriteLine($"  Control Type: {element.ControlType}");
            Console.WriteLine($"  Automation ID: {element.AutomationId}");
            Console.WriteLine($"  Class Name: {element.ClassName}");
            Console.WriteLine($"  Framework: {element.Framework}");
            Console.WriteLine($"  Process ID: {element.ProcessId}");
            Console.WriteLine($"  Enabled: {element.IsEnabled}");
            Console.WriteLine($"  Focusable: {element.IsKeyboardFocusable}");
            Console.WriteLine($"  Offscreen: {element.IsOffscreen}");
            Console.WriteLine($"  Bounds: ({element.BoundingRectangle.X}, {element.BoundingRectangle.Y}) " +
                             $"{element.BoundingRectangle.Width}x{element.BoundingRectangle.Height}");
        }
        else
        {
            Console.WriteLine("No element found at that location.");
        }
    }

    /// <summary>
    /// Example 3: Get and display element tree
    /// </summary>
    private static async Task Example3_GetElementTree(int processId)
    {
        Console.WriteLine("\n=== Example 3: Get Element Tree ===\n");

        using var scanner = new AccessibilityScanner();

        Console.WriteLine($"Getting element tree for process {processId} (max depth: 5)...");
        
        var tree = await scanner.GetElementTreeAsync(processId, maxDepth: 5);

        Console.WriteLine($"\nTree Information:");
        Console.WriteLine($"  Total Elements: {tree.TotalElements}");
        Console.WriteLine($"  Max Depth: {tree.MaxDepth}");
        Console.WriteLine($"  Capture Time: {tree.CaptureTime:yyyy-MM-dd HH:mm:ss}");

        Console.WriteLine("\nTree Structure (first 3 levels):");
        PrintTree(tree.Root, maxDepth: 3);
    }

    private static void PrintTree(ElementInfo? element, int indent = 0, int currentDepth = 0, int maxDepth = int.MaxValue)
    {
        if (element == null || currentDepth > maxDepth) return;

        var prefix = new string(' ', indent * 2);
        var name = string.IsNullOrEmpty(element.Name) ? "<no name>" : element.Name;
        Console.WriteLine($"{prefix}[{element.ControlType}] {name}");

        if (element.Children != null)
        {
            foreach (var child in element.Children)
            {
                PrintTree(child, indent + 1, currentDepth + 1, maxDepth);
            }
        }
    }

    /// <summary>
    /// Example 4: Live monitoring of UI changes
    /// </summary>
    private static async Task Example4_LiveMonitoring(int processId)
    {
        Console.WriteLine("\n=== Example 4: Live Monitoring ===\n");

        using var scanner = new AccessibilityScanner();

        Console.WriteLine($"Starting live monitoring of process {processId}...");
        Console.WriteLine("(This feature will be implemented when event recording is added)");
        Console.WriteLine("Press Enter to continue...");
        Console.ReadLine();

        // Note: Live monitoring implementation requires additional work
        // to hook into UI Automation events from Axe.Windows
    }

    /// <summary>
    /// Example 5: Using events
    /// </summary>
    private static async Task Example5_WithEvents(int processId)
    {
        Console.WriteLine("\n=== Example 5: With Events ===\n");

        using var scanner = new AccessibilityScanner();

        // Subscribe to events
        scanner.ScanCompleted += (s, e) =>
        {
            if (e.Success)
            {
                Console.WriteLine($"\n✓ Scan completed successfully!");
                Console.WriteLine($"  Found {e.Result.ErrorCount} errors in {e.Result.ScanDuration.TotalSeconds:F2}s");
            }
            else
            {
                Console.WriteLine($"\n✗ Scan failed: {e.ErrorMessage}");
            }
        };

        // Note: ErrorOccurred is explicitly implemented, so cast to interface
        ((IAccessibilityScanner)scanner).ErrorOccurred += (s, e) =>
        {
            Console.WriteLine($"\n⚠ Error occurred: {e.Message}");
        };

        Console.WriteLine($"Scanning process {processId} with event handlers...");
        
        var result = await scanner.ScanProcessAsync(processId);

        Console.WriteLine("\nPress Enter to exit...");
        Console.ReadLine();
    }
}
