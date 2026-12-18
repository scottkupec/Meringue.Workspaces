// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>Provides data for the <see cref="WindowPaneViewModel.MaximizeRequested"/> event.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class PaneMaximizeRequestedEventArgs : PaneRequestEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="PaneMaximizeRequestedEventArgs"/> class.</summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> that is requesting to be maximized.</param>
        public PaneMaximizeRequestedEventArgs(WindowPaneViewModel pane)
            : base(pane)
        {
        }
    }
}
