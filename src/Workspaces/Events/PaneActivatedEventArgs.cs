// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is activated.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneActivatedEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneActivatedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was activated.</param>
        public PaneActivatedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
