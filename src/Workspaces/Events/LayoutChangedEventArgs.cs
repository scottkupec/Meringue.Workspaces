// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.Managers;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Raised for any change that impacts the layout of a control managed by a <see cref="WorkspaceManager"/>.
    /// </summary>
    /// <remarks>
    /// This is an aggregate event for any change.  To listen for specific changes, see the event types related to those changes:
    /// <list type="bullet">
    ///   <item><see cref="PaneClosedEventArgs"/></item>
    ///   <item><see cref="PaneClosingEventArgs"/></item>
    ///   <item><see cref="PaneHiddenEventArgs"/></item>
    ///   <item><see cref="PaneHidingEventArgs"/></item>
    ///   <item><see cref="PaneMovedEventArgs"/></item>
    ///   <item><see cref="PaneMovingEventArgs"/></item>
    ///   <item><see cref="PaneShowingEventArgs"/></item>
    ///   <item><see cref="PaneShownEventArgs"/></item>
    ///  </list>
    ///  This event may be seen in bursts when a user is defining a new layout.  If monitoring for purposes
    ///  of saving the layout to disk, consider buffering the event for a few seconds to reduce the number
    ///  of write operations needed.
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
