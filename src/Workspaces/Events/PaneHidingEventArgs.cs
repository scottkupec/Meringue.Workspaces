// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>Raised when a <see cref="WindowPaneViewModel"/> is being hidden.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneHidingEventArgs : PaneDoingEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="PaneHidingEventArgs"/> class.</summary>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> that is being hidden.</param>
        public PaneHidingEventArgs(WindowPaneViewModel pane)
            : base(pane)
        {
        }
    }
}
