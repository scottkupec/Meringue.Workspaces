// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WorkspaceWindowViewModel.ActivateRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowActivateRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowActivateRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting to be activated.</param>
        public WindowActivateRequestedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
