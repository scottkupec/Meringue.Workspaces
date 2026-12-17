// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is closed.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowClosedEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowClosedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was closed.</param>
        public WindowClosedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
