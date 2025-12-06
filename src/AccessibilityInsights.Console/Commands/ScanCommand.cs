// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api;
using Spectre.Console;
using System.CommandLine;
using System.Diagnostics;
using SpectreColor = Spectre.Console.Color;

namespace AccessibilityInsights.Console.Commands;

/// <summary>
/// Command for scanning a process for accessibility issues
/// </summary>
public static class ScanCommand
{
    public static Command Create()
    {
        var command = new Command("scan", "Scan a process for accessibility issues");

        var processIdOption = new Option<int>(
            aliases: new[] { "--process", "-p" },
            description: "Process ID to scan")
        {
            IsRequired = true
        };

        var outputOption = new Option<string?>(
            aliases: new[] { "--output", "-o" },
            description: "Output file for results (JSON)");

        command.AddOption(processIdOption);
        command.AddOption(outputOption);

        command.SetHandler(async (int processId, string? output) =>
        {
            await RunScan(processId, output);
        }, processIdOption, outputOption);

        return command;
    }

    private static async Task RunScan(int processId, string? outputFile)
    {
        AnsiConsole.Clear();
        
        var rule = new Rule("[bold cyan]Accessibility Scan[/]");
        AnsiConsole.Write(rule);
        AnsiConsole.MarkupLine("");

        // Get process info
        try
        {
            var process = Process.GetProcessById(processId);
            AnsiConsole.MarkupLine($"[dim]Process: {process.ProcessName} (PID: {processId})[/]");
        }
        catch
        {
            AnsiConsole.MarkupLine($"[red]Error: Process {processId} not found[/]");
            return;
        }

        AnsiConsole.MarkupLine("");

        using var scanner = new AccessibilityScanner();
        
        var result = await AnsiConsole.Status()
            .StartAsync("Scanning...", async ctx =>
            {
                ctx.Status("Initializing scanner...");
                await Task.Delay(500);

                ctx.Status("Scanning process...");
                var scanResult = await scanner.ScanProcessAsync(processId);

                ctx.Status("Analyzing results...");
                await Task.Delay(500);

                return scanResult;
            });

        // Display results
        DisplayResults(result);

        // Export if requested
        if (!string.IsNullOrEmpty(outputFile))
        {
            var json = System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(outputFile, json);
            AnsiConsole.MarkupLine($"[green]Results exported to: {outputFile}[/]");
        }
    }

    private static void DisplayResults(Api.Models.ScanResult result)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(SpectreColor.Grey);

        table.AddColumn(new TableColumn("[bold]Metric[/]").LeftAligned());
        table.AddColumn(new TableColumn("[bold]Count[/]").RightAligned());

        table.AddRow("Total Elements", result.TotalElements.ToString());
        table.AddRow("[green]Passed[/]", result.PassCount.ToString());
        table.AddRow("[red]Errors[/]", result.ErrorCount.ToString());
        table.AddRow("[yellow]Warnings[/]", result.WarningCount.ToString());

        var duration = result.ScanEndTime - result.ScanStartTime;
        table.AddRow("Scan Duration", $"{duration.TotalSeconds:F2}s");

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("");

        // Display errors if any
        if (result.Errors.Count > 0)
        {
            AnsiConsole.MarkupLine("[bold red]Errors Found:[/]");
            AnsiConsole.MarkupLine("");

            var errorTable = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(SpectreColor.Red);

            errorTable.AddColumn(new TableColumn("[bold]Rule[/]").LeftAligned());
            errorTable.AddColumn(new TableColumn("[bold]Element[/]").LeftAligned());
            errorTable.AddColumn(new TableColumn("[bold]Message[/]").LeftAligned());

            foreach (var error in result.Errors.Take(10))
            {
                errorTable.AddRow(
                    error.RuleId ?? "Unknown",
                    error.Element?.Name ?? "(no name)",
                    error.Message ?? "No message"
                );
            }

            AnsiConsole.Write(errorTable);

            if (result.Errors.Count > 10)
            {
                AnsiConsole.MarkupLine($"[dim]... and {result.Errors.Count - 10} more errors[/]");
            }
        }
        else
        {
            AnsiConsole.MarkupLine("[green]✓ No accessibility errors found![/]");
        }
    }
}
