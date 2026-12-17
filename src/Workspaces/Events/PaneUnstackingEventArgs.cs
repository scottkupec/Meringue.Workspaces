// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being unstacked into a new window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneUnstackingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneUnstackingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being unstacked.</param>
        public PaneUnstackingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
