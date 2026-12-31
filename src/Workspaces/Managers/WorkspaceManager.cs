// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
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
    // - WorkspaceManager.AutoLayout.cs - auto geometry resolution for windows declared with auto coordinates
    // - WorkspaceManager.Events.cs - related to events this class raises
    // - WorkspaceManager.Panes.cs - related to operations on Panes
    // - WorkspaceManager.Subscribers.cs - related to events this class subscribes to

    /// <summary>
    /// Manages the windows and panes of a workspace, including their geometry, state, and
    /// the events raised as they change.
    /// </summary>
    public partial class WorkspaceManager : ObservableObject
    {
        /// <summary>
        /// The coordinate used to park a floating window's OS host off-screen while the window is
        /// minimized or hidden. The value follows the classic Win32 convention of placing a window
        /// far outside any screen so that it stays alive but out of sight.
        /// </summary>
        private const Int32 OffscreenPosition = -32000;

        /// <summary>
        /// The maximum z-index value before z-index values are renormalized to a dense sequence.
        /// </summary>
        private const Int32 ZIndexRenormalizeThreshold = 1000;

        /// <summary>Mutatable backing field for <see cref="MinimizedWindows"/>.</summary>
        private readonly ObservableCollection<WorkspaceWindowViewModel> minimizedWindows = [];

        /// <summary>
        /// The on-screen bounds of each floating window whose OS host is parked off-screen, keyed
        /// by the window. The bounds are captured when the host is parked and restore it when the
        /// window is shown, restored, or previewed again.
        /// </summary>
        private readonly Dictionary<WorkspaceWindowViewModel, Rect> parkedBounds = [];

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
            this.MinimizedWindows = new ReadOnlyObservableCollection<WorkspaceWindowViewModel>(this.minimizedWindows);
            this.Windows = new ReadOnlyObservableCollection<WorkspaceWindowViewModel>(this.windows);
            this.windows.CollectionChanged += this.OnWindowsChanged;
            this.WindowMonitor = new(this.HookPane, this.UnhookPane);
            this.WindowMonitor.Monitor(this.windows);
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

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/>s that are currently hidden from the canvas.
        /// </summary>
        /// <remarks>
        /// A window is hidden when its <see cref="WorkspaceWindowViewModel.IsHidden"/> flag is set.
        /// Panes have no hidden state of their own; a pane is hidden only while its containing
        /// window is hidden.
        /// </remarks>
        public IEnumerable<WorkspaceWindowViewModel> HiddenWindows => this.Windows.Where(window => window.IsHidden);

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

            window.Manager = this;
            this.windows.Add(window);
            this.ResolveAutoLayout(window);
            this.HookWindow(window);
            this.OnWindowCreated(new WindowCreatedEventArgs(window));
            return true;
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
        /// <see cref="WorkspaceWindowViewModel.MinimumRelativeSize"/>) when the canvas size is known; otherwise the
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
            // close handler does not close the window's panes.
            window.IsFloating = false;

            Size canvasSize = this.WorkspaceSizeProvider?.Invoke() ?? default;
            Boolean canPreserveSize = canvasSize.Width > 0
                && canvasSize.Height > 0
                && floatingSize.Width > 0
                && floatingSize.Height > 0;

            if (canPreserveSize)
            {
                window.Width = Math.Clamp(floatingSize.Width / canvasSize.Width, WorkspaceWindowViewModel.MinimumRelativeSize, 1.0);
                window.Height = Math.Clamp(floatingSize.Height / canvasSize.Height, WorkspaceWindowViewModel.MinimumRelativeSize, 1.0);
            }

            // Keep the window fully inside the workspace.
            window.X = Math.Min(window.X, 1.0 - window.Width);
            window.Y = Math.Min(window.Y, 1.0 - window.Height);

            // Release the OS host's claims on the window's content before activation. Activation
            // can synchronously force a layout pass (for example, a WindowActivating subscriber that
            // scrolls an ItemsControl into view), which applies the canvas's WorkspaceWindow
            // template; that template's ContentPresenter throws if a pane's content still has a
            // visual parent, so each hosted pane content is detached from the host first. In
            // Avalonia 12 a control's logical parent is only assigned while it has none, so the
            // stale host's ContentPresenters would otherwise keep the logical parenting and leave
            // the content with a broken parent chain that fails implicit theme lookup.
            if (child is AvaloniaWindowAdapter adapter)
            {
                foreach (WindowPaneViewModel pane in window.Tabs)
                {
                    if (pane.Context is Visual content && content.GetVisualParent() is ContentPresenter presenter)
                    {
                        presenter.Content = null;
                    }
                }

                foreach (StyledElement element in adapter.Window.GetSelfAndVisualDescendants())
                {
                    element.DataContext = null;
                }
            }

            child?.Close();

            _ = this.ActivateWindow(window);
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
        /// Closes a <see cref="WorkspaceWindowViewModel"/> and removes it from the current instance.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to close.</param>
        /// <returns><c>true</c> if the window was closed; otherwise <c>false</c>.</returns>
        public Boolean CloseWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            List<WindowPaneViewModel> panes = [.. window.Tabs];

            if (panes.Any(pane => pane.DisableClose))
            {
                return false;
            }

            Workspaces.Events.WindowClosingEventArgs closingArgs = new(window);
            this.OnWindowClosing(closingArgs);

            if (closingArgs.Cancel || WorkspaceManager.RaisePaneBeforeEvents(panes, (pane) => new PaneClosingEventArgs(pane), this.OnPaneClosing))
            {
                return false;
            }

            if (!this.windows.Remove(window))
            {
                return false;
            }

            window.IsPreviewing = false;
            window.Manager = null;

            this.UnhookWindow(window);

            // Detach the tabs after the window is unhooked so a close request raised during
            // detach cannot re-enter this method.
            foreach (WindowPaneViewModel pane in panes)
            {
                _ = window.RemoveTab(pane);
            }

            if (this.ActiveWindow == window)
            {
                this.ActiveWindow = null;
            }

            WorkspaceManager.RaisePaneAfterEvents(panes, (pane) => new PaneClosedEventArgs(pane), this.OnPaneClosed);
            this.OnWindowClosed(new WindowClosedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Removes a <see cref="WorkspaceWindowViewModel"/> from the current instance without
        /// closing it or its panes and without raising any window events.
        /// </summary>
        /// <remarks>
        /// The window's panes remain open and continue to reference the window; the window simply
        /// stops being owned by the current instance. This is the source-side half of a
        /// cross-workspace move (see <see cref="MoveWindow(WorkspaceWindowViewModel, WorkspaceManager)"/>);
        /// pair it with <see cref="AddWindow"/> on the target instance. Because no events are raised,
        /// callers that need a cancellable check or a notification should use
        /// <see cref="MoveWindow(WorkspaceWindowViewModel, WorkspaceManager)"/>, which raises
        /// <see cref="WindowMoving"/> and <see cref="WindowMoved"/>.
        /// </remarks>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to release.</param>
        /// <returns><c>true</c> if the window was released; otherwise <c>false</c>.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public Boolean ReleaseWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window))
            {
                return false;
            }

            if (!this.windows.Remove(window))
            {
                return false;
            }

            window.IsPreviewing = false;
            window.Manager = null;

            this.UnhookWindow(window);

            if (this.ActiveWindow == window)
            {
                this.ActiveWindow = null;
            }

            return true;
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

            // A fresh host starts on-screen; discard any bounds saved while this window was parked
            // from an earlier floating session so the new host is not sent back to them.
            _ = this.parkedBounds.Remove(window);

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
            // window is being attached back, <see cref="WorkspaceWindowViewModel.Floating"/>
            // is cleared before the host closes, so this path is skipped.
            child.Closing += (sender, closingEventArgs) =>
            {
                if (closingEventArgs.CloseReason == WindowCloseReason.WindowClosing && window.IsFloating)
                {
                    if (window.Tabs.Any(pane => pane.DisableClose))
                    {
                        closingEventArgs.Cancel = true;
                        return;
                    }

                    // Clear the floating flag before closing panes so the canvas does not re-add
                    // the window and the emptied window's close does not re-enter this handler.
                    window.IsFloating = false;

                    foreach (WindowPaneViewModel pane in window.Tabs.ToList())
                    {
                        if (pane.CloseCommand.CanExecute(null))
                        {
                            pane.CloseCommand.Execute(null);
                        }
                    }
                }
            };

            // Detach the window from the canvas before the floating host's WorkspaceWindow
            // <see cref="WorkspaceWindow"/> template instantiates. In Avalonia 12 a control's logical
            // parent is only assigned while it has none, so the pane content must be released by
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
        /// Hides a <see cref="WorkspaceWindowViewModel"/> from the canvas while keeping it in the workspace.
        /// </summary>
        /// <remarks>
        /// If the <see cref="WindowHiding"/> event is cancelled, the window is not hidden.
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

            WindowHidingEventArgs hidingArgs = new(window);
            this.OnWindowHiding(hidingArgs);

            if (hidingArgs.Cancel)
            {
                return false;
            }

            window.IsHidden = true;
            this.OnWindowHidden(new WindowHiddenEventArgs(window));
            return true;
        }

        /// <summary>
        /// Maximizes a <see cref="WorkspaceWindowViewModel"/>, filling the canvas and remembering its prior bounds.
        /// </summary>
        /// <remarks>
        /// Maximizing also activates the window, bringing it to the front of the z-order so it is
        /// never maximized behind another window.
        /// </remarks>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to maximize.</param>
        /// <returns><c>true</c> if the window was maximized; otherwise <c>false</c>.</returns>
        public Boolean MaximizeWindow(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (!this.windows.Contains(window) || window.State == WorkspaceWindowState.Maximized)
            {
                return false;
            }

            List<WindowPaneViewModel> panes = [.. window.Tabs];
            WindowMaximizingEventArgs maximizingArgs = new(window);
            this.OnWindowMaximizing(maximizingArgs);

            if (maximizingArgs.Cancel || WorkspaceManager.RaisePaneBeforeEvents(panes, (pane) => new PaneMaximizingEventArgs(pane), this.OnPaneMaximizing))
            {
                return false;
            }

            this.restoredBounds[window] = window.Bounds;
            window.State = WorkspaceWindowState.Maximized;
            window.SetBounds(0, 0, 1, 1);
            _ = this.ActivateWindow(window);
            WorkspaceManager.RaisePaneAfterEvents(panes, (pane) => new PaneMaximizedEventArgs(pane), this.OnPaneMaximized);
            this.OnWindowMaximized(new WindowMaximizedEventArgs(window));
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

            if (!this.windows.Contains(window) || window.State == WorkspaceWindowState.Minimized)
            {
                return false;
            }

            List<WindowPaneViewModel> panes = [.. window.Tabs];
            WindowMinimizingEventArgs minimizingArgs = new(window);
            this.OnWindowMinimizing(minimizingArgs);

            if (minimizingArgs.Cancel || WorkspaceManager.RaisePaneBeforeEvents(panes, (pane) => new PaneMinimizingEventArgs(pane), this.OnPaneMinimizing))
            {
                return false;
            }

            window.State = WorkspaceWindowState.Minimized;
            this.minimizedWindows.Add(window);
            this.OnPropertyChanged(nameof(this.ShouldShowMinimizedWindows));
            WorkspaceManager.RaisePaneAfterEvents(panes, (pane) => new PaneMinimizedEventArgs(pane), this.OnPaneMinimized);
            this.OnWindowMinimized(new WindowMinimizedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Moves a <see cref="WorkspaceWindowViewModel"/> to a new workspace-relative position, keeping it on the canvas.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to move.</param>
        /// <param name="x">The requested X coordinate, or <c>null</c> to make the X coordinate <c>auto</c>.</param>
        /// <param name="y">The requested Y coordinate, or <c>null</c> to make the Y coordinate <c>auto</c>.</param>
        /// <returns><c>true</c> if the window was moved; otherwise <c>false</c>.</returns>
        /// <remarks>
        /// An explicit coordinate takes manual control of that axis and clears its <c>auto</c>
        /// flag. A <c>null</c> coordinate re-enables <c>auto</c> and is resolved immediately to
        /// the leftmost (for X) or topmost (for Y) position that does not overlap another
        /// window in the workspace.
        /// </remarks>
        public Boolean MoveWindow(WorkspaceWindowViewModel window, Double? x, Double? y)
        {
            ArgumentNullException.ThrowIfNull(window);

            List<WindowPaneViewModel> panes = [.. window.Tabs];
            WindowMovingEventArgs movingArgs = new(window);
            this.OnWindowMoving(movingArgs);

            if (movingArgs.Cancel || WorkspaceManager.RaisePaneBeforeEvents(panes, (pane) => new PaneMovingEventArgs(pane, window, window, null), this.OnPaneMoving))
            {
                return false;
            }

            if (x is null)
            {
                window.IsAutoX = true;
            }
            else
            {
                window.IsAutoX = false;

                // An auto-width window extends to the right edge, so it can move anywhere that
                // leaves at least the minimum relative width; a fixed window is bounded by its
                // own width.
                Double maxX = window.IsAutoWidth ? 1 - WorkspaceWindowViewModel.MinimumRelativeSize : 1 - window.Width;
                window.X = Math.Clamp(x.Value, 0, maxX);
            }

            if (y is null)
            {
                window.IsAutoY = true;
            }
            else
            {
                window.IsAutoY = false;
                Double maxY = window.IsAutoHeight ? 1 - WorkspaceWindowViewModel.MinimumRelativeSize : 1 - window.Height;
                window.Y = Math.Clamp(y.Value, 0, maxY);
            }

            this.ResolveAutoLayout(window);
            WorkspaceManager.RaisePaneAfterEvents(panes, (pane) => new PaneMovedEventArgs(pane, window, window, null), this.OnPaneMoved);
            this.OnWindowMoved(new WindowMovedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Moves a <see cref="WorkspaceWindowViewModel"/> from the current instance to another
        /// <see cref="WorkspaceManager"/>, keeping the window and its panes open.
        /// </summary>
        /// <remarks>
        /// If the window is floating, it is first attached to the current canvas so its OS host is
        /// closed and its pixel size is converted to workspace-relative coordinates. A minimized
        /// window is restored before the move so it does not remain in the source taskbar. The
        /// current instance raises <see cref="WindowMoving"/> (which may cancel the move) before any
        /// change and <see cref="WindowMoved"/> after the window is owned by the target instance;
        /// the target instance raises <see cref="WindowCreated"/> for the transferred window and
        /// activates it.
        /// </remarks>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to move.</param>
        /// <param name="target">The <see cref="WorkspaceManager"/> that will own the window.</param>
        /// <returns><c>true</c> if the window was moved; otherwise <c>false</c>.</returns>
        public Boolean MoveWindow(WorkspaceWindowViewModel window, WorkspaceManager target)
        {
            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(target);

            if (!this.windows.Contains(window) || ReferenceEquals(this, target) || target.windows.Contains(window))
            {
                return false;
            }

            WindowMovingEventArgs movingArgs = new(window);
            this.OnWindowMoving(movingArgs);

            if (movingArgs.Cancel)
            {
                return false;
            }

            if (window.IsFloating)
            {
                this.AttachWindow(window);
            }

            if (window.State == WorkspaceWindowState.Minimized)
            {
                _ = this.RestoreWindow(window);
            }

            if (!this.ReleaseWindow(window))
            {
                return false;
            }

            _ = target.AddWindow(window);
            _ = target.ActivateWindow(window);

            this.OnWindowMoved(new WindowMovedEventArgs(window));
            return true;
        }

        /// <summary>
        /// Resizes a <see cref="WorkspaceWindowViewModel"/> to a new workspace-relative size, keeping it on the canvas.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to resize.</param>
        /// <param name="width">The requested width, or <c>null</c> to make the width <c>auto</c>.</param>
        /// <param name="height">The requested height, or <c>null</c> to make the height <c>auto</c>.</param>
        /// <returns><c>true</c> if the window was resized; otherwise <c>false</c>.</returns>
        /// <remarks>
        /// An explicit dimension takes manual control of that axis and clears its <c>auto</c>
        /// flag. A <c>null</c> dimension re-enables <c>auto</c>: an <c>auto</c> width extends to
        /// the right edge of the workspace and an <c>auto</c> height extends to the bottom edge,
        /// tracking the workspace as it is resized. If the change leaves more than one
        /// <c>auto</c> dimension in the window's row or column, the balance fallback applies.
        /// </remarks>
        public Boolean ResizeWindow(WorkspaceWindowViewModel window, Double? width, Double? height)
        {
            ArgumentNullException.ThrowIfNull(window);

            List<WindowPaneViewModel> panes = [.. window.Tabs];
            WindowResizingEventArgs resizingArgs = new(window);
            this.OnWindowResizing(resizingArgs);

            if (resizingArgs.Cancel || WorkspaceManager.RaisePaneBeforeEvents(panes, (pane) => new PaneResizingEventArgs(pane), this.OnPaneResizing))
            {
                return false;
            }

            if (width is null)
            {
                window.IsAutoWidth = true;
            }
            else
            {
                window.IsAutoWidth = false;
                window.Width = Math.Clamp(width.Value, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - window.X);
            }

            if (height is null)
            {
                window.IsAutoHeight = true;
            }
            else
            {
                window.IsAutoHeight = false;
                window.Height = Math.Clamp(height.Value, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - window.Y);
            }

            this.ResolveAutoLayout(window);
            WorkspaceManager.RaisePaneAfterEvents(panes, (pane) => new PaneResizedEventArgs(pane), this.OnPaneResized);
            this.OnWindowResized(new Events.WindowResizedEventArgs(window));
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

            if (!this.windows.Contains(window) || window.State == WorkspaceWindowState.Normal)
            {
                return false;
            }

            List<WindowPaneViewModel> panes = [.. window.Tabs];
            WindowRestoringEventArgs restoringArgs = new(window);
            this.OnWindowRestoring(restoringArgs);

            if (restoringArgs.Cancel || WorkspaceManager.RaisePaneBeforeEvents(panes, (pane) => new PaneRestoringEventArgs(pane), this.OnPaneRestoring))
            {
                return false;
            }

            // Stop showing the window as a hover preview so it transitions to a fully
            // interactive, opaque window at its restore location.
            window.IsPreviewing = false;

            Rect? restored = this.restoredBounds.TryGetValue(window, out Rect saved) ? saved : null;
            _ = this.restoredBounds.Remove(window);
            window.State = WorkspaceWindowState.Normal;
            _ = this.minimizedWindows.Remove(window);
            this.OnPropertyChanged(nameof(this.ShouldShowMinimizedWindows));

            if (restored is not null)
            {
                window.SetBounds(restored.Value.X, restored.Value.Y, restored.Value.Width, restored.Value.Height);
            }

            WorkspaceManager.RaisePaneAfterEvents(panes, (pane) => new PaneRestoredEventArgs(pane), this.OnPaneRestored);
            this.OnWindowRestored(new WindowRestoredEventArgs(window));
            return true;
        }

        /// <summary>
        /// Shows all floating windows associated with the current instance.
        /// </summary>
        public void ShowAllWindows()
        {
            this.WindowManager.ShowAll();
        }

        /// <summary>
        /// Shows a previously hidden <see cref="WorkspaceWindowViewModel"/> on the canvas.
        /// </summary>
        /// <remarks>
        /// If the <see cref="WindowShowing"/> event is cancelled, the window is not shown.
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

            WindowShowingEventArgs showingArgs = new(window);
            this.OnWindowShowing(showingArgs);

            if (showingArgs.Cancel)
            {
                return false;
            }

            window.IsHidden = false;
            this.OnWindowShown(new WindowShownEventArgs(window));
            return true;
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
            WindowPaneViewModel? activePane = sourceWindow.Selected;
            List<WindowPaneViewModel> panes = [.. sourceWindow.Tabs];

            if (!this.RaiseWindowStacking(sourceWindow, panes))
            {
                return;
            }

            foreach (WindowPaneViewModel pane in panes)
            {
                _ = this.RemovePane(pane);
                pane.PreferredWindowId = targetWindow.Id;
                _ = this.AddPane(pane);
            }

            if (activePane is not null)
            {
                targetWindow.Selected = activePane;
            }

            _ = this.ActivateWindow(targetWindow);

            // If stacking emptied the source window, the workspace closes it; if it was
            // floating, the window closed handler closes its OS host.

            this.RaiseWindowStacked(sourceWindow, panes);
        }

        /// <summary>
        /// Updates the visibility of the floating OS window that hosts the specified window.
        /// </summary>
        /// <remarks>
        /// The child window is parked off-screen (through its position rather than by minimizing or
        /// hiding it) when the window is minimized and not being previewed or is hidden, and returned
        /// to its saved bounds when the window is restored, shown, or previewed from the taskbar.
        /// Parking off-screen rather than hiding keeps the host owned by the main window: hiding it
        /// clears the host's owner, which detaches it from the main window so it survives the main
        /// window's close and keeps the process alive. Parking rather than minimizing keeps Windows
        /// from showing the taskbar-less host as a thumbnail in the corner of the screen.
        /// </remarks>
        /// <param name="window">The floating <see cref="WorkspaceWindowViewModel"/> whose OS host to update.</param>
        private void UpdateFloatingWindowVisibility(WorkspaceWindowViewModel window)
        {
            IWindow? child = this.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            if (child is not { } childWindow)
            {
                return;
            }

            Boolean shouldBeParked = (window.State == WorkspaceWindowState.Minimized && !window.IsPreviewing)
                || window.IsHidden;

            if (shouldBeParked)
            {
                if (!this.parkedBounds.ContainsKey(window))
                {
                    // A maximized host cannot be repositioned reliably, so return it to a normal
                    // state before parking it; like the minimize behavior this replaces, the
                    // maximized state is not preserved across the hide.
                    if (childWindow.WindowState == WindowState.Maximized)
                    {
                        childWindow.WindowState = WindowState.Normal;
                    }

                    this.parkedBounds[window] = new Rect(
                        childWindow.Position.X,
                        childWindow.Position.Y,
                        childWindow.Width,
                        childWindow.Height);
                }

                childWindow.Position = new PixelPoint(OffscreenPosition, OffscreenPosition);

                // Minimizing moved focus away from the host through the OS; parking leaves the host
                // focused while it is out of sight, so hand focus back to the main window. Only when
                // the host itself is active, so toggling visibility from another window (for example
                // the workspace manager) does not steal focus from it.
                if (childWindow.IsActive && this.WindowManager.MainWindow is { } mainWindow)
                {
                    mainWindow.Activate();
                }
            }
            else if (this.parkedBounds.Remove(window, out Rect parked))
            {
                childWindow.Position = new PixelPoint((Int32)parked.X, (Int32)parked.Y);
                childWindow.Width = parked.Width;
                childWindow.Height = parked.Height;
            }
        }

        /// <summary>
        /// Synchronizes <see cref="WorkspaceWindowViewModel.IsActive"/> with the active window.
        /// </summary>
        /// <param name="oldValue">The previous active window, or <c>null</c>.</param>
        /// <param name="newValue">The new active window, or <c>null</c>.</param>
        partial void OnActiveWindowChanged(WorkspaceWindowViewModel? oldValue, WorkspaceWindowViewModel? newValue)
        {
            if (!ReferenceEquals(oldValue, newValue))
            {
                oldValue?.IsActive = false;
                newValue?.IsActive = true;
            }
        }
    }
}
