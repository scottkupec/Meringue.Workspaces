// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Base class for events that are raised by <see cref="WorkspaceWindowViewModel"/>s to request an action.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowRequestEventArgs : EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowRequestEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting the action.</param>
        public WindowRequestEventArgs(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);
            this.Window = window;
        }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> that is requesting the action.
        /// </summary>
        public WorkspaceWindowViewModel Window { get; }
    }
}
