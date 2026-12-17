// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being stacked onto another window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneStackingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneStackingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being stacked.</param>
        public PaneStackingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
