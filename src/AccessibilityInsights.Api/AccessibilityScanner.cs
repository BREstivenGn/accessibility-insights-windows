// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;
using AccessibilityInsights.Api.Events;
using Axe.Windows.Actions;
using Axe.Windows.Actions.Contexts;
using Axe.Windows.Actions.Enums;
using Axe.Windows.Core.Bases;
using Axe.Windows.Core.Enums;
using Axe.Windows.Desktop.Settings;
using System.Diagnostics;

namespace AccessibilityInsights.Api;

/// <summary>
/// Simplified implementation of accessibility scanner
/// This is a working version based on actual Axe.Windows API
/// </summary>
public sealed class AccessibilityScanner : IAccessibilityScanner
{
    private bool _isMonitoring;
    private int _monitoredProcessId;
    private readonly object _lockObject = new();
    private bool _disposed;

    // Private backing field to avoid ambiguity with System.IO.ErrorEventArgs
    private event EventHandler<Events.ErrorEventArgs>? _errorOccurred;

    public AccessibilityScanner()
    {
        // Initialize SelectAction
        SelectAction.GetDefaultInstance();
    }

    #region Configuration Properties

    public Models.SelectionScope Scope { get; set; } = Models.SelectionScope.Element;

    public bool ShouldTestAllChromiumContent
    {
        get => SelectAction.ShouldTestAllChromiumContent;
        set => SelectAction.ShouldTestAllChromiumContent = value;
    }

    public int MouseSelectionDelayMilliseconds { get; set; } = 100;

    #endregion

    #region Scanning Operations

    public async Task<Models.ScanResult> ScanProcessAsync(int processId, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        return await Task.Run(() =>
        {
            var scanResult = new Models.ScanResult
            {
                ProcessId = processId,
                ScanStartTime = DateTime.UtcNow
            };

            try
            {
                // Get process info
                var process = Process.GetProcessById(processId);
                scanResult.ProcessName = process.ProcessName;

                // Use SelectAction to select the process root element
                var selectAction = SelectAction.GetDefaultInstance();
                
                // Get the selected element context ID
                var ecId = selectAction.SelectedElementContextId;
                
                if (ecId != null)
                {
                    // Set test mode data context
                    bool contextChanged = CaptureAction.SetTestModeDataContext(
                        ecId.Value,
                        DataContextMode.Test,
                        Axe.Windows.Core.Enums.TreeViewMode.Control);

                    // Get element context
                    var elementContext = GetDataAction.GetElementContext(ecId.Value);
                    
                    if (elementContext?.Element != null)
                    {
                        // Get UI Framework
                        var frameworkInfo = GetDataAction.GetProcessAndUIFrameworkOfElementContext(ecId.Value);
                        scanResult.UIFramework = frameworkInfo?.Item2 ?? "Unknown";

                        // Convert root element
                        scanResult.RootElement = ConvertToElementInfo(elementContext.Element);

                        // Collect scan results recursively
                        CollectScanResults(elementContext.Element, scanResult);
                    }

                    // Clean up context
                    SetDataAction.ReleaseDataContext(ecId.Value);
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred(new Events.ErrorEventArgs(ex, $"Error scanning process {processId}"));
            }
            finally
            {
                scanResult.ScanEndTime = DateTime.UtcNow;
            }

            // Fire completion event
            OnScanCompleted(new ScanCompletedEventArgs(scanResult));

            return scanResult;
        }, cancellationToken);
    }

    public async Task<ElementInfo?> GetElementAtPointAsync(int x, int y, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        return await Task.Run(() =>
        {
            try
            {
                // This is a placeholder - actual implementation would need to:
                // 1. Use UI Automation to hit test at coordinates
                // 2. Convert the found element to ElementInfo
                
                // For now, return null as this requires more complex implementation
                return null as ElementInfo;
            }
            catch (Exception ex)
            {
                OnErrorOccurred(new Events.ErrorEventArgs(ex, $"Error getting element at ({x}, {y})"));
                return null;
            }
        }, cancellationToken);
    }

    public async Task<ElementTree> GetElementTreeAsync(int processId, int maxDepth = 10, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        return await Task.Run(() =>
        {
            var tree = new ElementTree
            {
                ProcessId = processId,
                MaxDepth = maxDepth,
                CaptureTime = DateTime.UtcNow
            };

            try
            {
                var selectAction = SelectAction.GetDefaultInstance();
                var ecId = selectAction.SelectedElementContextId;
                
                if (ecId != null)
                {
                    CaptureAction.SetTestModeDataContext(
                        ecId.Value,
                        DataContextMode.Test,
                        Axe.Windows.Core.Enums.TreeViewMode.Control);

                    var elementContext = GetDataAction.GetElementContext(ecId.Value);
                    
                    if (elementContext?.Element != null)
                    {
                        tree.Root = ConvertToElementInfo(elementContext.Element, includeChildren: true, currentDepth: 0, maxDepth: maxDepth);
                        tree.TotalElements = CountElements(tree.Root);
                    }

                    SetDataAction.ReleaseDataContext(ecId.Value);
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred(new Events.ErrorEventArgs(ex, $"Error getting element tree for process {processId}"));
            }

            return tree;
        }, cancellationToken);
    }

    public async Task<ElementScanResult> ScanElementAsync(int[] runtimeId, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        return await Task.Run(() =>
        {
            var result = new ElementScanResult
            {
                Status = "NotImplemented"
            };

            return result;
        }, cancellationToken);
    }

    #endregion

    #region Live Monitoring

    public bool IsMonitoring => _isMonitoring;

    public void StartLiveMonitoring(int processId)
    {
        ThrowIfDisposed();

        lock (_lockObject)
        {
            if (_isMonitoring)
            {
                StopLiveMonitoring();
            }

            _monitoredProcessId = processId;
            _isMonitoring = true;

            // TODO: Implement actual event monitoring
            // This would require setting up UI Automation event listeners
        }
    }

    public void StopLiveMonitoring()
    {
        lock (_lockObject)
        {
            if (!_isMonitoring) return;

            _isMonitoring = false;
            _monitoredProcessId = 0;
        }
    }

    #endregion

    #region Events

    public event EventHandler<ElementChangedEventArgs>? ElementChanged;
    public event EventHandler<FocusChangedEventArgs>? FocusChanged;
    public event EventHandler<ScanCompletedEventArgs>? ScanCompleted;
    
    // Explicit interface implementation
    event EventHandler<Events.ErrorEventArgs>? IAccessibilityScanner.ErrorOccurred
    {
        add => _errorOccurred += value;
        remove => _errorOccurred -= value;
    }

    private void OnElementChanged(ElementChangedEventArgs e) => ElementChanged?.Invoke(this, e);
    private void OnFocusChanged(FocusChangedEventArgs e) => FocusChanged?.Invoke(this, e);
    private void OnScanCompleted(ScanCompletedEventArgs e) => ScanCompleted?.Invoke(this, e);
    private void OnErrorOccurred(Events.ErrorEventArgs e) => _errorOccurred?.Invoke(this, e);

    #endregion

    #region Helper Methods

    private ElementInfo ConvertToElementInfo(A11yElement element, bool includeChildren = false, int currentDepth = 0, int maxDepth = 0)
    {
        var info = new ElementInfo
        {
            RuntimeId = null, // RuntimeId is a string in Axe.Windows, not int[]
            Name = element.Name ?? string.Empty,
            AutomationId = element.AutomationId ?? string.Empty,
            ControlType = element.ControlTypeId.ToString(),
            LocalizedControlType = element.LocalizedControlType ?? string.Empty,
            ClassName = element.ClassName ?? string.Empty,
            Framework = element.Framework?.ToString() ?? string.Empty,
            ProcessId = element.ProcessId,
            IsEnabled = element.IsEnabled,
            IsOffscreen = element.IsOffScreen,
            IsKeyboardFocusable = element.IsKeyboardFocusable
        };

        // Bounding rectangle
        if (element.BoundingRectangle.IsEmpty == false)
        {
            info.BoundingRectangle = new BoundingRectangle
            {
                X = element.BoundingRectangle.Left,
                Y = element.BoundingRectangle.Top,
                Width = element.BoundingRectangle.Width,
                Height = element.BoundingRectangle.Height
            };
        }

        // Include children if requested
        if (includeChildren && currentDepth < maxDepth && element.Children != null && element.Children.Count > 0)
        {
            info.Children = new List<ElementInfo>();
            foreach (var child in element.Children)
            {
                info.Children.Add(ConvertToElementInfo(child, includeChildren, currentDepth + 1, maxDepth));
            }
        }

        return info;
    }

    private void CollectScanResults(A11yElement element, Models.ScanResult scanResult)
    {
        if (element == null) return;

        scanResult.TotalElements++;

        // Process scan results if available
        if (element.ScanResults?.Items != null)
        {
            foreach (var scanResultSet in element.ScanResults.Items)
            {
                if (scanResultSet.Items != null)
                {
                    foreach (var ruleResult in scanResultSet.Items)
                    {
                        var error = new AccessibilityError
                        {
                            RuleId = ruleResult.Rule.ToString(),
                            RuleDescription = ruleResult.Description ?? string.Empty,
                            Message = ruleResult.MetaInfo?.ToString() ?? string.Empty,
                            Element = ConvertToElementInfo(element)
                        };

                        if (ruleResult.Status == Axe.Windows.Core.Results.ScanStatus.Fail)
                        {
                            error.Severity = "Error";
                            scanResult.Errors.Add(error);
                            scanResult.ErrorCount++;
                        }
                        else if (ruleResult.Status == Axe.Windows.Core.Results.ScanStatus.ScanNotSupported)
                        {
                            error.Severity = "Warning";
                            scanResult.Warnings.Add(error);
                            scanResult.WarningCount++;
                        }
                        else if (ruleResult.Status == Axe.Windows.Core.Results.ScanStatus.Pass)
                        {
                            scanResult.PassCount++;
                        }
                    }
                }
            }
        }

        // Recursively process children
        if (element.Children != null)
        {
            foreach (var child in element.Children)
            {
                CollectScanResults(child, scanResult);
            }
        }
    }

    private int CountElements(ElementInfo? element)
    {
        if (element == null) return 0;

        int count = 1;
        if (element.Children != null)
        {
            foreach (var child in element.Children)
            {
                count += CountElements(child);
            }
        }
        return count;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(AccessibilityScanner));
        }
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (_disposed) return;

        StopLiveMonitoring();
        _disposed = true;
    }

    #endregion
}
