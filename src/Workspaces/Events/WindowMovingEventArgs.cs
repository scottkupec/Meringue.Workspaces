// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being moved.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowMovingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowMovingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being moved.</param>
        public WindowMovingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
