// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is created and added to a workspace.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowCreatedEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowCreatedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was created.</param>
        public WindowCreatedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
