// Copyright (C) Scott Kupec. All rights reserved.

using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class WorkspaceBuilderTests
    {
        [Fact]
        public void Workspace_AddsWindow()
        {
            WindowPaneViewModel pane = WorkspaceBuilder.Pane(null, "pane-1", "Pane One");
            WorkspaceWindowViewModel window = WorkspaceBuilder.Window(pane);

            WorkspaceManager workspace = WorkspaceBuilder.Workspace(window);

            workspace.Windows.ShouldContain(
                window,
                $"A window passed to {nameof(WorkspaceBuilder.Window)} should be added to the workspace.");
        }

        [Fact]
        public void Workspace_AddsMultipleWindows()
        {
            WorkspaceWindowViewModel window1 = WorkspaceBuilder.Window(WorkspaceBuilder.Pane(null, "pane-1", "Pane One"));
            WorkspaceWindowViewModel window2 = WorkspaceBuilder.Window(WorkspaceBuilder.Pane(null, "pane-2", "Pane Two"));

            WorkspaceManager workspace = WorkspaceBuilder.Workspace(window1, window2);

            workspace.Windows.ShouldContain(
                window1,
                $"The first window passed to {nameof(WorkspaceBuilder.Window)} should be added to the workspace.");

            workspace.Windows.ShouldContain(
                window2,
                $"The second window passed to {nameof(WorkspaceBuilder.Window)} should be added to the workspace.");
        }

        [Fact]
        public void Window_CreatesWindowWithTabs()
        {
            WindowPaneViewModel pane1 = WorkspaceBuilder.Pane(null, "tab-1", "Tab One");
            WindowPaneViewModel pane2 = WorkspaceBuilder.Pane(null, "tab-2", "Tab Two");

            WorkspaceWindowViewModel window = WorkspaceBuilder.Window(pane1, pane2);

            window.Tabs.ShouldContain(
                pane1,
                $"The first tab passed to {nameof(WorkspaceBuilder.Window)} should be added to the window.");

            window.Tabs.ShouldContain(
                pane2,
                $"The second tab passed to {nameof(WorkspaceBuilder.Window)} should be added to the window.");
        }
    }
}
