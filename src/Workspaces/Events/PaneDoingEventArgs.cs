// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Base class for cancellable events related to <see cref="WindowPaneViewModel"/> state changes.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class PaneDoingEventArgs : CancelEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneDoingEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that will be acted upon.</param>
        public PaneDoingEventArgs(WindowPaneViewModel item)
        {
            ArgumentNullException.ThrowIfNull(item);
            this.Item = item;
        }

        /// <summary>
        /// Gets the <see cref="WindowPaneViewModel"/> associated with the event.
        /// </summary>
        public WindowPaneViewModel Item { get; }
    }
}
