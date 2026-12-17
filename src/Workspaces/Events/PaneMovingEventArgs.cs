// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being moved.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneMovingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMovingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being moved.</param>
        /// <param name="fromWindow">The <see cref="WorkspaceWindowViewModel"/> that the item is being moved from, if known.</param>
        /// <param name="toWindow">The <see cref="WorkspaceWindowViewModel"/> that the item is being moved to, if known.</param>
        /// <param name="insertionIndex">The index at which the item should be inserted into the target window, if applicable.</param>
        public PaneMovingEventArgs(
            WindowPaneViewModel item,
            WorkspaceWindowViewModel? fromWindow,
            WorkspaceWindowViewModel? toWindow,
            Int32? insertionIndex)
            : base(item)
        {
            this.FromWindow = fromWindow;
            this.ToWindow = toWindow;
            this.InsertionIndex = insertionIndex;
        }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> that the item is moving from, if known.
        /// </summary>
        public WorkspaceWindowViewModel? FromWindow { get; }

        /// <summary>
        /// Gets the index at which the item will be inserted into the target window, or <c>null</c> if not specified.
        /// </summary>
        public Int32? InsertionIndex { get; }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> that the item is moving to, if known.
        /// </summary>
        public WorkspaceWindowViewModel? ToWindow { get; }
    }
}
