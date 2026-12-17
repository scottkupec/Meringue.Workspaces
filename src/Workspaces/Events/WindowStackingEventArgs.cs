// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is being stacked onto another window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowStackingEventArgs : WindowDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowStackingEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is being stacked.</param>
        public WindowStackingEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
