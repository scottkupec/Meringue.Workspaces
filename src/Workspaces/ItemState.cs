// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>
    /// Stores the display state of the control associated with a <see cref="WindowPaneViewModel"/>.
    /// </summary>
    /// <remarks>
    /// This is a flags enum so the <see cref="Hidden"/> state can be combined with other
    /// states. The <see cref="Minimized"/> value is retained for deserializing legacy
    /// version 1 layouts; minimize is now a window-level operation tracked on the
    /// <see cref="WorkspaceWindowViewModel"/> state.
    /// </remarks>
    [Flags]
    public enum ItemState
    {
        /// <summary>
        /// The <see cref="WindowPaneViewModel"/> is currently in the normal state.
        /// </summary>
        Normal = 0,

        /// <summary>
        /// The <see cref="WindowPaneViewModel"/> is currently minimized.
        /// </summary>
        /// <remarks>
        /// Legacy value retained for deserializing version 1 layouts. Minimize is now a
        /// window-level operation; items are not individually minimized.
        /// </remarks>
        Minimized = 1,

        /// <summary>
        /// The <see cref="WindowPaneViewModel"/> is currently maximized.
        /// </summary>
        /// <remarks>Not currently implemented.</remarks>
        Maximized = 2,

        /// <summary>
        /// The <see cref="WindowPaneViewModel"/> is currently hidden.
        /// </summary>
        Hidden = 4,
    }
}
