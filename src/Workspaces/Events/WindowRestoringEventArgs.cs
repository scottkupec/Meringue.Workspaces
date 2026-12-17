// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being restored.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowRestoringEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowRestoringEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being restored.</param>
        public WindowRestoringEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
