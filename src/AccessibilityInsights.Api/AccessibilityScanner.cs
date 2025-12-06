// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using AccessibilityInsights.Api.Models;
using AccessibilityInsights.Api.Events;
using Axe.Windows.Actions;
using Axe.Windows.Actions.Contexts;
using Axe.Windows.Core.Bases;
using Axe.Windows.Core.Results;
using Axe.Windows.Desktop.Settings;
using System.Diagnostics;

namespace AccessibilityInsights.Api;

/// <summary>
/// Main implementation of accessibility scanner
/// </summary>
public sealed class AccessibilityScanner : IAccessibilityScanner
{
    private SelectAction? _selectAction;
    private bool _isMonitoring;
    private int _monitoredProcessId;
    private readonly object _lockObject = new();
    private bool _disposed;

    public AccessibilityScanner()
    {
        InitializeActions();
    }

    #region Initialization

    private void InitializeActions()
    {
        _selectAction = SelectAction.GetDefaultInstance();
        
        // Set default configuration
        _selectAction.Scope = Axe.Windows.Actions.Enums.SelectionScope.Element;
        _selectAction.IntervalMouseSelector = 100; // Default 100ms
    }

    #endregion

    #region Configuration Properties

    public SelectionScope Scope
    {
        get => _selectAction?.Scope == Axe.Windows.Actions.Enums.SelectionScope.Element 
            ? SelectionScope.Element 
            : SelectionScope.Application;
        set
        {
            if (_selectAction != null)
            {
                _selectAction.Scope = value == SelectionScope.Element
                    ? Axe.Windows.Actions.Enums.SelectionScope.Element
                    : Axe.Windows.Actions.Enums.SelectionScope.Application;
            }
        }
    }

    public bool ShouldTestAllChromiumContent
    {
        get => SelectAction.ShouldTestAllChromiumContent;
        set => SelectAction.ShouldTestAllChromiumContent = value;
    }

    public int MouseSelectionDelayMilliseconds
    {
        get => _selectAction?.IntervalMouseSelector ?? 100;
        set
        {
            if (_selectAction != null)
            {
                _selectAction.IntervalMouseSelector = value;
            }
        }
    }

    #endregion

    #region Scanning Operations

    public async Task<ScanResult> ScanProcessAsync(int processId, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        return await Task.Run(() =>
        {
            var scanResult = new ScanResult
            {
                ProcessId = processId,
                ScanStartTime = DateTime.UtcNow
            };

            try
            {
                // Get process info
                var process = Process.GetProcessById(processId);
                scanResult.ProcessName = process.ProcessName;

                // Get element context for the process
                var ecId = CaptureAction.SetTestModeDataContext(processId, Axe.Windows.Actions.Enums.DataContextMode.Test, TreeViewMode.Control);
                
                if (ecId.HasValue)
                {
                    var elementContext = GetDataAction.GetElementContext(ecId.Value);
                    
                    if (elementContext?.Element != null)
                    {
                        // Get UI Framework
                        var frameworkInfo = GetDataAction.GetProcessAndUIFrameworkOfElementContext(ecId.Value);
                        scanResult.UIFramework = frameworkInfo?.Item2 ?? "Unknown";

                        // Convert root element
                        scanResult.RootElement = ConvertToElementInfo(elementContext.Element);

                        // Collect scan results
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
                if (_selectAction == null) return null;

                // Use SelectAction to get element at point
                var element = _selectAction.GetElementAtPoint(x, y);
                
                return element != null ? ConvertToElementInfo(element) : null;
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
                // Capture the element tree
                var ecId = CaptureAction.SetTestModeDataContext(processId, Axe.Windows.Actions.Enums.DataContextMode.Test, TreeViewMode.Control);
                
                if (ecId.HasValue)
                {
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
            var result = new ElementScanResult();

            try
            {
                // Implementation would use Axe.Windows to find and scan specific element
                // This is a simplified placeholder
                throw new NotImplementedException("ScanElementAsync by RuntimeId not yet implemented");
            }
            catch (Exception ex)
            {
                OnErrorOccurred(new Events.ErrorEventArgs(ex, "Error scanning element"));
            }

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

            // TODO: Implement actual event monitoring using Axe.Windows event recording
            // This would involve:
            // 1. Starting UI Automation event listeners
            // 2. Hooking into focus change events
            // 3. Monitoring element structure changes
        }
    }

    public void StopLiveMonitoring()
    {
        lock (_lockObject)
        {
            if (!_isMonitoring) return;

            _isMonitoring = false;
            _monitoredProcessId = 0;

            // TODO: Stop event listeners
        }
    }

    #endregion

    #region Events

    public event EventHandler<ElementChangedEventArgs>? ElementChanged;
    public event EventHandler<FocusChangedEventArgs>? FocusChanged;
    public event EventHandler<ScanCompletedEventArgs>? ScanCompleted;
    public event EventHandler<Events.ErrorEventArgs>? ErrorOccurred;

    private void OnElementChanged(ElementChangedEventArgs e) => ElementChanged?.Invoke(this, e);
    private void OnFocusChanged(FocusChangedEventArgs e) => FocusChanged?.Invoke(this, e);
    private void OnScanCompleted(ScanCompletedEventArgs e) => ScanCompleted?.Invoke(this, e);
    private void OnErrorOccurred(Events.ErrorEventArgs e) => ErrorOccurred?.Invoke(this, e);

    #endregion

    #region Helper Methods

    private ElementInfo ConvertToElementInfo(A11yElement element, bool includeChildren = false, int currentDepth = 0, int maxDepth = 0)
    {
        var info = new ElementInfo
        {
            RuntimeId = element.RuntimeId,
            Name = element.Name ?? string.Empty,
            AutomationId = element.AutomationId ?? string.Empty,
            ControlType = element.ControlTypeId.ToString(),
            LocalizedControlType = element.LocalizedControlType ?? string.Empty,
            ClassName = element.ClassName ?? string.Empty,
            Framework = element.Framework ?? string.Empty,
            ProcessId = element.ProcessId,
            IsEnabled = element.IsEnabled,
            IsOffscreen = element.IsOffScreen,
            IsKeyboardFocusable = element.IsKeyboardFocusable
        };

        // Bounding rectangle
        if (element.BoundingRectangle != null)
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

    private void CollectScanResults(A11yElement element, ScanResult scanResult)
    {
        if (element == null) return;

        scanResult.TotalElements++;

        // Process scan results if available
        if (element.ScanResults?.Items != null)
        {
            foreach (var scanResultItem in element.ScanResults.Items)
            {
                var error = new AccessibilityError
                {
                    RuleId = scanResultItem.Rule.ToString(),
                    RuleDescription = scanResultItem.Description ?? string.Empty,
                    Message = scanResultItem.Message ?? string.Empty,
                    HelpUrl = scanResultItem.HelpUrl?.OriginalString ?? string.Empty,
                    Element = ConvertToElementInfo(element)
                };

                if (scanResultItem.Status == ScanStatus.Fail)
                {
                    error.Severity = "Error";
                    scanResult.Errors.Add(error);
                    scanResult.ErrorCount++;
                }
                else if (scanResultItem.Status == ScanStatus.ScanNotSupported)
                {
                    error.Severity = "Warning";
                    scanResult.Warnings.Add(error);
                    scanResult.WarningCount++;
                }
                else if (scanResultItem.Status == ScanStatus.Pass)
                {
                    scanResult.PassCount++;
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
        
        _selectAction = null;
        _disposed = true;
    }

    #endregion
}
