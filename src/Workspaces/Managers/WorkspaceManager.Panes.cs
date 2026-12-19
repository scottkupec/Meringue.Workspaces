// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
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
        /// <summary>Mutatable backing field for <see cref="HiddenPanes"/>.</summary>
        private readonly ObservableCollection<WindowPaneViewModel> hiddenPanes = [];

        /// <summary>Mutatable backing field for <see cref="Items"/>.</summary>
        private readonly ObservableCollection<WindowPaneViewModel> panes = [];

        /// <summary>
        /// Gets or sets the currently active <see cref="WindowPaneViewModel"/> in this workspace.
        /// </summary>
        [ObservableProperty]
        private WindowPaneViewModel? activePane;

        /// <summary>
        /// Gets the list of <see cref="WindowPaneViewModel"/> that are currently soft-closed and not part of the visuals.
        /// </summary>
        public IEnumerable<WindowPaneViewModel> HiddenPanes => this.hiddenPanes;

        /// <summary>
        /// Gets the list of <see cref="WindowPaneViewModel"/> that are currently soft-closed and not part of the visuals.
        /// </summary>
        public ReadOnlyObservableCollection<WindowPaneViewModel> Items { get; }

        /// <summary>
        /// Adds a <see cref="WindowPaneViewModel"/> to the current instance.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to process.</param>
        /// <returns><c>true</c> if the <see cref="WindowPaneViewModel"/> is part of the current instance; otherwise <c>false</c>.</returns>
        public Boolean AddItem(WindowPaneViewModel pane)
        {
            Boolean success;

            if (this.hiddenPanes.Contains(pane) || this.panes.Contains(pane))
            {
                return false;
            }

            ItemState state = WindowContext.GetItemState(pane) ?? ItemState.Normal;

            if (state.HasFlag(ItemState.Hidden))
            {
                this.hiddenPanes.Add(pane);
                success = true;
            }
            else
            {
                WorkspaceWindowViewModel? window = null;

                // Prefer to insert back into the original window.
                String? preferredWindowId = WindowContext.GetPreferredTabPanelId(pane);

                if (preferredWindowId is not null)
                {
                    window = this.FindWindow(preferredWindowId);
                }

                // Fallback to the first available window.
                window ??= this.Windows.FirstOrDefault();

                // Otherwise, create a new cascaded window.
                window ??= this.CascadeWindows();

                window.AddTab(pane);
                WindowContext.ClearPreferredTabPanelId(pane);
                success = true;
            }

            return success;
        }

        /// <summary>
        /// Adds the specified <see cref="WindowPaneViewModel"/> with an optional preferred tab panel.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to be added.</param>
        /// <param name="preferredTabPanelId">Optional id of the preferred tab panel for the pane.</param>
        /// <returns>The added <see cref="WindowPaneViewModel"/> if successful; otherwise <c>null</c>.</returns>
        public WindowPaneViewModel? AddPane(WindowPaneViewModel pane, String? preferredTabPanelId = null)
        {
            ArgumentNullException.ThrowIfNull(pane);

            if (preferredTabPanelId is not null)
            {
                WindowContext.SetPreferredTabPanelId(pane, preferredTabPanelId);
            }

            return this.AddItem(pane) ? pane : null;
        }

        /// <summary>
        /// Finds the <see cref="WorkspaceWindowViewModel"/> that currently contains the specified
        /// <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to locate.</param>
        /// <returns>The containing <see cref="WorkspaceWindowViewModel"/>, or <c>null</c> if the pane is not in any window.</returns>
        public WorkspaceWindowViewModel? FindWindowContainingPane(WindowPaneViewModel pane)
        {
            ArgumentNullException.ThrowIfNull(pane);
            return this.Windows.FirstOrDefault(window => window.Tabs.Contains(pane));
        }

        /// <summary>Find an existing <see cref="WindowPaneViewModel"/> by id.</summary>
        /// <param name="paneId">The id of the <see cref="WindowPaneViewModel"/> to find.</param>
        /// <returns>The <see cref="WindowPaneViewModel"/> found or <c>null</c> if no such <see cref="WindowPaneViewModel"/> exists.</returns>
        public WindowPaneViewModel? FindPane(String paneId)
        {
            if (String.IsNullOrWhiteSpace(paneId))
            {
                return null;
            }

            WindowPaneViewModel? existingItem = this.Items.FirstOrDefault(pane => pane.Id == paneId);
            existingItem ??= this.HiddenPanes.FirstOrDefault(pane => pane.Id == paneId);
            return existingItem;
        }

        /// <summary>
        /// Removes a <see cref="WindowPaneViewModel"/> from the current instance.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to process.</param>
        /// <returns><c>true</c> if the <see cref="WindowPaneViewModel"/> is no longer part of the current instance; otherwise <c>false</c>.</returns>
        public Boolean RemovePane(WindowPaneViewModel pane)
        {
            ArgumentNullException.ThrowIfNull(pane);
            Boolean success = false;

            if (this.hiddenPanes.Contains(pane))
            {
                success = this.hiddenPanes.Remove(pane);
            }
            else
            {
                WorkspaceWindowViewModel? window = this.FindWindowContainingPane(pane);

                if (window is not null)
                {
                    if (window.RemoveTab(pane))
                    {
                        success = true;
                    }
                    else
                    {
                        System.Diagnostics.Debug.Assert(false, "Failed to remove pane from window.");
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

                if (this.ActivePane == pane)
                {
                    this.ActivePane = null;
                }
            }

            return success;
        }

        /// <summary>
        /// Removes the <see cref="WindowPaneViewModel"/> with the specified id.
        /// </summary>
        /// <param name="paneId">The id of the <see cref="WindowPaneViewModel"/> to remove.</param>
        /// <returns><c>true</c> if the pane was removed; otherwise <c>false</c>.</returns>
        public Boolean RemovePane(String paneId)
        {
            WindowPaneViewModel? pane = this.FindPane(paneId);
            return pane is not null && this.RemovePane(pane);
        }

        /// <summary>
        /// Removes the specified <see cref="WindowPaneViewModel"/> from its current window and
        /// places it into a new window with the same geometry as the source window, so the tab
        /// is unstacked from its tab group.
        /// </summary>
        /// <param name="sourceWindow">The window that currently contains the pane.</param>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to unstack.</param>
        /// <returns>
        /// The new window containing the pane, or <c>null</c> if the pane is not a tab of
        /// <paramref name="sourceWindow"/>.
        /// </returns>
        public WorkspaceWindowViewModel? UnstackPane(WorkspaceWindowViewModel sourceWindow, WindowPaneViewModel pane)
        {
            ArgumentNullException.ThrowIfNull(sourceWindow);
            ArgumentNullException.ThrowIfNull(pane);

            if (!sourceWindow.Tabs.Contains(pane))
            {
                return null;
            }

            WindowUnstackingEventArgs unstackingArgs = new(sourceWindow);
            this.OnWindowUnstacking(unstackingArgs);

            PaneUnstackingEventArgs paneUnstackingArgs = new(pane);
            this.OnPaneUnstacking(paneUnstackingArgs);

            if (unstackingArgs.Cancel || paneUnstackingArgs.Cancel)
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

            if (!sourceWindow.RemoveTab(pane))
            {
                _ = this.CloseWindow(newWindow);
                return null;
            }

            newWindow.AddTab(pane);
            this.CloseEmptyWindows();
            _ = this.ActivateWindow(newWindow);

            this.OnWindowUnstacked(new WindowUnstackedEventArgs(sourceWindow));
            this.OnPaneUnstacked(new PaneUnstackedEventArgs(pane));
            return newWindow;
        }

        /// <summary>
        /// Closes any <see cref="WorkspaceWindowViewModel"/> that no longer contains any tabs.
        /// </summary>
        /// <remarks>
        /// Called after pane removal so that windows do not linger once their last tab is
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

        /// <summary>
        /// Floats the window containing the specified <see cref="WindowPaneViewModel"/> by
        /// detaching all of its tabs into a new floating window and positioning it according
        /// to the provided coordinates and size. The specified pane becomes the selected tab
        /// of the floated window.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> whose window to float.</param>
        /// <param name="screenLocation">
        /// The top-left position of the floated window in screen coordinates. If <c>null</c>,
        /// the default OS positioning is used.
        /// </param>
        /// <param name="windowSize">
        /// The size of the floating window. If <c>null</c>, a default size will be used.
        /// </param>
        private void FloatPane(WindowPaneViewModel pane, PixelPoint? screenLocation, Size? windowSize)
        {
            // Float the whole window the pane belongs to, not just the pane, so the user's
            // tab group stays together. The window stays owned by the current instance; only
            // its floating flag and OS host change.
            WorkspaceWindowViewModel? sourceWindow = this.FindWindowContainingPane(pane);

            if (sourceWindow is null)
            {
                return;
            }

            windowSize ??= new Size(300, 200);
            sourceWindow.Selected = pane;
            _ = this.FloatWindow(sourceWindow, screenLocation, windowSize.Value);
        }

        /// <summary>
        /// Floats a single <see cref="WindowPaneViewModel"/> into a new floating window, leaving
        /// the pane's sibling tabs in the source window.
        /// </summary>
        /// <remarks>
        /// Used by the unstack request so unstacking a tab in a floating window matches the
        /// attached behavior of moving only the selected tab, unlike
        /// <see cref="FloatPane(WindowPaneViewModel, PixelPoint?, Size?)"/> which floats the
        /// whole window.
        /// </remarks>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to float.</param>
        /// <param name="screenLocation">
        /// The top-left position of the floated window in screen coordinates. If <c>null</c>,
        /// the default OS positioning is used.
        /// </param>
        /// <param name="windowSize">
        /// The size of the floating window. If <c>null</c>, a default size will be used.
        /// </param>
        private void FloatSinglePane(WindowPaneViewModel pane, PixelPoint? screenLocation, Size? windowSize)
        {
            WorkspaceWindowViewModel? sourceWindow = this.FindWindowContainingPane(pane);

            if (sourceWindow is null)
            {
                return;
            }

            // Unstack the pane into a new window, then float that new window. Unstacking
            // closes the source window if it is left empty.
            WorkspaceWindowViewModel? newWindow = this.UnstackPane(sourceWindow, pane);

            if (newWindow is null)
            {
                return;
            }

            windowSize ??= new Size(300, 200);
            _ = this.FloatWindow(newWindow, screenLocation, windowSize.Value);
        }

        /// <summary>
        /// Moves a <see cref="WindowPaneViewModel"/> to a target <see cref="WorkspaceWindowViewModel"/>,
        /// either reordering it within the same window or transferring it to a different window.
        /// </summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> to move.</param>
        /// <param name="sourceWindow">The <see cref="WorkspaceWindowViewModel"/> the pane is currently in, if known.</param>
        /// <param name="targetWindow">The <see cref="WorkspaceWindowViewModel"/> to move the pane to.</param>
        /// <param name="insertionIndex">The zero-based index at which to insert the pane, if applicable.</param>
        /// <returns><c>true</c> if the pane was moved; otherwise, <c>false</c>.</returns>
        private Boolean MoveTab(WindowPaneViewModel pane, WorkspaceWindowViewModel? sourceWindow, WorkspaceWindowViewModel targetWindow, Int32? insertionIndex)
        {
            ArgumentNullException.ThrowIfNull(pane);
            ArgumentNullException.ThrowIfNull(targetWindow);

            // Reorder within the same window.
            if (ReferenceEquals(sourceWindow, targetWindow))
            {
                return targetWindow.MoveTab(pane, insertionIndex);
            }

            // Transfer between windows.
            if (sourceWindow is not null)
            {
                if (!sourceWindow.RemoveTab(pane))
                {
                    return false;
                }
            }

            targetWindow.InsertTab(pane, insertionIndex ?? targetWindow.Tabs.Count);
            this.CloseEmptyWindows();
            return true;
        }

        /// <inheritdoc/>
        partial void OnActivePaneChanged(WindowPaneViewModel? oldValue, WindowPaneViewModel? newValue)
        {
            oldValue?.Active = false;
            newValue?.Active = true;
        }
    }
}
