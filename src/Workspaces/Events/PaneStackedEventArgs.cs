// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is stacked onto another window.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneStackedEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneStackedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was stacked.</param>
        public PaneStackedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
