// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being resized.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowResizingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowResizingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being resized.</param>
        public WindowResizingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
