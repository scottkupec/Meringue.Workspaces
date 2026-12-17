// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is being shown.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneShowingEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneShowingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is being shown.</param>
        public PaneShowingEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
