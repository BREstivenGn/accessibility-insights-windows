// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Console.Services;
using Spectre.Console;
using System.CommandLine;

namespace AccessibilityInsights.Console.Commands;

/// <summary>
/// Command for live element inspection
/// </summary>
public static class InspectorCommand
{
    public static Command Create()
    {
        var command = new Command("inspect", "Start live element inspector (hover mode)");

        var durationOption = new Option<int>(
            aliases: new[] { "--duration", "-d" },
            getDefaultValue: () => 30,
            description: "Duration in seconds (default: 30)");

        command.AddOption(durationOption);

        command.SetHandler(async (int duration) =>
        {
            await RunInspector(duration);
        }, durationOption);

        return command;
    }

    private static async Task RunInspector(int duration)
    {
        AnsiConsole.Clear();
        
        var rule = new Rule("[bold blue]Live Element Inspector[/]");
        AnsiConsole.Write(rule);
        AnsiConsole.MarkupLine("");
        AnsiConsole.MarkupLine("[dim]Hover your mouse over UI elements to inspect them[/]");
        AnsiConsole.MarkupLine($"[dim]Running for {duration} seconds. Press ESC to stop early.[/]");
        AnsiConsole.MarkupLine("");

        using var inspector = new RealtimeInspectorService();
        await inspector.StartAsync();

        var startTime = DateTime.Now;
        var endTime = startTime.AddSeconds(duration);

        await AnsiConsole.Progress()
            .AutoClear(false)
            .Columns(new ProgressColumn[]
            {
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new RemainingTimeColumn(),
            })
            .StartAsync(async ctx =>
            {
                var task = ctx.AddTask("[green]Inspecting...[/]", maxValue: duration);

                while (DateTime.Now < endTime)
                {
                    if (System.Console.KeyAvailable)
                    {
                        var key = System.Console.ReadKey(intercept: true);
                        if (key.Key == ConsoleKey.Escape)
                        {
                            break;
                        }
                    }

                    var elapsed = (DateTime.Now - startTime).TotalSeconds;
                    task.Value = elapsed;

                    await Task.Delay(100);
                }

                task.Value = duration;
            });

        await inspector.StopAsync();

        AnsiConsole.MarkupLine("");
        AnsiConsole.MarkupLine("[green]Inspector stopped[/]");
    }
}
