// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>Stores the display state of the control associated with a <see cref="WindowPaneViewModel"/>.</summary>
    /// <remarks>This is a flags enum so the <see cref="Hidden"/> state can be combined with other states.</remarks>
    [Flags]
    public enum ItemState
    {
        /// <summary>The <see cref="WindowPaneViewModel"/> is currently in the normal state.</summary>
        Normal = 0,

        /// <summary>The <see cref="WindowPaneViewModel"/> is currently minimized.</summary>
        Minimized = 1,

        /// <summary>The <see cref="WindowPaneViewModel"/> is currently maximized.</summary>
        Maximized = 2,

        /// <summary>The <see cref="WindowPaneViewModel"/> is currently hidden.</summary>
        Hidden = 4,
    }
}
