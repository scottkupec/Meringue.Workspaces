// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is activated.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowActivatedEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowActivatedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was activated.</param>
        public WindowActivatedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
