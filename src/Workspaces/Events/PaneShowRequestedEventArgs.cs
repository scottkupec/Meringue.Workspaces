// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WindowPaneViewModel.ShowRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneShowRequestedEventArgs : PaneRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneShowRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is requesting to be shown.</param>
        public PaneShowRequestedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
