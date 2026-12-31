// Copyright (C) Scott Kupec. All rights reserved.

using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>Stores the display state of a <see cref="WorkspaceWindowViewModel"/>.</summary>
    public enum WorkspaceWindowState
    {
        /// <summary>The <see cref="WorkspaceWindowViewModel"/> is displayed at its normal bounds.</summary>
        Normal = 0,

        /// <summary>The <see cref="WorkspaceWindowViewModel"/> is minimized to the taskbar.</summary>
        Minimized = 1,

        /// <summary>The window is maximized to fill the workspace (attached) or screen (floating).</summary>
        Maximized = 2,
    }
}
