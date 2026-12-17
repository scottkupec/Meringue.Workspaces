// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being maximized.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowMaximizingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowMaximizingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being maximized.</param>
        public WindowMaximizingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
