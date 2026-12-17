// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being hidden from the canvas.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowHidingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowHidingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being hidden.</param>
        public WindowHidingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
