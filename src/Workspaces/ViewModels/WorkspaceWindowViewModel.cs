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
using Meringue.Workspaces.Managers;

namespace Meringue.Workspaces.ViewModels
{
    /// <summary>Defines the view model for a window on the workspace canvas.</summary>
    /// <remarks>
    /// A window is a tab panel with its own geometry and state. Geometry is expressed in
    /// workspace-relative coordinates (fractions of the workspace canvas, 0..1).
    /// </remarks>
    public partial class WorkspaceWindowViewModel : ObservableObject
    {
        /// <summary>The minimum workspace-relative size a window can be resized to.</summary>
        internal const Double MinimumRelativeSize = 0.1;

        /// <summary>Gets the minimize command.</summary>
        private readonly RelayCommand minimizeCommand;

        /// <summary>Gets or sets the workspace-relative height of the window.</summary>
        /// <remarks><see cref="Height"/> is canvas relative.  For a floating window, it is always 1.0.</remarks>
        [ObservableProperty]
        private Double height = 0.5;

        /// <summary>
        /// Gets or sets a value indicating whether this window is the active window in its workspace.
        /// </summary>
        /// <remarks>
        /// Maintained by the workspace manager when the active window changes. Consumers can style
        /// the active window, e.g. <c>&lt;Style Selector="workspaces|WorkspaceWindow[IsActive=true]"&gt;</c>.
        /// </remarks>
        [ObservableProperty]
        private Boolean isActive;

        /// <summary>Gets or sets a value indicating whether the window is floating in its own OS window.</summary>
        [ObservableProperty]
        private Boolean isFloating;

        /// <summary>Gets or sets a value indicating whether the window is hidden from the canvas.</summary>
        /// <remarks>
        /// A hidden window is kept in memory (along with its tabs) but is not rendered on the
        /// workspace canvas or in a floating window.<br/>
        /// This is independent of <see cref="State"/>: a window can be hidden while in any display state and is
        /// restored to that same state when shown.
        /// </remarks>
        [ObservableProperty]
        private Boolean isHidden;

        /// <summary>Gets or sets a value indicating whether the window is being shown as a hover preview.</summary>
        /// <remarks>
        /// Set while the user hovers the window's entry in the <c>Taskbar</c>. A previewed minimized window is shown at its
        /// restore location so the user can see the whole window temporarily.
        /// </remarks>
        [ObservableProperty]
        private Boolean isPreviewing;

        /// <summary>Gets the currently selected <see cref="WindowPaneViewModel"/>.</summary>
        [ObservableProperty]
        private WindowPaneViewModel? selected;

        /// <summary>Gets or sets the display state of the window.</summary>
        [ObservableProperty]
        private WorkspaceWindowState state = WorkspaceWindowState.Normal;

        /// <summary>Gets or sets the workspace-relative width of the window.</summary>
        /// <remarks><see cref="Width"/> is canvas relative.  For a floating window, it is always 1.0.</remarks>
        [ObservableProperty]
        private Double width = 0.5;

        /// <summary>Gets or sets the workspace-relative X coordinate of the window's left edge.</summary>
        /// <remarks><see cref="X"/> is canvas relative.  For a floating window, it is always 0.</remarks>
        [ObservableProperty]
        private Double x;

        /// <summary>Gets or sets the workspace-relative Y coordinate of the window's top edge.</summary>
        /// <remarks><see cref="Y"/> is canvas relative.  For a floating window, it is always 0.</remarks>
        [ObservableProperty]
        private Double y;

        /// <summary>Gets or sets the z-order of the window. Higher values are drawn on top.</summary>
        [ObservableProperty]
        private Int32 zIndex;

        /// <summary>Initializes a new instance of the <see cref="WorkspaceWindowViewModel"/> class.</summary>
        public WorkspaceWindowViewModel()
        {
            this.minimizeCommand = new RelayCommand(this.RequestMinimize);
            this.ObservableTabs.CollectionChanged += this.OnTabsItemsChanged;
        }

        /// <summary>Occurs when a request is made to activate this window.</summary>
        public event EventHandler<WindowActivateRequestedEventArgs>? ActivateRequested;

        /// <summary>Occurs when a request is made to attach this (floated) window back to the primary workspace.</summary>
        public event EventHandler<WindowAttachRequestedEventArgs>? AttachRequested;

        /// <summary>
        /// Occurs when a request is made to close this window.
        /// </summary>
        /// <remarks>
        /// This event is raised both by <see cref="RequestClose"/> and automatically when the
        /// <see cref="Tabs"/> collection becomes empty. If the resulting <c>WindowClosing</c>
        /// event is cancelled, the empty window remains on the canvas.
        /// </remarks>
        public event EventHandler<WindowCloseRequestedEventArgs>? CloseRequested;

        /// <summary>
        /// Occurs when a request is made to float this window into its own OS window.
        /// </summary>
        public event EventHandler<WindowFloatRequestedEventArgs>? FloatRequested;

        /// <summary>Occurs when a request is made to maximize this window.</summary>
        public event EventHandler<WindowMaximizeRequestedEventArgs>? MaximizeRequested;

        /// <summary>Occurs when a request is made to minimize this window.</summary>
        public event EventHandler<WindowMinimizeRequestedEventArgs>? MinimizeRequested;

        /// <summary>Occurs when a request is made to move this window.</summary>
        public event EventHandler<WindowMoveRequestedEventArgs>? MoveRequested;

        /// <summary>Occurs when a request is made to resize this window.</summary>
        public event EventHandler<WindowResizeRequestedEventArgs>? ResizeRequested;

        /// <summary>Occurs when a request is made to restore this window.</summary>
        public event EventHandler<WindowRestoreRequestedEventArgs>? RestoreRequested;

        /// <summary>Occurs when a request is made to stack this window's tabs onto another window.</summary>
        public event EventHandler<WindowStackRequestedEventArgs>? StackRequested;

        /// <summary>
        /// Occurs when the contents of the <see cref="Tabs"/> collection change.
        /// </summary>
        public event NotifyCollectionChangedEventHandler? TabsChanged;

        /// <summary>Occurs when a request is made to unstack the selected tab of this window into a new window.</summary>
        public event EventHandler<WindowUnstackRequestedEventArgs>? UnstackRequested;

        /// <summary>Gets the bounds of the window in workspace-relative coordinates.</summary>
        public Rect Bounds => new(this.X, this.Y, this.Width, this.Height);

        /// <summary>Gets the id of the window.</summary>
        public String Id { get; init; } = Guid.NewGuid().ToString("N");

        /// <summary>Gets the command that requests the window be minimized.</summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="MinimizeRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand MinimizeCommand => this.minimizeCommand;

        /// <summary>Gets or sets the <see cref="WindowPaneViewModel"/> presented by the window's tab panel.</summary>
        /// <remarks>
        /// Returns <c>null</c> while the window is minimized and not being previewed so the tab panel releases the
        /// selected pane's content visual. While a minimized window is shown as a hover preview, <see cref="Selected"/> is
        /// presented so the preview displays the window's active content. Restoring the window re-presents <see cref="Selected"/>.
        /// </remarks>
        public WindowPaneViewModel? PresentedSelected
        {
            get => (this.State == WorkspaceWindowState.Minimized && !this.IsPreviewing) ? null : this.Selected;
            set => this.Selected = value;
        }

        /// <summary>Gets the list of <see cref="WindowPaneViewModel"/>s presented as tabs.</summary>
        public IReadOnlyList<WindowPaneViewModel> Tabs => this.ObservableTabs;

        /// <summary>
        /// Gets a property dictionary usable for attaching implementation specific information
        /// to the current instance.
        /// </summary>
        public Dictionary<Object, Object> Tags { get; } = [];

        /// <summary>Gets the display title of the window, derived from the active tab.</summary>
        /// <remarks>
        /// Returns the title of the selected tab, falling back to the first tab's title, or the
        /// window <see cref="Id"/> when the window has no tabs.
        /// </remarks>
        public String Title => this.Selected?.Title ?? this.ObservableTabs.FirstOrDefault()?.Title ?? this.Id;

        /// <summary>
        /// Gets or sets a value indicating whether the window's X coordinate was declared as
        /// <c>auto</c> and resolved by the workspace's auto-layout.
        /// </summary>
        /// <remarks>
        /// Cleared when the user moves the window, which takes manual control of its position.
        /// </remarks>
        internal Boolean IsAutoX { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the window's Y coordinate was declared as
        /// <c>auto</c> and resolved by the workspace's auto-layout.
        /// </summary>
        /// <remarks>
        /// Cleared when the user moves the window, which takes manual control of its position.
        /// </remarks>
        internal Boolean IsAutoY { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the window's width was declared as
        /// <c>auto</c>, meaning it extends to the right edge of the workspace.
        /// </summary>
        /// <remarks>
        /// While set, the effective width is <c>1.0 - X</c> and tracks the workspace's right
        /// edge as it is resized. Cleared when the user resizes the window, which takes manual
        /// control of its size.
        /// </remarks>
        internal Boolean IsAutoWidth { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the window's height was declared as
        /// <c>auto</c>, meaning it extends to the bottom edge of the workspace.
        /// </summary>
        /// <remarks>
        /// While set, the effective height is <c>1.0 - Y</c> and tracks the workspace's bottom
        /// edge as it is resized. Cleared when the user resizes the window, which takes manual
        /// control of its size.
        /// </remarks>
        internal Boolean IsAutoHeight { get; set; }

        /// <summary>
        /// Gets or sets the <see cref="WorkspaceManager"/> that currently owns the current instance, if any.
        /// </summary>
        /// <remarks>
        /// Maintained by the owning <see cref="WorkspaceManager"/>: set when the window is added and
        /// cleared when it is closed. Used to resolve the owning workspace for auto-layout.
        /// </remarks>
        internal WorkspaceManager? Manager { get; set; }

        /// <summary>Gets the mutable collection of <see cref="WindowPaneViewModel"/>s currently in the window.</summary>
        private ObservableCollection<WindowPaneViewModel> ObservableTabs { get; } = [];

        /// <summary>Adds a <see cref="WindowPaneViewModel"/> as a tab.</summary>
        /// <remarks>
        /// If the pane is already a tab of another window, it is removed from that window first,
        /// so an pane can never be a member of two windows' tab lists.
        /// </remarks>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to be added.</param>
        public void AddTab(WindowPaneViewModel pane)
        {
            ArgumentNullException.ThrowIfNull(pane);
            _ = pane.Window?.RemoveTab(pane);
            this.ObservableTabs.Add(pane);
        }

        /// <summary>Inserts a <see cref="WindowPaneViewModel"/> as a tab at the specified position.</summary>
        /// <remarks>
        /// If the pane is already a tab of another window, it is removed from that window first,
        /// so an pane can never be a member of two windows' tab lists.
        /// </remarks>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to be inserted.</param>
        /// <param name="index">The zero-based index at which to insert pane item, clamped to the valid range.</param>
        public void InsertTab(WindowPaneViewModel pane, Int32 index)
        {
            ArgumentNullException.ThrowIfNull(pane);
            _ = pane.Window?.RemoveTab(pane);
            Int32 clamped = Math.Clamp(index, 0, this.ObservableTabs.Count);
            this.ObservableTabs.Insert(clamped, pane);
        }

        /// <summary>Moves a <see cref="WindowPaneViewModel"/> to a new position within the window's tabs.</summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to be moved.</param>
        /// <param name="newIndex">
        /// The zero-based index at which to place the pane, clamped to the valid range.
        /// When <c>null</c>, the pane is not moved.
        /// </param>
        /// <returns><c>true</c> if the pane was moved; otherwise, <c>false</c>.</returns>
        public Boolean MoveTab(WindowPaneViewModel pane, Int32? newIndex)
        {
            ArgumentNullException.ThrowIfNull(pane);

            Int32 oldIndex = this.ObservableTabs.IndexOf(pane);
            if (oldIndex < 0)
            {
                return false;
            }

            Int32 target = newIndex ?? oldIndex;
            if (target < 0 || target >= this.ObservableTabs.Count)
            {
                target = this.ObservableTabs.Count - 1;
            }

            if (oldIndex == target)
            {
                return false;
            }

            this.ObservableTabs.Move(oldIndex, target);
            return true;
        }

        /// <summary>Removes a <see cref="WindowPaneViewModel"/> that is currently a tab.</summary>
        /// <remarks>
        /// When the removal empties the window, <see cref="CloseRequested"/> is raised after the
        /// <see cref="Tabs"/> change notifications have completed, so the window's tab panel can
        /// process the removal before the close removes the window from the visual tree.
        /// </remarks>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to be removed.</param>
        /// <returns><c>true</c> on success; otherwise, <c>false</c>.</returns>
        public Boolean RemoveTab(WindowPaneViewModel pane)
        {
            ArgumentNullException.ThrowIfNull(pane);
            Boolean removed = this.ObservableTabs.Remove(pane);

            if (removed && this.ObservableTabs.Count == 0)
            {
                this.RequestClose();
            }

            return removed;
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
        /// Requests that this (floated) window be attached back to the primary workspace.
        /// </summary>
        public void RequestAttach()
        {
            WindowAttachRequestedEventArgs args = new(this);
            this.AttachRequested?.Invoke(this, args);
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
        /// Requests that this window be floated into its own OS window.
        /// </summary>
        /// <param name="screenLocation">
        /// The top-left position of the floated window in screen coordinates. If <c>null</c>,
        /// the default OS positioning is used.
        /// </param>
        /// <param name="windowSize">The size of the floated window. If <c>null</c>, a default size is used.</param>
        public void RequestFloat(PixelPoint? screenLocation, Size? windowSize)
        {
            WindowFloatRequestedEventArgs args = new(this, screenLocation, windowSize);
            this.FloatRequested?.Invoke(this, args);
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
        /// <param name="x">The requested X coordinate, or <c>null</c> to request an <c>auto</c> X coordinate.</param>
        /// <param name="y">The requested Y coordinate, or <c>null</c> to request an <c>auto</c> Y coordinate.</param>
        /// <returns>The <see cref="WindowMoveRequestedEventArgs"/> raised, so the caller can inspect <see cref="WindowMoveRequestedEventArgs.Cancel"/>.</returns>
        public WindowMoveRequestedEventArgs RequestMove(Double? x, Double? y)
        {
            WindowMoveRequestedEventArgs args = new(this, x, y);
            this.MoveRequested?.Invoke(this, args);
            return args;
        }

        /// <summary>
        /// Requests that this window be resized to a new workspace-relative size.
        /// </summary>
        /// <param name="width">The requested width, or <c>null</c> to request an <c>auto</c> width.</param>
        /// <param name="height">The requested height, or <c>null</c> to request an <c>auto</c> height.</param>
        /// <returns>The <see cref="WindowResizeRequestedEventArgs"/> raised, so the caller can inspect <see cref="WindowResizeRequestedEventArgs.Cancel"/>.</returns>
        public WindowResizeRequestedEventArgs RequestResize(Double? width, Double? height)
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
        /// Sets the bounds of the window in workspace-relative coordinates.
        /// </summary>
        /// <param name="x">The X coordinate of the left edge, or <c>null</c> to make the X coordinate <c>auto</c>.</param>
        /// <param name="y">The Y coordinate of the top edge, or <c>null</c> to make the Y coordinate <c>auto</c>.</param>
        /// <param name="width">The width, or <c>null</c> to make the width <c>auto</c>.</param>
        /// <param name="height">The height, or <c>null</c> to make the height <c>auto</c>.</param>
        /// <remarks>
        /// An explicit value takes manual control of that axis and clears its <c>auto</c> flag;
        /// a <c>null</c> value re-enables <c>auto</c>. When the window belongs to a workspace,
        /// auto coordinates are resolved immediately against the other windows in the workspace.
        /// </remarks>
        public void SetBounds(Double? x, Double? y, Double? width, Double? height)
        {
            if (x is null)
            {
                this.IsAutoX = true;
            }
            else
            {
                this.IsAutoX = false;
                this.X = x.Value;
            }

            if (y is null)
            {
                this.IsAutoY = true;
            }
            else
            {
                this.IsAutoY = false;
                this.Y = y.Value;
            }

            if (width is null)
            {
                this.IsAutoWidth = true;
            }
            else
            {
                this.IsAutoWidth = false;
                this.Width = width.Value;
            }

            if (height is null)
            {
                this.IsAutoHeight = true;
            }
            else
            {
                this.IsAutoHeight = false;
                this.Height = height.Value;
            }

            this.Manager?.ResolveAutoLayout(this);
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
                foreach (WindowPaneViewModel pane in eventArgs.OldItems.OfType<WindowPaneViewModel>())
                {
                    pane.Window = null;
                }
            }

            if (eventArgs.NewItems is not null)
            {
                foreach (WindowPaneViewModel pane in eventArgs.NewItems.OfType<WindowPaneViewModel>())
                {
                    pane.Window = this;
                }
            }

            Boolean visibleChanged = (eventArgs.OldItems?.OfType<WindowPaneViewModel>().Any() ?? false)
                || (eventArgs.NewItems?.OfType<WindowPaneViewModel>().Any() ?? false);

            if (visibleChanged)
            {
                this.OnPropertyChanged(nameof(this.Tabs));
            }

            this.UpdateSelected(eventArgs);
            this.TabsChanged?.Invoke(this, eventArgs);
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

        /// <summary>
        /// Raises a change notification for <see cref="PresentedSelected"/> when <see cref="IsPreviewing"/> changes.
        /// </summary>
        /// <param name="value">The new preview state.</param>
        partial void OnIsPreviewingChanged(Boolean value)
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
        /// Raises a change notification for <see cref="PresentedSelected"/> when <see cref="State"/> changes.
        /// </summary>
        /// <param name="value">The new state.</param>
        partial void OnStateChanged(WorkspaceWindowState value)
        {
            this.OnPropertyChanged(nameof(this.PresentedSelected));
        }
    }
}
