// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being activated.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowActivatingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowActivatingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being activated.</param>
        public WindowActivatingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
