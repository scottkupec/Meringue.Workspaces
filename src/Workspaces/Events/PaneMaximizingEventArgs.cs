// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>Raised when a <see cref="WindowPaneViewModel"/> is being maximized.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class PaneMaximizingEventArgs : PaneDoingEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="PaneMaximizingEventArgs"/> class.</summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> that is being maximized.</param>
        public PaneMaximizingEventArgs(WindowPaneViewModel pane)
            : base(pane)
        {
        }
    }
}
