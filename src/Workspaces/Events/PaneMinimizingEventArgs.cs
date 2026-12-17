// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being minimized as part of a window operation.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneMinimizingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMinimizingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being minimized.</param>
        public PaneMinimizingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
