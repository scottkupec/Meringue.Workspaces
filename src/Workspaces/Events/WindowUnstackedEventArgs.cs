// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is unstacked into a new window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowUnstackedEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowUnstackedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was unstacked.</param>
        public WindowUnstackedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
