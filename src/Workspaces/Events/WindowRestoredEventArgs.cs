// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is restored.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowRestoredEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowRestoredEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was restored.</param>
        public WindowRestoredEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
