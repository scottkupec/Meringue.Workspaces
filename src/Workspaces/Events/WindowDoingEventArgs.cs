// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Base class for cancellable events related to <see cref="WorkspaceWindowViewModel"/> state changes.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowDoingEventArgs : CancelEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowDoingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that will be acted upon.</param>
        public WindowDoingEventArgs(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);
            this.Window = window;
        }

        /// <summary>
        /// Gets the <see cref="WorkspaceWindowViewModel"/> associated with the event.
        /// </summary>
        public WorkspaceWindowViewModel Window { get; }
    }
}
