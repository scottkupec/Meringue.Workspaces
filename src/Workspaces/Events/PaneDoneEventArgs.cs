// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Base class for completed events related to <see cref="WindowPaneViewModel"/> state changes.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneDoneEventArgs : EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneDoneEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that was acted upon.</param>
        public PaneDoneEventArgs(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            this.Item = item;
        }

        /// <summary>
        /// Gets the <see cref="WindowPaneViewModel"/> that is associated with the event.
        /// </summary>
        public WindowPaneViewModel Item { get; }
    }
}
