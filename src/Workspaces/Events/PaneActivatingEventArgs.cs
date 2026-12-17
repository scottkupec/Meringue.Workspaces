// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being activated.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneActivatingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneActivatingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being activated.</param>
        public PaneActivatingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
