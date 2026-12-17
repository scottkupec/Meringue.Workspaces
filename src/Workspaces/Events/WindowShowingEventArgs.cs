// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being shown on the canvas.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowShowingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowShowingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being shown.</param>
        public WindowShowingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
