// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;
using AccessibilityInsights.Api.Events;

namespace AccessibilityInsights.Api;

/// <summary>
/// Main interface for accessibility scanning and monitoring
/// </summary>
public interface IAccessibilityScanner : IDisposable
{
    #region Scanning Operations

    /// <summary>
    /// Scans a complete process for accessibility issues
    /// </summary>
    /// <param name="processId">The process ID to scan</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Complete scan results with all issues found</returns>
    Task<ScanResult> ScanProcessAsync(int processId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets detailed information about the UI element at specific screen coordinates
    /// </summary>
    /// <param name="x">Screen X coordinate</param>
    /// <param name="y">Screen Y coordinate</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Element information or null if no element found</returns>
    Task<ElementInfo?> GetElementAtPointAsync(int x, int y, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the UI Automation element tree for a process
    /// </summary>
    /// <param name="processId">The process ID</param>
    /// <param name="maxDepth">Maximum depth to traverse (default: 10)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Complete element tree</returns>
    Task<ElementTree> GetElementTreeAsync(int processId, int maxDepth = 10, CancellationToken cancellationToken = default);

    /// <summary>
    /// Scans a specific element by its runtime ID
    /// </summary>
    /// <param name="runtimeId">UI Automation runtime ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Scan results for the specific element</returns>
    Task<ElementScanResult> ScanElementAsync(int[] runtimeId, CancellationToken cancellationToken = default);

    #endregion

    #region Live Monitoring

    /// <summary>
    /// Starts live monitoring of UI changes in a process
    /// </summary>
    /// <param name="processId">The process ID to monitor</param>
    void StartLiveMonitoring(int processId);

    /// <summary>
    /// Stops live monitoring
    /// </summary>
    void StopLiveMonitoring();

    /// <summary>
    /// Gets whether live monitoring is currently active
    /// </summary>
    bool IsMonitoring { get; }

    #endregion

    #region Events

    /// <summary>
    /// Fired when a UI element changes during live monitoring
    /// </summary>
    event EventHandler<ElementChangedEventArgs>? ElementChanged;

    /// <summary>
    /// Fired when keyboard focus changes
    /// </summary>
    event EventHandler<FocusChangedEventArgs>? FocusChanged;

    /// <summary>
    /// Fired when a scan operation completes
    /// </summary>
    event EventHandler<ScanCompletedEventArgs>? ScanCompleted;

    /// <summary>
    /// Fired when an error occurs during scanning or monitoring
    /// </summary>
    event EventHandler<Events.ErrorEventArgs>? ErrorOccurred;

    #endregion

    #region Configuration

    /// <summary>
    /// Gets or sets the selection scope for scanning
    /// </summary>
    SelectionScope Scope { get; set; }

    /// <summary>
    /// Gets or sets whether to test all Chromium content
    /// </summary>
    bool ShouldTestAllChromiumContent { get; set; }

    /// <summary>
    /// Gets or sets the mouse selection delay in milliseconds
    /// </summary>
    int MouseSelectionDelayMilliseconds { get; set; }

    #endregion
}
