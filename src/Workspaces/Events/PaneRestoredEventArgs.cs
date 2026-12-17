// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is restored as part of a window operation.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneRestoredEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneRestoredEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was restored.</param>
        public PaneRestoredEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
