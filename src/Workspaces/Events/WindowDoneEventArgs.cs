// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Base class for completed events related to <see cref="WorkspaceWindowViewModel"/> state changes.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowDoneEventArgs : EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowDoneEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was acted upon.</param>
        public WindowDoneEventArgs(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);
            this.Window = window;
        }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> that is associated with the event.
        /// </summary>
        public WorkspaceWindowViewModel Window { get; }
    }
}
