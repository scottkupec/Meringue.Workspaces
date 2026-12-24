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
        public void Position_WithoutArguments_IsAuto()
        {
            WindowPosition position = WorkspaceBuilder.Position();
            position.X
                .ShouldBeNull($"A parameterless {nameof(WorkspaceBuilder.Position)} should have an auto X.");

            position.Y
                .ShouldBeNull($"A parameterless {nameof(WorkspaceBuilder.Position)} should have an auto Y.");
        }

        [Fact]
        public void Size_WithoutArguments_IsAuto()
        {
            WindowSize size = WorkspaceBuilder.Size();

            size.Height
                .ShouldBeNull($"A parameterless {nameof(WorkspaceBuilder.Size)} should have an auto height.");

            size.Width
                .ShouldBeNull($"A parameterless {nameof(WorkspaceBuilder.Size)} should have an auto width.");
        }

        [Fact]
        public void Window_CreatesWindowWithTabs()
        {
            WindowPaneViewModel pane1 = WorkspaceBuilder.Pane(null, "tab-1", "Tab One");
            WindowPaneViewModel pane2 = WorkspaceBuilder.Pane(null, "tab-2", "Tab Two");

            WorkspaceWindowViewModel window = WorkspaceBuilder.Window(pane1, pane2);

            window.Tabs
                .ShouldContain(pane1, $"The first tab passed to {nameof(WorkspaceBuilder.Window)} should be added to the window.");

            window.Tabs
                .ShouldContain(pane2, $"The second tab passed to {nameof(WorkspaceBuilder.Window)} should be added to the window.");
        }

        [Fact]
        public void Window_WithAutoGeometry_SetsAutoFlags()
        {
            WorkspaceWindowViewModel window = WorkspaceBuilder.Window(
                "auto",
                WorkspaceBuilder.Position(null, 0.2),
                WorkspaceBuilder.Size(null, null),
                WorkspaceBuilder.Pane(null, "pane-1", "Pane One"));

            window.IsAutoWidth
                .ShouldBeTrue($"A null width should set {nameof(WorkspaceWindowViewModel.IsAutoWidth)}.");

            window.IsAutoX
                .ShouldBeTrue($"A null X should set {nameof(WorkspaceWindowViewModel.IsAutoX)}.");

            window.IsAutoY
                .ShouldBeFalse($"A fixed Y should not set {nameof(WorkspaceWindowViewModel.IsAutoY)}.");

            window.IsAutoHeight
                .ShouldBeTrue($"A null height should set {nameof(WorkspaceWindowViewModel.IsAutoHeight)}.");

            window.Y
                .ShouldBe(0.2, $"A fixed Y should be applied to the window.");
        }

        [Fact]
        public void Window_WithFixedGeometry_DoesNotSetAutoFlags()
        {
            WorkspaceWindowViewModel window = WorkspaceBuilder.Window(
                "fixed",
                WorkspaceBuilder.Position(0.1, 0.2),
                WorkspaceBuilder.Size(0.3, 0.4),
                WorkspaceBuilder.Pane(null, "pane-1", "Pane One"));

            window.Height
                .ShouldBe(0.3, $"A fixed height should be applied to the window.");

            window.IsAutoX
                .ShouldBeFalse($"A fixed X should not set {nameof(WorkspaceWindowViewModel.IsAutoX)}.");

            window.IsAutoY
                .ShouldBeFalse($"A fixed Y should not set {nameof(WorkspaceWindowViewModel.IsAutoY)}.");

            window.IsAutoWidth
                .ShouldBeFalse($"A fixed width should not set {nameof(WorkspaceWindowViewModel.IsAutoWidth)}.");

            window.IsAutoHeight
                .ShouldBeFalse($"A fixed height should not set {nameof(WorkspaceWindowViewModel.IsAutoHeight)}.");

            window.Width
                .ShouldBe(0.4, $"A fixed width should be applied to the window.");

            window.X
                .ShouldBe(0.1, $"A fixed X should be applied to the window.");

            window.Y
                .ShouldBe(0.2, $"A fixed Y should be applied to the window.");
        }

        [Fact]
        public void Workspace_AddsMultipleWindows()
        {
            WorkspaceWindowViewModel window1 = WorkspaceBuilder.Window(WorkspaceBuilder.Pane(null, "pane-1", "Pane One"));
            WorkspaceWindowViewModel window2 = WorkspaceBuilder.Window(WorkspaceBuilder.Pane(null, "pane-2", "Pane Two"));

            WorkspaceManager workspace = WorkspaceBuilder.Workspace(window1, window2);

            workspace.Windows
                .ShouldContain(window1, $"The first window passed to {nameof(WorkspaceBuilder.Window)} should be added to the workspace.");

            workspace.Windows
                .ShouldContain(window2, $"The second window passed to {nameof(WorkspaceBuilder.Window)} should be added to the workspace.");
        }

        [Fact]
        public void Workspace_AddsWindow()
        {
            WindowPaneViewModel pane = WorkspaceBuilder.Pane(null, "pane-1", "Pane One");
            WorkspaceWindowViewModel window = WorkspaceBuilder.Window(pane);

            WorkspaceManager workspace = WorkspaceBuilder.Workspace(window);

            workspace.Windows
                .ShouldContain(window, $"A window passed to {nameof(WorkspaceBuilder.Window)} should be added to the workspace.");
        }
    }
}
