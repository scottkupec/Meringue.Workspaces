// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being resized as part of a window operation.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneResizingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneResizingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being resized.</param>
        public PaneResizingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
