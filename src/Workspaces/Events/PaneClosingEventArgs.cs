// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being closed.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneClosingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneClosingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being closed.</param>
        public PaneClosingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
