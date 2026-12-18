// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.Managers;

namespace Meringue.Workspaces.Events
{
    /// <summary>Raised for any change that impacts the layout of a control managed by a <see cref="WorkspaceManager"/>.</summary>
    /// <remarks>
    /// This is an aggregate event for any change and doesn't carry information about the specific change involved.
    /// To listen for specific changes, see the event types related to those changes.
    /// </remarks>
    public class LayoutChangedEventArgs : EventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LayoutChangedEventArgs"/> class.
        /// </summary>
        public LayoutChangedEventArgs()
        {
            this.Timestamp = DateTime.UtcNow;
        }

        /// <summary>
        /// Gets the timestamp when the layout change was detected.
        /// </summary>
        public DateTime Timestamp { get; }
    }
}
