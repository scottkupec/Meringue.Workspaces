// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is shown on the canvas.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowShownEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowShownEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was shown.</param>
        public WindowShownEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
