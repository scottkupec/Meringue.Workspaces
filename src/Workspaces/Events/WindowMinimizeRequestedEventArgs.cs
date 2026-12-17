// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WorkspaceWindowViewModel.MinimizeRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowMinimizeRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowMinimizeRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting to be minimized.</param>
        public WindowMinimizeRequestedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
