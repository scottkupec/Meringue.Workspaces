// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WindowPaneViewModel.HideRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneHideRequestedEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneHideRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is requesting to be hidden.</param>
        public PaneHideRequestedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
