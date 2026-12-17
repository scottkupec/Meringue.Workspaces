// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is maximized.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowMaximizedEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowMaximizedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was maximized.</param>
        public WindowMaximizedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
