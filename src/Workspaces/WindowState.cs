// Copyright (C) Scott Kupec. All rights reserved.

using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>
    /// Stores the display state of a <see cref="WorkspaceWindowViewModel"/>.
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="ItemState"/>, this is a single-value enum: a window is in
    /// exactly one of these states at a time.
    /// </remarks>
    public enum WindowState
    {
        /// <summary>
        /// The <see cref="WorkspaceWindowViewModel"/> is displayed at its normal bounds.
        /// </summary>
        Normal = 0,

        /// <summary>
        /// The <see cref="WorkspaceWindowViewModel"/> is minimized to the taskbar.
        /// </summary>
        Minimized = 1,

        /// <summary>
        /// The <see cref="WorkspaceWindowViewModel"/> is maximized to fill the workspace.
        /// </summary>
        Maximized = 2,
    }
}
