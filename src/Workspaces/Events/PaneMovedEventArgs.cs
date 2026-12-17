// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is moved.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneMovedEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMovedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was moved.</param>
        /// <param name="fromWindow">The <see cref="WorkspaceWindowViewModel"/> that the item was moved from, if known.</param>
        /// <param name="toWindow">The <see cref="WorkspaceWindowViewModel"/> that the item was moved to, if known.</param>
        /// <param name="insertionIndex">The index at which the item was inserted into the target window, if applicable.</param>
        public PaneMovedEventArgs(
            WindowPaneViewModel item,
            WorkspaceWindowViewModel? fromWindow,
            WorkspaceWindowViewModel? toWindow,
            Int32? insertionIndex = null)
            : base(item)
        {
            this.FromWindow = fromWindow;
            this.ToWindow = toWindow;
            this.InsertionIndex = insertionIndex;
        }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> that the item was moved from, if known.
        /// </summary>
        public WorkspaceWindowViewModel? FromWindow { get; }

        /// <summary>
        /// Gets the index at which the item was inserted into the target window, or <c>null</c> if not specified.
        /// </summary>
        public Int32? InsertionIndex { get; }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> that the item was moved to, if known.
        /// </summary>
        public WorkspaceWindowViewModel? ToWindow { get; }
    }
}
