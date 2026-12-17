// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Meringue.Workspaces.Events;

namespace Meringue.Workspaces.ViewModels
{
    /// <summary>
    /// Defines the view model for a window on the workspace canvas.
    /// </summary>
    /// <remarks>
    /// A window is a tab panel with its own geometry and state. Geometry is expressed in
    /// workspace-relative coordinates (fractions of the workspace canvas, 0..1). This is the
    /// window-manager replacement for the legacy tab node view model.
    /// </remarks>
    public partial class WorkspaceWindowViewModel : ObservableObject
    {
        /// <summary>
        /// Gets the minimize command.
        /// </summary>
        private readonly RelayCommand minimizeCommand;

        /// <summary>
        /// Gets or sets the workspace-relative X coordinate of the window's left edge.
        /// </summary>
        [ObservableProperty]
        private Double x;

        /// <summary>
        /// Gets or sets the workspace-relative Y coordinate of the window's top edge.
        /// </summary>
        [ObservableProperty]
        private Double y;

        /// <summary>
        /// Gets or sets the workspace-relative width of the window.
        /// </summary>
        [ObservableProperty]
        private Double width = 0.5;

        /// <summary>
        /// Gets or sets the workspace-relative height of the window.
        /// </summary>
        [ObservableProperty]
        private Double height = 0.5;

        /// <summary>
        /// Gets or sets the z-order of the window. Higher values are drawn on top.
        /// </summary>
        [ObservableProperty]
        private Int32 zIndex;

        /// <summary>
        /// Gets or sets the display state of the window.
        /// </summary>
        [ObservableProperty]
        private WindowState state = WindowState.Normal;

        /// <summary>
        /// Gets the currently selected <see cref="WindowPaneViewModel"/>.
        /// </summary>
        [ObservableProperty]
        private WindowPaneViewModel? selected;

        /// <summary>
        /// Gets or sets a value indicating whether the window is being shown as a hover preview.
        /// </summary>
        /// <remarks>
        /// Set while the user hovers the window's entry in the <c>Taskbar</c>. A previewed
        /// minimized window is shown at its restore location with reduced opacity so the user can
        /// see the whole window (including its tab strip) before restoring it.
        /// </remarks>
        [ObservableProperty]
        private Boolean isPreviewing;

        /// <summary>
        /// Gets or sets a value indicating whether the window is hidden from the canvas.
        /// </summary>
        /// <remarks>
        /// A hidden window is kept in memory (along with its tabs) but is not rendered on the
        /// workspace canvas. This is independent of <see cref="State"/>: a window can be hidden
        /// while in any display state and is restored to that same state when shown.
        /// </remarks>
        [ObservableProperty]
        private Boolean isHidden;

        /// <summary>
        /// Gets or sets a value indicating whether the window is floating in its own OS window.
        /// </summary>
        /// <remarks>
        /// When <c>true</c>, the window is rendered in its own borderless OS window rather than on
        /// the primary workspace canvas. The window's <see cref="X"/>, <see cref="Y"/>,
        /// <see cref="Width"/>, and <see cref="Height"/> are workspace-relative and only meaningful
        /// when docked; while floating they are <c>(0, 0, 1, 1)</c> and the real screen
        /// position/size lives on the OS window.
        /// </remarks>
        [ObservableProperty]
        private Boolean floating;

        /// <summary>
        /// Initializes a new instance of the <see cref="WorkspaceWindowViewModel"/> class.
        /// </summary>
        public WorkspaceWindowViewModel()
        {
            this.minimizeCommand = new RelayCommand(this.RequestMinimize);
            this.ObservableTabs.CollectionChanged += this.OnTabsItemsChanged;
        }

        /// <summary>
        /// Occurs when a request is made to activate this window.
        /// </summary>
        public event EventHandler<WindowActivateRequestedEventArgs>? ActivateRequested;

        /// <summary>
        /// Occurs when a request is made to close this window.
        /// </summary>
        public event EventHandler<WindowCloseRequestedEventArgs>? CloseRequested;

        /// <summary>
        /// Occurs when a request is made to maximize this window.
        /// </summary>
        public event EventHandler<WindowMaximizeRequestedEventArgs>? MaximizeRequested;

        /// <summary>
        /// Occurs when a request is made to minimize this window.
        /// </summary>
        public event EventHandler<WindowMinimizeRequestedEventArgs>? MinimizeRequested;

        /// <summary>
        /// Occurs when a request is made to move this window.
        /// </summary>
        public event EventHandler<WindowMoveRequestedEventArgs>? MoveRequested;

        /// <summary>
        /// Occurs when a request is made to resize this window.
        /// </summary>
        public event EventHandler<WindowResizeRequestedEventArgs>? ResizeRequested;

        /// <summary>
        /// Occurs when a request is made to restore this window.
        /// </summary>
        public event EventHandler<WindowRestoreRequestedEventArgs>? RestoreRequested;

        /// <summary>
        /// Occurs when a request is made to attach this (floated) window back to the primary workspace.
        /// </summary>
        public event EventHandler<WindowAttachRequestedEventArgs>? AttachRequested;

        /// <summary>
        /// Occurs when a request is made to unstack the selected tab of this window into a new window.
        /// </summary>
        public event EventHandler<WindowUnstackRequestedEventArgs>? UnstackRequested;

        /// <summary>
        /// Occurs when a request is made to stack this window's tabs onto another window.
        /// </summary>
        public event EventHandler<WindowStackRequestedEventArgs>? StackRequested;

        /// <summary>
        /// Gets the id of the window.
        /// </summary>
        public String Id { get; init; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Gets the command that requests the window be minimized.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="MinimizeRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand MinimizeCommand => this.minimizeCommand;

        /// <summary>
        /// Gets a property dictionary usable for attaching implementation specific information
        /// to the current instance.
        /// </summary>
        public Dictionary<Object, Object> Tags { get; } = [];

        /// <summary>
        /// Gets the bounds of the window in workspace-relative coordinates.
        /// </summary>
        public Rect Bounds => new(this.X, this.Y, this.Width, this.Height);

        /// <summary>
        /// Gets or sets the bounds to restore to when the window is un-maximized.
        /// </summary>
        /// <remarks>
        /// Populated when the window is maximized; <c>null</c> when the window is not maximized.
        /// </remarks>
        public Rect? RestoredBounds { get; set; }

        /// <summary>
        /// Gets or sets the <see cref="WindowPaneViewModel"/> presented by the window's tab panel.
        /// </summary>
        /// <remarks>
        /// Returns <c>null</c> while the window is minimized and not being previewed so the tab
        /// panel releases the selected item's content visual. While a minimized window is shown as
        /// a hover preview, <see cref="Selected"/> is presented so the preview displays the
        /// window's active content. Restoring the window re-presents <see cref="Selected"/>.
        /// </remarks>
        public WindowPaneViewModel? PresentedSelected
        {
            get => (this.State == WindowState.Minimized && !this.IsPreviewing) ? null : this.Selected;
            set => this.Selected = value;
        }

        /// <summary>
        /// Gets the list of <see cref="WindowPaneViewModel"/>s presented as tabs.
        /// </summary>
        public IReadOnlyList<WindowPaneViewModel> Tabs => this.ObservableTabs;

        /// <summary>
        /// Gets the display title of the window, derived from the active tab.
        /// </summary>
        /// <remarks>
        /// Returns the title of the selected tab, falling back to the first tab's title, or the
        /// window <see cref="Id"/> when the window has no tabs.
        /// </remarks>
        public String Title => this.Selected?.Title ?? this.ObservableTabs.FirstOrDefault()?.Title ?? this.Id;

        /// <summary>
        /// Gets the mutable collection of <see cref="WindowPaneViewModel"/>s currently in the window.
        /// </summary>
        internal ObservableCollection<WindowPaneViewModel> ObservableTabs { get; } = [];

        /// <summary>
        /// Adds a <see cref="WindowPaneViewModel"/> as a tab.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to be added.</param>
        public void AddTab(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            this.ObservableTabs.Add(item);
        }

        /// <summary>
        /// Removes a <see cref="WindowPaneViewModel"/> that is currently a tab.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> to be removed.</param>
        /// <returns><c>true</c> on success; otherwise, <c>false</c>.</returns>
        public Boolean RemoveTab(WindowPaneViewModel item)
        {
            Int32 index = this.ObservableTabs.IndexOf(item);
            return index < 0 || this.ObservableTabs.Remove(item);
        }

        /// <summary>
        /// Sets the bounds of the window in workspace-relative coordinates.
        /// </summary>
        /// <param name="x">The X coordinate of the left edge.</param>
        /// <param name="y">The Y coordinate of the top edge.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        public void SetBounds(Double x, Double y, Double width, Double height)
        {
            this.X = x;
            this.Y = y;
            this.Width = width;
            this.Height = height;
        }

        /// <summary>
        /// Requests that this window be activated (brought to the front and focused).
        /// </summary>
        public void RequestActivate()
        {
            WindowActivateRequestedEventArgs args = new(this);
            this.ActivateRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests that this window be closed.
        /// </summary>
        public void RequestClose()
        {
            WindowCloseRequestedEventArgs args = new(this);
            this.CloseRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests that this window be maximized.
        /// </summary>
        public void RequestMaximize()
        {
            WindowMaximizeRequestedEventArgs args = new(this);
            this.MaximizeRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests that this window be minimized.
        /// </summary>
        public void RequestMinimize()
        {
            WindowMinimizeRequestedEventArgs args = new(this);
            this.MinimizeRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests that this window be moved to a new workspace-relative position.
        /// </summary>
        /// <param name="x">The requested X coordinate.</param>
        /// <param name="y">The requested Y coordinate.</param>
        /// <returns>The <see cref="WindowMoveRequestedEventArgs"/> raised, so the caller can inspect <see cref="WindowMoveRequestedEventArgs.Cancel"/>.</returns>
        public WindowMoveRequestedEventArgs RequestMove(Double x, Double y)
        {
            WindowMoveRequestedEventArgs args = new(this, x, y);
            this.MoveRequested?.Invoke(this, args);
            return args;
        }

        /// <summary>
        /// Requests that this window be resized to a new workspace-relative size.
        /// </summary>
        /// <param name="width">The requested width.</param>
        /// <param name="height">The requested height.</param>
        /// <returns>The <see cref="WindowResizeRequestedEventArgs"/> raised, so the caller can inspect <see cref="WindowResizeRequestedEventArgs.Cancel"/>.</returns>
        public WindowResizeRequestedEventArgs RequestResize(Double width, Double height)
        {
            WindowResizeRequestedEventArgs args = new(this, width, height);
            this.ResizeRequested?.Invoke(this, args);
            return args;
        }

        /// <summary>
        /// Requests that this window be restored from its minimized or maximized state.
        /// </summary>
        public void RequestRestore()
        {
            WindowRestoreRequestedEventArgs args = new(this);
            this.RestoreRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests that this (floated) window be attached back to the primary workspace.
        /// </summary>
        public void RequestAttach()
        {
            WindowAttachRequestedEventArgs args = new(this);
            this.AttachRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests that the selected tab of this window be removed from the current tab group
        /// and placed into a new window.
        /// </summary>
        /// <param name="screenLocation">
        /// The top-left position of the new window in screen coordinates, used when the new
        /// window should be floating.
        /// </param>
        /// <param name="windowSize">
        /// The size of the new window, used when the new window should be floating.
        /// </param>
        public void RequestUnstack(PixelPoint? screenLocation, Size? windowSize)
        {
            WindowUnstackRequestedEventArgs args = new(this, screenLocation, windowSize);
            this.UnstackRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests that this window's tabs be stacked onto another window, merging the two
        /// windows into a single tab group.
        /// </summary>
        /// <param name="targetWindowId">
        /// The Id of the <see cref="WorkspaceWindowViewModel"/> to stack this window's tabs onto.
        /// </param>
        public void RequestStack(String targetWindowId)
        {
            WindowStackRequestedEventArgs args = new(this, targetWindowId);
            this.StackRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Called when the <see cref="Tabs"/> collection is added to or removed from.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="NotifyCollectionChangedEventArgs"/> for the event.</param>
        private void OnTabsItemsChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            if (eventArgs.OldItems is not null)
            {
                foreach (WindowPaneViewModel item in eventArgs.OldItems.OfType<WindowPaneViewModel>())
                {
                    item.Window = null;
                }
            }

            if (eventArgs.NewItems is not null)
            {
                foreach (WindowPaneViewModel item in eventArgs.NewItems.OfType<WindowPaneViewModel>())
                {
                    item.Window = this;
                }
            }

            Boolean visibleChanged = (eventArgs.OldItems?.OfType<WindowPaneViewModel>().Any() ?? false)
                || (eventArgs.NewItems?.OfType<WindowPaneViewModel>().Any() ?? false);

            if (visibleChanged)
            {
                this.OnPropertyChanged(nameof(this.Tabs));
            }

            this.UpdateSelected(eventArgs);
        }

        /// <summary>
        /// Raises a change notification for <see cref="PresentedSelected"/> when <see cref="State"/> changes.
        /// </summary>
        /// <param name="value">The new state.</param>
        partial void OnStateChanged(WindowState value)
        {
            this.OnPropertyChanged(nameof(this.PresentedSelected));
        }

        /// <summary>
        /// Raises change notifications for <see cref="PresentedSelected"/> and <see cref="Title"/>
        /// when <see cref="Selected"/> changes.
        /// </summary>
        /// <remarks>
        /// A window that has tabs always presents an active tab. If the selection is cleared while
        /// tabs remain (for example, the selected tab is dragged out and the tab panel pushes
        /// <c>null</c> back through the two-way <see cref="PresentedSelected"/> binding), the
        /// selection falls back to the first tab so the window never goes blank.
        /// </remarks>
        /// <param name="value">The new selection.</param>
        partial void OnSelectedChanged(WindowPaneViewModel? value)
        {
            if (value is null && this.ObservableTabs.Count > 0)
            {
                this.Selected = this.ObservableTabs[0];
                return;
            }

            this.OnPropertyChanged(nameof(this.PresentedSelected));
            this.OnPropertyChanged(nameof(this.Title));
        }

        /// <summary>
        /// Raises a change notification for <see cref="PresentedSelected"/> when <see cref="IsPreviewing"/> changes.
        /// </summary>
        /// <param name="value">The new preview state.</param>
        partial void OnIsPreviewingChanged(Boolean value)
        {
            this.OnPropertyChanged(nameof(this.PresentedSelected));
        }

        /// <summary>
        /// Keeps <see cref="Selected"/> in sync with the <see cref="Tabs"/> collection so the
        /// window always has a selected tab (the first tab) when one is added to an empty
        /// window or the current selection is removed.
        /// </summary>
        /// <param name="eventArgs">The <see cref="NotifyCollectionChangedEventArgs"/> for the event.</param>
        private void UpdateSelected(NotifyCollectionChangedEventArgs eventArgs)
        {
            switch (eventArgs.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    this.Selected ??= this.ObservableTabs.FirstOrDefault();
                    break;

                case NotifyCollectionChangedAction.Remove:
                    if (this.Selected is not null && !this.ObservableTabs.Contains(this.Selected))
                    {
                        this.Selected = this.ObservableTabs.FirstOrDefault();
                    }

                    break;

                case NotifyCollectionChangedAction.Reset:
                    if (this.Selected is null || !this.ObservableTabs.Contains(this.Selected))
                    {
                        this.Selected = this.ObservableTabs.FirstOrDefault();
                    }

                    break;

                case NotifyCollectionChangedAction.Replace:
                case NotifyCollectionChangedAction.Move:
                default:
                    break;
            }
        }
    }
}
