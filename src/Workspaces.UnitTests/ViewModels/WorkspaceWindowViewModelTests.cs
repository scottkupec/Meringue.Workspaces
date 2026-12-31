// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using Avalonia;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.Managers;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.ViewModels.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class WorkspaceWindowViewModelTests
    {
        [Fact]
        public void AddTab_AddsToTabs()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);

            window.Tabs
                .ShouldContain(pane, $"{nameof(window.AddTab)} should add the pane to {nameof(window.Tabs)}");
        }

        [Fact]
        public void AddTab_PreservesExistingSelection()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel first = new() { Id = "pane1" };
            WindowPaneViewModel second = new() { Id = "pane2" };
            window.AddTab(first);
            window.AddTab(second);

            window.Selected
                .ShouldBe(first, $"{nameof(window.AddTab)} should not change {nameof(window.Selected)} when a selection already exists");
        }

        [Fact]
        public void AddTab_SetsPaneWindow()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);

            pane.Window
                .ShouldBe(window, $"{nameof(window.AddTab)} should set {nameof(WindowPaneViewModel.Window)} to the containing window");
        }

        [Fact]
        public void AddTab_SetsSelectedWhenNoSelectionExists()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);

            window.Selected
                .ShouldBe(pane, $"{nameof(window.AddTab)} should set {nameof(window.Selected)} when the window has no selection");
        }

        [Fact]
        public void Bounds_ReflectsCurrentGeometry()
        {
            WorkspaceWindowViewModel window = new();
            window.SetBounds(0.1, 0.2, 0.3, 0.4);

            window.Bounds.Height
                .ShouldBe(0.4, $"{nameof(WorkspaceWindowViewModel.Bounds)} should reflect {nameof(WorkspaceWindowViewModel.Height)}");

            window.Bounds.Width
                .ShouldBe(0.3, $"{nameof(WorkspaceWindowViewModel.Bounds)} should reflect {nameof(WorkspaceWindowViewModel.Width)}");

            window.Bounds.X
                .ShouldBe(0.1, $"{nameof(WorkspaceWindowViewModel.Bounds)} should reflect {nameof(WorkspaceWindowViewModel.X)}");

            window.Bounds.Y
                .ShouldBe(0.2, $"{nameof(WorkspaceWindowViewModel.Bounds)} should reflect {nameof(WorkspaceWindowViewModel.Y)}");
        }

        [Fact]
        public void Constructor_SetsDefaults()
        {
            WorkspaceWindowViewModel window = new();

            window.Height
                .ShouldBe(0.5, $"The default value for {nameof(WorkspaceWindowViewModel.Height)} should be correct");

            window.Selected
                .ShouldBeNull($"The default value for {nameof(WorkspaceWindowViewModel.Selected)} should be correct");

            window.State
                .ShouldBe(WorkspaceWindowState.Normal, $"The default value for {nameof(WorkspaceWindowViewModel.State)} should be correct");

            window.Width
                .ShouldBe(0.5, $"The default value for {nameof(WorkspaceWindowViewModel.Width)} should be correct");

            window.X
                .ShouldBe(0, $"The default value for {nameof(WorkspaceWindowViewModel.X)} should be correct");

            window.Y
                .ShouldBe(0, $"The default value for {nameof(WorkspaceWindowViewModel.Y)} should be correct");

            window.ZIndex
                .ShouldBe(0, $"The default value for {nameof(WorkspaceWindowViewModel.ZIndex)} should be correct");

            Guid.TryParse(window.Id, out _)
                .ShouldBeTrue($"The default value for {nameof(WorkspaceWindowViewModel.Id)} should be a valid guid");
        }

        [Fact]
        public void MinimizeCommand_RaisesMinimizeRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowMinimizeRequestedEventArgs? received = null;
            window.MinimizeRequested += (_, args) => received = args;

            Boolean canExecute = window.MinimizeCommand.CanExecute(null);
            window.MinimizeCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(window.MinimizeCommand)} should be executable");

            received
                .ShouldNotBeNull($"{nameof(window.MinimizeRequested)} should be raised by {nameof(window.MinimizeCommand)}");

            received.Window
                .ShouldBe(window, $"{nameof(WindowMinimizeRequestedEventArgs.Window)} should reference the requesting window");
        }

        [Fact]
        public void PresentedSelected_RaisesPropertyChanged_WhenStateChanges()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);

            List<String> changed = [];
            window.PropertyChanged += (_, args) => changed.Add(args.PropertyName!);

            window.State = WorkspaceWindowState.Minimized;
            window.State = WorkspaceWindowState.Normal;

            changed
                .ShouldContain(
                    nameof(WorkspaceWindowViewModel.PresentedSelected),
                    $"{nameof(WorkspaceWindowViewModel.PresentedSelected)} should raise a change notification when the state changes");
        }

        [Fact]
        public void PresentedSelected_ReturnsNull_WhenMinimized()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);
            window.State = WorkspaceWindowState.Minimized;

            window.PresentedSelected
                .ShouldBeNull($"{nameof(WorkspaceWindowViewModel.PresentedSelected)} should be null while the window is minimized");

            window.Selected
                .ShouldBe(pane, $"{nameof(WorkspaceWindowViewModel.Selected)} should be preserved while the window is minimized");
        }

        [Fact]
        public void PresentedSelected_ReturnsSelected_WhenNotMinimized()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);

            window.PresentedSelected
                .ShouldBe(pane, $"{nameof(WorkspaceWindowViewModel.PresentedSelected)} should return the selected pane while the window is not minimized");
        }

        [Fact]
        public void RemoveTab_ClearsPaneWindow()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);
            _ = window.RemoveTab(pane);

            pane.Window
                .ShouldBeNull($"{nameof(window.RemoveTab)} should clear {nameof(WindowPaneViewModel.Window)}");
        }

        [Fact]
        public void RemoveTab_ClearsSelectedWhenLastTabRemoved()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);
            _ = window.RemoveTab(pane);

            window.Selected
                .ShouldBeNull($"{nameof(window.RemoveTab)} should clear {nameof(window.Selected)} when the last tab is removed");
        }

        [Fact]
        public void RemoveTab_FallsBackToFirstTabWhenSelectionRemoved()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel first = new() { Id = "pane1" };
            WindowPaneViewModel second = new() { Id = "pane2" };
            window.AddTab(first);
            window.AddTab(second);
            window.Selected = second;
            _ = window.RemoveTab(second);

            window.Selected
                .ShouldBe(first, $"{nameof(window.RemoveTab)} should fall back to the first tab when the selected tab is removed");
        }

        [Fact]
        public void RemoveTab_LastTab_RaisesCloseRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);
            Boolean closeRequested = false;

            window.CloseRequested += (_, _) => closeRequested = true;
            window.RemoveTab(pane);

            closeRequested
                .ShouldBeTrue($"Removing the last tab should raise {nameof(window.CloseRequested)}");
        }

        [Fact]
        public void RemoveTab_LastTab_RaisesCloseRequestedAfterTabsChanged()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);
            List<String> order = [];

            window.TabsChanged += (_, _) => order.Add(nameof(WorkspaceWindowViewModel.TabsChanged));
            window.CloseRequested += (_, _) => order.Add(nameof(WorkspaceWindowViewModel.CloseRequested));
            window.RemoveTab(pane);
            order
                .ShouldBeEquivalentTo(
                    new List<String> { nameof(WorkspaceWindowViewModel.TabsChanged), nameof(WorkspaceWindowViewModel.CloseRequested) },
                    $"{nameof(window.CloseRequested)} should be raised after {nameof(window.TabsChanged)} so the tab panel processes the removal before the window closes");
        }

        [Fact]
        public void RemoveTab_NotLastTab_DoesNotRaiseCloseRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane1 = new() { Id = "pane1" };
            WindowPaneViewModel pane2 = new() { Id = "pane2" };
            window.AddTab(pane1);
            window.AddTab(pane2);
            Boolean closeRequested = false;

            window.CloseRequested += (_, _) => closeRequested = true;
            window.RemoveTab(pane1);

            closeRequested
                .ShouldBeFalse($"Removing a tab that leaves others should not raise {nameof(window.CloseRequested)}");
        }

        [Fact]
        public void RemoveTab_RemovesFromTabs()
        {
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            window.AddTab(pane);

            Boolean removed = window.RemoveTab(pane);

            removed
                .ShouldBeTrue($"{nameof(window.RemoveTab)} should return true when the pane is present");

            window.Tabs
                .ShouldNotContain(pane, $"{nameof(window.RemoveTab)} should remove the pane from {nameof(window.Tabs)}");
        }

        [Fact]
        public void RequestActivate_RaisesActivateRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowActivateRequestedEventArgs? received = null;

            window.ActivateRequested += (_, args) => received = args;
            window.RequestActivate();

            received
                .ShouldNotBeNull($"{nameof(window.ActivateRequested)} should be raised by {nameof(window.RequestActivate)}");

            received.Window
                .ShouldBe(window, $"{nameof(WindowActivateRequestedEventArgs.Window)} should reference the requesting window");
        }

        [Fact]
        public void RequestClose_RaisesCloseRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowCloseRequestedEventArgs? received = null;

            window.CloseRequested += (_, args) => received = args;
            window.RequestClose();

            received
                .ShouldNotBeNull($"{nameof(window.CloseRequested)} should be raised by {nameof(window.RequestClose)}");
        }

        [Fact]
        public void RequestFloat_RaisesFloatRequestedWithLocationAndSize()
        {
            WorkspaceWindowViewModel window = new();
            WindowFloatRequestedEventArgs? received = null;
            PixelPoint location = new(10, 20);
            Size size = new(300, 200);

            window.FloatRequested += (_, args) => received = args;
            window.RequestFloat(location, size);

            received
                .ShouldNotBeNull($"{nameof(window.FloatRequested)} should be raised by {nameof(window.RequestFloat)}");

            received.Window
                .ShouldBe(window, $"{nameof(WindowFloatRequestedEventArgs.Window)} should reference the requesting window");

            received.ScreenLocation
                .ShouldBe(location, $"{nameof(WindowFloatRequestedEventArgs.ScreenLocation)} should carry the requested location");

            received.WindowSize
                .ShouldBe(size, $"{nameof(WindowFloatRequestedEventArgs.WindowSize)} should carry the requested size");
        }

        [Fact]
        public void RequestMaximize_RaisesMaximizeRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowMaximizeRequestedEventArgs? received = null;

            window.MaximizeRequested += (_, args) => received = args;
            window.RequestMaximize();

            received
                .ShouldNotBeNull($"{nameof(window.MaximizeRequested)} should be raised by {nameof(window.RequestMaximize)}");
        }

        [Fact]
        public void RequestMinimize_RaisesMinimizeRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowMinimizeRequestedEventArgs? received = null;

            window.MinimizeRequested += (_, args) => received = args;
            window.RequestMinimize();

            received
                .ShouldNotBeNull($"{nameof(window.MinimizeRequested)} should be raised by {nameof(window.RequestMinimize)}");
        }

        [Fact]
        public void RequestMove_NullCoordinates_CarryAutoRequest()
        {
            WorkspaceWindowViewModel window = new();
            WindowMoveRequestedEventArgs? received = null;

            window.MoveRequested += (_, args) => received = args;
            window.RequestMove(null, 0.5);

            received
                .ShouldNotBeNull($"{nameof(window.MoveRequested)} should be raised by {nameof(window.RequestMove)}");

            received.X
                .ShouldBeNull($"{nameof(WindowMoveRequestedEventArgs.X)} should be null for an auto X request");

            received.Y
                .ShouldBe(0.5, $"{nameof(WindowMoveRequestedEventArgs.Y)} should carry the requested Y");
        }

        [Fact]
        public void RequestMove_RaisesMoveRequestedWithCoordinates()
        {
            WorkspaceWindowViewModel window = new();
            WindowMoveRequestedEventArgs? received = null;

            window.MoveRequested += (_, args) => received = args;
            window.RequestMove(0.25, 0.75);

            received
                .ShouldNotBeNull($"{nameof(window.MoveRequested)} should be raised by {nameof(window.RequestMove)}");

            received.X
                .ShouldBe(0.25, $"{nameof(WindowMoveRequestedEventArgs.X)} should carry the requested X");

            received.Y
                .ShouldBe(0.75, $"{nameof(WindowMoveRequestedEventArgs.Y)} should carry the requested Y");
        }

        [Fact]
        public void RequestResize_NullDimensions_CarryAutoRequest()
        {
            WorkspaceWindowViewModel window = new();
            WindowResizeRequestedEventArgs? received = null;

            window.ResizeRequested += (_, args) => received = args;
            window.RequestResize(null, 0.4);

            received
                .ShouldNotBeNull($"{nameof(window.ResizeRequested)} should be raised by {nameof(window.RequestResize)}");

            received.Width
                .ShouldBeNull($"{nameof(WindowResizeRequestedEventArgs.Width)} should be null for an auto width request");

            received.Height
                .ShouldBe(0.4, $"{nameof(WindowResizeRequestedEventArgs.Height)} should carry the requested height");
        }

        [Fact]
        public void RequestResize_RaisesResizeRequestedWithSize()
        {
            WorkspaceWindowViewModel window = new();
            WindowResizeRequestedEventArgs? received = null;

            window.ResizeRequested += (_, args) => received = args;
            window.RequestResize(0.6, 0.4);

            received
                .ShouldNotBeNull($"{nameof(window.ResizeRequested)} should be raised by {nameof(window.RequestResize)}");

            received.Width
                .ShouldBe(0.6, $"{nameof(WindowResizeRequestedEventArgs.Width)} should carry the requested width");

            received.Height
                .ShouldBe(0.4, $"{nameof(WindowResizeRequestedEventArgs.Height)} should carry the requested height");
        }

        [Fact]
        public void RequestRestore_RaisesRestoreRequested()
        {
            WorkspaceWindowViewModel window = new();
            WindowRestoreRequestedEventArgs? received = null;

            window.RestoreRequested += (_, args) => received = args;
            window.RequestRestore();

            received
                .ShouldNotBeNull($"{nameof(window.RestoreRequested)} should be raised by {nameof(window.RequestRestore)}");
        }

        [Fact]
        public void RequestStack_RaisesStackRequestedWithTargetWindowId()
        {
            WorkspaceWindowViewModel window = new();
            WindowStackRequestedEventArgs? received = null;

            window.StackRequested += (_, args) => received = args;
            window.RequestStack("target-id");

            received
                .ShouldNotBeNull($"{nameof(window.StackRequested)} should be raised by {nameof(window.RequestStack)}");

            received.Window
                .ShouldBe(window, $"{nameof(WindowStackRequestedEventArgs.Window)} should reference the requesting window");

            received.TargetWindowId
                .ShouldBe("target-id", $"{nameof(WindowStackRequestedEventArgs.TargetWindowId)} should carry the target window id");
        }

        [Fact]
        public void RequestUnstack_RaisesUnstackRequestedWithLocationAndSize()
        {
            WorkspaceWindowViewModel window = new();
            WindowUnstackRequestedEventArgs? received = null;
            PixelPoint location = new(10, 20);
            Size size = new(300, 200);

            window.UnstackRequested += (_, args) => received = args;
            window.RequestUnstack(location, size);

            received
                .ShouldNotBeNull($"{nameof(window.UnstackRequested)} should be raised by {nameof(window.RequestUnstack)}");

            received.Window
                .ShouldBe(window, $"{nameof(WindowUnstackRequestedEventArgs.Window)} should reference the requesting window");

            received.ScreenLocation
                .ShouldBe(location, $"{nameof(WindowUnstackRequestedEventArgs.ScreenLocation)} should carry the requested location");

            received.WindowSize
                .ShouldBe(size, $"{nameof(WindowUnstackRequestedEventArgs.WindowSize)} should carry the requested size");
        }

        [Fact]
        public void SetBounds_ExplicitValues_ClearAutoFlags()
        {
            WorkspaceWindowViewModel window = new();
            window.IsAutoX = true;
            window.IsAutoY = true;
            window.IsAutoWidth = true;
            window.IsAutoHeight = true;

            window.SetBounds(0.1, 0.2, 0.3, 0.4);

            window.IsAutoX
                .ShouldBe(false, $"{nameof(window.SetBounds)} should clear {nameof(WorkspaceWindowViewModel.IsAutoX)} for an explicit X");

            window.IsAutoY
                .ShouldBe(false, $"{nameof(window.SetBounds)} should clear {nameof(WorkspaceWindowViewModel.IsAutoY)} for an explicit Y");

            window.IsAutoWidth
                .ShouldBe(false, $"{nameof(window.SetBounds)} should clear {nameof(WorkspaceWindowViewModel.IsAutoWidth)} for an explicit width");

            window.IsAutoHeight
                .ShouldBe(false, $"{nameof(window.SetBounds)} should clear {nameof(WorkspaceWindowViewModel.IsAutoHeight)} for an explicit height");

            window.X
                .ShouldBe(0.1, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.X)}");

            window.Y
                .ShouldBe(0.2, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Y)}");

            window.Width
                .ShouldBe(0.3, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Width)}");

            window.Height
                .ShouldBe(0.4, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Height)}");
        }

        [Fact]
        public void SetBounds_NullValues_SetAutoFlagsAndResolve()
        {
            WorkspaceManager manager = new();
            WorkspaceWindowViewModel blocker = new() { X = 0.0, Y = 0.0, Width = 0.4, Height = 0.4 };
            WorkspaceWindowViewModel window = new() { X = 0.8, Y = 0.0, Width = 0.2, Height = 0.4 };
            manager.AddWindow(blocker);
            manager.AddWindow(window);

            window.SetBounds(null, 0.5, null, 0.3);

            window.IsAutoX
                .ShouldBe(false, $"{nameof(window.SetBounds)} should resolve {nameof(WorkspaceWindowViewModel.IsAutoX)} against the workspace");

            window.IsAutoY
                .ShouldBe(false, $"{nameof(window.SetBounds)} should clear {nameof(WorkspaceWindowViewModel.IsAutoY)} for an explicit Y");

            window.IsAutoWidth
                .ShouldBe(true, $"{nameof(window.SetBounds)} should keep a lone auto width dynamic");

            window.IsAutoHeight
                .ShouldBe(false, $"{nameof(window.SetBounds)} should clear {nameof(WorkspaceWindowViewModel.IsAutoHeight)} for an explicit height");

            window.X
                .ShouldBe(0.0, $"Auto X should resolve to the leftmost non-overlapping position");

            window.Y
                .ShouldBe(0.5, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Y)}");

            window.Width
                .ShouldBe(0.2, $"{nameof(window.SetBounds)} should not change the width of a dynamic auto width");

            window.Height
                .ShouldBe(0.3, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Height)}");
        }

        [Fact]
        public void SetBounds_UpdatesAllGeometry()
        {
            WorkspaceWindowViewModel window = new();
            window.SetBounds(0.1, 0.2, 0.3, 0.4);

            window.Height
                .ShouldBe(0.4, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Height)}");

            window.Width
                .ShouldBe(0.3, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Width)}");

            window.X
                .ShouldBe(0.1, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.X)}");

            window.Y
                .ShouldBe(0.2, $"{nameof(window.SetBounds)} should update {nameof(WorkspaceWindowViewModel.Y)}");
        }
    }
}
