// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being restored as part of a window operation.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneRestoringEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneRestoringEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being restored.</param>
        public PaneRestoringEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
