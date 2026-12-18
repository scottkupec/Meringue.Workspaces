// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia.Input;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>
    /// Context class for use with the windows.
    /// </summary>
    /// CONSIDER: This should possibly be public. Developers may need to inspect current item state, in particular, for decision making.
    internal class WindowContext
    {
        /// <summary>
        /// The name of the <see cref="WindowPaneViewModel.Tags"/> entry for tracking <see cref="Workspaces.ItemState"/> of a <see cref="WindowPaneViewModel"/>.
        /// </summary>
        private const String ItemState = "Workspace.ItemState";

        /// <summary>
        /// The name of the <see cref="WindowPaneViewModel.Tags"/> entry for tracking <see cref="WindowPaneViewModel"/> to <see cref="WorkspaceWindowViewModel"/> mapping.
        /// </summary>
        private const String PreferredTabPanelIdPropertyName = "Workspace.PreferredTabPanelId";

        /// <summary>
        /// The <see cref="DataFormat{T}"/> for dragging a <see cref="WindowPaneViewModel"/> in Avalonia 12.
        /// </summary>
        public static readonly DataFormat<WindowPaneViewModel> WindowPaneDragFormat =
            DataFormat.CreateInProcessFormat<WindowPaneViewModel>("application/x-meringuewindowpane");

        /// <summary>
        /// Adds the specified state flags to the <see cref="ItemState"/> of the specified <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> whose state is being modified.</param>
        /// <param name="state">The state flags to add.</param>
        public static void AddItemState(WindowPaneViewModel item, ItemState state)
        {
            ArgumentNullException.ThrowIfNull(item);
            ItemState current = GetItemState(item) ?? Workspaces.ItemState.Normal;
            item.Tags[WindowContext.ItemState] = current | state;
        }

        /// <summary>
        /// Clears the preferred <see cref="WorkspaceWindowViewModel"/> panel Id for the specified <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> whose preferred panel ID is being cleared.</param>
        public static void ClearPreferredTabPanelId(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            _ = item.Tags.Remove(WindowContext.PreferredTabPanelIdPropertyName);
        }

        /// <summary>
        /// Gets the <see cref="ItemState"/> for the specified <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> for which to retrieve the <see cref="ItemState"/>.</param>
        /// <returns>
        /// The <see cref="ItemState"/>, or <c>null</c> if no state has been set.
        /// </returns>
        public static ItemState? GetItemState(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return item.Tags.TryGetValue(WindowContext.ItemState, out Object? value) && value is ItemState state
                ? state
                : null;
        }

        /// <summary>
        /// Gets the preferred <see cref="WorkspaceWindowViewModel"/> panel Id for the specified <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> whose preferred panel ID is being retrieved.</param>
        /// <returns>
        /// The Id of the preferred <see cref="WorkspaceWindowViewModel"/> panel, or <c>null</c> if no preference has been set.
        /// </returns>
        public static String? GetPreferredTabPanelId(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return item.Tags.TryGetValue(WindowContext.PreferredTabPanelIdPropertyName, out Object? value)
                ? value as String
                : null;
        }

        /// <summary>
        /// Removes the specified state flags from the <see cref="ItemState"/> of the specified <see cref="WindowPaneViewModel"/>.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> whose state is being modified.</param>
        /// <param name="state">The state flags to remove.</param>
        public static void RemoveItemState(WindowPaneViewModel item, ItemState state)
        {
            ArgumentNullException.ThrowIfNull(item);
            ItemState current = GetItemState(item) ?? Workspaces.ItemState.Normal;

            if ((current & state) == state)
            {
                current &= ~state;

                if (current == Workspaces.ItemState.Normal)
                {
                    _ = item.Tags.Remove(WindowContext.ItemState);
                }
                else
                {
                    item.Tags[WindowContext.ItemState] = current;
                }
            }
        }

        /// <summary>
        /// Sets the preferred <see cref="WorkspaceWindowViewModel"/> panel Id for the specified <see cref="WindowPaneViewModel"/>.
        /// This value can be used later to restore or move the tab back to its intended panel.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> whose preferred panel ID is being set.</param>
        /// <param name="tabPanelId">The Id of the preferred <see cref="WorkspaceWindowViewModel"/> panel to associate with this tab.</param>
        public static void SetPreferredTabPanelId(WindowPaneViewModel item, String tabPanelId)
        {
            ArgumentNullException.ThrowIfNull(item);
            item.Tags[WindowContext.PreferredTabPanelIdPropertyName] = tabPanelId;
        }
    }
}
