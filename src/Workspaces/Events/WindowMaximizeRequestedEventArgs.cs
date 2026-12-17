// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WorkspaceWindowViewModel.MaximizeRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowMaximizeRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowMaximizeRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting to be maximized.</param>
        public WindowMaximizeRequestedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
