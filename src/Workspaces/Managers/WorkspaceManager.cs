// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using Meringue.Workspaces.Controls;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.Services;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Managers
{
    // This is a huge class (about 25% of the entire assembly) and is split across multiple files.  See also:
    // - WorkspaceManager.cs (this file) - the public API
    // - WorkspaceManager.Events.cs - related to events this class raises
    // - WorkspaceManager.Panes.cs - related to operations on Panes
    // - WorkspaceManager.Subscribers.cs - related to events this class subscribes to

    /// <summary>
    /// Defines the view model for use with <see cref="WorkspaceControl"/>.
    /// </summary>
    public partial class WorkspaceManager : ObservableObject
    {
        /// <summary>
        /// The minimum workspace-relative size of a window.
        /// </summary>
        private const Double MinimumWindowRelativeSize = 0.1;

        /// <summary>
        /// The maximum z-index value before z-index values are renormalized to a dense sequence.
        /// </summary>
        private const Int32 ZIndexRenormalizeThreshold = 1000;

        /// <summary>Mutatable backing field for <see cref="MinimizedWindows"/>.</summary>
        private readonly ObservableCollection<WorkspaceWindowViewModel> minimizedWindows = [];

        /// <summary>
        /// The pre-maximize bounds of each maximized window, keyed by the window.
        /// </summary>
        private readonly Dictionary<WorkspaceWindowViewModel, Rect> restoredBounds = [];

        /// <summary>Mutatable backing field for <see cref="Windows"/>.</summary>
        private readonly ObservableCollection<WorkspaceWindowViewModel> windows = [];

        /// <summary>
        /// Gets or sets the currently active <see cref="WorkspaceWindowViewModel"/> in this workspace.
        /// </summary>
        [ObservableProperty]
        private WorkspaceWindowViewModel? activeWindow;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkspaceManager"/> class.
        /// </summary>
        public WorkspaceManager()
        {
            this.hiddenPanes.CollectionChanged += this.OnHiddenItemsChanged;
            this.panes.CollectionChanged += this.OnItemsChanged;
            this.Items = new ReadOnlyObservableCollection<WindowPaneViewModel>(this.panes);
            this.MinimizedWindows = new ReadOnlyObservableCollection<WorkspaceWindowViewModel>(this.minimizedWindows);
            this.Windows = new ReadOnlyObservableCollection<WorkspaceWindowViewModel>(this.windows);
            this.windows.CollectionChanged += this.OnWindowsChanged;
            this.WindowMonitor = new(this.HookPane, this.UnhookPane);
            this.WindowMonitor.Monitor(this.windows);
        }

        /// <summary>
        /// Occurs when the contents of the <see cref="HiddenPanes"/> collection change.
        /// </summary>
        /// <remarks>
        /// The event is raised whenever items are added to, removed from, or replaced
        /// within the <see cref="HiddenPanes"/> collection. It mirrors the behavior of
        /// the <see cref="ObservableCollection{T}.CollectionChanged"/> event on the
        /// private backing collection.
        /// </remarks>
        public event NotifyCollectionChangedEventHandler? HiddenItemsChanged
        {
            add => this.hiddenPanes.CollectionChanged += value;
            remove => this.hiddenPanes.CollectionChanged -= value;
        }

        /// <summary>
        /// Occurs when the contents of the <see cref="Items"/> collection change.
        /// </summary>
        /// <remarks>
        /// The event is raised whenever items are added to, removed from, or replaced
        /// within the <see cref="Items"/> collection. It mirrors the behavior of
        /// the <see cref="ObservableCollection{T}.CollectionChanged"/> event on the
        /// private backing collection.
        /// </remarks>
        public event NotifyCollectionChangedEventHandler? ItemsChanged
        {
            add => this.panes.CollectionChanged += value;
            remove => this.panes.CollectionChanged -= value;
        }

        /// <summary>
        /// Occurs when the contents of the <see cref="Windows"/> collection change.
        /// </summary>
        /// <remarks>
        /// The event is raised whenever windows are added to, removed from, or replaced
        /// within the <see cref="Windows"/> collection. It mirrors the behavior of the
        /// <see cref="ObservableCollection{T}.CollectionChanged"/> event on the private
        /// backing collection.
        /// </remarks>
        public event NotifyCollectionChangedEventHandler? WindowsChanged
        {
            add => this.windows.CollectionChanged += value;
            remove => this.windows.CollectionChanged -= value;
        }

        /// <summary>
        /// Gets the id of the current instance.
        /// </summary>
        public String Id { get; init; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Gets the list of <see cref="WorkspaceWindowViewModel"/>s currently on the workspace canvas.
        /// </summary>
        public ReadOnlyObservableCollection<WorkspaceWindowViewModel> Windows { get; }

        /// <summary>
        /// Gets the list of <see cref="WorkspaceWindowViewModel"/>s that are currently minimized and represented by the <see cref="Workspaces.Controls.Taskbar"/>.
        /// </summary>
        public ReadOnlyObservableCollection<WorkspaceWindowViewModel> MinimizedWindows { get; }

        /// <summary>
        /// Gets a value indicating whether the <see cref="MinimizedWindows"/> taskbar should be displayed.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)] // Used to enable the UI display of the minimized windows taskbar.
        public Boolean ShouldShowMinimizedWindows => this.MinimizedWindows.Count > 0;

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/>s that are currently floating in their own OS window.
        /// </summary>
        /// <remarks>
        /// All windows (attached and floating) are owned by the current instance; a window is
        /// floating when its <see cref="WorkspaceWindowViewModel.IsFloating"/> flag is set.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public IEnumerable<WorkspaceWindowViewModel> FloatingWindows => this.Windows.Where(window => window.IsFloating);

        /// <summary>Gets or sets the manager for floating windows.</summary>
        // TODO: Refactor so this is private instead of internal.
        internal WindowManager WindowManager { get; set; } = new(new AvaloniaWindowFactory());

        /// <summary>
        /// Gets or sets a function that reports the current pixel size of the workspace canvas.
        /// </summary>
        /// <remarks>
        /// Set by <see cref="WorkspaceControl"/> so that a floating window's pixel size can be
        /// converted to workspace-relative coordinates when the window is attached back to the
        /// canvas. When <c>null</c>, attached windows fall back to the floating window's own
        /// relative size.
        /// </remarks>
        internal Func<Size>? WorkspaceSizeProvider { get; set; }

        /// <summary>
        /// Gets the <see cref="Workspaces.Services.WindowMonitor"/> used to monitor for <see cref="WindowPaneViewModel"/>
        /// changes within the <see cref="Windows"/> collection.
        /// </summary>
        private WindowMonitor WindowMonitor { get; }

        /// <summary>
        /// Adds a <see cref="WorkspaceWindowViewModel"/> to the current instance.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to add.</param>
        /// <returns><c>true</c> if the window was added; otherwise <c>false</c>.</returns>
        public Boolean AddWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (this.windows.Contains(window))
            {
                return false;
            }

            this.windows.Add(window);
            this.HookWindow(window);
            this.OnWindowCreated(new WindowCreatedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Closes a <see cref="WorkspaceWindowViewModel"/> and removes it from the current instance.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to close.</param>
        /// <returns><c>true</c> if the window was closed; otherwise <c>false</c>.</returns>
        public Boolean CloseWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            List<WindowPaneViewModel> items = [.. window.Tabs];

            if (items.Any(item => item.DisableClose))
            {
                return false;
            }

            Workspaces.Events.WindowClosingEventArgs closingArgs = new(window);
            this.OnWindowClosing(closingArgs);

            if (closingArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneClosingEventArgs(item), this.OnPaneClosing))
            {
                return false;
            }

            if (!this.windows.Remove(window))
            {
                return false;
            }

            window.IsPreviewing = false;

            this.UnhookWindow(window);

            // Detach the tabs after the window is unhooked so a close request raised during
            // detach cannot re-enter this method.
            foreach (WindowPaneViewModel item in items)
            {
                _ = window.RemoveTab(item);
            }

            if (this.ActiveWindow == window)
            {
                this.ActiveWindow = null;
            }

            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneClosedEventArgs(item), this.OnPaneClosed);
            this.OnWindowClosed(new WindowClosedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Activates a <see cref="WorkspaceWindowViewModel"/>, bringing it to the front of the z-order.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to activate.</param>
        /// <returns><c>true</c> if the window was activated; otherwise <c>false</c>.</returns>
        public Boolean ActivateWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window))
            {
                return false;
            }

            WindowActivatingEventArgs activatingArgs = new(window);
            this.OnWindowActivating(activatingArgs);

            if (activatingArgs.Cancel)
            {
                return false;
            }

            Int32 maxZIndex = this.windows.Max(w => w.ZIndex);
            window.ZIndex = maxZIndex + 1;

            if (maxZIndex >= ZIndexRenormalizeThreshold)
            {
                this.RenormalizeZIndex();
            }

            this.ActiveWindow = window;
            this.OnWindowActivated(new WindowActivatedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Minimizes a <see cref="WorkspaceWindowViewModel"/>.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to minimize.</param>
        /// <returns><c>true</c> if the window was minimized; otherwise <c>false</c>.</returns>
        public Boolean MinimizeWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window) || window.State == WindowState.Minimized)
            {
                return false;
            }

            List<WindowPaneViewModel> items = [.. window.Tabs];
            WindowMinimizingEventArgs minimizingArgs = new(window);
            this.OnWindowMinimizing(minimizingArgs);

            if (minimizingArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneMinimizingEventArgs(item), this.OnPaneMinimizing))
            {
                return false;
            }

            window.State = WindowState.Minimized;
            this.minimizedWindows.Add(window);
            this.OnPropertyChanged(nameof(this.ShouldShowMinimizedWindows));
            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneMinimizedEventArgs(item), this.OnPaneMinimized);
            this.OnWindowMinimized(new WindowMinimizedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Maximizes a <see cref="WorkspaceWindowViewModel"/>, filling the canvas and remembering its prior bounds.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to maximize.</param>
        /// <returns><c>true</c> if the window was maximized; otherwise <c>false</c>.</returns>
        public Boolean MaximizeWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window) || window.State == WindowState.Maximized)
            {
                return false;
            }

            List<WindowPaneViewModel> items = [.. window.Tabs];
            WindowMaximizingEventArgs maximizingArgs = new(window);
            this.OnWindowMaximizing(maximizingArgs);

            if (maximizingArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneMaximizingEventArgs(item), this.OnPaneMaximizing))
            {
                return false;
            }

            this.restoredBounds[window] = window.Bounds;
            window.State = WindowState.Maximized;
            window.SetBounds(0, 0, 1, 1);
            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneMaximizedEventArgs(item), this.OnPaneMaximized);
            this.OnWindowMaximized(new WindowMaximizedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Restores a <see cref="WorkspaceWindowViewModel"/> from its minimized or maximized state.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to restore.</param>
        /// <returns><c>true</c> if the window was restored; otherwise <c>false</c>.</returns>
        public Boolean RestoreWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window) || window.State == WindowState.Normal)
            {
                return false;
            }

            List<WindowPaneViewModel> items = [.. window.Tabs];
            WindowRestoringEventArgs restoringArgs = new(window);
            this.OnWindowRestoring(restoringArgs);

            if (restoringArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneRestoringEventArgs(item), this.OnPaneRestoring))
            {
                return false;
            }

            // Stop showing the window as a hover preview so it transitions to a fully
            // interactive, opaque window at its restore location.
            window.IsPreviewing = false;

            Rect? restored = this.restoredBounds.TryGetValue(window, out Rect saved) ? saved : null;
            _ = this.restoredBounds.Remove(window);
            window.State = WindowState.Normal;
            _ = this.minimizedWindows.Remove(window);
            this.OnPropertyChanged(nameof(this.ShouldShowMinimizedWindows));

            if (restored is not null)
            {
                window.SetBounds(restored.Value.X, restored.Value.Y, restored.Value.Width, restored.Value.Height);
            }

            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneRestoredEventArgs(item), this.OnPaneRestored);
            this.OnWindowRestored(new WindowRestoredEventArgs(window));
            return true;
        }

        /// <summary>
        /// Moves a <see cref="WorkspaceWindowViewModel"/> to a new workspace-relative position, keeping it on the canvas.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to move.</param>
        /// <param name="x">The requested X coordinate.</param>
        /// <param name="y">The requested Y coordinate.</param>
        /// <returns><c>true</c> if the window was moved; otherwise <c>false</c>.</returns>
        public Boolean MoveWindow(WorkspaceWindowViewModel window, Double x, Double y)
        {
            ArgumentNullException.ThrowIfNull(window);

            x = Math.Clamp(x, 0, 1 - window.Width);
            y = Math.Clamp(y, 0, 1 - window.Height);

            List<WindowPaneViewModel> items = [.. window.Tabs];
            WindowMovingEventArgs movingArgs = new(window);
            this.OnWindowMoving(movingArgs);

            if (movingArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneMovingEventArgs(item, window, window, null), this.OnPaneMoving))
            {
                return false;
            }

            window.X = x;
            window.Y = y;
            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneMovedEventArgs(item, window, window, null), this.OnPaneMoved);
            this.OnWindowMoved(new WindowMovedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Resizes a <see cref="WorkspaceWindowViewModel"/> to a new workspace-relative size, keeping it on the canvas.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to resize.</param>
        /// <param name="width">The requested width.</param>
        /// <param name="height">The requested height.</param>
        /// <returns><c>true</c> if the window was resized; otherwise <c>false</c>.</returns>
        public Boolean ResizeWindow(WorkspaceWindowViewModel window, Double width, Double height)
        {
            ArgumentNullException.ThrowIfNull(window);

            width = Math.Clamp(width, MinimumWindowRelativeSize, 1 - window.X);
            height = Math.Clamp(height, MinimumWindowRelativeSize, 1 - window.Y);

            List<WindowPaneViewModel> items = [.. window.Tabs];
            WindowResizingEventArgs resizingArgs = new(window);
            this.OnWindowResizing(resizingArgs);

            if (resizingArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneResizingEventArgs(item), this.OnPaneResizing))
            {
                return false;
            }

            window.Width = width;
            window.Height = height;
            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneResizedEventArgs(item), this.OnPaneResized);
            this.OnWindowResized(new Events.WindowResizedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Hides a <see cref="WorkspaceWindowViewModel"/> from the canvas while keeping it in the workspace.
        /// </summary>
        /// <remarks>
        /// Hiding a window raises the corresponding before/after item events for each item it hosts.
        /// If the window before event or any item before event is cancelled, the window is not hidden.
        /// </remarks>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to hide.</param>
        /// <returns><c>true</c> if the window was hidden; otherwise <c>false</c>.</returns>
        public Boolean HideWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window) || window.IsHidden)
            {
                return false;
            }

            List<WindowPaneViewModel> items = [.. window.Tabs];
            WindowHidingEventArgs hidingArgs = new(window);
            this.OnWindowHiding(hidingArgs);

            if (hidingArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneHidingEventArgs(item), this.OnPaneHiding))
            {
                return false;
            }

            window.IsHidden = true;
            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneHiddenEventArgs(item), this.OnPaneHidden);
            this.OnWindowHidden(new WindowHiddenEventArgs(window));
            return true;
        }

        /// <summary>
        /// Shows a previously hidden <see cref="WorkspaceWindowViewModel"/> on the canvas.
        /// </summary>
        /// <remarks>
        /// Showing a window raises the corresponding before/after item events for each item it hosts.
        /// If the window before event or any item before event is cancelled, the window is not shown.
        /// </remarks>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to show.</param>
        /// <returns><c>true</c> if the window was shown; otherwise <c>false</c>.</returns>
        public Boolean ShowWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window) || !window.IsHidden)
            {
                return false;
            }

            List<WindowPaneViewModel> items = [.. window.Tabs];
            WindowShowingEventArgs showingArgs = new(window);
            this.OnWindowShowing(showingArgs);

            if (showingArgs.Cancel || WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneShowingEventArgs(item), this.OnPaneShowing))
            {
                return false;
            }

            window.IsHidden = false;
            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneShownEventArgs(item), this.OnPaneShown);
            this.OnWindowShown(new WindowShownEventArgs(window));
            return true;
        }

        /// <summary>
        /// Creates a new <see cref="WorkspaceWindowViewModel"/> at a cascaded position and adds it to the workspace.
        /// </summary>
        /// <returns>The newly created <see cref="WorkspaceWindowViewModel"/>.</returns>
        public WorkspaceWindowViewModel CascadeWindows()
        {
            Int32 count = this.windows.Count;
            Double offset = count % (8 * 0.05);
            WorkspaceWindowViewModel window = new()
            {
                X = 0.1 + offset,
                Y = 0.1 + offset,
                Width = 0.5,
                Height = 0.5,
                ZIndex = count,
            };

            _ = this.AddWindow(window);
            return window;
        }

        /// <summary>
        /// Finds a <see cref="WorkspaceWindowViewModel"/> by id.
        /// </summary>
        /// <param name="windowId">The id of the <see cref="WorkspaceWindowViewModel"/> to find.</param>
        /// <returns>The <see cref="WorkspaceWindowViewModel"/> found, or <c>null</c> if no such window exists.</returns>
        public WorkspaceWindowViewModel? FindWindow(String windowId)
        {
            return String.IsNullOrWhiteSpace(windowId)
                ? null
                : this.windows.FirstOrDefault(window => window.Id == windowId);
        }

        /// <summary>
        /// Floats the specified <see cref="WorkspaceWindowViewModel"/> by hosting it in a new
        /// borderless OS window and applying the given bounds.
        /// </summary>
        /// <remarks>
        /// The window remains owned by the current instance; floating is a per-window flag plus
        /// an OS-window host window. The OS window's content is the single <see cref="WorkspaceWindow"/>
        /// for the window.
        /// </remarks>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to host in a new floating window.</param>
        /// <param name="location">The location to position the window. If <c>null</c>, the default OS location is used.</param>
        /// <param name="size">The initial size of the floating window.</param>
        /// <returns>The <see cref="IWindow"/> hosting the floated window.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public IWindow? FloatWindow(WorkspaceWindowViewModel window, PixelPoint? location, Size size)
        {
            ArgumentNullException.ThrowIfNull(window);

            IWindow child = this.WindowManager.CreateWindow();
            child.Width = size.Width;
            child.Height = size.Height;
            child.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            child.ShowInTaskbar = false;

            if (location is not null)
            {
                child.WindowStartupLocation = WindowStartupLocation.Manual;
                child.Position = location.Value;
            }

            // Closing the floating OS window closes the window and its panes. When the
            // window is being docked back (attach), <see cref="WorkspaceWindowViewModel.Floating"/>
            // is cleared before the host closes, so this path is skipped.
            child.Closing += (sender, closingEventArgs) =>
            {
                if (closingEventArgs.CloseReason == WindowCloseReason.WindowClosing && window.IsFloating)
                {
                    if (window.Tabs.Any(item => item.DisableClose))
                    {
                        closingEventArgs.Cancel = true;
                        return;
                    }

                    // Clear the floating flag before closing items so the canvas does not re-add
                    // the window and the emptied window's close does not re-enter this handler.
                    window.IsFloating = false;

                    foreach (WindowPaneViewModel item in window.Tabs.ToList())
                    {
                        if (item.CloseCommand.CanExecute(null))
                        {
                            item.CloseCommand.Execute(null);
                        }
                    }
                }
            };

            // Detach the window from the canvas before the floating host's WorkspaceWindow
            // <see cref="WorkspaceWindow"/> template instantiates. In Avalonia 12 a control's logical
            // parent is only assigned while it has none, so the item content must be released by
            // the canvas's <see cref="WorkspaceWindow"/> before the host re-hosts it; otherwise the
            // stale template's ContentPresenter keeps the logical parenting and the content is
            // left with a broken parent chain that fails implicit theme lookup.
            window.IsFloating = true;
            child.Content = window;
            child.DataContext = window;
            child.Show(this.WindowManager.MainWindow);
            return child;
        }

        /// <summary>
        /// Shows all floating windows associated with the current instance.
        /// </summary>
        public void ShowAllWindows()
        {
            this.WindowManager.ShowAll();
        }

        /// <summary>
        /// Attaches the specified floating <see cref="WorkspaceWindowViewModel"/> back onto the canvas by
        /// clearing its floating flag, closing its OS host, and repositioning it using the host's
        /// pixel size.
        /// </summary>
        /// <remarks>
        /// The window's tabs are never moved; the window simply transitions from floating to
        /// attached within the current instance. The OS host's pixel size is converted to
        /// workspace-relative coordinates (clamped to
        /// <see cref="MinimumWindowRelativeSize"/>) when the canvas size is known; otherwise the
        /// window's current relative size is preserved.
        /// </remarks>
        /// <param name="window">The floating <see cref="WorkspaceWindowViewModel"/> to attach.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void AttachWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            IWindow? child = this.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));

            // Capture the floating window's pixel size before it is closed so the re-attached
            // window can preserve it.
            Size floatingSize = child is not null ? new Size(child.Width, child.Height) : default;

            // Clear the floating flag first so the canvas re-adds the window and the OS host's
            // close handler does not close the window's items.
            window.IsFloating = false;

            Size canvasSize = this.WorkspaceSizeProvider?.Invoke() ?? default;
            Boolean canPreserveSize = canvasSize.Width > 0
                && canvasSize.Height > 0
                && floatingSize.Width > 0
                && floatingSize.Height > 0;

            if (canPreserveSize)
            {
                window.Width = Math.Clamp(floatingSize.Width / canvasSize.Width, MinimumWindowRelativeSize, 1.0);
                window.Height = Math.Clamp(floatingSize.Height / canvasSize.Height, MinimumWindowRelativeSize, 1.0);
            }

            // Keep the window fully inside the workspace.
            window.X = Math.Min(window.X, 1.0 - window.Width);
            window.Y = Math.Min(window.Y, 1.0 - window.Height);

            _ = this.ActivateWindow(window);

            // Release the OS host's claims on the window's content before it is closed so the
            // canvas's WorkspaceWindow template can reparent the hosted item content. In Avalonia 12
            // a control's logical parent is only assigned while it has none, so the stale host's
            // ContentPresenters would otherwise keep the logical parenting and leave the content
            // with a broken parent chain that fails implicit theme lookup.
            if (child is AvaloniaWindowAdapter adapter)
            {
                foreach (StyledElement element in adapter.Window.GetSelfAndVisualDescendants())
                {
                    element.DataContext = null;
                }
            }

            child?.Close();
        }

        /// <summary>
        /// Stacks the tabs of a source window onto a target window, merging the two windows
        /// into a single tab group. The target window's geometry is not changed. The tab that
        /// was selected in the source window becomes the selected tab of the merged window,
        /// and the merged window is activated.
        /// </summary>
        /// <param name="sourceWindow">The window whose tabs will be moved.</param>
        /// <param name="targetWindow">The window that will receive the source window's tabs.</param>
        private void StackWindow(WorkspaceWindowViewModel sourceWindow, WorkspaceWindowViewModel targetWindow)
        {
            WindowPaneViewModel? activeItem = sourceWindow.Selected;
            List<WindowPaneViewModel> items = [.. sourceWindow.Tabs];

            if (!this.RaiseWindowStacking(sourceWindow, items))
            {
                return;
            }

            foreach (WindowPaneViewModel item in items)
            {
                _ = this.RemovePane(item);
                WindowContext.SetPreferredTabPanelId(item, targetWindow.Id);
                _ = this.AddItem(item);
            }

            if (activeItem is not null)
            {
                targetWindow.Selected = activeItem;
            }

            _ = this.ActivateWindow(targetWindow);

            // If stacking emptied the source window, the workspace closes it; if it was
            // floating, the window closed handler closes its OS host.

            this.RaiseWindowStacked(sourceWindow, items);
        }

        /// <summary>
        /// Updates the visibility of the floating OS window that hosts the specified window.
        /// </summary>
        /// <remarks>
        /// The child window is hidden when the window is minimized and not being previewed, and
        /// re-shown (at its previous location) when the window is restored or previewed from the
        /// taskbar.
        /// </remarks>
        /// <param name="window">The floating <see cref="WorkspaceWindowViewModel"/> whose OS host to update.</param>
        private void UpdateFloatingWindowVisibility(WorkspaceWindowViewModel window)
        {
            IWindow? child = this.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            if (child is { } childWindow)
            {
                childWindow.IsVisible = window.State != WindowState.Minimized || window.IsPreviewing;
            }
        }

        /// <summary>
        /// Renormalizes the <see cref="WorkspaceWindowViewModel.ZIndex"/> values of all windows to a
        /// dense sequence (0, 1, 2, ...) preserving their relative order.
        /// </summary>
        /// <remarks>
        /// Called lazily from <see cref="ActivateWindow"/> when the maximum z-index exceeds
        /// <see cref="ZIndexRenormalizeThreshold"/> to prevent unbounded growth.
        /// </remarks>
        private void RenormalizeZIndex()
        {
            List<WorkspaceWindowViewModel> ordered = [.. this.windows.OrderBy(w => w.ZIndex)];

            for (Int32 i = 0; i < ordered.Count; i++)
            {
                ordered[i].ZIndex = i;
            }
        }
    }
}
