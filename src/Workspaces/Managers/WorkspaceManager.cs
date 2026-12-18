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
    /// <summary>
    /// Defines the view model for use with <see cref="WorkspaceControl"/>.
    /// </summary>
    public partial class WorkspaceManager : ObservableObject
    {
        /// <summary>
        /// The minimum workspace-relative size of a window.
        /// </summary>
        internal const Double MinimumWindowRelativeSize = 0.1;

        /// <summary>
        /// The maximum z-index value before z-index values are renormalized to a dense sequence.
        /// </summary>
        private const Int32 ZIndexRenormalizeThreshold = 1000;

        /// <summary>Mutatable backing field for <see cref="HiddenItems"/>.</summary>
        private readonly ObservableCollection<WindowPaneViewModel> hiddenItems = [];

        /// <summary>Mutatable backing field for <see cref="Items"/>.</summary>
        private readonly ObservableCollection<WindowPaneViewModel> items = [];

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
        /// Gets or sets the currently active <see cref="WindowPaneViewModel"/> in this workspace.
        /// </summary>
        [ObservableProperty]
        private WindowPaneViewModel? activeItem;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkspaceManager"/> class.
        /// </summary>
        public WorkspaceManager()
        {
            this.hiddenItems.CollectionChanged += this.OnHiddenItemsChanged;
            this.items.CollectionChanged += this.OnItemsChanged;
            this.Items = new ReadOnlyObservableCollection<WindowPaneViewModel>(this.items);
            this.MinimizedWindows = new ReadOnlyObservableCollection<WorkspaceWindowViewModel>(this.minimizedWindows);
            this.Windows = new ReadOnlyObservableCollection<WorkspaceWindowViewModel>(this.windows);
            this.windows.CollectionChanged += this.OnWindowsChanged;
            this.WindowMonitor = new(this.HookItem, this.UnhookItem);
            this.WindowMonitor.Monitor(this.windows);
        }

        /// <summary>
        /// Occurs when the contents of the <see cref="HiddenItems"/> collection change.
        /// </summary>
        /// <remarks>
        /// The event is raised whenever items are added to, removed from, or replaced
        /// within the <see cref="HiddenItems"/> collection. It mirrors the behavior of
        /// the <see cref="ObservableCollection{T}.CollectionChanged"/> event on the
        /// private backing collection.
        /// </remarks>
        public event NotifyCollectionChangedEventHandler? HiddenItemsChanged
        {
            add => this.hiddenItems.CollectionChanged += value;
            remove => this.hiddenItems.CollectionChanged -= value;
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
            add => this.items.CollectionChanged += value;
            remove => this.items.CollectionChanged -= value;
        }

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> has been made active.
        /// </summary>
        public event EventHandler<PaneActivatedEventArgs>? ItemActivated;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being made active
        /// </summary>
        public event EventHandler<PaneActivatingEventArgs>? ItemActivating;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> has been closed.
        /// </summary>
        public event EventHandler<PaneClosedEventArgs>? ItemClosed;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being closed
        /// </summary>
        public event EventHandler<PaneClosingEventArgs>? ItemClosing;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> has been hidden.
        /// </summary>
        public event EventHandler<PaneHiddenEventArgs>? ItemHidden;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being hidden
        /// </summary>
        public event EventHandler<PaneHidingEventArgs>? ItemHiding;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> has been moved.
        /// </summary>
        public event EventHandler<PaneMovedEventArgs>? ItemMoved;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being moved.
        /// </summary>
        public event EventHandler<PaneMovingEventArgs>? ItemMoving;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> has been shown (restored from hidden state)..
        /// </summary>
        public event EventHandler<PaneShownEventArgs>? ItemShown;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being shown (restored from hidden state).
        /// </summary>
        public event EventHandler<PaneShowingEventArgs>? ItemShowing;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being minimized as part of a window operation.
        /// </summary>
        public event EventHandler<PaneMinimizingEventArgs>? ItemMinimizing;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is minimized as part of a window operation.
        /// </summary>
        public event EventHandler<PaneMinimizedEventArgs>? ItemMinimized;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being maximized as part of a window operation.
        /// </summary>
        public event EventHandler<PaneMaximizingEventArgs>? ItemMaximizing;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is maximized as part of a window operation.
        /// </summary>
        public event EventHandler<PaneMaximizedEventArgs>? ItemMaximized;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being restored as part of a window operation.
        /// </summary>
        public event EventHandler<PaneRestoringEventArgs>? ItemRestoring;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is restored as part of a window operation.
        /// </summary>
        public event EventHandler<PaneRestoredEventArgs>? ItemRestored;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being resized as part of a window operation.
        /// </summary>
        public event EventHandler<PaneResizingEventArgs>? ItemResizing;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is resized as part of a window operation.
        /// </summary>
        public event EventHandler<PaneResizedEventArgs>? ItemResized;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being stacked onto another window.
        /// </summary>
        public event EventHandler<PaneStackingEventArgs>? ItemStacking;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is stacked onto another window.
        /// </summary>
        public event EventHandler<PaneStackedEventArgs>? ItemStacked;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is being unstacked into a new window.
        /// </summary>
        public event EventHandler<PaneUnstackingEventArgs>? ItemUnstacking;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> is unstacked into a new window.
        /// </summary>
        public event EventHandler<PaneUnstackedEventArgs>? ItemUnstacked;

        /// <summary>
        /// Occurs when a <see cref="WindowPaneViewModel"/> requests to be floated into its own window.
        /// </summary>
        public event EventHandler<PaneFloatRequestedEventArgs>? ItemFloatRequested;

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
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is created and added to the workspace.
        /// </summary>
        public event EventHandler<WindowCreatedEventArgs>? WindowCreated;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being closed.
        /// </summary>
        public event EventHandler<Workspaces.Events.WindowClosingEventArgs>? WindowClosing;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is closed.
        /// </summary>
        public event EventHandler<WindowClosedEventArgs>? WindowClosed;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being activated.
        /// </summary>
        public event EventHandler<WindowActivatingEventArgs>? WindowActivating;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is activated.
        /// </summary>
        public event EventHandler<WindowActivatedEventArgs>? WindowActivated;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being minimized.
        /// </summary>
        public event EventHandler<WindowMinimizingEventArgs>? WindowMinimizing;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is minimized.
        /// </summary>
        public event EventHandler<WindowMinimizedEventArgs>? WindowMinimized;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being maximized.
        /// </summary>
        public event EventHandler<WindowMaximizingEventArgs>? WindowMaximizing;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is maximized.
        /// </summary>
        public event EventHandler<WindowMaximizedEventArgs>? WindowMaximized;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being restored.
        /// </summary>
        public event EventHandler<WindowRestoringEventArgs>? WindowRestoring;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is restored.
        /// </summary>
        public event EventHandler<WindowRestoredEventArgs>? WindowRestored;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being moved.
        /// </summary>
        public event EventHandler<WindowMovingEventArgs>? WindowMoving;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is moved.
        /// </summary>
        public event EventHandler<WindowMovedEventArgs>? WindowMoved;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being resized.
        /// </summary>
        public event EventHandler<WindowResizingEventArgs>? WindowResizing;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is resized.
        /// </summary>
        public event EventHandler<Workspaces.Events.WindowResizedEventArgs>? WindowResized;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests to be attached back to the primary workspace.
        /// </summary>
        public event EventHandler<WindowAttachRequestedEventArgs>? WindowAttachRequested;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests that its selected tab be
        /// unstacked into a new window.
        /// </summary>
        public event EventHandler<WindowUnstackRequestedEventArgs>? WindowUnstackRequested;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests that its tabs be stacked
        /// onto another window.
        /// </summary>
        public event EventHandler<WindowStackRequestedEventArgs>? WindowStackRequested;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests to be moved to a new
        /// workspace-relative position.
        /// </summary>
        public event EventHandler<WindowMoveRequestedEventArgs>? WindowMoveRequested;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests to be resized to a new
        /// workspace-relative size.
        /// </summary>
        public event EventHandler<WindowResizeRequestedEventArgs>? WindowResizeRequested;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being stacked onto another window.
        /// </summary>
        public event EventHandler<WindowStackingEventArgs>? WindowStacking;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is stacked onto another window.
        /// </summary>
        public event EventHandler<WindowStackedEventArgs>? WindowStacked;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being unstacked into a new window.
        /// </summary>
        public event EventHandler<WindowUnstackingEventArgs>? WindowUnstacking;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is unstacked into a new window.
        /// </summary>
        public event EventHandler<WindowUnstackedEventArgs>? WindowUnstacked;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being hidden from the canvas.
        /// </summary>
        public event EventHandler<WindowHidingEventArgs>? WindowHiding;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is hidden from the canvas.
        /// </summary>
        public event EventHandler<WindowHiddenEventArgs>? WindowHidden;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is being shown on the canvas.
        /// </summary>
        public event EventHandler<WindowShowingEventArgs>? WindowShowing;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> is shown on the canvas.
        /// </summary>
        public event EventHandler<WindowShownEventArgs>? WindowShown;

        /// <summary>
        /// Occurs when the layout of the workspace has changed.
        /// </summary>
        public event EventHandler<LayoutChangedEventArgs>? LayoutChanged;

        /// <summary>
        /// Gets the id of the current instance.
        /// </summary>
        public String Id { get; init; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Gets the list of <see cref="WindowPaneViewModel"/> that are currently soft-closed and not part of the visuals.
        /// </summary>
        public IEnumerable<WindowPaneViewModel> HiddenItems => this.hiddenItems;

        /// <summary>
        /// Gets the list of <see cref="WindowPaneViewModel"/> that are currently soft-closed and not part of the visuals.
        /// </summary>
        public ReadOnlyObservableCollection<WindowPaneViewModel> Items { get; }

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
        /// Gets a property dictionary usable for implementation specific purposes.
        /// </summary>
        public Dictionary<Object, Object> Tags { get; } = [];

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
        /// Adds a <see cref="WindowPaneViewModel"/> to the current instance.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to process.</param>
        /// <returns><c>true</c> if the <see cref="WindowPaneViewModel"/> is part of the current instance; otherwise <c>false</c>.</returns>
        public Boolean AddItem(WindowPaneViewModel item)
        {
            Boolean success;

            if (this.hiddenItems.Contains(item))
            {
                return false;
            }

            if (this.items.Contains(item))
            {
                return false;
            }

            ItemState state = WindowContext.GetItemState(item) ?? ItemState.Normal;

            if (state.HasFlag(ItemState.Hidden))
            {
                this.hiddenItems.Add(item);
                success = true;
            }
            else
            {
                WorkspaceWindowViewModel? window = null;

                // Prefer to insert back into the original window.
                String? preferredWindowId = WindowContext.GetPreferredTabPanelId(item);

                if (preferredWindowId is not null)
                {
                    window = this.FindWindow(preferredWindowId);
                }

                // Fallback to the first available window.
                window ??= this.Windows.FirstOrDefault();

                // Otherwise, create a new cascaded window.
                window ??= this.CascadeWindows();

                window.AddTab(item);
                WindowContext.ClearPreferredTabPanelId(item);
                success = true;
            }

            return success;
        }

        /// <summary>
        /// Adds the specified <see cref="WindowPaneViewModel"/> with an optional preferred tab panel.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to be added.</param>
        /// <param name="preferredTabPanelId">Optional id of the preferred tab panel for the item.</param>
        /// <returns>The added <see cref="WindowPaneViewModel"/> if successful; otherwise <c>null</c>.</returns>
        public WindowPaneViewModel? AddItem(WindowPaneViewModel item, String? preferredTabPanelId = null)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (preferredTabPanelId is not null)
            {
                WindowContext.SetPreferredTabPanelId(item, preferredTabPanelId);
            }

            return this.AddItem(item) ? item : null;
        }

        /// <summary>
        /// Finds the <see cref="WorkspaceWindowViewModel"/> that currently contains the specified
        /// <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to locate.</param>
        /// <returns>The containing <see cref="WorkspaceWindowViewModel"/>, or <c>null</c> if the item is not in any window.</returns>
        public WorkspaceWindowViewModel? FindWindowContainingItem(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return this.Windows.FirstOrDefault(window => window.Tabs.Contains(item));
        }

        /// <summary>
        /// Signals that a batch of structural changes to the workspace is complete.
        /// </summary>
        /// <param name="collapseTree">
        /// Retained for API compatibility; no longer used in the window model.
        /// </param>
        /// <remarks>
        /// In the window model the UI is driven directly by the observable
        /// <see cref="Windows"/> collection, so no explicit commit or tree rebuild is
        /// required. This method is retained so existing callers continue to compile.
        /// </remarks>
#pragma warning disable CA1822 // Member can be marked as static: retained as an instance no-op for API compatibility.
        public void CommitChanges(Boolean collapseTree = true)
        {
        }
#pragma warning restore CA1822

        /// <summary>Find an existing <see cref="WindowPaneViewModel"/> by id.</summary>
        /// <param name="itemId">The id of the <see cref="WindowPaneViewModel"/> to find.</param>
        /// <returns>The <see cref="WindowPaneViewModel"/> found or <c>null</c> if no such <see cref="WindowPaneViewModel"/> exists.</returns>
        public WindowPaneViewModel? FindItem(String itemId)
        {
            if (String.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }

            WindowPaneViewModel? existingItem = this.Items.FirstOrDefault(item => item.Id == itemId);
            existingItem ??= this.HiddenItems.FirstOrDefault(item => item.Id == itemId);
            return existingItem;
        }

        /// <summary>
        /// Removes a <see cref="WindowPaneViewModel"/> from the current instance.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to process.</param>
        /// <returns><c>true</c> if the <see cref="WindowPaneViewModel"/> is no longer part of the current instance; otherwise <c>false</c>.</returns>
        public Boolean RemoveItem(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            Boolean success = false;

            if (this.hiddenItems.Contains(item))
            {
                success = this.hiddenItems.Remove(item);
            }
            else
            {
                WorkspaceWindowViewModel? window = this.FindWindowContainingItem(item);

                if (window is not null)
                {
                    if (window.RemoveTab(item))
                    {
                        success = true;
                    }
                    else
                    {
                        System.Diagnostics.Debug.Assert(false, "Failed to remove item from window.");
                    }
                }
                else
                {
                    success = true;
                }
            }

            if (success)
            {
                this.CloseEmptyWindows();

                if (this.ActiveItem == item)
                {
                    this.ActiveItem = null;
                }
            }

            return success;
        }

        /// <summary>
        /// Removes the <see cref="WindowPaneViewModel"/> with the specified id.
        /// </summary>
        /// <param name="itemId">The id of the <see cref="WindowPaneViewModel"/> to remove.</param>
        /// <returns><c>true</c> if the item was removed; otherwise <c>false</c>.</returns>
        public Boolean RemoveItem(String itemId)
        {
            WindowPaneViewModel? item = this.FindItem(itemId);
            return item is not null && this.RemoveItem(item);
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

            if (closingArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneClosingEventArgs(item), this.OnItemClosing))
            {
                return false;
            }

            if (!this.windows.Remove(window))
            {
                return false;
            }

            window.IsPreviewing = false;

            this.UnhookWindow(window);

            if (this.ActiveWindow == window)
            {
                this.ActiveWindow = null;
            }

            RaiseItemAfterEvents(items, (item) => new PaneClosedEventArgs(item), this.OnItemClosed);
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

            if (minimizingArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneMinimizingEventArgs(item), this.OnItemMinimizing))
            {
                return false;
            }

            window.State = WindowState.Minimized;
            this.minimizedWindows.Add(window);
            this.OnPropertyChanged(nameof(this.ShouldShowMinimizedWindows));
            RaiseItemAfterEvents(items, (item) => new PaneMinimizedEventArgs(item), this.OnItemMinimized);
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

            if (maximizingArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneMaximizingEventArgs(item), this.OnItemMaximizing))
            {
                return false;
            }

            this.restoredBounds[window] = window.Bounds;
            window.State = WindowState.Maximized;
            window.SetBounds(0, 0, 1, 1);
            RaiseItemAfterEvents(items, (item) => new PaneMaximizedEventArgs(item), this.OnItemMaximized);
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

            if (restoringArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneRestoringEventArgs(item), this.OnItemRestoring))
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

            RaiseItemAfterEvents(items, (item) => new PaneRestoredEventArgs(item), this.OnItemRestored);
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

            if (movingArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneMovingEventArgs(item, window, window, null), this.OnItemMoving))
            {
                return false;
            }

            window.X = x;
            window.Y = y;
            RaiseItemAfterEvents(items, (item) => new PaneMovedEventArgs(item, window, window, null), this.OnItemMoved);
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

            if (resizingArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneResizingEventArgs(item), this.OnItemResizing))
            {
                return false;
            }

            window.Width = width;
            window.Height = height;
            RaiseItemAfterEvents(items, (item) => new PaneResizedEventArgs(item), this.OnItemResized);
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

            if (hidingArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneHidingEventArgs(item), this.OnItemHiding))
            {
                return false;
            }

            window.IsHidden = true;
            RaiseItemAfterEvents(items, (item) => new PaneHiddenEventArgs(item), this.OnItemHidden);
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

            if (showingArgs.Cancel || RaiseItemBeforeEvents(items, (item) => new PaneShowingEventArgs(item), this.OnItemShowing))
            {
                return false;
            }

            window.IsHidden = false;
            RaiseItemAfterEvents(items, (item) => new PaneShownEventArgs(item), this.OnItemShown);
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
        /// Removes the specified <see cref="WindowPaneViewModel"/> from its current window and
        /// places it into a new window with the same geometry as the source window, so the tab
        /// is unstacked from its tab group.
        /// </summary>
        /// <param name="sourceWindow">The window that currently contains the item.</param>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to unstack.</param>
        /// <returns>
        /// The new window containing the item, or <c>null</c> if the item is not a tab of
        /// <paramref name="sourceWindow"/>.
        /// </returns>
        public WorkspaceWindowViewModel? UnstackItem(WorkspaceWindowViewModel sourceWindow, WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(sourceWindow);
            ArgumentNullException.ThrowIfNull(item);

            if (!sourceWindow.Tabs.Contains(item))
            {
                return null;
            }

            WindowUnstackingEventArgs unstackingArgs = new(sourceWindow);
            this.OnWindowUnstacking(unstackingArgs);

            PaneUnstackingEventArgs itemUnstackingArgs = new(item);
            this.OnItemUnstacking(itemUnstackingArgs);

            if (unstackingArgs.Cancel || itemUnstackingArgs.Cancel)
            {
                return null;
            }

            // Use the restored bounds when the source window is maximized so the new window
            // matches the size the source window had before it was maximized.
            Rect bounds = this.restoredBounds.TryGetValue(sourceWindow, out Rect saved) ? saved : sourceWindow.Bounds;
            WorkspaceWindowViewModel newWindow = new()
            {
                X = bounds.X,
                Y = bounds.Y,
                Width = bounds.Width,
                Height = bounds.Height,
                ZIndex = sourceWindow.ZIndex + 1,
            };

            _ = this.AddWindow(newWindow);

            if (!sourceWindow.RemoveTab(item))
            {
                _ = this.CloseWindow(newWindow);
                return null;
            }

            newWindow.AddTab(item);
            this.CloseEmptyWindows();
            _ = this.ActivateWindow(newWindow);

            this.OnWindowUnstacked(new WindowUnstackedEventArgs(sourceWindow));
            this.OnItemUnstacked(new PaneUnstackedEventArgs(item));
            return newWindow;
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
        /// Shows all floating windows associated with the current instance.
        /// </summary>
        public void ShowAllWindows()
        {
            this.WindowManager.ShowAll();
        }

        /// <summary>
        /// Adds the specified <see cref="WindowPaneViewModel"/> to the collection of closed items
        /// and associates it with the given panel ID. This method ensures that the item is properly
        /// hooked for property change notifications so that runtime changes (e.g., reopening)
        /// are handled correctly.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to add as a closed item.</param>
        internal void AddHiddenItem(WindowPaneViewModel item)
        {
            WindowContext.AddItemState(item, ItemState.Hidden);
            _ = this.AddItem(item);
        }

        /// <summary>
        /// Floats the window containing the specified <see cref="WindowPaneViewModel"/> by
        /// detaching all of its tabs into a new floating window and positioning it according
        /// to the provided coordinates and size. The specified item becomes the selected tab
        /// of the floated window.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> whose window to float.</param>
        /// <param name="screenLocation">
        /// The top-left position of the floated window in screen coordinates. If <c>null</c>,
        /// the default OS positioning is used.
        /// </param>
        /// <param name="windowSize">
        /// The size of the floating window. If <c>null</c>, a default size will be used.
        /// </param>
        internal void FloatItem(WindowPaneViewModel item, PixelPoint? screenLocation, Size? windowSize)
        {
            // Float the whole window the item belongs to, not just the item, so the user's
            // tab group stays together. The window stays owned by the current instance; only
            // its floating flag and OS host change.
            WorkspaceWindowViewModel? sourceWindow = this.FindWindowContainingItem(item);

            if (sourceWindow is null)
            {
                return;
            }

            windowSize ??= new Size(300, 200);
            sourceWindow.Selected = item;
            _ = this.FloatWindow(sourceWindow, screenLocation, windowSize.Value);
        }

        /// <summary>
        /// Floats a single <see cref="WindowPaneViewModel"/> into a new floating window, leaving
        /// the item's sibling tabs in the source window.
        /// </summary>
        /// <remarks>
        /// Used by the unstack request so unstacking a tab in a floating window matches the
        /// attached behavior of moving only the selected tab, unlike
        /// <see cref="FloatItem(WindowPaneViewModel, PixelPoint?, Size?)"/> which floats the
        /// whole window.
        /// </remarks>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to float.</param>
        /// <param name="screenLocation">
        /// The top-left position of the floated window in screen coordinates. If <c>null</c>,
        /// the default OS positioning is used.
        /// </param>
        /// <param name="windowSize">
        /// The size of the floating window. If <c>null</c>, a default size will be used.
        /// </param>
        internal void FloatSingleItem(WindowPaneViewModel item, PixelPoint? screenLocation, Size? windowSize)
        {
            WorkspaceWindowViewModel? sourceWindow = this.FindWindowContainingItem(item);

            if (sourceWindow is null)
            {
                return;
            }

            // Unstack the item into a new window, then float that new window. Unstacking
            // closes the source window if it is left empty.
            WorkspaceWindowViewModel? newWindow = this.UnstackItem(sourceWindow, item);

            if (newWindow is null)
            {
                return;
            }

            windowSize ??= new Size(300, 200);
            _ = this.FloatWindow(newWindow, screenLocation, windowSize.Value);
        }

        /// <summary>
        /// Stacks the tabs of a source window onto a target window, merging the two windows
        /// into a single tab group. The target window's geometry is not changed. The tab that
        /// was selected in the source window becomes the selected tab of the merged window,
        /// and the merged window is activated.
        /// </summary>
        /// <param name="sourceWindow">The window whose tabs will be moved.</param>
        /// <param name="targetWindow">The window that will receive the source window's tabs.</param>
        internal void StackWindow(WorkspaceWindowViewModel sourceWindow, WorkspaceWindowViewModel targetWindow)
        {
            WindowPaneViewModel? activeItem = sourceWindow.Selected;
            List<WindowPaneViewModel> items = [.. sourceWindow.Tabs];

            if (!this.RaiseWindowStacking(sourceWindow, items))
            {
                return;
            }

            foreach (WindowPaneViewModel item in items)
            {
                _ = this.RemoveItem(item);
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
        /// Raises the <see cref="WindowCreated"/> event when a window is created and added.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowCreatedEventArgs"/> for the event.</param>
        protected virtual void OnWindowCreated(WindowCreatedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            this.TrackWindowPreview(this, eventArgs);
            this.WindowCreated?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="WindowClosing"/> event when a window is being closed.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowClosingEventArgs"/> for the event.</param>
        protected virtual void OnWindowClosing(Workspaces.Events.WindowClosingEventArgs eventArgs) => this.WindowClosing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowClosed"/> event when a window is closed.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowClosedEventArgs"/> for the event.</param>
        protected virtual void OnWindowClosed(WindowClosedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            eventArgs.Window.PropertyChanged -= this.OnWindowPreviewPropertyChanged;

            // When a floating window is closed (e.g. its last tab was hidden), close its OS
            // host. Attached windows are owned by the canvas and need no OS host.
            if (eventArgs.Window.IsFloating)
            {
                IWindow? child = this.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, eventArgs.Window));
                child?.Close();
            }

            this.WindowClosed?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="WindowActivating"/> event when a window is being activated.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowActivatingEventArgs"/> for the event.</param>
        protected virtual void OnWindowActivating(WindowActivatingEventArgs eventArgs) => this.WindowActivating?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowActivated"/> event when a window is activated.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowActivatedEventArgs"/> for the event.</param>
        protected virtual void OnWindowActivated(WindowActivatedEventArgs eventArgs) => this.WindowActivated?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowAttachRequested"/> event when a window requests to be
        /// attached back to the primary workspace.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowAttachRequestedEventArgs"/> for the event.</param>
        protected virtual void OnWindowAttachRequested(WindowAttachRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            this.WindowAttachRequested?.Invoke(this, eventArgs);
            this.AttachWindow(eventArgs.Window);
        }

        /// <summary>
        /// Raises the <see cref="WindowUnstackRequested"/> event when a window requests that
        /// its selected tab be unstacked into a new window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowUnstackRequestedEventArgs"/> for the event.</param>
        protected virtual void OnWindowUnstackRequested(WindowUnstackRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            this.WindowUnstackRequested?.Invoke(this, eventArgs);

            if (eventArgs.Window.Selected is not { } item)
            {
                return;
            }

            if (eventArgs.Window.IsFloating)
            {
                // Unstack moves only the selected tab, matching the attached behavior, rather
                // than floating the whole window.
                this.FloatSingleItem(item, eventArgs.ScreenLocation, eventArgs.WindowSize);
            }
            else
            {
                _ = this.UnstackItem(eventArgs.Window, item);
            }
        }

        /// <summary>
        /// Raises the <see cref="WindowStackRequested"/> event when a window requests that its
        /// tabs be stacked onto another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowStackRequestedEventArgs"/> for the event.</param>
        protected virtual void OnWindowStackRequested(WindowStackRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            this.WindowStackRequested?.Invoke(this, eventArgs);

            WorkspaceWindowViewModel sourceWindow = eventArgs.Window;

            if (sourceWindow.Tabs.Count == 0)
            {
                return;
            }

            if (this.FindWindow(eventArgs.TargetWindowId) is not { } targetWindow || ReferenceEquals(targetWindow, sourceWindow))
            {
                return;
            }

            this.StackWindow(sourceWindow, targetWindow);
        }

        /// <summary>
        /// Raises the <see cref="WindowMoveRequested"/> event when a window requests to be moved
        /// to a new workspace-relative position.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowMoveRequestedEventArgs"/> for the event.</param>
        protected virtual void OnWindowMoveRequested(WindowMoveRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            this.WindowMoveRequested?.Invoke(this, eventArgs);
        }

        /// <summary>
        /// Raises the <see cref="WindowResizeRequested"/> event when a window requests to be
        /// resized to a new workspace-relative size.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowResizeRequestedEventArgs"/> for the event.</param>
        protected virtual void OnWindowResizeRequested(WindowResizeRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            this.WindowResizeRequested?.Invoke(this, eventArgs);
        }

        /// <summary>
        /// Raises the <see cref="WindowMinimizing"/> event when a window is being minimized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowMinimizingEventArgs"/> for the event.</param>
        protected virtual void OnWindowMinimizing(WindowMinimizingEventArgs eventArgs) => this.WindowMinimizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowMinimized"/> event when a window is minimized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowMinimizedEventArgs"/> for the event.</param>
        protected virtual void OnWindowMinimized(WindowMinimizedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            // A minimized floating window appears in the taskbar alongside attached minimized
            // windows. Its OS host is hidden while the window is minimized (and not previewed).
            if (eventArgs.Window.IsFloating)
            {
                this.UpdateFloatingWindowVisibility(eventArgs.Window);
            }

            this.WindowMinimized?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="WindowMaximizing"/> event when a window is being maximized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowMaximizingEventArgs"/> for the event.</param>
        protected virtual void OnWindowMaximizing(WindowMaximizingEventArgs eventArgs) => this.WindowMaximizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowMaximized"/> event when a window is maximized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowMaximizedEventArgs"/> for the event.</param>
        protected virtual void OnWindowMaximized(WindowMaximizedEventArgs eventArgs)
        {
            this.WindowMaximized?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="WindowRestoring"/> event when a window is being restored.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowRestoringEventArgs"/> for the event.</param>
        protected virtual void OnWindowRestoring(WindowRestoringEventArgs eventArgs) => this.WindowRestoring?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowRestored"/> event when a window is restored.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowRestoredEventArgs"/> for the event.</param>
        protected virtual void OnWindowRestored(WindowRestoredEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);

            // When a floating window is restored, its OS host is re-shown at its previous location.
            if (eventArgs.Window.IsFloating)
            {
                this.UpdateFloatingWindowVisibility(eventArgs.Window);
            }

            this.WindowRestored?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="WindowMoving"/> event when a window is being moved.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowMovingEventArgs"/> for the event.</param>
        protected virtual void OnWindowMoving(WindowMovingEventArgs eventArgs) => this.WindowMoving?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowMoved"/> event when a window is moved.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowMovedEventArgs"/> for the event.</param>
        protected virtual void OnWindowMoved(WindowMovedEventArgs eventArgs)
        {
            this.WindowMoved?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="WindowResizing"/> event when a window is being resized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowResizingEventArgs"/> for the event.</param>
        protected virtual void OnWindowResizing(WindowResizingEventArgs eventArgs) => this.WindowResizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowResized"/> event when a window is resized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowResizedEventArgs"/> for the event.</param>
        protected virtual void OnWindowResized(Workspaces.Events.WindowResizedEventArgs eventArgs)
        {
            this.WindowResized?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="WindowStacking"/> event when a window is being stacked onto another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowStackingEventArgs"/> for the event.</param>
        protected virtual void OnWindowStacking(WindowStackingEventArgs eventArgs) => this.WindowStacking?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowStacked"/> event when a window has been stacked onto another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowStackedEventArgs"/> for the event.</param>
        protected virtual void OnWindowStacked(WindowStackedEventArgs eventArgs) => this.WindowStacked?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowUnstacking"/> event when a window is being unstacked from another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowUnstackingEventArgs"/> for the event.</param>
        protected virtual void OnWindowUnstacking(WindowUnstackingEventArgs eventArgs) => this.WindowUnstacking?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowUnstacked"/> event when a window has been unstacked from another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowUnstackedEventArgs"/> for the event.</param>
        protected virtual void OnWindowUnstacked(WindowUnstackedEventArgs eventArgs) => this.WindowUnstacked?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowHiding"/> event when a window is being hidden.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowHidingEventArgs"/> for the event.</param>
        protected virtual void OnWindowHiding(WindowHidingEventArgs eventArgs) => this.WindowHiding?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowHidden"/> event when a window has been hidden.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowHiddenEventArgs"/> for the event.</param>
        protected virtual void OnWindowHidden(WindowHiddenEventArgs eventArgs) => this.WindowHidden?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowShowing"/> event when a window is being shown.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowShowingEventArgs"/> for the event.</param>
        protected virtual void OnWindowShowing(WindowShowingEventArgs eventArgs) => this.WindowShowing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="WindowShown"/> event when a window has been shown.
        /// </summary>
        /// <param name="eventArgs">The <see cref="WindowShownEventArgs"/> for the event.</param>
        protected virtual void OnWindowShown(WindowShownEventArgs eventArgs) => this.WindowShown?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemActivated"/> event when an item is made active.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneActivatedEventArgs"/> for the event.</param>
        protected virtual void OnItemActivated(PaneActivatedEventArgs eventArgs) => this.ItemActivated?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemActivating"/> event when item is in the process of being made active.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneActivatingEventArgs"/> for the event.</param>
        protected virtual void OnItemActivating(PaneActivatingEventArgs eventArgs) => this.ItemActivating?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemClosed"/> event when an item is closed.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneClosedEventArgs"/> for the event.</param>
        protected virtual void OnItemClosed(PaneClosedEventArgs eventArgs)
        {
            this.ItemClosed?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="ItemClosing"/> event when item is in the process of being closed.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneClosingEventArgs"/> for the event.</param>
        protected virtual void OnItemClosing(PaneClosingEventArgs eventArgs) => this.ItemClosing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemHidden"/> event when an item is hidden.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneHiddenEventArgs"/> for the event.</param>
        protected virtual void OnItemHidden(PaneHiddenEventArgs eventArgs)
        {
            this.ItemHidden?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="ItemHiding"/> event when a item is being hidden.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneHidingEventArgs"/> for the event.</param>
        protected virtual void OnItemHiding(PaneHidingEventArgs eventArgs) => this.ItemHiding?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemMoved"/> event when an item has been moved.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMovedEventArgs"/> for the event.</param>
        protected virtual void OnItemMoved(PaneMovedEventArgs eventArgs)
        {
            this.ItemMoved?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="ItemMoving"/> event when an item is in the process of being moved.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMovingEventArgs"/> for the event.</param>
        protected virtual void OnItemMoving(PaneMovingEventArgs eventArgs) => this.ItemMoving?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemShown"/> event.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneShownEventArgs"/> for the event.</param>
        protected virtual void OnItemShown(PaneShownEventArgs eventArgs)
        {
            this.ItemShown?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="ItemShowing"/> event when a workspace is in the process of being attached.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneShowingEventArgs"/> for the event.</param>
        protected virtual void OnItemShowing(PaneShowingEventArgs eventArgs) => this.ItemShowing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemMinimizing"/> event when an item is being minimized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMinimizingEventArgs"/> for the event.</param>
        protected virtual void OnItemMinimizing(PaneMinimizingEventArgs eventArgs) => this.ItemMinimizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemMinimized"/> event when an item has been minimized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMinimizedEventArgs"/> for the event.</param>
        protected virtual void OnItemMinimized(PaneMinimizedEventArgs eventArgs) => this.ItemMinimized?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemMaximizing"/> event when an item is being maximized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMaximizingEventArgs"/> for the event.</param>
        protected virtual void OnItemMaximizing(PaneMaximizingEventArgs eventArgs) => this.ItemMaximizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemMaximized"/> event when an item has been maximized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMaximizedEventArgs"/> for the event.</param>
        protected virtual void OnItemMaximized(PaneMaximizedEventArgs eventArgs) => this.ItemMaximized?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemRestoring"/> event when an item is being restored.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneRestoringEventArgs"/> for the event.</param>
        protected virtual void OnItemRestoring(PaneRestoringEventArgs eventArgs) => this.ItemRestoring?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemRestored"/> event when an item has been restored.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneRestoredEventArgs"/> for the event.</param>
        protected virtual void OnItemRestored(PaneRestoredEventArgs eventArgs) => this.ItemRestored?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemResizing"/> event when an item is being resized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneResizingEventArgs"/> for the event.</param>
        protected virtual void OnItemResizing(PaneResizingEventArgs eventArgs) => this.ItemResizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemResized"/> event when an item has been resized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneResizedEventArgs"/> for the event.</param>
        protected virtual void OnItemResized(PaneResizedEventArgs eventArgs) => this.ItemResized?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemStacking"/> event when an item is being stacked onto another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneStackingEventArgs"/> for the event.</param>
        protected virtual void OnItemStacking(PaneStackingEventArgs eventArgs) => this.ItemStacking?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemStacked"/> event when an item has been stacked onto another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneStackedEventArgs"/> for the event.</param>
        protected virtual void OnItemStacked(PaneStackedEventArgs eventArgs) => this.ItemStacked?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemUnstacking"/> event when an item is being unstacked from another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneUnstackingEventArgs"/> for the event.</param>
        protected virtual void OnItemUnstacking(PaneUnstackingEventArgs eventArgs) => this.ItemUnstacking?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemUnstacked"/> event when an item has been unstacked from another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneUnstackedEventArgs"/> for the event.</param>
        protected virtual void OnItemUnstacked(PaneUnstackedEventArgs eventArgs) => this.ItemUnstacked?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="ItemFloatRequested"/> event when an item requests to be floated
        /// into its own window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneFloatRequestedEventArgs"/> for the event.</param>
        protected virtual void OnItemFloatRequested(PaneFloatRequestedEventArgs eventArgs) => this.ItemFloatRequested?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="LayoutChanged"/> event.
        /// </summary>
        /// <param name="eventArgs">The event arguments.</param>
        protected virtual void OnLayoutChanged(LayoutChangedEventArgs eventArgs) => this.LayoutChanged?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises a cancellable before item event for each item in the collection.
        /// </summary>
        /// <typeparam name="TArgs">The type of the item event arguments.</typeparam>
        /// <param name="items">The items to raise the event for.</param>
        /// <param name="createArgs">A function that creates the event arguments for an item.</param>
        /// <param name="raise">A delegate that raises the event with the created arguments.</param>
        /// <returns><c>true</c> if any item's event was cancelled; otherwise <c>false</c>.</returns>
        private static Boolean RaiseItemBeforeEvents<TArgs>(
            IReadOnlyList<WindowPaneViewModel> items,
            Func<WindowPaneViewModel, TArgs> createArgs,
            Action<TArgs> raise)
            where TArgs : PaneDoingEventArgs
        {
            Boolean anyCancelled = false;
            foreach (WindowPaneViewModel item in items)
            {
                TArgs args = createArgs(item);
                raise(args);
                anyCancelled |= args.Cancel;
            }

            return anyCancelled;
        }

        /// <summary>
        /// Raises a non-cancellable after item event for each item in the collection.
        /// </summary>
        /// <typeparam name="TArgs">The type of the item event arguments.</typeparam>
        /// <param name="items">The items to raise the event for.</param>
        /// <param name="createArgs">A function that creates the event arguments for an item.</param>
        /// <param name="raise">A delegate that raises the event with the created arguments.</param>
        private static void RaiseItemAfterEvents<TArgs>(
            IReadOnlyList<WindowPaneViewModel> items,
            Func<WindowPaneViewModel, TArgs> createArgs,
            Action<TArgs> raise)
            where TArgs : EventArgs
        {
            foreach (WindowPaneViewModel item in items)
            {
                raise(createArgs(item));
            }
        }

        /// <summary>
        /// Subscribes to preview changes on a newly created window so the floating child window
        /// can be shown while one of its minimized windows is previewed.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that raised the event.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the event.</param>
        private void TrackWindowPreview(Object? sender, WindowCreatedEventArgs eventArgs)
        {
            eventArgs.Window.PropertyChanged += this.OnWindowPreviewPropertyChanged;
        }

        /// <summary>
        /// Handles <see cref="WorkspaceWindowViewModel.IsPreviewing"/> changes on floating windows so
        /// the OS host is shown while a minimized window is previewed and hidden again when the
        /// preview ends.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that raised the event.</param>
        /// <param name="eventArgs">The <see cref="PropertyChangedEventArgs"/> for the event.</param>
        private void OnWindowPreviewPropertyChanged(Object? sender, PropertyChangedEventArgs eventArgs)
        {
            if (eventArgs.PropertyName != nameof(WorkspaceWindowViewModel.IsPreviewing)
                || sender is not WorkspaceWindowViewModel window)
            {
                return;
            }

            if (window.IsFloating)
            {
                this.UpdateFloatingWindowVisibility(window);
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be floated in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be floated.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the float request.</param>
        private void HandleItemFloatRequested(Object? sender, PaneFloatRequestedEventArgs eventArgs)
        {
            this.OnItemFloatRequested(eventArgs);
            this.FloatItem(eventArgs.Item, eventArgs.ScreenLocation, eventArgs.WindowSize);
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
        /// Raises the before (cancellable) stack events for a window and the specified items.
        /// </summary>
        /// <remarks>
        /// Used by the <see cref="WorkspaceManager"/> to raise the <see cref="WindowStacking"/> and
        /// <see cref="ItemStacking"/> events before moving a window's items onto another window.
        /// </remarks>
        /// <param name="window">The window being stacked.</param>
        /// <param name="items">The items being stacked.</param>
        /// <returns><c>true</c> if the operation was not cancelled; otherwise <c>false</c>.</returns>
        private Boolean RaiseWindowStacking(WorkspaceWindowViewModel window, IReadOnlyList<WindowPaneViewModel> items)
        {
            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(items);

            WindowStackingEventArgs stackingArgs = new(window);
            this.OnWindowStacking(stackingArgs);

            return !stackingArgs.Cancel && !RaiseItemBeforeEvents(items, (item) => new PaneStackingEventArgs(item), this.OnItemStacking);
        }

        /// <summary>
        /// Raises the after stack events for a window and the specified items.
        /// </summary>
        /// <remarks>
        /// Used by the <see cref="WorkspaceManager"/> to raise the <see cref="WindowStacked"/> and
        /// <see cref="ItemStacked"/> events after moving a window's items onto another window.
        /// </remarks>
        /// <param name="window">The window that was stacked.</param>
        /// <param name="items">The items that were stacked.</param>
        private void RaiseWindowStacked(WorkspaceWindowViewModel window, IReadOnlyList<WindowPaneViewModel> items)
        {
            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(items);

            RaiseItemAfterEvents(items, (item) => new PaneStackedEventArgs(item), this.OnItemStacked);
            this.OnWindowStacked(new WindowStackedEventArgs(window));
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
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be activated in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be activated.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the activate request.</param>
        private void HandleItemActivateRequested(Object? sender, PaneActivateRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Item;

            if (this.Items.Contains(item))
            {
                // A pane can request activation from both a pointer press and the focus change
                // that follows it, so re-activating the already-active item is a no-op. This
                // ensures ItemActivating/ItemActivated only fire for real activation changes.
                if (!ReferenceEquals(this.ActiveItem, item))
                {
                    PaneActivatingEventArgs activatingEventArgs = new(item);
                    this.OnItemActivating(activatingEventArgs);

                    if (!activatingEventArgs.Cancel)
                    {
                        this.ActiveItem = item;
                        this.OnItemActivated(new PaneActivatedEventArgs(item));
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.Assert(this.Items.Contains(item), "Can't activate an item that isn't present");
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be maximized by maximizing its window.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested maximizing.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the maximize request.</param>
        private void HandleItemMaximizeRequested(Object? sender, PaneMaximizeRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Item;
            WorkspaceWindowViewModel? window = this.FindWindowContainingItem(item);

            if (window is not null)
            {
                _ = this.MaximizeWindow(window);
            }
            else
            {
                System.Diagnostics.Debug.Assert(window is not null, "Couldn't find window containing item being maximized.");
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be closed.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested closing.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the close request.</param>
        private void HandleItemCloseRequested(Object? sender, PaneCloseRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Item;
            PaneClosingEventArgs closingEventArgs = new(item);
            this.OnItemClosing(closingEventArgs);

            if (!closingEventArgs.Cancel)
            {
                if (this.hiddenItems.Contains(item))
                {
                    _ = this.hiddenItems.Remove(item);
                }
                else
                {
                    WorkspaceWindowViewModel? window = this.FindWindowContainingItem(item);
                    System.Diagnostics.Debug.Assert(window is not null, "Couldn't find item being closed.");

                    if (window is not null)
                    {
                        _ = window.RemoveTab(item);
                        this.CloseEmptyWindows();
                    }
                }

                this.OnItemClosed(new PaneClosedEventArgs(item));
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be hidden in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be hidden.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the hide request.</param>
        private void HandleItemHideRequested(Object? sender, PaneHideRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Item;

            if (!this.hiddenItems.Contains(item))
            {
                if (this.Items.Contains(item))
                {
                    PaneHidingEventArgs hidingEventArgs = new(item);
                    this.OnItemHiding(hidingEventArgs);

                    if (!hidingEventArgs.Cancel)
                    {
                        if (this.RemoveItem(item))
                        {
                            WindowContext.AddItemState(item, ItemState.Hidden);
                            this.hiddenItems.Add(item);
                            this.OnPropertyChanged(nameof(this.HiddenItems));
                            this.CommitChanges();
                            this.OnItemHidden(new PaneHiddenEventArgs(item));
                        }
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.Assert(!this.hiddenItems.Contains(item), "Can't re-hide a hidden item.");
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be moved in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested the move.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the move request.</param>
        private void HandleItemMoveRequested(Object? sender, PaneMoveRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Item;
            WorkspaceWindowViewModel targetWindow = eventArgs.ToWindow;
            WorkspaceWindowViewModel? sourceWindow = eventArgs.FromWindow ?? this.FindWindowContainingItem(item);
            Int32? insertionIndex = eventArgs.InsertionIndex;

            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(targetWindow);

            PaneMovingEventArgs movingEventArgs = new(item, sourceWindow, targetWindow, insertionIndex);

            if (!movingEventArgs.Cancel)
            {
                Boolean result = this.MoveTab(item, sourceWindow, targetWindow, insertionIndex);

                if (result)
                {
                    this.OnItemMoved(new PaneMovedEventArgs(item, sourceWindow, targetWindow, insertionIndex));
                }
            }
        }

        /// <summary>
        /// Moves a <see cref="WindowPaneViewModel"/> to a target <see cref="WorkspaceWindowViewModel"/>,
        /// either reordering it within the same window or transferring it to a different window.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to move.</param>
        /// <param name="sourceWindow">The <see cref="WorkspaceWindowViewModel"/> the item is currently in, if known.</param>
        /// <param name="targetWindow">The <see cref="WorkspaceWindowViewModel"/> to move the item to.</param>
        /// <param name="insertionIndex">The zero-based index at which to insert the item, if applicable.</param>
        /// <returns><c>true</c> if the item was moved; otherwise, <c>false</c>.</returns>
        private Boolean MoveTab(WindowPaneViewModel item, WorkspaceWindowViewModel? sourceWindow, WorkspaceWindowViewModel targetWindow, Int32? insertionIndex)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(targetWindow);

            // Reorder within the same window.
            if (ReferenceEquals(sourceWindow, targetWindow))
            {
                Int32 oldIndex = targetWindow.ObservableTabs.IndexOf(item);
                if (oldIndex < 0)
                {
                    return false;
                }

                Int32 newIndex = insertionIndex ?? oldIndex;
                if (newIndex < 0 || newIndex >= targetWindow.ObservableTabs.Count)
                {
                    newIndex = targetWindow.ObservableTabs.Count - 1;
                }

                if (oldIndex == newIndex)
                {
                    return false;
                }

                targetWindow.ObservableTabs.Move(oldIndex, newIndex);
                return true;
            }

            // Transfer between windows.
            if (sourceWindow is not null)
            {
                if (!sourceWindow.RemoveTab(item))
                {
                    return false;
                }
            }

            Int32 index = insertionIndex ?? targetWindow.ObservableTabs.Count;
            if (index < 0)
            {
                index = 0;
            }

            if (index > targetWindow.ObservableTabs.Count)
            {
                index = targetWindow.ObservableTabs.Count;
            }

            targetWindow.ObservableTabs.Insert(index, item);
            this.CloseEmptyWindows();
            return true;
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be show in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be shown.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the show request.</param>
        private void HandleItemShowRequested(Object? sender, PaneShowRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Item;

            if (this.hiddenItems.Contains(item))
            {
                PaneShowingEventArgs showingEventArgs = new(item);
                this.OnItemShowing(showingEventArgs);

                if (!showingEventArgs.Cancel)
                {
                    if (this.hiddenItems.Remove(item))
                    {
                        WindowContext.RemoveItemState(item, ItemState.Hidden);
                        Boolean added = this.AddItem(item);
                        System.Diagnostics.Debug.Assert(added, "Failed to add item to workspace during show request.");

                        this.OnPropertyChanged(nameof(this.HiddenItems));
                        this.CommitChanges();
                        this.OnItemShown(new PaneShownEventArgs(item));
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.Assert(this.hiddenItems.Contains(item), "Can't show an item that isn't hidden.");
            }
        }

        /// <summary>
        /// Subscribes the current instance to the request events of a <see cref="WorkspaceWindowViewModel"/>.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to hook.</param>
        private void HookWindow(WorkspaceWindowViewModel window)
        {
            window.ActivateRequested += this.HandleWindowActivateRequested;
            window.AttachRequested += this.HandleWindowAttachRequested;
            window.CloseRequested += this.HandleWindowCloseRequested;
            window.MaximizeRequested += this.HandleWindowMaximizeRequested;
            window.MinimizeRequested += this.HandleWindowMinimizeRequested;
            window.MoveRequested += this.HandleWindowMoveRequested;
            window.RestoreRequested += this.HandleWindowRestoreRequested;
            window.ResizeRequested += this.HandleWindowResizeRequested;
            window.UnstackRequested += this.HandleWindowUnstackRequested;
            window.StackRequested += this.HandleWindowStackRequested;
        }

        /// <summary>
        /// Unsubscribes the current instance from the request events of a <see cref="WorkspaceWindowViewModel"/>.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to unhook.</param>
        private void UnhookWindow(WorkspaceWindowViewModel window)
        {
            window.ActivateRequested -= this.HandleWindowActivateRequested;
            window.AttachRequested -= this.HandleWindowAttachRequested;
            window.CloseRequested -= this.HandleWindowCloseRequested;
            window.MaximizeRequested -= this.HandleWindowMaximizeRequested;
            window.MinimizeRequested -= this.HandleWindowMinimizeRequested;
            window.MoveRequested -= this.HandleWindowMoveRequested;
            window.RestoreRequested -= this.HandleWindowRestoreRequested;
            window.ResizeRequested -= this.HandleWindowResizeRequested;
            window.UnstackRequested -= this.HandleWindowUnstackRequested;
            window.StackRequested -= this.HandleWindowStackRequested;
        }

        /// <summary>
        /// Handles a request to activate a window by routing it to <see cref="ActivateWindow"/>.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowActivateRequestedEventArgs"/> for the event.</param>
        private void HandleWindowActivateRequested(Object? sender, WindowActivateRequestedEventArgs eventArgs)
        {
            _ = this.ActivateWindow(eventArgs.Window);
        }

        /// <summary>
        /// Handles a request to attach a window back to the primary workspace by raising
        /// the <see cref="WindowAttachRequested"/> event so an owning
        /// <see cref="WorkspaceManager"/> can perform the transfer.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowAttachRequestedEventArgs"/> for the event.</param>
        private void HandleWindowAttachRequested(Object? sender, WindowAttachRequestedEventArgs eventArgs)
        {
            this.OnWindowAttachRequested(eventArgs);
        }

        /// <summary>
        /// Handles a request to unstack a window's selected tab by raising the
        /// <see cref="WindowUnstackRequested"/> event so an owning
        /// <see cref="WorkspaceManager"/> can create the new window.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowUnstackRequestedEventArgs"/> for the event.</param>
        private void HandleWindowUnstackRequested(Object? sender, WindowUnstackRequestedEventArgs eventArgs)
        {
            this.OnWindowUnstackRequested(eventArgs);
        }

        /// <summary>
        /// Handles a request to stack a window's tabs onto another window by raising the
        /// <see cref="WindowStackRequested"/> event so an owning
        /// <see cref="WorkspaceManager"/> can perform the merge.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowStackRequestedEventArgs"/> for the event.</param>
        private void HandleWindowStackRequested(Object? sender, WindowStackRequestedEventArgs eventArgs)
        {
            this.OnWindowStackRequested(eventArgs);
        }

        /// <summary>
        /// Handles a request to move a window by raising the <see cref="WindowMoveRequested"/> event.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowMoveRequestedEventArgs"/> for the event.</param>
        private void HandleWindowMoveRequested(Object? sender, WindowMoveRequestedEventArgs eventArgs)
        {
            this.OnWindowMoveRequested(eventArgs);
        }

        /// <summary>
        /// Handles a request to resize a window by raising the <see cref="WindowResizeRequested"/> event.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowResizeRequestedEventArgs"/> for the event.</param>
        private void HandleWindowResizeRequested(Object? sender, WindowResizeRequestedEventArgs eventArgs)
        {
            this.OnWindowResizeRequested(eventArgs);
        }

        /// <summary>
        /// Handles a request to close a window by routing it to <see cref="CloseWindow"/>.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowCloseRequestedEventArgs"/> for the event.</param>
        private void HandleWindowCloseRequested(Object? sender, WindowCloseRequestedEventArgs eventArgs)
        {
            _ = this.CloseWindow(eventArgs.Window);
        }

        /// <summary>
        /// Handles a request to maximize a window by routing it to <see cref="MaximizeWindow"/>.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowMaximizeRequestedEventArgs"/> for the event.</param>
        private void HandleWindowMaximizeRequested(Object? sender, WindowMaximizeRequestedEventArgs eventArgs)
        {
            _ = this.MaximizeWindow(eventArgs.Window);
        }

        /// <summary>
        /// Handles a request to minimize a window by routing it to <see cref="MinimizeWindow"/>.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowMinimizeRequestedEventArgs"/> for the event.</param>
        private void HandleWindowMinimizeRequested(Object? sender, WindowMinimizeRequestedEventArgs eventArgs)
        {
            _ = this.MinimizeWindow(eventArgs.Window);
        }

        /// <summary>
        /// Handles a request to restore a window by routing it to <see cref="RestoreWindow"/>.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowRestoreRequestedEventArgs"/> for the event.</param>
        private void HandleWindowRestoreRequested(Object? sender, WindowRestoreRequestedEventArgs eventArgs)
        {
            _ = this.RestoreWindow(eventArgs.Window);
        }

        /// <summary>
        /// Unhooks windows that are removed from the <see cref="Windows"/> collection.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="NotifyCollectionChangedEventArgs"/> for the event.</param>
        private void OnWindowsChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            if (eventArgs.OldItems is not null)
            {
                foreach (WorkspaceWindowViewModel window in eventArgs.OldItems.OfType<WorkspaceWindowViewModel>())
                {
                    _ = this.restoredBounds.Remove(window);
                    this.UnhookWindow(window);
                }
            }
        }

        /// <summary>
        /// Handles hooking a single <see cref="WindowPaneViewModel"/> so the current instance
        /// will be notified of changes.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void HookItem(WindowPaneViewModel item)
        {
            this.items.Add(item);
            this.MonitorItem(item);
            item.FloatRequested += this.HandleItemFloatRequested;
        }

        /// <summary>
        /// Handles hooking a single <see cref="WindowPaneViewModel"/> so the current instance
        /// will be notified of changes.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void MonitorItem(WindowPaneViewModel item)
        {
            this.UnmonitorItem(item); // Safety mechanism for HiddenItems collection changes.
            item.CloseRequested += this.HandleItemCloseRequested;
            item.HideRequested += this.HandleItemHideRequested;
            item.MakeActiveRequested += this.HandleItemActivateRequested;
            item.MaximizeRequested += this.HandleItemMaximizeRequested;
            item.MoveRequested += this.HandleItemMoveRequested;
            item.ShowRequested += this.HandleItemShowRequested;
        }

        /// <summary>
        /// Handles changes to the <see cref="items"/> collection by notifying
        /// <see cref="INotifyPropertyChanged"/> subscribers that the <see cref="Items"/>
        /// property has changed.
        /// </summary>
        /// <param name="sender">
        /// The <see cref="Object"/> that raised the event (the <see cref="ObservableCollection{T}"/>).
        /// </param>
        /// <param name="eventArgs">
        /// The <see cref="NotifyCollectionChangedEventArgs"/> containing details
        /// about which items were added, removed, or reset.
        /// </param>
        private void OnItemsChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            this.OnPropertyChanged(nameof(this.Items));
        }

        /// <summary>
        /// Handles changes to the <see cref="hiddenItems"/> collection by attaching
        /// or detaching event handlers for each added or removed <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="sender">
        /// The <see cref="Object"/> that raised the event (the <see cref="ObservableCollection{T}"/>).
        /// </param>
        /// <param name="eventArgs">
        /// The <see cref="NotifyCollectionChangedEventArgs"/> containing details
        /// about which items were added, removed, or reset.
        /// </param>
        private void OnHiddenItemsChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            if (eventArgs.Action is NotifyCollectionChangedAction.Add && eventArgs.NewItems is not null)
            {
                foreach (WindowPaneViewModel item in eventArgs.NewItems)
                {
                    this.MonitorItem(item);
                }
            }

            if (eventArgs.Action is NotifyCollectionChangedAction.Remove && eventArgs.OldItems is not null)
            {
                foreach (WindowPaneViewModel item in eventArgs.OldItems)
                {
                    this.UnmonitorItem(item);
                }
            }

            // Reset - collection replaced (rare, but possible)
            // Note: For Reset, OldItems/NewItems are null per ObservableCollection contract.
            // We cannot reliably unmonitor items that were removed, so items removed during a Reset
            // may retain their request handlers until they are garbage collected. This is acceptable
            // because the collection is owned by this workspace and items are not externally retained;
            // the handlers are weak references from the item to this manager, not the reverse.
            // MonitorItem is idempotent, so re-monitoring current items is safe.
            if (eventArgs.Action is NotifyCollectionChangedAction.Reset)
            {
                System.Diagnostics.Debug.WriteLine($"[WorkspaceManager] HiddenItems Reset detected. OldItems count: {eventArgs.OldItems?.Count ?? 0}");

                foreach (WindowPaneViewModel item in eventArgs.OldItems ?? Array.Empty<WindowPaneViewModel>())
                {
                    this.UnmonitorItem(item);
                }

                foreach (WindowPaneViewModel item in this.hiddenItems)
                {
                    this.MonitorItem(item);
                }
            }
        }

        /// <summary>
        /// Removes all handlers for a <see cref="WindowPaneViewModel"/> so the current instance
        /// will no longer be notified of changes.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void UnhookItem(WindowPaneViewModel item)
        {
            _ = this.items.Remove(item);
            this.UnmonitorItem(item);
            item.FloatRequested -= this.HandleItemFloatRequested;
        }

        /// <summary>
        /// Removes all handlers for a <see cref="WindowPaneViewModel"/> so the current instance
        /// will no longer be notified of changes.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void UnmonitorItem(WindowPaneViewModel item)
        {
            item.CloseRequested -= this.HandleItemCloseRequested;
            item.HideRequested -= this.HandleItemHideRequested;
            item.MakeActiveRequested -= this.HandleItemActivateRequested;
            item.MaximizeRequested -= this.HandleItemMaximizeRequested;
            item.MoveRequested -= this.HandleItemMoveRequested;
            item.ShowRequested -= this.HandleItemShowRequested;
        }

        /// <inheritdoc/>
        partial void OnActiveItemChanged(WindowPaneViewModel? oldValue, WindowPaneViewModel? newValue)
        {
            oldValue?.Active = false;
            newValue?.Active = true;
        }

        /// <summary>
        /// Closes any <see cref="WorkspaceWindowViewModel"/> that no longer contains any tabs.
        /// </summary>
        /// <remarks>
        /// Called after item removal so that windows do not linger once their last tab is
        /// minimized, hidden, or removed.
        /// </remarks>
        private void CloseEmptyWindows()
        {
            List<WorkspaceWindowViewModel> emptyWindows = [.. this.Windows.Where(window => window.Tabs.Count == 0)];

            foreach (WorkspaceWindowViewModel window in emptyWindows)
            {
                _ = this.CloseWindow(window);
            }
        }
    }
}
