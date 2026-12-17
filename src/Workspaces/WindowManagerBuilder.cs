// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>
    /// Provides helpers for constructing declarative dock layouts.
    /// </summary>
    public static class WindowManagerBuilder
    {
        /// <summary>Helper for more readable layout setups.</summary>
        /// <returns>The new <see cref="WorkspaceManager"/>.</returns>
        public static WorkspaceManager Control() => new();

        /// <summary>Helper for more readable layout setups.</summary>
        /// <param name="item">The item to hide.</param>
        /// <returns>A list of <see cref="WindowPaneViewModel"/>.</returns>
        public static List<WindowPaneViewModel> Hidden(WindowPaneViewModel item) => [item];

        /// <summary>Helper for more readable layout setups.</summary>
        /// <param name="items">The items to hide.</param>
        /// <returns>A list of <see cref="WindowPaneViewModel"/>.</returns>
        public static List<WindowPaneViewModel> Hidden(WindowPaneViewModel[] items) => [.. items];

        /// <summary>
        /// Creates a dock item with the specified id and optional title and panel preference.
        /// </summary>
        /// <param name="context">The context (display content) for the item.</param>
        /// <param name="id">The id of the item.</param>
        /// <param name="title">Optional title.</param>
        /// <returns>A new <see cref="WindowPaneViewModel"/> instance.</returns>
        public static WindowPaneViewModel Item(Object? context, String? id = null, String? title = null)
        {
            return new WindowPaneViewModel()
            {
                Id = id ?? Guid.NewGuid().ToString("N"),
                Title = title ?? "[Untitled]",
                Context = context,
            };
        }

        /// <summary>Helper for more readable layout setups.</summary>
        /// <param name="item">The item to minimize.</param>
        /// <returns>A list of <see cref="WindowPaneViewModel"/>.</returns>
        public static List<WindowPaneViewModel> Minimized(WindowPaneViewModel item) => [item];

        /// <summary>Helper for more readable layout setups.</summary>
        /// <param name="items">The items to minimize.</param>
        /// <returns>A list of <see cref="WindowPaneViewModel"/>.</returns>
        public static List<WindowPaneViewModel> Minimized(params WindowPaneViewModel[] items) => [.. items];

        /// <summary>
        /// Creates a <see cref="WorkspaceWindowViewModel"/> containing the specified <see cref="WindowPaneViewModel"/>s as tabs.
        /// </summary>
        /// <param name="tabs">The <see cref="WindowPaneViewModel"/>s to add as tabs.</param>
        /// <returns>A new <see cref="WorkspaceWindowViewModel"/> instance with default geometry.</returns>
        public static WorkspaceWindowViewModel Window(params WindowPaneViewModel[] tabs)
        {
            WorkspaceWindowViewModel window = new();

            foreach (WindowPaneViewModel tab in tabs ?? [])
            {
                window.AddTab(tab);
            }

            return window;
        }

        /// <summary>
        /// Creates a <see cref="WorkspaceWindowViewModel"/> with the specified geometry and tabs.
        /// </summary>
        /// <param name="id">The id of the window.</param>
        /// <param name="x">The workspace-relative X coordinate of the window's left edge.</param>
        /// <param name="y">The workspace-relative Y coordinate of the window's top edge.</param>
        /// <param name="width">The workspace-relative width of the window.</param>
        /// <param name="height">The workspace-relative height of the window.</param>
        /// <param name="tabs">The <see cref="WindowPaneViewModel"/>s to add as tabs.</param>
        /// <returns>A new <see cref="WorkspaceWindowViewModel"/> instance.</returns>
        public static WorkspaceWindowViewModel Window(String id, Double x, Double y, Double width, Double height, params WindowPaneViewModel[] tabs)
        {
            WorkspaceWindowViewModel window = new() { Id = id };
            window.X = x;
            window.Y = y;
            window.Width = width;
            window.Height = height;

            foreach (WindowPaneViewModel tab in tabs ?? [])
            {
                window.AddTab(tab);
            }

            return window;
        }

        /// <summary>
        /// Creates a <see cref="WorkspaceManager"/> containing the specified <see cref="WorkspaceWindowViewModel"/>s.
        /// </summary>
        /// <param name="window">The first <see cref="WorkspaceWindowViewModel"/> to add.</param>
        /// <param name="additionalWindows">Additional <see cref="WorkspaceWindowViewModel"/>s to add.</param>
        /// <returns>A new <see cref="WorkspaceManager"/> instance.</returns>
        public static WorkspaceManager Workspace(WorkspaceWindowViewModel window, params WorkspaceWindowViewModel[] additionalWindows)
        {
            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);

            foreach (WorkspaceWindowViewModel additional in additionalWindows ?? [])
            {
                _ = manager.AddWindow(additional);
            }

            return manager;
        }
    }
}
