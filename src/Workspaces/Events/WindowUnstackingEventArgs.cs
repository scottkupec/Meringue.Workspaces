// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being unstacked into a new window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowUnstackingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowUnstackingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being unstacked.</param>
        public WindowUnstackingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
