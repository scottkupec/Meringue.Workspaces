// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being maximized.
    /// </summary>
    /// <remarks>Future looking event. Not yet implemented.</remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class PaneMaximizingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMaximizingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being maximized.</param>
        public PaneMaximizingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
