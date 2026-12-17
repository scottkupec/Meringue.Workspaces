// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WindowPaneViewModel.CloseRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneCloseRequestedEventArgs : PaneRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneCloseRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is requesting to be closed.</param>
        public PaneCloseRequestedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
