// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being minimized.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowMinimizingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowMinimizingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being minimized.</param>
        public WindowMinimizingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
