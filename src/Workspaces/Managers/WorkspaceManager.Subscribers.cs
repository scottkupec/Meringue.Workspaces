// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Meringue.Workspaces.Controls;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Managers
{
    /// <summary>
    /// Defines the view model for use with <see cref="WorkspaceControl"/>.
    /// </summary>
    public partial class WorkspaceManager : ObservableObject
    {
        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be floated in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be floated.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the float request.</param>
        private void HandlePaneFloatRequested(Object? sender, PaneFloatRequestedEventArgs eventArgs)
        {
            this.OnPaneFloatRequested(eventArgs);
            this.FloatPane(eventArgs.Pane, eventArgs.ScreenLocation, eventArgs.WindowSize);
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be activated in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be activated.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the activate request.</param>
        private void HandlePaneActivateRequested(Object? sender, PaneActivateRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Pane;

            if (this.Items.Contains(item))
            {
                // A pane can request activation from both a pointer press and the focus change
                // that follows it, so re-activating the already-active item is a no-op. This
                // ensures ItemActivating/ItemActivated only fire for real activation changes.
                if (!ReferenceEquals(this.ActivePane, item))
                {
                    PaneActivatingEventArgs activatingEventArgs = new(item);
                    this.OnPaneActivating(activatingEventArgs);

                    if (!activatingEventArgs.Cancel)
                    {
                        this.ActivePane = item;
                        this.OnPaneActivated(new PaneActivatedEventArgs(item));
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.Assert(this.Items.Contains(item), "Can't activate an item that isn't present");
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be closed.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested closing.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the close request.</param>
        private void HandlePaneCloseRequested(Object? sender, PaneCloseRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Pane;
            PaneClosingEventArgs closingEventArgs = new(item);
            this.OnPaneClosing(closingEventArgs);

            if (!closingEventArgs.Cancel)
            {
                if (this.hiddenPanes.Contains(item))
                {
                    _ = this.hiddenPanes.Remove(item);
                }
                else
                {
                    WorkspaceWindowViewModel? window = this.FindWindowContainingPane(item);
                    System.Diagnostics.Debug.Assert(window is not null, "Couldn't find item being closed.");

                    if (window is not null)
                    {
                        _ = window.RemoveTab(item);
                        this.CloseEmptyWindows();
                    }
                }

                this.OnPaneClosed(new PaneClosedEventArgs(item));
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be hidden in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be hidden.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the hide request.</param>
        private void HandlePaneHideRequested(Object? sender, PaneHideRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Pane;

            if (!this.hiddenPanes.Contains(item))
            {
                if (this.Items.Contains(item))
                {
                    PaneHidingEventArgs hidingEventArgs = new(item);
                    this.OnPaneHiding(hidingEventArgs);

                    if (!hidingEventArgs.Cancel)
                    {
                        if (this.RemovePane(item))
                        {
                            WindowContext.AddItemState(item, ItemState.Hidden);
                            this.hiddenPanes.Add(item);
                            this.OnPropertyChanged(nameof(this.HiddenPanes));
                            this.OnPaneHidden(new PaneHiddenEventArgs(item));
                        }
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.Assert(!this.hiddenPanes.Contains(item), "Can't re-hide a hidden item.");
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be maximized by maximizing its window.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested maximizing.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the maximize request.</param>
        private void HandlePaneMaximizeRequested(Object? sender, PaneMaximizeRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Pane;
            WorkspaceWindowViewModel? window = this.FindWindowContainingPane(item);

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
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be moved in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested the move.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the move request.</param>
        private void HandlePaneMoveRequested(Object? sender, PaneMoveRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Pane;
            WorkspaceWindowViewModel targetWindow = eventArgs.ToWindow;
            WorkspaceWindowViewModel? sourceWindow = eventArgs.FromWindow ?? this.FindWindowContainingPane(item);
            Int32? insertionIndex = eventArgs.InsertionIndex;

            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(targetWindow);

            PaneMovingEventArgs movingEventArgs = new(item, sourceWindow, targetWindow, insertionIndex);

            if (!movingEventArgs.Cancel)
            {
                Boolean result = this.MoveTab(item, sourceWindow, targetWindow, insertionIndex);

                if (result)
                {
                    this.OnPaneMoved(new PaneMovedEventArgs(item, sourceWindow, targetWindow, insertionIndex));
                }
            }
        }

        /// <summary>
        /// Handles a request from a <see cref="WindowPaneViewModel"/> to be show in the UI.
        /// </summary>
        /// <param name="sender">The <see cref="Object"/> that requested to be shown.</param>
        /// <param name="eventArgs">The event arguments containing additional information about the show request.</param>
        private void HandlePaneShowRequested(Object? sender, PaneShowRequestedEventArgs eventArgs)
        {
            WindowPaneViewModel item = eventArgs.Pane;

            if (this.hiddenPanes.Contains(item))
            {
                PaneShowingEventArgs showingEventArgs = new(item);
                this.OnPaneShowing(showingEventArgs);

                if (!showingEventArgs.Cancel)
                {
                    if (this.hiddenPanes.Remove(item))
                    {
                        WindowContext.RemoveItemState(item, ItemState.Hidden);
                        Boolean added = this.AddItem(item);
                        System.Diagnostics.Debug.Assert(added, "Failed to add item to workspace during show request.");

                        this.OnPropertyChanged(nameof(this.HiddenPanes));
                        this.OnPaneShown(new PaneShownEventArgs(item));
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.Assert(this.hiddenPanes.Contains(item), "Can't show an item that isn't hidden.");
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
        /// Handles hooking a single <see cref="WindowPaneViewModel"/> so the current instance
        /// will be notified of changes.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void HookPane(WindowPaneViewModel pane)
        {
            this.panes.Add(pane);
            this.MonitorPane(pane);
            pane.FloatRequested += this.HandlePaneFloatRequested;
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
        /// Handles hooking a single <see cref="WindowPaneViewModel"/> so the current instance
        /// will be notified of changes.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void MonitorPane(WindowPaneViewModel pane)
        {
            this.UnmonitorPane(pane); // Safety mechanism for HiddenItems collection changes.
            pane.CloseRequested += this.HandlePaneCloseRequested;
            pane.HideRequested += this.HandlePaneHideRequested;
            pane.MakeActiveRequested += this.HandlePaneActivateRequested;
            pane.MaximizeRequested += this.HandlePaneMaximizeRequested;
            pane.MoveRequested += this.HandlePaneMoveRequested;
            pane.ShowRequested += this.HandlePaneShowRequested;
        }

        /// <summary>
        /// Handles changes to the <see cref="hiddenPanes"/> collection by attaching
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
                    this.MonitorPane(item);
                }
            }

            if (eventArgs.Action is NotifyCollectionChangedAction.Remove && eventArgs.OldItems is not null)
            {
                foreach (WindowPaneViewModel item in eventArgs.OldItems)
                {
                    this.UnmonitorPane(item);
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
                    this.UnmonitorPane(item);
                }

                foreach (WindowPaneViewModel item in this.hiddenPanes)
                {
                    this.MonitorPane(item);
                }
            }
        }

        /// <summary>
        /// Handles changes to the <see cref="panes"/> collection by notifying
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
                    this.UnhookWindow(window);
                }
            }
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
            _ = this.panes.Remove(pane);
            this.UnmonitorPane(pane);
            pane.FloatRequested -= this.HandlePaneFloatRequested;
        }

        /// <summary>
        /// Removes all handlers for a <see cref="WindowPaneViewModel"/> so the current instance
        /// will no longer be notified of changes.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to process.</param>
        private void UnmonitorPane(WindowPaneViewModel pane)
        {
            pane.CloseRequested -= this.HandlePaneCloseRequested;
            pane.HideRequested -= this.HandlePaneHideRequested;
            pane.MakeActiveRequested -= this.HandlePaneActivateRequested;
            pane.MaximizeRequested -= this.HandlePaneMaximizeRequested;
            pane.MoveRequested -= this.HandlePaneMoveRequested;
            pane.ShowRequested -= this.HandlePaneShowRequested;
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
    }
}
