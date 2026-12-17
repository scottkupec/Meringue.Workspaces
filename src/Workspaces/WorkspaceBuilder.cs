// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces
{
    /// <summary>Provides helpers for constructing declarative window layouts.</summary>
    public static class WorkspaceBuilder
    {
        /// <summary>Creates a pane with the specified context and optional id and title.</summary>
        /// <param name="context">The context (display content) for the pane.</param>
        /// <param name="id">The id of the pane.</param>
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

        /// <summary>Creates a <see cref="WindowPosition"/> for use in declarative construction.</summary>
        /// <param name="x">The X coordinate for the upper left corner, or <c>null</c> for <c>auto</c>.</param>
        /// <param name="y">The Y coordinate for the upper left corner, or <c>null</c> for <c>auto</c>.</param>
        /// <returns>A new <see cref="WindowPosition"/> instance.</returns>
        public static WindowPosition Position(Double? x, Double? y) => new() { X = x, Y = y };

        /// <summary>Creates a <see cref="WindowPosition"/> with both coordinates set to <c>auto</c>.</summary>
        /// <returns>A new <see cref="WindowPosition"/> instance with <c>auto</c> coordinates.</returns>
        public static WindowPosition Position() => new() { X = null, Y = null };

        /// <summary>Creates a <see cref="WindowSize"/> for use in declarative construction.</summary>
        /// <param name="height">The height for the window, or <c>null</c> for <c>auto</c>.</param>
        /// <param name="width">The width for the window, or <c>null</c> for <c>auto</c>.</param>
        /// <returns>A new <see cref="WindowSize"/> instance.</returns>
        public static WindowSize Size(Double? height, Double? width) => new() { Height = height, Width = width };

        /// <summary>Creates a <see cref="WindowSize"/> with both dimensions set to <c>auto</c>.</summary>
        /// <returns>A new <see cref="WindowSize"/> instance with <c>auto</c> dimensions.</returns>
        public static WindowSize Size() => new() { Height = null, Width = null };

        /// <summary>Creates a <see cref="WorkspaceWindowViewModel"/> containing the specified <see cref="WindowPaneViewModel"/>s as tabs.</summary>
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
        /// <param name="position">The workspace-relative position of the window's upper-left corner. A <c>null</c> coordinate is <c>auto</c>.</param>
        /// <param name="size">The workspace-relative size of the window. A <c>null</c> dimension is <c>auto</c>.</param>
        /// <param name="panes">The <see cref="WindowPaneViewModel"/>s to add as tabs.</param>
        /// <returns>A new <see cref="WorkspaceWindowViewModel"/> instance.</returns>
        /// <remarks>
        /// <c>Auto</c> coordinates are resolved when the window is added to a workspace: an
        /// <c>auto</c> X starts as far left as possible without overlapping another window, and
        /// an <c>auto</c> Y starts as far up as possible. An <c>auto</c> width extends to the
        /// right edge of the workspace, and an <c>auto</c> height extends to the bottom edge.
        /// </remarks>
        public static WorkspaceWindowViewModel Window(String id, WindowPosition position, WindowSize size, params WindowPaneViewModel[] panes)
        {
            ArgumentNullException.ThrowIfNull(position);
            ArgumentNullException.ThrowIfNull(size);

            WorkspaceWindowViewModel window = new() { Id = id };

            if (position.X is not null)
            {
                window.X = position.X.Value;
            }
            else
            {
                window.IsAutoX = true;
            }

            if (position.Y is not null)
            {
                window.Y = position.Y.Value;
            }
            else
            {
                window.IsAutoY = true;
            }

            if (size.Width is not null)
            {
                window.Width = size.Width.Value;
            }
            else
            {
                window.IsAutoWidth = true;
            }

            if (size.Height is not null)
            {
                window.Height = size.Height.Value;
            }
            else
            {
                window.IsAutoHeight = true;
            }

            foreach (WindowPaneViewModel tab in panes ?? [])
            {
                window.AddTab(tab);
            }

            return window;
        }

        /// <summary>Creates a <see cref="WorkspaceManager"/> containing the specified <see cref="WorkspaceWindowViewModel"/>s.</summary>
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

    /// <summary>Wrapper for positioning a window.</summary>
    /// <remarks>A <c>null</c> coordinate is <c>auto</c> and is resolved when the window is added to a workspace.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1402:File may only contain a single type", Justification = "Only used for the builder.")]
    public class WindowPosition
    {
        /// <summary>Gets or sets the X coordinate, or <c>null</c> for <c>auto</c>.</summary>
        public Double? X { get; set; }

        /// <summary>Gets or sets the Y coordinate, or <c>null</c> for <c>auto</c>.</summary>
        public Double? Y { get; set; }
    }

    /// <summary>Wrapper for sizing a window.</summary>
    /// <remarks>A <c>null</c> dimension is <c>auto</c> and extends the window to the workspace edge.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1402:File may only contain a single type", Justification = "Only used for the builder.")]
    public class WindowSize
    {
        /// <summary>Gets or sets the height, or <c>null</c> for <c>auto</c>.</summary>
        public Double? Height { get; set; }

        /// <summary>Gets or sets the width, or <c>null</c> for <c>auto</c>.</summary>
        public Double? Width { get; set; }
    }
}
