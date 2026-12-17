// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WindowPaneViewModel.MaximizeRequested"/> event.
    /// </summary>
    /// <remarks>Future looking event. Not yet implemented.</remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class PaneMaximizeRequestedEventArgs : PaneRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneMaximizeRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is requesting to be maximized.</param>
        public PaneMaximizeRequestedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
