// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Console.Services;
using Spectre.Console;
using System.CommandLine;
using SpectreColor = Spectre.Console.Color;

namespace AccessibilityInsights.Console.Commands;

/// <summary>
/// Interactive mode with live inspector and event monitoring
/// This is the main feature similar to AgentWind
/// </summary>
public static class InteractiveCommand
{
    public static Command Create()
    {
        var command = new Command("interactive", "Start interactive mode with live inspector and event monitor")
        {
            new Option<int>(
                aliases: new[] { "--process", "-p" },
                description: "Process ID to monitor (optional, defaults to all processes)")
        };

        command.SetHandler(async (int processId) =>
        {
            await RunInteractiveMode(processId);
        }, command.Options.OfType<Option<int>>().First());

        return command;
    }

    private static async Task RunInteractiveMode(int processId)
    {
        AnsiConsole.Clear();
        
        var rule = new Rule("[bold green]Interactive Mode[/]");
        AnsiConsole.Write(rule);
        AnsiConsole.MarkupLine("");

        using var inspector = new RealtimeInspectorService();
        using var monitor = new EventMonitorService();

        var shouldExit = false;

        // Display help
        DisplayHelp();

        // Start services
        await inspector.StartAsync();

        while (!shouldExit)
        {
            var key = System.Console.ReadKey(intercept: true);

            switch (key.Key)
            {
                case ConsoleKey.I:
                    // Toggle inspector
                    if (inspector.IsRunning)
                    {
                        await inspector.StopAsync();
                        AnsiConsole.MarkupLine("[yellow]Inspector stopped[/]");
                    }
                    else
                    {
                        await inspector.StartAsync();
                        AnsiConsole.MarkupLine("[green]Inspector started[/]");
                    }
                    break;

                case ConsoleKey.E:
                    // Toggle event monitor
                    if (monitor.IsMonitoring)
                    {
                        await monitor.StopAsync();
                        AnsiConsole.MarkupLine("[yellow]Event monitor stopped[/]");
                    }
                    else
                    {
                        await monitor.StartAsync(processId);
                        AnsiConsole.MarkupLine("[green]Event monitor started[/]");
                    }
                    break;

                case ConsoleKey.F:
                    // Inspect focused element
                    await inspector.InspectFocusedElementAsync();
                    break;

                case ConsoleKey.C:
                    // Clear display
                    AnsiConsole.Clear();
                    DisplayHelp();
                    break;

                case ConsoleKey.X:
                    // Export events
                    if (monitor.IsMonitoring)
                    {
                        var filename = $"events_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                        await monitor.ExportEventsAsync(filename);
                        AnsiConsole.MarkupLine($"[green]Events exported to {filename}[/]");
                    }
                    else
                    {
                        AnsiConsole.MarkupLine("[red]Event monitor not running[/]");
                    }
                    break;

                case ConsoleKey.H:
                    // Show help
                    AnsiConsole.Clear();
                    DisplayHelp();
                    break;

                case ConsoleKey.Q:
                case ConsoleKey.Escape:
                    // Quit
                    shouldExit = true;
                    break;
            }

            // Small delay to prevent CPU spinning
            await Task.Delay(10);
        }

        // Cleanup
        await inspector.StopAsync();
        await monitor.StopAsync();

        AnsiConsole.MarkupLine("");
        AnsiConsole.MarkupLine("[dim]Exiting interactive mode...[/]");
    }

    private static void DisplayHelp()
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(SpectreColor.Grey)
            .AddColumn(new TableColumn("[bold]Key[/]").Centered())
            .AddColumn(new TableColumn("[bold]Action[/]").LeftAligned());

        table.AddRow("[green]I[/]", "Toggle live inspector (hover over elements)");
        table.AddRow("[green]E[/]", "Toggle event monitor (focus, structure changes)");
        table.AddRow("[green]F[/]", "Inspect currently focused element");
        table.AddRow("[green]C[/]", "Clear console display");
        table.AddRow("[green]X[/]", "Export events to JSON file");
        table.AddRow("[green]H[/]", "Show this help");
        table.AddRow("[red]Q/ESC[/]", "Quit interactive mode");

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("");
        AnsiConsole.MarkupLine("[dim]Status information will appear below...[/]");
        AnsiConsole.MarkupLine("");
    }
}
