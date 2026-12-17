// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WorkspaceWindowViewModel"/> is stacked onto another window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowStackedEventArgs : WindowDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowStackedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was stacked.</param>
        public WindowStackedEventArgs(WorkspaceWindowViewModel window)
            : base(window)
        {
        }
    }
}
