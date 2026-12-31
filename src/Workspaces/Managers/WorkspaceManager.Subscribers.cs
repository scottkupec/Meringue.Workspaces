// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Managers
{
    /// <summary>
    /// Manages the windows and panes of a workspace, including their geometry, state, and
    /// the events raised as they change.
    /// </summary>
    public partial class WorkspaceManager : ObservableObject
    {
        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be activated in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be activated.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the activate request.</param>
        private void HandlePaneActivateRequested(Object? sender, PaneActivateRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel pane = eventArgs.Pane;

            if (pane.Window is not null)
            {
                // A pane can request activation from both a pointer press and the focus change
                // that follows it, so re-activating the already-active window is a no-op.
                if (!ReferenceEquals(this.ActiveWindow, pane.Window))
                {
                    _ = this.ActivateWindow(pane.Window);
                }
            }
            else
            {
                System.Diagnostics.Debug.Assert(pane.Window is not null, "Can't activate an pane that isn't present");
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be closed.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested closing.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the close request.</param>
        private void HandlePaneCloseRequested(Object? sender, PaneCloseRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel pane = eventArgs.Pane;
            PaneClosingEventArgs closingEventArgs = new(pane);
            this.OnPaneClosing(closingEventArgs);

            if (!closingEventArgs.Cancel)
            {
                WorkspaceWindowViewModel? window = pane.Window;
                System.Diagnostics.Debug.Assert(window is not null, "Couldn't find pane being closed.");

                if (window is not null)
                {
                    _ = window.RemoveTab(pane);
                }

                this.OnPaneClosed(new PaneClosedEventArgs(pane));
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be floated in the UI by
        /// raising the <see cref="PaneFloatRequested"/> event and floating the pane.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be floated.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the float request.</param>
        private void HandlePaneFloatRequested(Object? sender, PaneFloatRequestedEventArgs eventArgs)
        {
            this.PaneFloatRequested?.Invoke(this, eventArgs);
            this.FloatPane(eventArgs.Pane, eventArgs.ScreenLocation, eventArgs.WindowSize);
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be maximized by maximizing its window.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested maximizing.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the maximize request.</param>
        private void HandlePaneMaximizeRequested(Object? sender, PaneMaximizeRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel pane = eventArgs.Pane;
            WorkspaceWindowViewModel? window = pane.Window;

            if (window is not null)
            {
                _ = this.MaximizeWindow(window);
            }
            else
            {
                System.Diagnostics.Debug.Assert(window is not null, "Couldn't find window containing pane being maximized.");
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be moved in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested the move.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the move request.</param>
        private void HandlePaneMoveRequested(Object? sender, PaneMoveRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel pane = eventArgs.Pane;
            WorkspaceWindowViewModel targetWindow = eventArgs.ToWindow;
            WorkspaceWindowViewModel? sourceWindow = pane.Window;
            Int32? insertionIndex = eventArgs.InsertionIndex;

            ArgumentNullException.ThrowIfNull(pane);
            ArgumentNullException.ThrowIfNull(targetWindow);

            PaneMovingEventArgs movingEventArgs = new(pane, sourceWindow, targetWindow, insertionIndex);

            if (!movingEventArgs.Cancel)
            {
                Boolean result = WorkspaceManager.MoveTab(pane, targetWindow, insertionIndex);

                if (result)
                {
                    this.OnPaneMoved(new PaneMovedEventArgs(pane, sourceWindow, targetWindow, insertionIndex));
                }
            }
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
        /// the <see cref="WindowAttachRequested"/> event and attaching the window.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowAttachRequestedEventArgs"/> for the event.</param>
        private void HandleWindowAttachRequested(Object? sender, WindowAttachRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);
            this.WindowAttachRequested?.Invoke(this, eventArgs);
            this.AttachWindow(eventArgs.Window);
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
        /// Handles a request to float a window by raising the <see cref="WindowFloatRequested"/> event
        /// and hosting the window in a new floating window.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowFloatRequestedEventArgs"/> for the event.</param>
        private void HandleWindowFloatRequested(Object? sender, WindowFloatRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);
            this.WindowFloatRequested?.Invoke(this, eventArgs);

            if (eventArgs.Window.IsFloating)
            {
                return;
            }

            _ = this.FloatWindow(eventArgs.Window, eventArgs.ScreenLocation, eventArgs.WindowSize ?? new Size(300, 200));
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
        /// Handles a request to move a window by raising the <see cref="WindowMoveRequested"/> event.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowMoveRequestedEventArgs"/> for the event.</param>
        private void HandleWindowMoveRequested(Object? sender, WindowMoveRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);
            this.WindowMoveRequested?.Invoke(this, eventArgs);
        }

        /// <summary>
        /// Handles a request to resize a window by raising the <see cref="WindowResizeRequested"/> event.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowResizeRequestedEventArgs"/> for the event.</param>
        private void HandleWindowResizeRequested(Object? sender, WindowResizeRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);
            this.WindowResizeRequested?.Invoke(this, eventArgs);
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
        /// Handles a request to stack a window's tabs onto another window by raising the
        /// <see cref="WindowStackRequested"/> event and performing the merge.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowStackRequestedEventArgs"/> for the event.</param>
        private void HandleWindowStackRequested(Object? sender, WindowStackRequestedEventArgs eventArgs)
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

        /// <summary>
        /// Handles a request to unstack a window's selected tab by raising the
        /// <see cref="WindowUnstackRequested"/> event and creating the new window.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="WindowUnstackRequestedEventArgs"/> for the event.</param>
        private void HandleWindowUnstackRequested(Object? sender, WindowUnstackRequestedEventArgs eventArgs)
        {
            ArgumentNullException.ThrowIfNull(eventArgs);
            this.WindowUnstackRequested?.Invoke(this, eventArgs);

            if (eventArgs.Window.Selected is not { } pane)
            {
                return;
            }

            if (eventArgs.Window.IsFloating)
            {
                // Unstack moves only the selected tab, matching the attached behavior, rather
                // than floating the whole window.
                this.FloatSinglePane(pane, eventArgs.ScreenLocation, eventArgs.WindowSize);
            }
            else
            {
                _ = this.UnstackPane(eventArgs.Window, pane);
            }
        }

        /// <summary>
        /// Handles hooking a single <see cref="WindowPaneViewModel"/> so the current instance
        /// will be notified of changes.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void HookPane(WindowPaneViewModel pane)
        {
            this.UnhookPane(pane); // Safety: make hooking idempotent.
            pane.CloseRequested += this.HandlePaneCloseRequested;
            pane.FloatRequested += this.HandlePaneFloatRequested;
            pane.MakeActiveRequested += this.HandlePaneActivateRequested;
            pane.MaximizeRequested += this.HandlePaneMaximizeRequested;
            pane.MoveRequested += this.HandlePaneMoveRequested;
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
            window.FloatRequested += this.HandleWindowFloatRequested;
            window.MaximizeRequested += this.HandleWindowMaximizeRequested;
            window.MinimizeRequested += this.HandleWindowMinimizeRequested;
            window.MoveRequested += this.HandleWindowMoveRequested;
            window.RestoreRequested += this.HandleWindowRestoreRequested;
            window.ResizeRequested += this.HandleWindowResizeRequested;
            window.UnstackRequested += this.HandleWindowUnstackRequested;
            window.StackRequested += this.HandleWindowStackRequested;
        }

        /// <summary>
        /// Handles <see cref="WorkspaceWindowViewModel.IsPreviewing"/> changes on floating windows so
        /// the OS host is returned from its off-screen position while a minimized window is previewed
        /// and parked again when the preview ends.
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

        /// <summary>Unhooks windows that are removed from the <see cref="Windows"/> collection.</summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="NotifyCollectionChangedEventArgs"/> for the event.</param>
        private void OnWindowsChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            if (eventArgs.OldItems is not null)
            {
                foreach (WorkspaceWindowViewModel window in eventArgs.OldItems.OfType<WorkspaceWindowViewModel>())
                {
                    _ = this.restoredBounds.Remove(window);
                    _ = this.parkedBounds.Remove(window);
                    this.UnhookWindow(window);
                }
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
        /// Removes all handlers for a <see cref="WindowPaneViewModel"/> so the current instance
        /// will no longer be notified of changes.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void UnhookPane(WindowPaneViewModel pane)
        {
            pane.CloseRequested -= this.HandlePaneCloseRequested;
            pane.FloatRequested -= this.HandlePaneFloatRequested;
            pane.MakeActiveRequested -= this.HandlePaneActivateRequested;
            pane.MaximizeRequested -= this.HandlePaneMaximizeRequested;
            pane.MoveRequested -= this.HandlePaneMoveRequested;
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
            window.FloatRequested -= this.HandleWindowFloatRequested;
            window.MaximizeRequested -= this.HandleWindowMaximizeRequested;
            window.MinimizeRequested -= this.HandleWindowMinimizeRequested;
            window.MoveRequested -= this.HandleWindowMoveRequested;
            window.RestoreRequested -= this.HandleWindowRestoreRequested;
            window.ResizeRequested -= this.HandleWindowResizeRequested;
            window.UnstackRequested -= this.HandleWindowUnstackRequested;
            window.StackRequested -= this.HandleWindowStackRequested;
        }
    }
}
