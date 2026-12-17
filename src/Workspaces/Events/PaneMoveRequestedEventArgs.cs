// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WindowPaneViewModel.MoveRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneMoveRequestedEventArgs : PaneRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMoveRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is requesting to be moved.</param>
        /// <param name="fromWindow">The <see cref="WorkspaceWindowViewModel"/> that the item is being moved from, if known.</param>
        /// <param name="toWindow">The <see cref="WorkspaceWindowViewModel"/> that the item is being moved to.</param>
        /// <param name="insertionIndex">The index at which the item should be inserted into the target window, if applicable.</param>
        public PaneMoveRequestedEventArgs(
            WindowPaneViewModel item,
            WorkspaceWindowViewModel? fromWindow,
            WorkspaceWindowViewModel toWindow,
            Int32? insertionIndex)
            : base(item)
        {
            this.FromWindow = fromWindow;
            this.ToWindow = toWindow;
            this.InsertionIndex = insertionIndex;
        }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> that the item is being moved from, if known.
        /// </summary>
        public WorkspaceWindowViewModel? FromWindow { get; }

        /// <summary>
        /// Gets the destination <see cref="WorkspaceWindowViewModel"/> that the item is being moved to.
        /// </summary>
        public WorkspaceWindowViewModel ToWindow { get; }

        /// <summary>
        /// Gets the index at which the item should be inserted into the target window, if applicable.
        /// </summary>
        public Int32? InsertionIndex { get; }
    }
}
