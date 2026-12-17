// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is hidden from the canvas.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowHiddenEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowHiddenEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was hidden.</param>
        public WindowHiddenEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
