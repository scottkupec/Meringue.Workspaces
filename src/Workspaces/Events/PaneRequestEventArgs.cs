// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Base class for events that are raised by <see cref="WindowPaneViewModel"/>s to request an action.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneRequestEventArgs : EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneRequestEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is requesting the action.</param>
        public PaneRequestEventArgs(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            this.Item = item;
        }

        /// <summary>
        /// Gets the <see cref="WindowPaneViewModel"/> that is requesting the action.
        /// </summary>
        public WindowPaneViewModel Item { get; }
    }
}
