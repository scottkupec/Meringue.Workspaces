// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>Provides helpers for constructing declarative window layouts.</summary>
    public static class WorkspaceBuilder
    {
        /// <summary>
        /// Creates a pane with the specified id and optional title and panel preference.
        /// </summary>
        /// <param name="context">The context (display content) for the item.</param>
        /// <param name="id">The id of the item.</param>
        /// <param name="title">Optional title.</param>
        /// <returns>A new <see cref="WindowPaneViewModel"/> instance.</returns>
        public static WindowPaneViewModel Pane(Object? context, String? id = null, String? title = null)
        {
            return new WindowPaneViewModel()
            {
                Id = id ?? Guid.NewGuid().ToString("N"),
                Title = title ?? "[Untitled]",
                Context = context,
            };
        }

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

        /// <summary>Creates a <see cref="WorkspaceWindowViewModel"/> with the specified geometry and tabs.</summary>
        /// <param name="id">The id of the window.</param>
        /// <param name="x">The workspace-relative X coordinate of the window's left edge.</param>
        /// <param name="y">The workspace-relative Y coordinate of the window's top edge.</param>
        /// <param name="width">The workspace-relative width of the window.</param>
        /// <param name="height">The workspace-relative height of the window.</param>
        /// <param name="panes">The <see cref="WindowPaneViewModel"/>s to add as tabs.</param>
        /// <returns>A new <see cref="WorkspaceWindowViewModel"/> instance.</returns>
        public static WorkspaceWindowViewModel Window(String id, Double x, Double y, Double width, Double height, params WindowPaneViewModel[] panes)
        {
            WorkspaceWindowViewModel window = new() { Id = id };
            window.X = x;
            window.Y = y;
            window.Width = width;
            window.Height = height;

            foreach (WindowPaneViewModel tab in panes ?? [])
            {
                window.AddTab(tab);
            }

            return window;
        }

        /// <summary>Creates a <see cref="WorkspaceWindowViewModel"/> with the specified geometry and tabs.</summary>
        /// <param name="id">The id of the window.</param>
        /// <param name="position">The workspace-relative positionX coordinate of the window's upper-left corner.</param>
        /// <param name="size">The workspace-relative size of the window.</param>
        /// <param name="panes">The <see cref="WindowPaneViewModel"/>s to add as tabs.</param>
        /// <returns>A new <see cref="WorkspaceWindowViewModel"/> instance.</returns>
        public static WorkspaceWindowViewModel Window(String id, WindowPosition position, WindowSize size, params WindowPaneViewModel[] panes)
        {
            ArgumentNullException.ThrowIfNull(position);
            ArgumentNullException.ThrowIfNull(size);
            return WorkspaceBuilder.Window(id, position.X, position.Y, size.Width, size.Height, panes);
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

        /// <summary>Creates a <see cref="WindowPosition"/> for use in declarative construction.</summary>
        /// <param name="x">The X coordinate for the upper left corner.</param>
        /// <param name="y">The Y coordinate for the upper left corner.</param>
        /// <returns>A new <see cref="WorkspaceManager"/> instance.</returns>
        public static WindowPosition Position(Double x, Double y) => new() { X = x, Y = y };

        /// <summary>Creates a <see cref="WindowSize"/> for use in declarative construction.</summary>
        /// <param name="height">The height for the window.</param>
        /// <param name="width">The width for the window.</param>
        /// <returns>A new <see cref="WorkspaceManager"/> instance.</returns>
        public static WindowSize Size(Double height, Double width) => new() { Height = height, Width = width };
    }

    /// <summary>Wrapper for positioning a window.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1402:File may only contain a single type", Justification = "Only used for the builder.")]
    public class WindowPosition
    {
        /// <summary>Gets or sets the X coordinate.</summary>
        public Double X { get; set; }

        /// <summary>Gets or sets the Y coordinate.</summary>
        public Double Y { get; set; }
    }

    /// <summary>Wrapper for sizing a window.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1402:File may only contain a single type", Justification = "Only used for the builder.")]
    public class WindowSize
    {
        /// <summary>Gets or sets the height.</summary>
        public Double Height { get; set; }

        /// <summary>Gets or sets the width.</summary>
        public Double Width { get; set; }
    }
}
