// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Console.Commands;
using Spectre.Console;
using System.CommandLine;

namespace AccessibilityInsights.Console;

/// <summary>
/// Real-time accessibility inspector console application
/// Similar to AgentWind's Tauri implementation but for Windows console
/// </summary>
class Program
{
    static async Task<int> Main(string[] args)
    {
        // Display banner
        DisplayBanner();

        // Create root command
        var rootCommand = new RootCommand("Accessibility Insights - Real-time Console Inspector");

        // Add subcommands
        rootCommand.AddCommand(AccessibleCommand.Create());
        rootCommand.AddCommand(InteractiveCommand.Create());
        rootCommand.AddCommand(InspectorCommand.Create());
        rootCommand.AddCommand(MonitorCommand.Create());
        rootCommand.AddCommand(ScanCommand.Create());

        // Parse and invoke
        return await rootCommand.InvokeAsync(args);
    }

    private static void DisplayBanner()
    {
        try
        {
            AnsiConsole.Clear();
        }
        catch
        {
            // Ignore if console is redirected
        }
        
        var rule = new Rule("[bold blue]Accessibility Insights - Console Inspector[/]");
        rule.Justification = Justify.Center;
        AnsiConsole.Write(rule);
        
        AnsiConsole.MarkupLine("");
        AnsiConsole.MarkupLine("[dim]Real-time accessibility monitoring and inspection[/]");
        AnsiConsole.MarkupLine("[dim]Similar to Microsoft Accessibility Insights for Windows[/]");
        AnsiConsole.MarkupLine("");
    }
}
