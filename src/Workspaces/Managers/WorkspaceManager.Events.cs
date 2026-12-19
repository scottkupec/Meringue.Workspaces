// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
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
        /// <summary>Occurs when the layout of the workspace has changed.</summary>
        public event EventHandler<LayoutChangedEventArgs>? LayoutChanged;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> has been made active.</summary>
        public event EventHandler<PaneActivatedEventArgs>? PaneActivated;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being made active</summary>
        public event EventHandler<PaneActivatingEventArgs>? PaneActivating;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> has been closed.</summary>
        public event EventHandler<PaneClosedEventArgs>? PaneClosed;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being closed</summary>
        public event EventHandler<PaneClosingEventArgs>? PaneClosing;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> requests to be floated into its own window.</summary>
        public event EventHandler<PaneFloatRequestedEventArgs>? PaneFloatRequested;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> has been hidden.</summary>
        public event EventHandler<PaneHiddenEventArgs>? PaneHidden;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being hidden</summary>
        public event EventHandler<PaneHidingEventArgs>? PaneHiding;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is maximized as part of a window operation.</summary>
        public event EventHandler<PaneMaximizedEventArgs>? PaneMaximized;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being maximized as part of a window operation.</summary>
        public event EventHandler<PaneMaximizingEventArgs>? PaneMaximizing;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is minimized as part of a window operation.</summary>
        public event EventHandler<PaneMinimizedEventArgs>? PaneMinimized;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being minimized as part of a window operation.</summary>
        public event EventHandler<PaneMinimizingEventArgs>? PaneMinimizing;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> has been moved.</summary>
        public event EventHandler<PaneMovedEventArgs>? PaneMoved;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being moved.</summary>
        public event EventHandler<PaneMovingEventArgs>? PaneMoving;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is restored as part of a window operation.</summary>
        public event EventHandler<PaneRestoredEventArgs>? PaneRestored;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being restored as part of a window operation.</summary>
        public event EventHandler<PaneRestoringEventArgs>? PaneRestoring;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is resized as part of a window operation.</summary>
        public event EventHandler<PaneResizedEventArgs>? PaneResized;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being resized as part of a window operation.</summary>
        public event EventHandler<PaneResizingEventArgs>? PaneResizing;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being shown (restored from hidden state).</summary>
        public event EventHandler<PaneShowingEventArgs>? PaneShowing;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> has been shown (restored from hidden state).</summary>
        public event EventHandler<PaneShownEventArgs>? PaneShown;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is stacked onto another window.</summary>
        public event EventHandler<PaneStackedEventArgs>? PaneStacked;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being stacked onto another window.</summary>
        public event EventHandler<PaneStackingEventArgs>? PaneStacking;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is unstacked into a new window.</summary>
        public event EventHandler<PaneUnstackedEventArgs>? PaneUnstacked;

        /// <summary>Occurs when a <see cref="WindowPaneViewModel"/> is being unstacked into a new window.</summary>
        public event EventHandler<PaneUnstackingEventArgs>? PaneUnstacking;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is activated.</summary>
        public event EventHandler<WindowActivatedEventArgs>? WindowActivated;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being activated.</summary>
        public event EventHandler<WindowActivatingEventArgs>? WindowActivating;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> requests to be attached back to the primary workspace.</summary>
        public event EventHandler<WindowAttachRequestedEventArgs>? WindowAttachRequested;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is closed.</summary>
        public event EventHandler<WindowClosedEventArgs>? WindowClosed;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being closed.</summary>
        public event EventHandler<Workspaces.Events.WindowClosingEventArgs>? WindowClosing;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is created and added to the workspace.</summary>
        public event EventHandler<WindowCreatedEventArgs>? WindowCreated;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is hidden from the canvas.</summary>
        public event EventHandler<WindowHiddenEventArgs>? WindowHidden;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being hidden from the canvas.</summary>
        public event EventHandler<WindowHidingEventArgs>? WindowHiding;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is maximized.</summary>
        public event EventHandler<WindowMaximizedEventArgs>? WindowMaximized;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being maximized.</summary>
        public event EventHandler<WindowMaximizingEventArgs>? WindowMaximizing;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is minimized.</summary>
        public event EventHandler<WindowMinimizedEventArgs>? WindowMinimized;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being minimized.</summary>
        public event EventHandler<WindowMinimizingEventArgs>? WindowMinimizing;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is moved.</summary>
        public event EventHandler<WindowMovedEventArgs>? WindowMoved;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests to be moved to a new
        /// workspace-relative position.
        /// </summary>
        public event EventHandler<WindowMoveRequestedEventArgs>? WindowMoveRequested;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being moved.</summary>
        public event EventHandler<WindowMovingEventArgs>? WindowMoving;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is restored.</summary>
        public event EventHandler<WindowRestoredEventArgs>? WindowRestored;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being restored.</summary>
        public event EventHandler<WindowRestoringEventArgs>? WindowRestoring;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is resized.</summary>
        public event EventHandler<Workspaces.Events.WindowResizedEventArgs>? WindowResized;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests to be resized to a new
        /// workspace-relative size.
        /// </summary>
        public event EventHandler<WindowResizeRequestedEventArgs>? WindowResizeRequested;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being resized.</summary>
        public event EventHandler<WindowResizingEventArgs>? WindowResizing;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being shown on the canvas.</summary>
        public event EventHandler<WindowShowingEventArgs>? WindowShowing;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is shown on the canvas.</summary>
        public event EventHandler<WindowShownEventArgs>? WindowShown;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is stacked onto another window.</summary>
        public event EventHandler<WindowStackedEventArgs>? WindowStacked;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being stacked onto another window.</summary>
        public event EventHandler<WindowStackingEventArgs>? WindowStacking;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests that its tabs be stacked
        /// onto another window.
        /// </summary>
        public event EventHandler<WindowStackRequestedEventArgs>? WindowStackRequested;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is unstacked into a new window.</summary>
        public event EventHandler<WindowUnstackedEventArgs>? WindowUnstacked;

        /// <summary>Occurs when a <see cref="WorkspaceWindowViewModel"/> is being unstacked into a new window.</summary>
        public event EventHandler<WindowUnstackingEventArgs>? WindowUnstacking;

        /// <summary>
        /// Occurs when a <see cref="WorkspaceWindowViewModel"/> requests that its selected tab be
        /// unstacked into a new window.
        /// </summary>
        public event EventHandler<WindowUnstackRequestedEventArgs>? WindowUnstackRequested;

        /// <summary>
        /// Raises the <see cref="LayoutChanged"/> event.
        /// </summary>
        /// <param name="eventArgs">The event arguments.</param>
        protected virtual void OnLayoutChanged(LayoutChangedEventArgs eventArgs) => this.LayoutChanged?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneActivated"/> event when an item is made active.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneActivatedEventArgs"/> for the event.</param>
        protected virtual void OnPaneActivated(PaneActivatedEventArgs eventArgs) => this.PaneActivated?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneActivating"/> event when item is in the process of being made active.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneActivatingEventArgs"/> for the event.</param>
        protected virtual void OnPaneActivating(PaneActivatingEventArgs eventArgs) => this.PaneActivating?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneClosed"/> event when an item is closed.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneClosedEventArgs"/> for the event.</param>
        protected virtual void OnPaneClosed(PaneClosedEventArgs eventArgs)
        {
            this.PaneClosed?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="PaneClosing"/> event when item is in the process of being closed.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneClosingEventArgs"/> for the event.</param>
        protected virtual void OnPaneClosing(PaneClosingEventArgs eventArgs) => this.PaneClosing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneFloatRequested"/> event when an item requests to be floated
        /// into its own window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneFloatRequestedEventArgs"/> for the event.</param>
        protected virtual void OnPaneFloatRequested(PaneFloatRequestedEventArgs eventArgs) => this.PaneFloatRequested?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneHidden"/> event when an item is hidden.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneHiddenEventArgs"/> for the event.</param>
        protected virtual void OnPaneHidden(PaneHiddenEventArgs eventArgs)
        {
            this.PaneHidden?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="PaneHiding"/> event when a item is being hidden.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneHidingEventArgs"/> for the event.</param>
        protected virtual void OnPaneHiding(PaneHidingEventArgs eventArgs) => this.PaneHiding?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneMaximized"/> event when an item has been maximized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMaximizedEventArgs"/> for the event.</param>
        protected virtual void OnPaneMaximized(PaneMaximizedEventArgs eventArgs) => this.PaneMaximized?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneMaximizing"/> event when an item is being maximized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMaximizingEventArgs"/> for the event.</param>
        protected virtual void OnPaneMaximizing(PaneMaximizingEventArgs eventArgs) => this.PaneMaximizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneMinimized"/> event when an item has been minimized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMinimizedEventArgs"/> for the event.</param>
        protected virtual void OnPaneMinimized(PaneMinimizedEventArgs eventArgs) => this.PaneMinimized?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneMinimizing"/> event when an item is being minimized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMinimizingEventArgs"/> for the event.</param>
        protected virtual void OnPaneMinimizing(PaneMinimizingEventArgs eventArgs) => this.PaneMinimizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneMoved"/> event when an item has been moved.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMovedEventArgs"/> for the event.</param>
        protected virtual void OnPaneMoved(PaneMovedEventArgs eventArgs)
        {
            this.PaneMoved?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="PaneMoving"/> event when an item is in the process of being moved.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneMovingEventArgs"/> for the event.</param>
        protected virtual void OnPaneMoving(PaneMovingEventArgs eventArgs) => this.PaneMoving?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneResized"/> event when an item has been resized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneResizedEventArgs"/> for the event.</param>
        protected virtual void OnPaneResized(PaneResizedEventArgs eventArgs) => this.PaneResized?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneResizing"/> event when an item is being resized.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneResizingEventArgs"/> for the event.</param>
        protected virtual void OnPaneResizing(PaneResizingEventArgs eventArgs) => this.PaneResizing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneRestored"/> event when an item has been restored.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneRestoredEventArgs"/> for the event.</param>
        protected virtual void OnPaneRestored(PaneRestoredEventArgs eventArgs) => this.PaneRestored?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneRestoring"/> event when an item is being restored.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneRestoringEventArgs"/> for the event.</param>
        protected virtual void OnPaneRestoring(PaneRestoringEventArgs eventArgs) => this.PaneRestoring?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneShowing"/> event when a workspace is in the process of being attached.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneShowingEventArgs"/> for the event.</param>
        protected virtual void OnPaneShowing(PaneShowingEventArgs eventArgs) => this.PaneShowing?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneShown"/> event.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneShownEventArgs"/> for the event.</param>
        protected virtual void OnPaneShown(PaneShownEventArgs eventArgs)
        {
            this.PaneShown?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>
        /// Raises the <see cref="PaneStacked"/> event when an item has been stacked onto another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneStackedEventArgs"/> for the event.</param>
        protected virtual void OnPaneStacked(PaneStackedEventArgs eventArgs) => this.PaneStacked?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneStacking"/> event when an item is being stacked onto another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneStackingEventArgs"/> for the event.</param>
        protected virtual void OnPaneStacking(PaneStackingEventArgs eventArgs) => this.PaneStacking?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneUnstacked"/> event when an item has been unstacked from another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneUnstackedEventArgs"/> for the event.</param>
        protected virtual void OnPaneUnstacked(PaneUnstackedEventArgs eventArgs) => this.PaneUnstacked?.Invoke(this, eventArgs);

        /// <summary>
        /// Raises the <see cref="PaneUnstacking"/> event when an item is being unstacked from another window.
        /// </summary>
        /// <param name="eventArgs">The <see cref="PaneUnstackingEventArgs"/> for the event.</param>
        protected virtual void OnPaneUnstacking(PaneUnstackingEventArgs eventArgs) => this.PaneUnstacking?.Invoke(this, eventArgs);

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

        /// <summary>Raises the <see cref="WindowActivated"/> event when a window is activated.</summary>
        /// <param name="eventArgs">The <see cref="WindowActivatedEventArgs"/> for the event.</param>
        protected virtual void OnWindowActivated(WindowActivatedEventArgs eventArgs) => this.WindowActivated?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowActivating"/> event when a window is being activated.</summary>
        /// <param name="eventArgs">The <see cref="WindowActivatingEventArgs"/> for the event.</param>
        protected virtual void OnWindowActivating(WindowActivatingEventArgs eventArgs) => this.WindowActivating?.Invoke(this, eventArgs);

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

        /// <summary>Raises the <see cref="WindowClosed"/> event when a window is closed.</summary>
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

        /// <summary>Raises the <see cref="WindowClosing"/> event when a window is being closed.</summary>
        /// <param name="eventArgs">The <see cref="WindowClosingEventArgs"/> for the event.</param>
        protected virtual void OnWindowClosing(Workspaces.Events.WindowClosingEventArgs eventArgs) => this.WindowClosing?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowHidden"/> event when a window has been hidden.</summary>
        /// <param name="eventArgs">The <see cref="WindowHiddenEventArgs"/> for the event.</param>
        protected virtual void OnWindowHidden(WindowHiddenEventArgs eventArgs) => this.WindowHidden?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowHiding"/> event when a window is being hidden.</summary>
        /// <param name="eventArgs">The <see cref="WindowHidingEventArgs"/> for the event.</param>
        protected virtual void OnWindowHiding(WindowHidingEventArgs eventArgs) => this.WindowHiding?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowMaximized"/> event when a window is maximized.</summary>
        /// <param name="eventArgs">The <see cref="WindowMaximizedEventArgs"/> for the event.</param>
        protected virtual void OnWindowMaximized(WindowMaximizedEventArgs eventArgs)
        {
            this.WindowMaximized?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>Raises the <see cref="WindowMaximizing"/> event when a window is being maximized.</summary>
        /// <param name="eventArgs">The <see cref="WindowMaximizingEventArgs"/> for the event.</param>
        protected virtual void OnWindowMaximizing(WindowMaximizingEventArgs eventArgs) => this.WindowMaximizing?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowMinimized"/> event when a window is minimized.</summary>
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

        /// <summary>Raises the <see cref="WindowMinimizing"/> event when a window is being minimized.</summary>
        /// <param name="eventArgs">The <see cref="WindowMinimizingEventArgs"/> for the event.</param>
        protected virtual void OnWindowMinimizing(WindowMinimizingEventArgs eventArgs) => this.WindowMinimizing?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowMoved"/> event when a window is moved.</summary>
        /// <param name="eventArgs">The <see cref="WindowMovedEventArgs"/> for the event.</param>
        protected virtual void OnWindowMoved(WindowMovedEventArgs eventArgs)
        {
            this.WindowMoved?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>Raises the <see cref="WindowMoving"/> event when a window is being moved.</summary>
        /// <param name="eventArgs">The <see cref="WindowMovingEventArgs"/> for the event.</param>
        protected virtual void OnWindowMoving(WindowMovingEventArgs eventArgs) => this.WindowMoving?.Invoke(this, eventArgs);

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

        /// <summary>Raises the <see cref="WindowResized"/> event when a window is resized.</summary>
        /// <param name="eventArgs">The <see cref="WindowResizedEventArgs"/> for the event.</param>
        protected virtual void OnWindowResized(Workspaces.Events.WindowResizedEventArgs eventArgs)
        {
            this.WindowResized?.Invoke(this, eventArgs);
            this.OnLayoutChanged(new LayoutChangedEventArgs());
        }

        /// <summary>Raises the <see cref="WindowResizing"/> event when a window is being resized.</summary>
        /// <param name="eventArgs">The <see cref="WindowResizingEventArgs"/> for the event.</param>
        protected virtual void OnWindowResizing(WindowResizingEventArgs eventArgs) => this.WindowResizing?.Invoke(this, eventArgs);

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

        /// <summary>Raises the <see cref="WindowRestored"/> event when a window is restored.</summary>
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

        /// <summary>Raises the <see cref="WindowRestoring"/> event when a window is being restored.</summary>
        /// <param name="eventArgs">The <see cref="WindowRestoringEventArgs"/> for the event.</param>
        protected virtual void OnWindowRestoring(WindowRestoringEventArgs eventArgs) => this.WindowRestoring?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowShowing"/> event when a window is being shown.</summary>
        /// <param name="eventArgs">The <see cref="WindowShowingEventArgs"/> for the event.</param>
        protected virtual void OnWindowShowing(WindowShowingEventArgs eventArgs) => this.WindowShowing?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowShown"/> event when a window has been shown.</summary>
        /// <param name="eventArgs">The <see cref="WindowShownEventArgs"/> for the event.</param>
        protected virtual void OnWindowShown(WindowShownEventArgs eventArgs) => this.WindowShown?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowStacked"/> event when a window has been stacked onto another window.</summary>
        /// <param name="eventArgs">The <see cref="WindowStackedEventArgs"/> for the event.</param>
        protected virtual void OnWindowStacked(WindowStackedEventArgs eventArgs) => this.WindowStacked?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowStacking"/> event when a window is being stacked onto another window.</summary>
        /// <param name="eventArgs">The <see cref="WindowStackingEventArgs"/> for the event.</param>
        protected virtual void OnWindowStacking(WindowStackingEventArgs eventArgs) => this.WindowStacking?.Invoke(this, eventArgs);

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

            if (sourceWindow.Tabs.Count == 0 || this.FindWindow(eventArgs.TargetWindowId) is not { } targetWindow || ReferenceEquals(targetWindow, sourceWindow))
            {
                return;
            }

            this.StackWindow(sourceWindow, targetWindow);
        }

        /// <summary>Raises the <see cref="WindowUnstacked"/> event when a window has been unstacked from another window.</summary>
        /// <param name="eventArgs">The <see cref="WindowUnstackedEventArgs"/> for the event.</param>
        protected virtual void OnWindowUnstacked(WindowUnstackedEventArgs eventArgs) => this.WindowUnstacked?.Invoke(this, eventArgs);

        /// <summary>Raises the <see cref="WindowUnstacking"/> event when a window is being unstacked from another window.</summary>
        /// <param name="eventArgs">The <see cref="WindowUnstackingEventArgs"/> for the event.</param>
        protected virtual void OnWindowUnstacking(WindowUnstackingEventArgs eventArgs) => this.WindowUnstacking?.Invoke(this, eventArgs);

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
                this.FloatSinglePane(item, eventArgs.ScreenLocation, eventArgs.WindowSize);
            }
            else
            {
                _ = this.UnstackPane(eventArgs.Window, item);
            }
        }

        /// <summary>
        /// Moves a <see cref="WindowPaneViewModel"/> to a target <see cref="WorkspaceWindowViewModel"/>,
        /// either reordering it within the same window or transferring it to a different window.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to move.</param>
        /// <param name="targetWindow">The <see cref="WorkspaceWindowViewModel"/> to move the pane to.</param>
        /// <param name="insertionIndex">The zero-based index at which to insert the pane, if applicable.</param>
        /// <returns><c>true</c> if the pane was moved; otherwise, <c>false</c>.</returns>
        private static Boolean MoveTab(WindowPaneViewModel pane, WorkspaceWindowViewModel targetWindow, Int32? insertionIndex)
        {
            ArgumentNullException.ThrowIfNull(pane);
            ArgumentNullException.ThrowIfNull(targetWindow);

            // Reorder within the same window.
            if (ReferenceEquals(pane.Window, targetWindow))
            {
                return targetWindow.MoveTab(pane, insertionIndex);
            }

            // Transfer between windows.
            if (pane.Window is not null && !pane.Window.RemoveTab(pane))
            {
                return false;
            }

            targetWindow.InsertTab(pane, insertionIndex ?? targetWindow.Tabs.Count);
            return true;
        }

        /// <summary>Raises a non-cancellable after item event for each item in the collection.</summary>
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

        /// <summary>Raises a cancellable before item event for each item in the collection.</summary>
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

        /// <summary>Raises the after stack events for a window and the specified items.</summary>
        /// <remarks>
        /// Used by the <see cref="WorkspaceManager"/> to raise the <see cref="WindowStacked"/> and
        /// <see cref="PaneStacked"/> events after moving a window's items onto another window.
        /// </remarks>
        /// <param name="window">The window that was stacked.</param>
        /// <param name="items">The items that were stacked.</param>
        private void RaiseWindowStacked(WorkspaceWindowViewModel window, IReadOnlyList<WindowPaneViewModel> items)
        {
            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(items);

            WorkspaceManager.RaiseItemAfterEvents(items, (item) => new PaneStackedEventArgs(item), this.OnPaneStacked);
            this.OnWindowStacked(new WindowStackedEventArgs(window));
        }

        /// <summary>Raises the before (cancellable) stack events for a window and the specified items.</summary>
        /// <remarks>
        /// Used by the <see cref="WorkspaceManager"/> to raise the <see cref="WindowStacking"/> and
        /// <see cref="PaneStacking"/> events before moving a window's items onto another window.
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

            return !stackingArgs.Cancel && !WorkspaceManager.RaiseItemBeforeEvents(items, (item) => new PaneStackingEventArgs(item), this.OnPaneStacking);
        }
    }
}
