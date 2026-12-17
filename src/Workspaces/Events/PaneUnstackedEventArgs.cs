// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is unstacked into a new window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneUnstackedEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneUnstackedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was unstacked.</param>
        public PaneUnstackedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
