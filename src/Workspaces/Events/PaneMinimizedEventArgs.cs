// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is minimized as part of a window operation.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneMinimizedEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMinimizedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was minimized.</param>
        public PaneMinimizedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
