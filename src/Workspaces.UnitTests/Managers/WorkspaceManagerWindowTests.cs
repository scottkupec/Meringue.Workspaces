// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using Avalonia;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.Managers.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class WorkspaceManagerWindowTests
    {
        [Fact]
        public void ActivateWindow_DoesNotRenormalizeBelowThreshold()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window1 = new() { ZIndex = 5 };
            WorkspaceWindowViewModel window2 = new() { ZIndex = 9 };
            manager.AddWindow(window1);
            manager.AddWindow(window2);

            manager.ActivateWindow(window1);
            window1.ZIndex
                .ShouldBe(10, $"{nameof(window1.ZIndex)} should be max+1 without renormalization below the threshold.");

            window2.ZIndex
                .ShouldBe(9, $"Other windows should keep their {nameof(window2.ZIndex)} below the threshold.");
        }

        [Fact]
        public void ActivateWindow_RenormalizesZIndexWhenThresholdExceeded()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window1 = new() { ZIndex = 998 };
            WorkspaceWindowViewModel window2 = new() { ZIndex = 999 };
            WorkspaceWindowViewModel window3 = new() { ZIndex = 1000 };
            manager.AddWindow(window1);
            manager.AddWindow(window2);
            manager.AddWindow(window3);

            manager.ActivateWindow(window1);
            manager.ActiveWindow
                .ShouldBe(window1, $"{nameof(manager.ActiveWindow)} should be the activated window.");

            window1.ZIndex
                .ShouldBe(2, "Activated window should be at the top of the dense z-order.");

            window2.ZIndex
                .ShouldBe(0, $"Lowest original {nameof(window2.ZIndex)} should map to 0.");

            window3.ZIndex
                .ShouldBe(1, $"Middle original {nameof(window3.ZIndex)} should map to 1.");
        }

        [Fact]
        public void ActivateWindow_SetsActiveAndBumpsZIndex()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window1 = new();
            WorkspaceWindowViewModel window2 = new();
            manager.AddWindow(window1);
            manager.AddWindow(window2);
            manager.ActivateWindow(window1);

            Boolean activatingRaised = false;
            Boolean activatedRaised = false;
            manager.WindowActivating += (s, e) => activatingRaised = true;
            manager.WindowActivated += (s, e) => activatedRaised = true;

            manager.ActivateWindow(window2);
            manager.ActiveWindow
                .ShouldBe(window2, $"{nameof(manager.ActiveWindow)} should be the activated window.");

            window2.ZIndex
                .ShouldBeGreaterThan(window1.ZIndex, $"Activated window should have a higher {nameof(window2.ZIndex)}.");

            activatingRaised
                .ShouldBeTrue($"{nameof(manager.WindowActivating)} should be raised.");

            activatedRaised
                .ShouldBeTrue($"{nameof(manager.WindowActivated)} should be raised.");
        }

        [Fact]
        public void AddWindow_AddsToWindowsAndRaisesCreated()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();
            WindowCreatedEventArgs? created = null;
            manager.WindowCreated += (s, e) => created = e;

            manager.AddWindow(window);
            manager.Windows
                .ShouldContain(window, $"{nameof(manager.Windows)} should contain the added window.");

            created
                .ShouldNotBeNull($"{nameof(manager.WindowCreated)} should be raised.");

            created.Window
                .ShouldBe(window, $"{nameof(manager.WindowCreated)}.{nameof(created.Window)} should be the added window.");
        }

        [Fact]
        public void CascadeWindows_CreatesCascadedWindow()
        {
            WorkspaceManager manager = CreateManager();

            WorkspaceWindowViewModel first = manager.CascadeWindows();
            WorkspaceWindowViewModel second = manager.CascadeWindows();
            manager.Windows.Count
                .ShouldBe(2, $"{nameof(manager.Windows)} should contain both cascaded windows.");

            second.X
                .ShouldBeGreaterThan(first.X, $"Second window {nameof(second.X)} should be offset from the first.");

            second.Y
                .ShouldBeGreaterThan(first.Y, $"Second window {nameof(second.Y)} should be offset from the first.");

            second.ZIndex
                .ShouldBeGreaterThan(first.ZIndex, $"Second window {nameof(second.ZIndex)} should be above the first.");
        }

        [Fact]
        public void CloseWindow_CancelledDoesNotRemove()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();
            manager.AddWindow(window);
            manager.WindowClosing += (s, e) => e.Cancel = true;

            manager.CloseWindow(window);
            manager.Windows
                .ShouldContain(window, $"{nameof(manager.Windows)} should still contain the window when closing is cancelled.");
        }

        [Fact]
        public void CloseWindow_PaneCancelAbortsWindowOperation()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            manager.PaneClosing += (s, e) =>
            {
                if (e.Pane == pane2)
                {
                    e.Cancel = true;
                }
            };

            Boolean closedRaised = false;
            manager.WindowClosed += (s, e) => closedRaised = true;

            Boolean result = manager.CloseWindow(window);
            result
                .ShouldBeFalse($"{nameof(manager.CloseWindow)} should return false when a pane cancels.");

            manager.Windows
                .ShouldContain(window, $"The window should remain in the {nameof(manager.Windows)} when a pane cancels close.");

            closedRaised
                .ShouldBeFalse($"{nameof(manager.WindowClosed)} should not be raised when a pane cancels close.");
        }

        [Fact]
        public void CloseWindow_RaisesPaneEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            List<WindowPaneViewModel> closing = [];
            List<WindowPaneViewModel> closed = [];
            manager.PaneClosing += (s, e) => closing.Add(e.Pane);
            manager.PaneClosed += (s, e) => closed.Add(e.Pane);

            manager.CloseWindow(window);
            closing.Count
                .ShouldBe(2, $"{nameof(manager.PaneClosing)} should be raised once per tab.");

            closing
                .ShouldContain(pane1, $"{nameof(manager.PaneClosing)} should be raised for the first tab.");

            closing
                .ShouldContain(pane2, $"{nameof(manager.PaneClosing)} should be raised for the second tab.");

            closed.Count
                .ShouldBe(2, $"{nameof(manager.PaneClosed)} should be raised once per tab.");

            closed
                .ShouldContain(pane1, $"{nameof(manager.PaneClosed)} should be raised for the first tab.");

            closed
                .ShouldContain(pane2, $"{nameof(manager.PaneClosed)} should be raised for the second tab.");
        }

        [Fact]
        public void CloseWindow_RemovesAndRaisesEvents()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();
            manager.AddWindow(window);
            manager.ActiveWindow = window;

            Boolean closingRaised = false;
            Boolean closedRaised = false;
            manager.WindowClosing += (s, e) => closingRaised = true;
            manager.WindowClosed += (s, e) => closedRaised = true;

            manager.CloseWindow(window);
            manager.Windows
                .ShouldNotContain(window, $"{nameof(manager.Windows)} should not contain the closed window.");

            closingRaised
                .ShouldBeTrue($"{nameof(manager.WindowClosing)} should be raised.");

            closedRaised
                .ShouldBeTrue($"{nameof(manager.WindowClosed)} should be raised.");

            manager.ActiveWindow
                .ShouldBeNull($"{nameof(manager.ActiveWindow)} should be cleared when the active window closes.");
        }

        [Fact]
        public void FindWindow_ReturnsMatchingWindow()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();

            manager.AddWindow(window);
            manager.FindWindow(window.Id)
                .ShouldBe(window, $"{nameof(manager.FindWindow)} should return the matching window.");

            manager.FindWindow("missing")
                .ShouldBeNull($"{nameof(manager.FindWindow)} should return null when no window matches.");
        }

        [Fact]
        public void HideWindow_AlreadyHiddenIsNoOp()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            _ = manager.HideWindow(window);

            Boolean hidingRaised = false;
            manager.WindowHiding += (s, e) => hidingRaised = true;

            Boolean result = manager.HideWindow(window);
            result
                .ShouldBeFalse($"{nameof(manager.HideWindow)} should return false when the window is already hidden.");

            hidingRaised
                .ShouldBeFalse($"{nameof(manager.WindowHiding)} should not be raised when the window is already hidden.");
        }

        [Fact]
        public void HideWindow_CancelAbortsWindowOperation()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            manager.WindowHiding += (s, e) =>
            {
                e.Cancel = true;
            };

            Boolean hiddenRaised = false;
            manager.WindowHidden += (s, e) => hiddenRaised = true;

            Boolean result = manager.HideWindow(window);
            result
                .ShouldBeFalse($"{nameof(manager.HideWindow)} should return false when hiding is cancelled.");

            window.IsHidden
                .ShouldBeFalse($"Window {nameof(window.IsHidden)} should remain false when hiding is cancelled.");

            hiddenRaised
                .ShouldBeFalse($"{nameof(manager.WindowHidden)} should not be raised when hiding is cancelled.");
        }

        [Fact]
        public void HideWindow_RaisesWindowEventsAndSetsIsHidden()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            Boolean hidingRaised = false;
            Boolean hiddenRaised = false;
            manager.WindowHiding += (s, e) => hidingRaised = true;
            manager.WindowHidden += (s, e) => hiddenRaised = true;

            Boolean result = manager.HideWindow(window);
            result
                .ShouldBeTrue($"{nameof(manager.HideWindow)} should return true when the window is hidden.");

            window.IsHidden
                .ShouldBeTrue($"Window {nameof(window.IsHidden)} should be true after hiding.");

            hidingRaised
                .ShouldBeTrue($"{nameof(manager.WindowHiding)} should be raised when the window is hidden.");

            hiddenRaised
                .ShouldBeTrue($"{nameof(manager.WindowHidden)} should be raised when the window is hidden.");
        }

        [Fact]
        public void MaximizeWindow_RaisesPaneEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            List<WindowPaneViewModel> maximizing = [];
            List<WindowPaneViewModel> maximized = [];
            manager.PaneMaximizing += (s, e) => maximizing.Add(e.Pane);
            manager.PaneMaximized += (s, e) => maximized.Add(e.Pane);

            manager.MaximizeWindow(window);
            maximizing.Count
                .ShouldBe(2, $"{nameof(manager.PaneMaximizing)} should be raised once per tab.");

            maximizing
                .ShouldContain(pane1, $"{nameof(manager.PaneMaximizing)} should be raised for the first tab.");

            maximizing
                .ShouldContain(pane2, $"{nameof(manager.PaneMaximizing)} should be raised for the second tab.");

            maximized.Count
                .ShouldBe(2, $"{nameof(manager.PaneMaximized)} should be raised once per tab.");

            maximized
                .ShouldContain(pane1, $"{nameof(manager.PaneMaximized)} should be raised for the first tab.");

            maximized
                .ShouldContain(pane2, $"{nameof(manager.PaneMaximized)} should be raised for the second tab.");
        }

        [Fact]
        public void MaximizeWindow_SetsMaximizedStateAndFullBounds()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.2, Y = 0.3, Width = 0.4, Height = 0.5 };
            manager.AddWindow(window);

            Boolean maximizingRaised = false;
            Boolean maximizedRaised = false;
            manager.WindowMaximizing += (s, e) => maximizingRaised = true;
            manager.WindowMaximized += (s, e) => maximizedRaised = true;

            manager.MaximizeWindow(window);
            window.State
                .ShouldBe(WorkspaceWindowState.Maximized, $"Window {nameof(window.State)} should be {nameof(WorkspaceWindowState.Maximized)}.");

            window.Bounds
                .ShouldBe(new Rect(0, 0, 1, 1), $"Maximized window {nameof(window.Bounds)} should fill the workspace.");

            maximizingRaised
                .ShouldBeTrue($"{nameof(manager.WindowMaximizing)} should be raised.");

            maximizedRaised
                .ShouldBeTrue($"{nameof(manager.WindowMaximized)} should be raised.");
        }

        [Fact]
        public void MaximizeWindow_BringsWindowToFrontOfZOrder()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window1 = new() { X = 0.1, Y = 0.1, Width = 0.4, Height = 0.4, ZIndex = 0 };
            WorkspaceWindowViewModel window2 = new() { X = 0.5, Y = 0.5, Width = 0.4, Height = 0.4, ZIndex = 1 };
            manager.AddWindow(window1);
            manager.AddWindow(window2);

            manager.MaximizeWindow(window1);

            window1.ZIndex
                .ShouldBeGreaterThan(window2.ZIndex, $"Maximized window {nameof(window1.ZIndex)} should be above the other window.");

            manager.ActiveWindow
                .ShouldBe(window1, $"{nameof(manager.ActiveWindow)} should be the maximized window.");
        }

        [Fact]
        public void MinimizeWindow_AlreadyMinimizedIsNoOp()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { State = WorkspaceWindowState.Minimized };
            manager.AddWindow(window);

            Boolean minimizingRaised = false;
            manager.WindowMinimizing += (s, e) => minimizingRaised = true;

            manager.MinimizeWindow(window);
            minimizingRaised
                .ShouldBeFalse($"{nameof(manager.WindowMinimizing)} should not be raised when already minimized.");
        }

        [Fact]
        public void MinimizeWindow_PaneCancelAbortsWindowOperation()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            manager.PaneMinimizing += (s, e) =>
            {
                if (e.Pane == pane2)
                {
                    e.Cancel = true;
                }
            };

            Boolean minimizedRaised = false;
            manager.WindowMinimized += (s, e) => minimizedRaised = true;

            Boolean result = manager.MinimizeWindow(window);
            result
                .ShouldBeFalse($"{nameof(manager.MinimizeWindow)} should return false when a pane cancels.");

            window.State
                .ShouldBe(WorkspaceWindowState.Normal, $"Window {nameof(window.State)} should remain {nameof(WorkspaceWindowState.Normal)} when a pane cancels minimize.");

            minimizedRaised
                .ShouldBeFalse($"{nameof(manager.WindowMinimized)} should not be raised when a pane cancels minimize.");
        }

        [Fact]
        public void MinimizeWindow_RaisesPaneEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            WindowPaneViewModel pane3 = CreatePane("3");
            window.AddTab(pane1);
            window.AddTab(pane2);
            window.AddTab(pane3);

            List<WindowPaneViewModel> minimizing = [];
            List<WindowPaneViewModel> minimized = [];
            manager.PaneMinimizing += (s, e) => minimizing.Add(e.Pane);
            manager.PaneMinimized += (s, e) => minimized.Add(e.Pane);

            manager.MinimizeWindow(window);
            minimizing.Count
                .ShouldBe(3, $"{nameof(manager.PaneMinimizing)} should be raised once per tab.");

            minimizing
                .ShouldContain(pane1, $"{nameof(manager.PaneMinimizing)} should be raised for the first tab.");

            minimizing
                .ShouldContain(pane2, $"{nameof(manager.PaneMinimizing)} should be raised for the second tab.");

            minimizing
                .ShouldContain(pane3, $"{nameof(manager.PaneMinimizing)} should be raised for the third tab.");

            minimized.Count
                .ShouldBe(3, $"{nameof(manager.PaneMinimized)} should be raised once per tab.");

            minimized
                .ShouldContain(pane1, $"{nameof(manager.PaneMinimized)} should be raised for the first tab.");

            minimized
                .ShouldContain(pane2, $"{nameof(manager.PaneMinimized)} should be raised for the second tab.");

            minimized
                .ShouldContain(pane3, $"{nameof(manager.PaneMinimized)} should be raised for the third tab.");
        }

        [Fact]
        public void MinimizeWindow_SetsStateAndRaisesEvents()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();
            manager.AddWindow(window);

            Boolean minimizingRaised = false;
            Boolean minimizedRaised = false;
            manager.WindowMinimizing += (s, e) => minimizingRaised = true;
            manager.WindowMinimized += (s, e) => minimizedRaised = true;

            manager.MinimizeWindow(window);
            window.State
                .ShouldBe(WorkspaceWindowState.Minimized, $"Window {nameof(window.State)} should be {nameof(WorkspaceWindowState.Minimized)}.");

            minimizingRaised
                .ShouldBeTrue($"{nameof(manager.WindowMinimizing)} should be raised.");

            minimizedRaised
                .ShouldBeTrue($"{nameof(manager.WindowMinimized)} should be raised.");
        }

        [Fact]
        public void MoveWindow_ClampsToWorkspace()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.5, Y = 0.5, Width = 0.4, Height = 0.4 };
            manager.AddWindow(window);

            Boolean movingRaised = false;
            Boolean movedRaised = false;
            manager.WindowMoving += (s, e) => movingRaised = true;
            manager.WindowMoved += (s, e) => movedRaised = true;

            manager.MoveWindow(window, 0.9, 0.9);
            window.X
                .ShouldBe(0.6, $"{nameof(window.X)} should be clamped so the window stays within the workspace.");

            window.Y
                .ShouldBe(0.6, $"{nameof(window.Y)} should be clamped so the window stays within the workspace.");

            movingRaised
                .ShouldBeTrue($"{nameof(manager.WindowMoving)} should be raised.");

            movedRaised
                .ShouldBeTrue($"{nameof(manager.WindowMoved)} should be raised.");
        }

        [Fact]
        public void MoveWindow_ExplicitCoordinates_ClearAutoFlags()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.1, Y = 0.1, Width = 0.3, Height = 0.3 };
            manager.AddWindow(window);
            window.IsAutoX = true;
            window.IsAutoY = true;

            manager.MoveWindow(window, 0.3, 0.4);

            window.IsAutoX
                .ShouldBeFalse($"An explicit X should clear the {nameof(window.IsAutoX)} flag.");

            window.IsAutoY
                .ShouldBeFalse($"An explicit Y should clear the {nameof(window.IsAutoY)} flag.");

            window.X
                .ShouldBe(0.3, $"The explicit X should be applied.");

            window.Y
                .ShouldBe(0.4, $"The explicit Y should be applied.");
        }

        [Fact]
        public void MoveWindow_NullX_ResolvesAutoPosition()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel blocker = new() { X = 0, Y = 0.5, Width = 0.4, Height = 0.4 };
            WorkspaceWindowViewModel window = new() { X = 0.8, Y = 0.5, Width = 0.2, Height = 0.4 };
            manager.AddWindow(blocker);
            manager.AddWindow(window);

            manager.MoveWindow(window, null, 0.5);

            window.X
                .ShouldBe(0.4, $"Auto X should resolve to the leftmost non-overlapping position.");

            window.IsAutoX
                .ShouldBeFalse($"The {nameof(window.IsAutoX)} flag should be cleared after resolution.");

            window.Y
                .ShouldBe(0.5, $"An explicit Y should be applied.");
        }

        [Fact]
        public void MoveWindow_RaisesPaneEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            List<WindowPaneViewModel> moving = [];
            List<WindowPaneViewModel> moved = [];
            manager.PaneMoving += (s, e) => moving.Add(e.Pane);
            manager.PaneMoved += (s, e) => moved.Add(e.Pane);

            manager.MoveWindow(window, 0.1, 0.1);
            moving.Count
                .ShouldBe(2, $"{nameof(manager.PaneMoving)} should be raised once per tab.");

            moving
                .ShouldContain(pane1, $"{nameof(manager.PaneMoving)} should be raised for the first tab.");

            moving
                .ShouldContain(pane2, $"{nameof(manager.PaneMoving)} should be raised for the second tab.");

            moved.Count
                .ShouldBe(2, $"{nameof(manager.PaneMoved)} should be raised once per tab.");

            moved
                .ShouldContain(pane1, $"{nameof(manager.PaneMoved)} should be raised for the first tab.");

            moved
                .ShouldContain(pane2, $"{nameof(manager.PaneMoved)} should be raised for the second tab.");
        }

        [Fact]
        public void PaneMaximizeRequested_MaximizesWindow()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane = CreatePane("1");
            window.AddTab(pane);

            Boolean windowMaximizingRaised = false;
            Boolean paneMaximizingRaised = false;
            manager.WindowMaximizing += (s, e) => windowMaximizingRaised = true;
            manager.PaneMaximizing += (s, e) => paneMaximizingRaised = true;

            pane.MaximizeCommand.Execute(null);
            window.State
                .ShouldBe(WorkspaceWindowState.Maximized, $"Window {nameof(window.State)} should be {nameof(WorkspaceWindowState.Maximized)} when its pane requests maximize.");

            windowMaximizingRaised
                .ShouldBeTrue($"{nameof(manager.WindowMaximizing)} should be raised.");

            paneMaximizingRaised.
                ShouldBeTrue($"{nameof(manager.PaneMaximizing)} should be raised.");
        }

        [Fact]
        public void ResizeWindow_ClampsToMinimumAndWorkspace()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.5, Y = 0.5, Width = 0.4, Height = 0.4 };
            manager.AddWindow(window);

            Boolean resizingRaised = false;
            Boolean resizedRaised = false;
            manager.WindowResizing += (s, e) => resizingRaised = true;
            manager.WindowResized += (s, e) => resizedRaised = true;

            manager.ResizeWindow(window, 0.9, 0.9);
            window.Height
                .ShouldBe(0.5, $"{nameof(window.Height)} should be clamped to the workspace edge.");

            window.Width
                .ShouldBe(0.5, $"{nameof(window.Width)} should be clamped to the workspace edge.");

            resizingRaised
                .ShouldBeTrue($"{nameof(manager.WindowResizing)} should be raised.");

            resizedRaised
                .ShouldBeTrue($"{nameof(manager.WindowResized)} should be raised.");
        }

        [Fact]
        public void ResizeWindow_ExplicitSize_ClearsAutoFlags()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.1, Y = 0.1, Width = 0.3, Height = 0.3 };
            manager.AddWindow(window);
            window.IsAutoWidth = true;
            window.IsAutoHeight = true;

            manager.ResizeWindow(window, 0.5, 0.6);

            window.IsAutoWidth
                .ShouldBeFalse($"An explicit width should clear the {nameof(window.IsAutoWidth)} flag.");

            window.IsAutoHeight
                .ShouldBeFalse($"An explicit height should clear the {nameof(window.IsAutoHeight)} flag.");

            window.Width
                .ShouldBe(0.5, $"The explicit width should be applied.");

            window.Height
                .ShouldBe(0.6, $"The explicit height should be applied.");
        }

        [Fact]
        public void ResizeWindow_NullWidth_SetsAutoWidth()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.1, Y = 0.1, Width = 0.3, Height = 0.3 };
            manager.AddWindow(window);

            manager.ResizeWindow(window, null, 0.4);

            window.IsAutoWidth
                .ShouldBeTrue($"A null width should re-enable {nameof(window.IsAutoWidth)}.");

            window.IsAutoHeight
                .ShouldBeFalse($"An explicit height should clear the {nameof(window.IsAutoHeight)} flag.");

            window.Height
                .ShouldBe(0.4, $"The explicit height should be applied.");
        }

        [Fact]
        public void ResizeWindow_NullWidth_WithAnotherAutoWidthInRow_Balances()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window1 = new() { X = 0, Y = 0.5, Width = 0.5, Height = 0.4 };
            WorkspaceWindowViewModel window2 = new() { X = 0.5, Y = 0.5, Width = 0.5, Height = 0.4 };
            manager.AddWindow(window1);
            manager.AddWindow(window2);

            _ = manager.ResizeWindow(window1, null, 0.4);
            _ = manager.ResizeWindow(window2, null, 0.4);

            window1.IsAutoWidth
                .ShouldBeFalse($"Balancing should clear the {nameof(window1.IsAutoWidth)} flag.");

            window2.IsAutoWidth
                .ShouldBeFalse($"Balancing should clear the {nameof(window2.IsAutoWidth)} flag.");

            window1.Width
                .ShouldBe(0.5, $"Balanced windows should split the row equally.");

            window2.Width
                .ShouldBe(0.5, $"Balanced windows should split the row equally.");

            window2.X
                .ShouldBe(0.5, $"The second balanced window should start where the first ends.");
        }

        [Fact]
        public void ResizeWindow_RaisesPaneEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);

            List<WindowPaneViewModel> resizing = [];
            List<WindowPaneViewModel> resized = [];
            manager.PaneResizing += (s, e) => resizing.Add(e.Pane);
            manager.PaneResized += (s, e) => resized.Add(e.Pane);

            manager.ResizeWindow(window, 0.6, 0.6);
            resizing.Count
                .ShouldBe(2, $"{nameof(manager.PaneResizing)} should be raised once per tab.");

            resizing
                .ShouldContain(pane1, $"{nameof(manager.PaneResizing)} should be raised for the first tab.");

            resizing
                .ShouldContain(pane2, $"{nameof(manager.PaneResizing)} should be raised for the second tab.");

            resized.Count
                .ShouldBe(2, $"{nameof(manager.PaneResized)} should be raised once per tab.");

            resized
                .ShouldContain(pane1, $"{nameof(manager.PaneResized)} should be raised for the first tab.");

            resized
                .ShouldContain(pane2, $"{nameof(manager.PaneResized)} should be raised for the second tab.");
        }

        [Fact]
        public void RestoreWindow_RaisesPaneEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);
            _ = manager.MaximizeWindow(window);

            List<WindowPaneViewModel> restoring = [];
            List<WindowPaneViewModel> restored = [];
            manager.PaneRestoring += (s, e) => restoring.Add(e.Pane);
            manager.PaneRestored += (s, e) => restored.Add(e.Pane);

            manager.RestoreWindow(window);
            restoring.Count
                .ShouldBe(2, $"{nameof(manager.PaneRestoring)} should be raised once per tab.");

            restoring
                .ShouldContain(pane1, $"{nameof(manager.PaneRestoring)} should be raised for the first tab.");

            restoring
                .ShouldContain(pane2, $"{nameof(manager.PaneRestoring)} should be raised for the second tab.");

            restored.Count
                .ShouldBe(2, $"{nameof(manager.PaneRestored)} should be raised once per tab.");

            restored
                .ShouldContain(pane1, $"{nameof(manager.PaneRestored)} should be raised for the first tab.");

            restored
                .ShouldContain(pane2, $"{nameof(manager.PaneRestored)} should be raised for the second tab.");
        }

        [Fact]
        public void RestoreWindow_RestoresSavedBounds()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.2, Y = 0.3, Width = 0.4, Height = 0.5 };
            manager.AddWindow(window);
            manager.MaximizeWindow(window);

            Boolean restoringRaised = false;
            Boolean restoredRaised = false;
            manager.WindowRestoring += (s, e) => restoringRaised = true;
            manager.WindowRestored += (s, e) => restoredRaised = true;

            manager.RestoreWindow(window);
            window.State
                .ShouldBe(WorkspaceWindowState.Normal, $"Window {nameof(window.State)} should be {nameof(WorkspaceWindowState.Normal)} after restore.");

            window.Bounds
                .ShouldBe(new Rect(0.2, 0.3, 0.4, 0.5), $"Window {nameof(window.Bounds)} should be restored to its pre-maximize bounds.");

            restoringRaised
                .ShouldBeTrue($"{nameof(manager.WindowRestoring)} should be raised.");

            restoredRaised
                .ShouldBeTrue($"{nameof(manager.WindowRestored)} should be raised.");
        }

        [Fact]
        public void ShowWindow_NotHiddenIsNoOp()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            Boolean showingRaised = false;
            manager.WindowShowing += (s, e) => showingRaised = true;

            Boolean result = manager.ShowWindow(window);
            result
                .ShouldBeFalse($"{nameof(manager.ShowWindow)} should return false when the window is not hidden.");

            showingRaised
                .ShouldBeFalse($"{nameof(manager.WindowShowing)} should not be raised when the window is not hidden.");
        }

        [Fact]
        public void ShowWindow_RaisesWindowEventsAndClearsIsHidden()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            window.AddTab(pane1);
            window.AddTab(pane2);
            _ = manager.HideWindow(window);

            Boolean showingRaised = false;
            Boolean shownRaised = false;
            manager.WindowShowing += (s, e) => showingRaised = true;
            manager.WindowShown += (s, e) => shownRaised = true;

            Boolean result = manager.ShowWindow(window);
            result
                .ShouldBeTrue($"{nameof(manager.ShowWindow)} should return true when the window is shown.");

            window.IsHidden
                .ShouldBeFalse($"Window {nameof(window.IsHidden)} should be false after showing.");

            showingRaised
                .ShouldBeTrue($"{nameof(manager.WindowShowing)} should be raised when the window is shown.");

            shownRaised
                .ShouldBeTrue($"{nameof(manager.WindowShown)} should be raised when the window is shown.");
        }

        [Fact]
        public void UnstackPane_PaneCancelAborts()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel pane = CreatePane("1");
            source.AddTab(pane);
            manager.PaneUnstacking += (s, e) => e.Cancel = true;

            WorkspaceWindowViewModel? newWindow = manager.UnstackPane(source, pane);
            newWindow
                .ShouldBeNull($"{nameof(manager.UnstackPane)} should return null when the pane cancels.");

            source.Tabs
                .ShouldContain(pane, $"The source window's {nameof(source.Tabs)} should retain the pane when unstacking is cancelled.");
        }

        [Fact]
        public void UnstackPane_ClosesSourceWindowWhenLastTabRemoved()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            source.AddTab(pane);

            WorkspaceWindowViewModel? newWindow = manager.UnstackPane(source, pane);
            newWindow
                .ShouldNotBeNull($"{nameof(manager.UnstackPane)} should create a new window for the pane.");

            newWindow.Tabs
                .ShouldContain(pane, $"The new window's {nameof(newWindow.Tabs)} should contain the unstacked pane.");

            manager.Windows
                .ShouldNotContain(source, $"The {nameof(manager.Windows)} should not contain the source window when its last tab is unstacked.");
        }

        [Fact]
        public void UnstackPane_CreatesNewWindowWithPane()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel first = new() { Id = "first", Title = "First" };
            WindowPaneViewModel second = new() { Id = "second", Title = "Second" };
            source.AddTab(first);
            source.AddTab(second);
            source.Selected = second;

            WorkspaceWindowViewModel? newWindow = manager.UnstackPane(source, second);
            newWindow
                .ShouldNotBeNull($"{nameof(manager.UnstackPane)} should create a new window for the pane.");

            newWindow.Tabs
                .ShouldContain(second, $"The new window's {nameof(newWindow.Tabs)} should contain the unstacked pane.");

            newWindow.Tabs
                .ShouldNotContain(first, $"The new window's {nameof(newWindow.Tabs)} should not contain the remaining tab.");

            source.Tabs
                .ShouldContain(first, $"The source window's {nameof(source.Tabs)} should retain the remaining tab.");

            source.Tabs
                .ShouldNotContain(second, $"The source window's {nameof(source.Tabs)} should no longer contain the unstacked pane.");

            manager.Windows
                .ShouldContain(newWindow, $"The new window should be part of the {nameof(manager.Windows)}.");

            newWindow.ZIndex
                .ShouldBeGreaterThan(source.ZIndex, $"The {nameof(newWindow.ZIndex)} should be activated above the source window.");

            newWindow.Bounds
                .ShouldBe(source.Bounds, $"The new window's {nameof(newWindow.Bounds)} should have the same geometry as the source window.");
        }

        [Fact]
        public void UnstackPane_RaisesWindowAndPaneUnstackEvents()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel pane1 = CreatePane("1");
            WindowPaneViewModel pane2 = CreatePane("2");
            source.AddTab(pane1);
            source.AddTab(pane2);

            Boolean windowUnstackingRaised = false;
            Boolean windowUnstackedRaised = false;
            WindowPaneViewModel? paneUnstackingPane = null;
            WindowPaneViewModel? paneUnstackedPane = null;
            manager.WindowUnstacking += (s, e) => windowUnstackingRaised = true;
            manager.WindowUnstacked += (s, e) => windowUnstackedRaised = true;
            manager.PaneUnstacking += (s, e) => paneUnstackingPane = e.Pane;
            manager.PaneUnstacked += (s, e) => paneUnstackedPane = e.Pane;

            WorkspaceWindowViewModel? newWindow = manager.UnstackPane(source, pane2);
            newWindow
                .ShouldNotBeNull($"{nameof(manager.UnstackPane)} should create a new window.");

            windowUnstackingRaised
                .ShouldBeTrue($"{nameof(manager.WindowUnstacking)} should be raised.");

            windowUnstackedRaised
                .ShouldBeTrue($"{nameof(manager.WindowUnstacked)} should be raised.");

            paneUnstackingPane
                .ShouldBe(pane2, $"{nameof(manager.PaneUnstacking)} should be raised for the unstacked pane.");

            paneUnstackedPane
                .ShouldBe(pane2, $"{nameof(manager.PaneUnstacked)} should be raised for the unstacked pane.");
        }

        [Fact]
        public void UnstackPane_ReturnsNullWhenPaneNotInWindow()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };

            WorkspaceWindowViewModel? newWindow = manager.UnstackPane(source, pane);
            newWindow
                .ShouldBeNull($"{nameof(manager.UnstackPane)} should return null when the pane is not a tab of the source window.");

            manager.Windows.Count
                .ShouldBe(1, $"{nameof(manager.UnstackPane)} should not create a window when the pane is not in the source window.");
        }

        private static WindowPaneViewModel CreatePane(String id) => new() { Id = id, Title = id };

        private static WorkspaceManager CreateManager() => new();
    }
}
