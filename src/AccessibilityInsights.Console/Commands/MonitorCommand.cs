// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Console.Services;
using Spectre.Console;
using System.CommandLine;

namespace AccessibilityInsights.Console.Commands;

/// <summary>
/// Command for monitoring accessibility events
/// </summary>
public static class MonitorCommand
{
    public static Command Create()
    {
        var command = new Command("monitor", "Monitor accessibility events (focus, structure changes)");

        var processIdOption = new Option<int>(
            aliases: new[] { "--process", "-p" },
            getDefaultValue: () => 0,
            description: "Process ID to monitor (0 = all processes)");

        var durationOption = new Option<int>(
            aliases: new[] { "--duration", "-d" },
            getDefaultValue: () => 60,
            description: "Duration in seconds (default: 60)");

        var outputOption = new Option<string?>(
            aliases: new[] { "--output", "-o" },
            description: "Output file for events (JSON)");

        command.AddOption(processIdOption);
        command.AddOption(durationOption);
        command.AddOption(outputOption);

        command.SetHandler(async (int processId, int duration, string? output) =>
        {
            await RunMonitor(processId, duration, output);
        }, processIdOption, durationOption, outputOption);

        return command;
    }

    private static async Task RunMonitor(int processId, int duration, string? outputFile)
    {
        AnsiConsole.Clear();
        
        var rule = new Rule("[bold purple]Event Monitor[/]");
        AnsiConsole.Write(rule);
        AnsiConsole.MarkupLine("");
        
        if (processId > 0)
        {
            AnsiConsole.MarkupLine($"[dim]Monitoring process: {processId}[/]");
        }
        else
        {
            AnsiConsole.MarkupLine("[dim]Monitoring all processes[/]");
        }
        
        AnsiConsole.MarkupLine($"[dim]Duration: {duration} seconds[/]");
        AnsiConsole.MarkupLine("");

        using var monitor = new EventMonitorService();
        await monitor.StartAsync(processId);

        var startTime = DateTime.Now;
        var endTime = startTime.AddSeconds(duration);

        while (DateTime.Now < endTime)
        {
            if (System.Console.KeyAvailable)
            {
                var key = System.Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Escape)
                {
                    AnsiConsole.MarkupLine("[yellow]Stopping early...[/]");
                    break;
                }
            }

            await Task.Delay(100);
        }

        await monitor.StopAsync();

        // Export if requested
        if (!string.IsNullOrEmpty(outputFile))
        {
            await monitor.ExportEventsAsync(outputFile);
            AnsiConsole.MarkupLine($"[green]Events exported to: {outputFile}[/]");
        }

        AnsiConsole.MarkupLine("");
        AnsiConsole.MarkupLine($"[green]Captured {monitor.EventCount} events[/]");
    }
}
