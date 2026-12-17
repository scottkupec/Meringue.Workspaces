// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WorkspaceWindowViewModel.RestoreRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowRestoreRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowRestoreRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting to be restored.</param>
        public WindowRestoreRequestedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
