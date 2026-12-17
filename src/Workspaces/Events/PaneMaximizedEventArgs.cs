// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is maximized.
    /// </summary>
    /// <remarks>Future looking event. Not yet implemented.</remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class PaneMaximizedEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMaximizedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was maximized.</param>
        public PaneMaximizedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
