// Copyright (C) Scott Kupec. All rights reserved.

using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class WindowManagerBuilderTests
    {
        [Fact]
        public void Workspace_AddsWindow()
        {
            WindowPaneViewModel item = WindowManagerBuilder.Pane(null, "item-1", "Item One");
            WorkspaceWindowViewModel window = WindowManagerBuilder.Window(item);

            WorkspaceManager workspace = WindowManagerBuilder.Workspace(window);

            workspace.Windows.ShouldContain(
                window,
                $"A window passed to {nameof(WindowManagerBuilder.Window)} should be added to the workspace.");
        }

        [Fact]
        public void Workspace_AddsMultipleWindows()
        {
            WorkspaceWindowViewModel window1 = WindowManagerBuilder.Window(WindowManagerBuilder.Pane(null, "item-1", "Item One"));
            WorkspaceWindowViewModel window2 = WindowManagerBuilder.Window(WindowManagerBuilder.Pane(null, "item-2", "Item Two"));

            WorkspaceManager workspace = WindowManagerBuilder.Workspace(window1, window2);

            workspace.Windows.ShouldContain(
                window1,
                $"The first window passed to {nameof(WindowManagerBuilder.Window)} should be added to the workspace.");

            workspace.Windows.ShouldContain(
                window2,
                $"The second window passed to {nameof(WindowManagerBuilder.Window)} should be added to the workspace.");
        }

        [Fact]
        public void Window_CreatesWindowWithTabs()
        {
            WindowPaneViewModel item1 = WindowManagerBuilder.Pane(null, "item-1", "Item One");
            WindowPaneViewModel item2 = WindowManagerBuilder.Pane(null, "item-2", "Item Two");

            WorkspaceWindowViewModel window = WindowManagerBuilder.Window(item1, item2);

            window.Tabs.ShouldContain(
                item1,
                $"The first tab passed to {nameof(WindowManagerBuilder.Window)} should be added to the window.");

            window.Tabs.ShouldContain(
                item2,
                $"The second tab passed to {nameof(WindowManagerBuilder.Window)} should be added to the window.");
        }
    }
}
