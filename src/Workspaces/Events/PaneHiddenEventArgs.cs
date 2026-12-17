// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised when a <see cref="WindowPaneViewModel"/> is hidden.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneHiddenEventArgs : PaneDoneEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneHiddenEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was hidden.</param>
        public PaneHiddenEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
