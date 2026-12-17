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
        public void AddWindow_AddsToWindowsAndRaisesCreated()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();
            WindowCreatedEventArgs? created = null;
            manager.WindowCreated += (s, e) => created = e;

            manager.AddWindow(window);

            manager.Windows.ShouldContain(window, "Windows should contain the added window.");
            created.ShouldNotBeNull("WindowCreated should be raised.");
            created.Window.ShouldBe(window, "WindowCreated.Window should be the added window.");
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

            manager.Windows.ShouldNotContain(window, "Windows should not contain the closed window.");
            closingRaised.ShouldBeTrue("WindowClosing should be raised.");
            closedRaised.ShouldBeTrue("WindowClosed should be raised.");
            manager.ActiveWindow.ShouldBeNull("ActiveWindow should be cleared when the active window closes.");
        }

        [Fact]
        public void CloseWindow_CancelledDoesNotRemove()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();
            manager.AddWindow(window);

            manager.WindowClosing += (s, e) => e.Cancel = true;

            manager.CloseWindow(window);

            manager.Windows.ShouldContain(window, "Windows should still contain the window when closing is cancelled.");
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

            manager.ActiveWindow.ShouldBe(window2, "ActiveWindow should be the activated window.");
            window2.ZIndex.ShouldBeGreaterThan(window1.ZIndex, "Activated window should have a higher ZIndex.");
            activatingRaised.ShouldBeTrue("WindowActivating should be raised.");
            activatedRaised.ShouldBeTrue("WindowActivated should be raised.");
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

            manager.ActiveWindow.ShouldBe(window1, "ActiveWindow should be the activated window.");
            window1.ZIndex.ShouldBe(2, "Activated window should be at the top of the dense z-order.");
            window2.ZIndex.ShouldBe(0, "Lowest original ZIndex should map to 0.");
            window3.ZIndex.ShouldBe(1, "Middle original ZIndex should map to 1.");
        }

        [Fact]
        public void ActivateWindow_DoesNotRenormalizeBelowThreshold()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window1 = new() { ZIndex = 5 };
            WorkspaceWindowViewModel window2 = new() { ZIndex = 9 };
            manager.AddWindow(window1);
            manager.AddWindow(window2);

            manager.ActivateWindow(window1);

            window1.ZIndex.ShouldBe(10, "ZIndex should be max+1 without renormalization below the threshold.");
            window2.ZIndex.ShouldBe(9, "Other windows should keep their ZIndex below the threshold.");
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

            window.State.ShouldBe(WindowState.Minimized, "Window state should be Minimized.");
            minimizingRaised.ShouldBeTrue("WindowMinimizing should be raised.");
            minimizedRaised.ShouldBeTrue("WindowMinimized should be raised.");
        }

        [Fact]
        public void MinimizeWindow_AlreadyMinimizedIsNoOp()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { State = WindowState.Minimized };
            manager.AddWindow(window);

            Boolean minimizingRaised = false;
            manager.WindowMinimizing += (s, e) => minimizingRaised = true;

            manager.MinimizeWindow(window);

            minimizingRaised.ShouldBeFalse("WindowMinimizing should not be raised when already minimized.");
        }

        [Fact]
        public void MaximizeWindow_SavesRestoredBoundsAndSetsFullBounds()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new() { X = 0.2, Y = 0.3, Width = 0.4, Height = 0.5 };
            manager.AddWindow(window);

            Boolean maximizingRaised = false;
            Boolean maximizedRaised = false;
            manager.WindowMaximizing += (s, e) => maximizingRaised = true;
            manager.WindowMaximized += (s, e) => maximizedRaised = true;

            manager.MaximizeWindow(window);

            window.State.ShouldBe(WindowState.Maximized, "Window state should be Maximized.");
            window.RestoredBounds.ShouldBe(new Rect(0.2, 0.3, 0.4, 0.5), "RestoredBounds should capture the pre-maximize bounds.");
            window.Bounds.ShouldBe(new Rect(0, 0, 1, 1), "Maximized window should fill the workspace.");
            maximizingRaised.ShouldBeTrue("WindowMaximizing should be raised.");
            maximizedRaised.ShouldBeTrue("WindowMaximized should be raised.");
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

            window.State.ShouldBe(WindowState.Normal, "Window state should be Normal after restore.");
            window.Bounds.ShouldBe(new Rect(0.2, 0.3, 0.4, 0.5), "Window should be restored to its pre-maximize bounds.");
            window.RestoredBounds.ShouldBeNull("RestoredBounds should be cleared after restore.");
            restoringRaised.ShouldBeTrue("WindowRestoring should be raised.");
            restoredRaised.ShouldBeTrue("WindowRestored should be raised.");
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

            window.X.ShouldBe(0.6, "X should be clamped so the window stays within the workspace.");
            window.Y.ShouldBe(0.6, "Y should be clamped so the window stays within the workspace.");
            movingRaised.ShouldBeTrue("WindowMoving should be raised.");
            movedRaised.ShouldBeTrue("WindowMoved should be raised.");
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

            window.Width.ShouldBe(0.5, "Width should be clamped to the workspace edge.");
            window.Height.ShouldBe(0.5, "Height should be clamped to the workspace edge.");
            resizingRaised.ShouldBeTrue("WindowResizing should be raised.");
            resizedRaised.ShouldBeTrue("WindowResized should be raised.");
        }

        [Fact]
        public void CascadeWindows_CreatesCascadedWindow()
        {
            WorkspaceManager manager = CreateManager();

            WorkspaceWindowViewModel first = manager.CascadeWindows();
            WorkspaceWindowViewModel second = manager.CascadeWindows();

            manager.Windows.Count.ShouldBe(2, "Windows should contain both cascaded windows.");
            second.X.ShouldBeGreaterThan(first.X, "Second window should be offset from the first.");
            second.Y.ShouldBeGreaterThan(first.Y, "Second window should be offset from the first.");
            second.ZIndex.ShouldBeGreaterThan(first.ZIndex, "Second window should be above the first.");
        }

        [Fact]
        public void UnstackItem_CreatesNewWindowWithItem()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel first = new() { Id = "first", Title = "First" };
            WindowPaneViewModel second = new() { Id = "second", Title = "Second" };
            source.AddTab(first);
            source.AddTab(second);
            source.Selected = second;

            WorkspaceWindowViewModel? newWindow = manager.UnstackItem(source, second);

            newWindow.ShouldNotBeNull("UnstackItem should create a new window for the item.");
            newWindow.Tabs.ShouldContain(second, "The new window should contain the unstacked item.");
            newWindow.Tabs.ShouldNotContain(first, "The new window should not contain the remaining tab.");
            source.Tabs.ShouldContain(first, "The source window should retain the remaining tab.");
            source.Tabs.ShouldNotContain(second, "The source window should no longer contain the unstacked item.");
            manager.Windows.ShouldContain(newWindow, "The new window should be part of the workspace.");
            newWindow.ZIndex.ShouldBeGreaterThan(source.ZIndex, "The new window should be activated above the source window.");
            newWindow.Bounds.ShouldBe(source.Bounds, "The new window should have the same geometry as the source window.");
        }

        [Fact]
        public void UnstackItem_ClosesSourceWindowWhenLastTabRemoved()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };
            source.AddTab(item);

            WorkspaceWindowViewModel? newWindow = manager.UnstackItem(source, item);

            newWindow.ShouldNotBeNull("UnstackItem should create a new window for the item.");
            newWindow.Tabs.ShouldContain(item, "The new window should contain the unstacked item.");
            manager.Windows.ShouldNotContain(source, "The source window should be closed when its last tab is unstacked.");
        }

        [Fact]
        public void UnstackItem_ReturnsNullWhenItemNotInWindow()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };

            WorkspaceWindowViewModel? newWindow = manager.UnstackItem(source, item);

            newWindow.ShouldBeNull("UnstackItem should return null when the item is not a tab of the source window.");
            manager.Windows.Count.ShouldBe(1, "UnstackItem should not create a window when the item is not in the source window.");
        }

        [Fact]
        public void FindWindow_ReturnsMatchingWindow()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = new();
            manager.AddWindow(window);

            manager.FindWindow(window.Id).ShouldBe(window, "FindWindow should return the matching window.");
            manager.FindWindow("missing").ShouldBeNull("FindWindow should return null when no window matches.");
        }

        [Fact]
        public void MinimizeWindow_RaisesItemEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            WindowPaneViewModel item3 = CreateItem("3");
            window.AddTab(item1);
            window.AddTab(item2);
            window.AddTab(item3);

            List<WindowPaneViewModel> minimizing = [];
            List<WindowPaneViewModel> minimized = [];
            manager.ItemMinimizing += (s, e) => minimizing.Add(e.Item);
            manager.ItemMinimized += (s, e) => minimized.Add(e.Item);

            manager.MinimizeWindow(window);

            minimizing.Count.ShouldBe(3, "ItemMinimizing should be raised once per tab.");
            minimizing.ShouldContain(item1, "ItemMinimizing should be raised for the first tab.");
            minimizing.ShouldContain(item2, "ItemMinimizing should be raised for the second tab.");
            minimizing.ShouldContain(item3, "ItemMinimizing should be raised for the third tab.");
            minimized.Count.ShouldBe(3, "ItemMinimized should be raised once per tab.");
            minimized.ShouldContain(item1, "ItemMinimized should be raised for the first tab.");
            minimized.ShouldContain(item2, "ItemMinimized should be raised for the second tab.");
            minimized.ShouldContain(item3, "ItemMinimized should be raised for the third tab.");
        }

        [Fact]
        public void MaximizeWindow_RaisesItemEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            List<WindowPaneViewModel> maximizing = [];
            List<WindowPaneViewModel> maximized = [];
            manager.ItemMaximizing += (s, e) => maximizing.Add(e.Item);
            manager.ItemMaximized += (s, e) => maximized.Add(e.Item);

            manager.MaximizeWindow(window);

            maximizing.Count.ShouldBe(2, "ItemMaximizing should be raised once per tab.");
            maximizing.ShouldContain(item1, "ItemMaximizing should be raised for the first tab.");
            maximizing.ShouldContain(item2, "ItemMaximizing should be raised for the second tab.");
            maximized.Count.ShouldBe(2, "ItemMaximized should be raised once per tab.");
            maximized.ShouldContain(item1, "ItemMaximized should be raised for the first tab.");
            maximized.ShouldContain(item2, "ItemMaximized should be raised for the second tab.");
        }

        [Fact]
        public void RestoreWindow_RaisesItemEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);
            _ = manager.MaximizeWindow(window);

            List<WindowPaneViewModel> restoring = [];
            List<WindowPaneViewModel> restored = [];
            manager.ItemRestoring += (s, e) => restoring.Add(e.Item);
            manager.ItemRestored += (s, e) => restored.Add(e.Item);

            manager.RestoreWindow(window);

            restoring.Count.ShouldBe(2, "ItemRestoring should be raised once per tab.");
            restoring.ShouldContain(item1, "ItemRestoring should be raised for the first tab.");
            restoring.ShouldContain(item2, "ItemRestoring should be raised for the second tab.");
            restored.Count.ShouldBe(2, "ItemRestored should be raised once per tab.");
            restored.ShouldContain(item1, "ItemRestored should be raised for the first tab.");
            restored.ShouldContain(item2, "ItemRestored should be raised for the second tab.");
        }

        [Fact]
        public void CloseWindow_RaisesItemEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            List<WindowPaneViewModel> closing = [];
            List<WindowPaneViewModel> closed = [];
            manager.ItemClosing += (s, e) => closing.Add(e.Item);
            manager.ItemClosed += (s, e) => closed.Add(e.Item);

            manager.CloseWindow(window);

            closing.Count.ShouldBe(2, "ItemClosing should be raised once per tab.");
            closing.ShouldContain(item1, "ItemClosing should be raised for the first tab.");
            closing.ShouldContain(item2, "ItemClosing should be raised for the second tab.");
            closed.Count.ShouldBe(2, "ItemClosed should be raised once per tab.");
            closed.ShouldContain(item1, "ItemClosed should be raised for the first tab.");
            closed.ShouldContain(item2, "ItemClosed should be raised for the second tab.");
        }

        [Fact]
        public void MoveWindow_RaisesItemEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            List<WindowPaneViewModel> moving = [];
            List<WindowPaneViewModel> moved = [];
            manager.ItemMoving += (s, e) => moving.Add(e.Item);
            manager.ItemMoved += (s, e) => moved.Add(e.Item);

            manager.MoveWindow(window, 0.1, 0.1);

            moving.Count.ShouldBe(2, "ItemMoving should be raised once per tab.");
            moving.ShouldContain(item1, "ItemMoving should be raised for the first tab.");
            moving.ShouldContain(item2, "ItemMoving should be raised for the second tab.");
            moved.Count.ShouldBe(2, "ItemMoved should be raised once per tab.");
            moved.ShouldContain(item1, "ItemMoved should be raised for the first tab.");
            moved.ShouldContain(item2, "ItemMoved should be raised for the second tab.");
        }

        [Fact]
        public void ResizeWindow_RaisesItemEventsForEachTab()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            List<WindowPaneViewModel> resizing = [];
            List<WindowPaneViewModel> resized = [];
            manager.ItemResizing += (s, e) => resizing.Add(e.Item);
            manager.ItemResized += (s, e) => resized.Add(e.Item);

            manager.ResizeWindow(window, 0.6, 0.6);

            resizing.Count.ShouldBe(2, "ItemResizing should be raised once per tab.");
            resizing.ShouldContain(item1, "ItemResizing should be raised for the first tab.");
            resizing.ShouldContain(item2, "ItemResizing should be raised for the second tab.");
            resized.Count.ShouldBe(2, "ItemResized should be raised once per tab.");
            resized.ShouldContain(item1, "ItemResized should be raised for the first tab.");
            resized.ShouldContain(item2, "ItemResized should be raised for the second tab.");
        }

        [Fact]
        public void HideWindow_RaisesItemEventsForEachTabAndSetsIsHidden()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            List<WindowPaneViewModel> hiding = [];
            List<WindowPaneViewModel> hidden = [];
            manager.ItemHiding += (s, e) => hiding.Add(e.Item);
            manager.ItemHidden += (s, e) => hidden.Add(e.Item);

            Boolean result = manager.HideWindow(window);

            result.ShouldBeTrue("HideWindow should return true when the window is hidden.");
            window.IsHidden.ShouldBeTrue("Window IsHidden should be true after hiding.");
            hiding.Count.ShouldBe(2, "ItemHiding should be raised once per tab.");
            hiding.ShouldContain(item1, "ItemHiding should be raised for the first tab.");
            hiding.ShouldContain(item2, "ItemHiding should be raised for the second tab.");
            hidden.Count.ShouldBe(2, "ItemHidden should be raised once per tab.");
            hidden.ShouldContain(item1, "ItemHidden should be raised for the first tab.");
            hidden.ShouldContain(item2, "ItemHidden should be raised for the second tab.");
        }

        [Fact]
        public void ShowWindow_RaisesItemEventsForEachTabAndClearsIsHidden()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);
            _ = manager.HideWindow(window);

            List<WindowPaneViewModel> showing = [];
            List<WindowPaneViewModel> shown = [];
            manager.ItemShowing += (s, e) => showing.Add(e.Item);
            manager.ItemShown += (s, e) => shown.Add(e.Item);

            Boolean result = manager.ShowWindow(window);

            result.ShouldBeTrue("ShowWindow should return true when the window is shown.");
            window.IsHidden.ShouldBeFalse("Window IsHidden should be false after showing.");
            showing.Count.ShouldBe(2, "ItemShowing should be raised once per tab.");
            showing.ShouldContain(item1, "ItemShowing should be raised for the first tab.");
            showing.ShouldContain(item2, "ItemShowing should be raised for the second tab.");
            shown.Count.ShouldBe(2, "ItemShown should be raised once per tab.");
            shown.ShouldContain(item1, "ItemShown should be raised for the first tab.");
            shown.ShouldContain(item2, "ItemShown should be raised for the second tab.");
        }

        [Fact]
        public void MinimizeWindow_ItemCancelAbortsWindowOperation()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            manager.ItemMinimizing += (s, e) =>
            {
                if (e.Item == item2)
                {
                    e.Cancel = true;
                }
            };

            Boolean minimizedRaised = false;
            manager.WindowMinimized += (s, e) => minimizedRaised = true;

            Boolean result = manager.MinimizeWindow(window);

            result.ShouldBeFalse("MinimizeWindow should return false when an item cancels.");
            window.State.ShouldBe(WindowState.Normal, "Window state should remain Normal when an item cancels minimize.");
            minimizedRaised.ShouldBeFalse("WindowMinimized should not be raised when an item cancels minimize.");
        }

        [Fact]
        public void CloseWindow_ItemCancelAbortsWindowOperation()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            manager.ItemClosing += (s, e) =>
            {
                if (e.Item == item2)
                {
                    e.Cancel = true;
                }
            };

            Boolean closedRaised = false;
            manager.WindowClosed += (s, e) => closedRaised = true;

            Boolean result = manager.CloseWindow(window);

            result.ShouldBeFalse("CloseWindow should return false when an item cancels.");
            manager.Windows.ShouldContain(window, "The window should remain in the workspace when an item cancels close.");
            closedRaised.ShouldBeFalse("WindowClosed should not be raised when an item cancels close.");
        }

        [Fact]
        public void HideWindow_ItemCancelAbortsWindowOperation()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            window.AddTab(item1);
            window.AddTab(item2);

            manager.ItemHiding += (s, e) =>
            {
                if (e.Item == item2)
                {
                    e.Cancel = true;
                }
            };

            Boolean hiddenRaised = false;
            manager.WindowHidden += (s, e) => hiddenRaised = true;

            Boolean result = manager.HideWindow(window);

            result.ShouldBeFalse("HideWindow should return false when an item cancels.");
            window.IsHidden.ShouldBeFalse("Window IsHidden should remain false when an item cancels hide.");
            hiddenRaised.ShouldBeFalse("WindowHidden should not be raised when an item cancels hide.");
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

            result.ShouldBeFalse("HideWindow should return false when the window is already hidden.");
            hidingRaised.ShouldBeFalse("WindowHiding should not be raised when the window is already hidden.");
        }

        [Fact]
        public void ShowWindow_NotHiddenIsNoOp()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();

            Boolean showingRaised = false;
            manager.WindowShowing += (s, e) => showingRaised = true;

            Boolean result = manager.ShowWindow(window);

            result.ShouldBeFalse("ShowWindow should return false when the window is not hidden.");
            showingRaised.ShouldBeFalse("WindowShowing should not be raised when the window is not hidden.");
        }

        [Fact]
        public void UnstackItem_RaisesWindowAndItemUnstackEvents()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel item1 = CreateItem("1");
            WindowPaneViewModel item2 = CreateItem("2");
            source.AddTab(item1);
            source.AddTab(item2);

            Boolean windowUnstackingRaised = false;
            Boolean windowUnstackedRaised = false;
            WindowPaneViewModel? itemUnstackingItem = null;
            WindowPaneViewModel? itemUnstackedItem = null;
            manager.WindowUnstacking += (s, e) => windowUnstackingRaised = true;
            manager.WindowUnstacked += (s, e) => windowUnstackedRaised = true;
            manager.ItemUnstacking += (s, e) => itemUnstackingItem = e.Item;
            manager.ItemUnstacked += (s, e) => itemUnstackedItem = e.Item;

            WorkspaceWindowViewModel? newWindow = manager.UnstackItem(source, item2);

            newWindow.ShouldNotBeNull("UnstackItem should create a new window.");
            windowUnstackingRaised.ShouldBeTrue("WindowUnstacking should be raised.");
            windowUnstackedRaised.ShouldBeTrue("WindowUnstacked should be raised.");
            itemUnstackingItem.ShouldBe(item2, "ItemUnstacking should be raised for the unstacked item.");
            itemUnstackedItem.ShouldBe(item2, "ItemUnstacked should be raised for the unstacked item.");
        }

        [Fact]
        public void UnstackItem_ItemCancelAborts()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel source = manager.CascadeWindows();
            WindowPaneViewModel item = CreateItem("1");
            source.AddTab(item);

            manager.ItemUnstacking += (s, e) => e.Cancel = true;

            WorkspaceWindowViewModel? newWindow = manager.UnstackItem(source, item);

            newWindow.ShouldBeNull("UnstackItem should return null when the item cancels.");
            source.Tabs.ShouldContain(item, "The source window should retain the item when unstacking is cancelled.");
        }

        [Fact]
        public void ItemMaximizeRequested_MaximizesWindow()
        {
            WorkspaceManager manager = CreateManager();
            WorkspaceWindowViewModel window = manager.CascadeWindows();
            WindowPaneViewModel item = CreateItem("1");
            window.AddTab(item);

            Boolean windowMaximizingRaised = false;
            Boolean itemMaximizingRaised = false;
            manager.WindowMaximizing += (s, e) => windowMaximizingRaised = true;
            manager.ItemMaximizing += (s, e) => itemMaximizingRaised = true;

            item.MaximizeCommand.Execute(null);

            window.State.ShouldBe(WindowState.Maximized, "Window should be maximized when its item requests maximize.");
            windowMaximizingRaised.ShouldBeTrue("WindowMaximizing should be raised.");
            itemMaximizingRaised.ShouldBeTrue("ItemMaximizing should be raised.");
        }

        private static WindowPaneViewModel CreateItem(String id)
        {
            return new() { Id = id, Title = id };
        }

        private static WorkspaceManager CreateManager()
        {
            return new();
        }
    }
}
