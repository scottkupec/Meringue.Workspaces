// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is shown (restored from the hidden state).
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneShownEventArgs : PaneDoingEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneShownEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was shown.</param>
        public PaneShownEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
