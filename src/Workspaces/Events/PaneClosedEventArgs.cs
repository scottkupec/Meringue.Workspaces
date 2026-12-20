// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>Raised when a <see cref="WindowPaneViewModel"/> is closed.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneClosedEventArgs : PaneDoneEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="PaneClosedEventArgs"/> class.</summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> that was closed.</param>
        public PaneClosedEventArgs(WindowPaneViewModel pane)
            : base(pane)
        {
        }
    }
}
