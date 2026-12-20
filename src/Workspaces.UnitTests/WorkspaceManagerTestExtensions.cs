// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.UnitTests
{
    /// <summary>
    /// Test helpers for <see cref="WorkspaceManager"/> that exercise the public API only.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public static class WorkspaceManagerTestExtensions
    {
        /// <summary>
        /// Floats the window containing the specified <see cref="WindowPaneViewModel"/> using
        /// only the public <see cref="WorkspaceManager"/> API, mirroring the behavior of the
        /// manager's private float-window operation.
        /// </summary>
        /// <param name="manager">The <see cref="WorkspaceManager"/> to float the window in.</param>
        /// <param name="pane">The <see cref="WindowPaneViewModel"/> whose window to float.</param>
        /// <param name="screenLocation">
        /// The top-left position of the floated window in screen coordinates. If <c>null</c>,
        /// the default OS positioning is used.
        /// </param>
        /// <param name="windowSize">
        /// The size of the floating window. If <c>null</c>, a default size will be used.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="manager"/> or <paramref name="pane"/> is <c>null</c>.
        /// </exception>
        public static void FloatWindow(
            this WorkspaceManager manager,
            WindowPaneViewModel pane,
            PixelPoint? screenLocation = null,
            Size? windowSize = null)
        {
            ArgumentNullException.ThrowIfNull(manager);
            ArgumentNullException.ThrowIfNull(pane);

            WorkspaceWindowViewModel? sourceWindow = pane.Window;

            if (sourceWindow is null)
            {
                return;
            }

            windowSize ??= new Size(300, 200);
            sourceWindow.Selected = pane;
            _ = manager.FloatWindow(sourceWindow, screenLocation, windowSize.Value);
        }
    }
}
