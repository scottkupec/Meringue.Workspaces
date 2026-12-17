// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being closed.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowClosingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowClosingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being closed.</param>
        public WindowClosingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
