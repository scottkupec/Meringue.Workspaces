// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.Services;
using Meringue.Workspaces.UnitTests;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;
using WindowResizedEventArgs = Meringue.Workspaces.Events.WindowResizedEventArgs;

namespace Meringue.Workspaces.Managers.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class WorkspaceManagerTests
    {
        [Fact]
        public void ActiveWindow_SetClearsPreviousWindowActiveFlag()
        {
            WorkspaceWindowViewModel window1 = new();
            WorkspaceWindowViewModel window2 = new();
            WorkspaceManager manager = new();
            _ = manager.AddWindow(window1);
            _ = manager.AddWindow(window2);
            manager.ActiveWindow = window1;

            manager.ActiveWindow = window2;
            window1.IsActive
                .ShouldBeFalse($"Previous active window should have {nameof(window1.IsActive)} cleared.");

            window2.IsActive
                .ShouldBeTrue($"New active window should have {nameof(window2.IsActive)} set.");
        }

        [Fact]
        public void ActiveWindow_SetToNullClearsActiveFlag()
        {
            WorkspaceWindowViewModel window = new();
            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            manager.ActiveWindow = window;

            manager.ActiveWindow = null;
            window.IsActive
                .ShouldBeFalse($"{nameof(window.IsActive)} should be cleared when {nameof(manager.ActiveWindow)} is set to null.");

            manager.ActiveWindow
                .ShouldBeNull($"{nameof(manager.ActiveWindow)} should be null.");
        }

        [Fact]
        public void ActiveWindow_SetUpdatesWindowActiveFlag()
        {
            WorkspaceWindowViewModel window1 = new();
            WorkspaceWindowViewModel window2 = new();
            WorkspaceManager manager = new();
            _ = manager.AddWindow(window1);
            _ = manager.AddWindow(window2);

            manager.ActiveWindow = window1;
            window1.IsActive
                .ShouldBeTrue($"Active window should have {nameof(window1.IsActive)} set.");

            window2.IsActive
                .ShouldBeFalse($"Inactive window should not have {nameof(window2.IsActive)} set.");
        }

        [Fact]
        public void AddPane_ShouldCreateWindowWhenNoWindowsExist()
        {
            WindowPaneViewModel pane = new() { Title = "Fallback Tab Pane" };
            WorkspaceManager manager = new();
            manager.Windows.Count
                .ShouldBe(0, $"Sanity: Initial workspace should not contain any {nameof(WorkspaceWindowViewModel)}.");

            Boolean result = manager.AddPane(pane);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddPane)} should succeed even when no windows exist.");

            WorkspaceWindowViewModel? insertedWindow = pane.Window;
            insertedWindow
                .ShouldNotBeNull($"Workspace should contain a new {nameof(WorkspaceWindowViewModel)}.");

            insertedWindow.Tabs
                .ShouldContain(pane, $"New {nameof(WorkspaceWindowViewModel)} should contain the inserted tab.");
        }

        [Fact]
        public void AddPane_ShouldInsertPaneUsingPreferredWindowId()
        {
            WindowPaneViewModel pane = new() { Title = "Preferred Tab" };
            WorkspaceWindowViewModel preferredWindow = new() { Id = "anywindow" };
            WorkspaceManager manager = new();
            _ = manager.AddWindow(preferredWindow);
            pane.PreferredWindowId = preferredWindow.Id;

            Boolean result = manager.AddPane(pane);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddPane)} should succeed when preferred window ID is set.");

            pane.Window
                .ShouldBe(preferredWindow, $"Pane should be inserted into preferred {nameof(WorkspaceWindowViewModel)}.");

            pane.PreferredWindowId
                .ShouldBeNull($"{nameof(pane.PreferredWindowId)} should be cleared after insertion.");
        }

        [Fact]
        public void AddPane_ShouldInsertPaneWhenNoPreferredWindowId()
        {
            WindowPaneViewModel pane = new() { Title = "Tab Without Preference" };
            WorkspaceManager manager = new();

            Boolean result = manager.AddPane(pane);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddPane)} should succeed when no preferred window ID is set.");

            pane.Window
                .ShouldNotBeNull($"Pane should be inserted into a {nameof(WorkspaceWindowViewModel)}.");

            pane.PreferredWindowId
                .ShouldBeNull($"{nameof(pane.PreferredWindowId)} should be cleared after insertion.");
        }

        [Fact]
        public void AddPane_ShouldInsertPaneWhenPreferredWindowIsNotPresent()
        {
            WindowPaneViewModel pane = new() { Title = "Tab With Missing Preference" };
            WorkspaceManager manager = new();
            pane.PreferredWindowId = "not-present-window";

            Boolean result = manager.AddPane(pane);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddPane)} should succeed when the preferred window is not present.");

            pane.Window
                .ShouldNotBeNull($"Pane should be inserted into a {nameof(WorkspaceWindowViewModel)}.");

            pane.PreferredWindowId
                .ShouldBeNull($"{nameof(pane.PreferredWindowId)} should be cleared after insertion.");
        }

        [AvaloniaFact]
        public void AttachWindow_BringsAttachedWindowToFront()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            WorkspaceWindowViewModel firstPaneWindow = new();
            _ = manager.AddWindow(firstPaneWindow);
            firstPaneWindow.AddTab(firstPane);
            WorkspaceWindowViewModel secondPaneWindow = new();
            _ = manager.AddWindow(secondPaneWindow);
            secondPaneWindow.AddTab(secondPane);

            // Activate the first window so it has the highest z-index.
            _ = manager.ActivateWindow(firstPaneWindow);

            // Float the second window and re-attach it.
            manager.FloatWindow(secondPane, null, null);
            Dispatcher.UIThread.RunJobs();

            secondPaneWindow.IsFloating
                .ShouldBeTrue($"Sanity: the second window should be {nameof(secondPaneWindow.IsFloating)}.");

            manager.AttachWindow(secondPaneWindow);
            Dispatcher.UIThread.RunJobs();

            Int32 maxOtherZIndex = manager.Windows
                .Where(window => !ReferenceEquals(window, secondPaneWindow))
                .Select(window => window.ZIndex)
                .DefaultIfEmpty(-1)
                .Max();
            secondPaneWindow.ZIndex
                .ShouldBeGreaterThan(maxOtherZIndex, $"The {nameof(secondPaneWindow.ZIndex)} should be in front of all other windows.");
        }

        [AvaloniaFact]
        public void AttachWindow_PlacesPanesInNewWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            // Create an existing window with one pane.
            WindowPaneViewModel existingPane = new() { Id = "existing", Title = "Existing" };
            WorkspaceWindowViewModel existingPaneWindow = new();
            _ = manager.AddWindow(existingPaneWindow);
            existingPaneWindow.AddTab(existingPane);

            // Create a second pane in its own window and float it.
            WindowPaneViewModel floatedPane = new() { Id = "floated", Title = "Floated" };
            WorkspaceWindowViewModel floatedPaneWindow = new();
            _ = manager.AddWindow(floatedPaneWindow);
            floatedPaneWindow.AddTab(floatedPane);

            manager.FloatWindow(floatedPane, null, null);
            Dispatcher.UIThread.RunJobs();
            floatedPaneWindow.IsFloating
                .ShouldBeTrue($"Sanity: the floated window should be {nameof(floatedPaneWindow.IsFloating)}.");

            // Attach the floating window.
            manager.AttachWindow(floatedPaneWindow);
            Dispatcher.UIThread.RunJobs();

            // The floated pane should be in a new window, not merged into the existing tab stack.
            WorkspaceWindowViewModel? existingWindow = existingPane.Window;
            existingWindow
                .ShouldNotBeNull("Sanity: the existing pane should be in a window.");

            WorkspaceWindowViewModel? floatedWindow = floatedPane.Window;
            floatedWindow
                .ShouldNotBeNull($"The floated pane should be in a {nameof(floatedPane.Window)} after attaching.");

            Boolean isDifferentWindow = !ReferenceEquals(existingWindow, floatedWindow);
            isDifferentWindow
                .ShouldBeTrue($"The floated pane should be in a new window, not merged into the existing {nameof(existingWindow.Tabs)} stack.");
        }

        [AvaloniaFact]
        public void AttachWindow_PreservesFloatingWindowPixelSize()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
                WorkspaceSizeProvider = () => new Size(1200, 800),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            window.IsFloating
                .ShouldBeTrue($"Sanity: the window should be {nameof(window.IsFloating)}.");

            IWindow? floatingWindow = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            floatingWindow
                .ShouldNotBeNull("Sanity: a floating OS window should exist for the floating window.");

            // Simulate the user resizing the floating window.
            floatingWindow.Width = 600;
            floatingWindow.Height = 400;

            manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();

            window.Height
                .ShouldBe(0.5, $"The attached window {nameof(window.Height)} should be the floating window's pixel height relative to the canvas height.");

            window.Width
                .ShouldBe(0.5, $"The attached window {nameof(window.Width)} should be the floating window's pixel width relative to the canvas width.");
        }

        [AvaloniaFact]
        public void AttachWindow_RemovesWindowFromFloatingState()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();
            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            window.IsFloating
                .ShouldBeTrue($"Sanity: the window should be {nameof(window.IsFloating)}.");

            manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();
            window.IsFloating
                .ShouldBeFalse($"The window should no longer be {nameof(window.IsFloating)} after attaching.");

            pane.Window
                .ShouldNotBeNull($"The pane should remain in a {nameof(pane.Window)} after attaching.");
        }

        [AvaloniaFact]
        public void CloseFloatingWindow_ClosesWindowAndPanes()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            window.IsFloating
                .ShouldBeTrue($"Sanity: the window should be {nameof(window.IsFloating)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            host.Close();
            Dispatcher.UIThread.RunJobs();
            manager.Windows
                .ShouldNotContain(window, $"Closing the floating OS window should remove the workspace window from the {nameof(manager.Windows)}.");

            pane.Window
                .ShouldBeNull($"Closing the floating OS window should close the pane and clear {nameof(pane.Window)}.");
        }

        [AvaloniaFact]
        public void CloseFloatingWindow_WithDisableCloseTab_CancelsClose()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane", DisableClose = true };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            window.IsFloating
                .ShouldBeTrue($"Sanity: the window should be {nameof(window.IsFloating)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            host.Close();
            Dispatcher.UIThread.RunJobs();
            window.IsFloating
                .ShouldBeTrue($"Closing should be cancelled when a tab has {nameof(pane.DisableClose)} set.");

            pane.Window
                .ShouldNotBeNull($"The pane should remain open when a tab has {nameof(pane.DisableClose)} set.");
        }

        [Fact]
        public void ClosePane_RemovesPaneFromWindow()
        {
            WindowPaneViewModel pane = new()
            {
                Id = "close1",
                Title = "Closable",
                Context = new Object(),
            };

            WorkspaceManager manager = new();
            manager.AddPane(pane);
            pane.Window
                .ShouldNotBeNull($"Pane should be in a {nameof(pane.Window)} before {nameof(pane.CloseCommand)} is executed.");

            pane.CloseCommand.Execute(null);
            pane.Window
                .ShouldBeNull($"Pane should be removed from its {nameof(pane.Window)} after {nameof(pane.CloseCommand)} is executed.");
        }

        [Fact]
        public void EventAccessors_CanSubscribeAndUnsubscribe()
        {
            WorkspaceManager manager = new();

            static void Handler(
                Object? o,
                NotifyCollectionChangedEventArgs eventArgs)
            {
            }

            manager.WindowsChanged += Handler;
            manager.WindowsChanged -= Handler;
        }

        [Fact]
        public void EventAccessors_MultipleSubscribersReceiveEvents()
        {
            TestWorkspaceManager manager = new();
            WindowPaneViewModel pane = new() { Id = "pane1" };
            Int32 callCount = 0;
            manager.PaneClosed += (_, _) => callCount++;
            manager.PaneClosed += (_, _) => callCount++;

            manager.RaisePaneClosed(pane);
            callCount
                .ShouldBe(2, "Multiple subscribers should each receive the event.");
        }

        [Fact]
        public void EventRaised_WhenPaneClosed()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WindowPaneViewModel pane = new() { Id = "pane1" };
            manager.PaneClosed += (_, _) => raised = true;

            manager.RaisePaneClosed(pane);
            raised
                .ShouldBeTrue($"{nameof(manager.PaneClosed)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenPaneMoved()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WindowPaneViewModel pane = new() { Id = "pane1" };
            WorkspaceWindowViewModel source = new();
            WorkspaceWindowViewModel target = new();
            manager.PaneMoved += (_, _) => raised = true;

            manager.RaisePaneMoved(pane, source, target, 0);
            raised
                .ShouldBeTrue($"{nameof(manager.PaneMoved)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowActivated()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowActivated += (_, _) => raised = true;

            manager.RaiseWindowActivated(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowActivated)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowClosed()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowClosed += (_, _) => raised = true;

            manager.RaiseWindowClosed(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowClosed)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowCreated()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowCreated += (_, _) => raised = true;

            manager.RaiseWindowCreated(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowCreated)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowMaximized()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowMaximized += (_, _) => raised = true;

            manager.RaiseWindowMaximized(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowMaximized)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowMinimized()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowMinimized += (_, _) => raised = true;

            manager.RaiseWindowMinimized(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowMinimized)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowMoved()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowMoved += (_, _) => raised = true;

            manager.RaiseWindowMoved(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowMoved)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowResized()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowResized += (_, _) => raised = true;

            manager.RaiseWindowResized(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowResized)} should be raised on the control manager.");
        }

        [Fact]
        public void EventRaised_WhenWindowRestored()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowRestored += (_, _) => raised = true;

            manager.RaiseWindowRestored(window);
            raised
                .ShouldBeTrue($"{nameof(manager.WindowRestored)} should be raised on the control manager.");
        }

        [Fact]
        public void FindPane_LocatesPaneInPrimaryWorkspace()
        {
            WindowPaneViewModel pane = new()
            {
                Id = "findme",
                Title = "Find Me",
                Context = new Object(),
            };

            WorkspaceManager manager = new();
            _ = manager.AddPane(pane);

            WindowPaneViewModel? found = manager.FindPane("findme");
            found
                .ShouldBe(pane, $"{nameof(manager.FindPane)} should return the pane from the manager.");
        }

        [Fact]
        public void FindPane_ReturnsNullWhenNotFound()
        {
            WorkspaceManager manager = new();
            WindowPaneViewModel? found = manager.FindPane("does-not-exist");
            found
                .ShouldBeNull($"{nameof(manager.FindPane)} should return null when the pane id is not found in the primary or hidden collections.");
        }

        [AvaloniaFact]
        public void FloatPane_FloatsEntireWindowNotJustRequestedTab()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            _ = manager.AddPane(firstPane);
            _ = manager.AddPane(secondPane);

            WorkspaceWindowViewModel? sourceWindow = firstPane.Window;
            sourceWindow
                .ShouldNotBeNull("Sanity: the panes should be in a window.");

            sourceWindow.Tabs
                .ShouldContain(secondPane, "Sanity: both panes should be tabs of the same window.");

            manager.FloatWindow(firstPane, null, null);
            Dispatcher.UIThread.RunJobs();
            sourceWindow.IsFloating
                .ShouldBeTrue($"{nameof(WorkspaceManagerTestExtensions.FloatWindow)} should float the whole window, not just the requested tab.");

            sourceWindow.Tabs
                .ShouldContain(firstPane, $"The floated window's {nameof(sourceWindow.Tabs)} should retain the requested tab.");

            sourceWindow.Tabs
                .ShouldContain(secondPane, $"The floated window's {nameof(sourceWindow.Tabs)} should retain the other tab.");

            firstPane.Window
                .ShouldNotBeNull($"The floated window's tabs should remain in a {nameof(firstPane.Window)}.");

            secondPane.Window
                .ShouldNotBeNull($"The floated window's tabs should remain in a {nameof(secondPane.Window)}.");

            sourceWindow.Selected
                .ShouldBe(firstPane, $"The requested pane should be the {nameof(sourceWindow.Selected)} tab of the floated window.");
        }

        [AvaloniaFact]
        public void FloatPane_StillWorksAfterFloatAndAttachCycle()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();
            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the pane should be in a {nameof(pane.Window)}.");

            window.IsFloating
                .ShouldBeTrue($"Sanity: the window should be {nameof(window.IsFloating)} after the first float.");

            manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();
            window.IsFloating
                .ShouldBeFalse($"The window should not be {nameof(window.IsFloating)} after re-attach.");

            manager
                .FloatWindow(pane, null, null);

            Dispatcher.UIThread.RunJobs();
            window.IsFloating
                .ShouldBeTrue($"The window should be {nameof(window.IsFloating)} again after the second float.");
        }

        [AvaloniaFact]
        public void HideWindow_FloatingWindow_ParksOsHostOffScreenInsteadOfHiding()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, new PixelPoint(100, 50), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            host.IsVisible
                .ShouldBeTrue($"Sanity: the floating OS host should be visible while the window is shown.");

            _ = manager.HideWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.IsVisible
                .ShouldBeTrue($"Hiding a floating window should park its OS host off-screen rather than hide it, so the host stays owned by the main window and closes with it instead of outliving it and keeping the process alive.");

            host.WindowState
                .ShouldNotBe(WindowState.Minimized, $"Hiding a floating window should not minimize its OS host: a minimized window without a taskbar button shows up as a thumbnail in the corner of the whole screen.");

            host.Position
                .ShouldBe(new PixelPoint(-32000, -32000), $"Hiding a floating window should park its OS host off-screen through its {nameof(host.Position)}.");
        }

        [AvaloniaFact]
        public void IsPreviewing_TogglesFloatingOsHostBetweenParkedAndSavedBounds()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, new PixelPoint(100, 50), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            _ = manager.MinimizeWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.Position
                .ShouldBe(new PixelPoint(-32000, -32000), $"Sanity: the OS host should be parked off-screen after the window is minimized.");

            window.IsPreviewing = true;
            Dispatcher.UIThread.RunJobs();

            host.Position
                .ShouldBe(new PixelPoint(100, 50), $"Previewing a minimized floating window should return its OS host to its saved bounds so the preview is visible.");

            window.IsPreviewing = false;
            Dispatcher.UIThread.RunJobs();

            host.Position
                .ShouldBe(new PixelPoint(-32000, -32000), $"Ending the preview should park the OS host off-screen again.");
        }

        [Fact]
        public void LayoutChangedRaised_WhenPaneClosed()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            manager.LayoutChanged += (_, _) => raised = true;
            WindowPaneViewModel pane = new() { Id = "pane1" };

            manager.RaisePaneClosed(pane);
            raised
                .ShouldBeTrue($"{nameof(manager.LayoutChanged)} should be raised when pane is closed.");
        }

        [Fact]
        public void LayoutChangedRaised_WhenPaneMoved()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            manager.LayoutChanged += (_, _) => raised = true;
            WindowPaneViewModel pane = new() { Id = "pane1" };
            WorkspaceWindowViewModel source = new();
            WorkspaceWindowViewModel target = new();

            manager.RaisePaneMoved(pane, source, target, 0);
            raised
                .ShouldBeTrue($"{nameof(manager.LayoutChanged)} should be raised when pane is moved.");
        }

        [Fact]
        public void MakeActiveRequested_AlreadyActiveWindow_RaisesNoEvents()
        {
            WindowPaneViewModel pane = new() { Title = "Pane" };
            WorkspaceManager manager = new();
            _ = manager.AddPane(pane);

            Int32 activatingCount = 0;
            Int32 activatedCount = 0;
            manager.WindowActivating += (_, _) => activatingCount++;
            manager.WindowActivated += (_, _) => activatedCount++;

            // Simulate the pane requesting activation twice (pointer press followed by the
            // focus change that follows it).
            pane.MakeActiveCommand.Execute(null);
            pane.MakeActiveCommand.Execute(null);
            activatingCount
                .ShouldBe(1, $"{nameof(manager.WindowActivating)} should only be raised for the initial activation.");

            activatedCount
                .ShouldBe(1, $"{nameof(manager.WindowActivated)} should only be raised for the initial activation.");

            manager.ActiveWindow
                .ShouldBe(pane.Window, $"Manager {nameof(manager.ActiveWindow)} should remain the activated window.");
        }

        [Fact]
        public void MakeActiveRequested_CancelPreventsActivation()
        {
            WindowPaneViewModel pane = new() { Title = "Pane" };
            WorkspaceManager manager = new();
            _ = manager.AddPane(pane);

            manager.WindowActivating += (_, e) => e.Cancel = true;

            pane.MakeActiveCommand.Execute(null);
            manager.ActiveWindow
                .ShouldBeNull($"{nameof(manager.ActiveWindow)} should remain null when activation is cancelled.");
        }

        [Fact]
        public void MakeActiveRequested_IgnoresPaneNotInWorkspace()
        {
            WindowPaneViewModel paneInWorkspace = new() { Title = "In" };
            WindowPaneViewModel paneOutside = new() { Title = "Out" };
            WorkspaceManager manager = new();
            _ = manager.AddPane(paneInWorkspace);

            Boolean activatingRaised = false;
            manager.WindowActivating += (_, _) => activatingRaised = true;

            // Simulate request for pane not in workspace
            paneOutside.MakeActiveCommand.Execute(null);
            activatingRaised
                .ShouldBeFalse($"{nameof(manager.WindowActivating)} should not be raised for pane not in workspace.");

            manager.ActiveWindow
                .ShouldBeNull($"{nameof(manager.ActiveWindow)} should remain null.");
        }

        [Fact]
        public void MakeActiveRequested_RaisesWindowActivatingAndWindowActivated()
        {
            WindowPaneViewModel pane = new() { Title = "Pane" };
            WorkspaceWindowViewModel window = new();

            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            _ = manager.AddPane(pane);

            WindowActivatingEventArgs? activatingArgs = null;
            WindowActivatedEventArgs? activatedArgs = null;
            manager.WindowActivating += (_, e) => activatingArgs = e;
            manager.WindowActivated += (_, e) => activatedArgs = e;

            pane.MakeActiveCommand.Execute(null);
            activatingArgs
                .ShouldNotBeNull($"{nameof(manager.WindowActivating)} should be raised.");

            activatingArgs.Window
                .ShouldBe(window, $"{nameof(activatingArgs.Window)} should reference the activated window.");

            activatingArgs.Cancel
                .ShouldBeFalse($"{nameof(activatingArgs.Cancel)} should not be cancelled by default.");

            activatedArgs
                .ShouldNotBeNull($"{nameof(manager.WindowActivated)} should be raised.");

            activatedArgs.Window
                .ShouldBe(window, $"{nameof(activatedArgs.Window)} should reference the activated window.");

            manager.ActiveWindow
                .ShouldBe(window, $"Manager {nameof(manager.ActiveWindow)} should be set after activation request.");

            window.IsActive
                .ShouldBeTrue($"Window {nameof(window.IsActive)} flag should be true after activation.");
        }

        [AvaloniaFact]
        public void MinimizeWindow_FloatingWindow_ParksOsHostOffScreenInsteadOfMinimizing()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, new PixelPoint(100, 50), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            host.IsVisible
                .ShouldBeTrue($"Sanity: the floating OS host should be visible while the window is shown.");

            _ = manager.MinimizeWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.IsVisible
                .ShouldBeTrue($"Minimizing a floating window should park its OS host off-screen rather than hide it, so the host stays owned by the main window and closes with it instead of outliving it and keeping the process alive.");

            host.WindowState
                .ShouldNotBe(WindowState.Minimized, $"Minimizing a floating window should not minimize its OS host: a minimized window without a taskbar button shows up as a thumbnail in the corner of the whole screen.");

            host.Position
                .ShouldBe(new PixelPoint(-32000, -32000), $"Minimizing a floating window should park its OS host off-screen through its {nameof(host.Position)}.");
        }

        [AvaloniaFact]
        public void MinimizeWindow_FloatingWindow_RedirectsFocusToMainWindowWhenHostIsActive()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, new PixelPoint(100, 50), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            IWindow? mainWindow = manager.WindowManager.MainWindow;
            mainWindow
                .ShouldNotBeNull("Sanity: the factory should provide a main window.");

            TestWindow testHost = (TestWindow)host;
            testHost.IsActive = true;

            _ = manager.MinimizeWindow(window);
            Dispatcher.UIThread.RunJobs();

            mainWindow.IsActive
                .ShouldBeTrue($"Parking the active host off-screen should hand focus back to the main window, because an off-screen window keeps the OS focus that minimizing would have moved away.");
        }

        [AvaloniaFact]
        public void MinimizeWindow_MaximizedFloatingHost_ParksOffScreenAfterNormalizing()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, new PixelPoint(100, 50), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            host.WindowState = WindowState.Maximized;

            _ = manager.MinimizeWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.WindowState
                .ShouldBe(WindowState.Normal, $"A maximized host cannot be repositioned reliably, so parking it should return it to {nameof(WindowState.Normal)} first.");

            host.Position
                .ShouldBe(new PixelPoint(-32000, -32000), $"Sanity: the host should still be parked off-screen.");
        }

        [Fact]
        public void MinimizeWindow_ShouldAddWindowToMinimizedWindows()
        {
            WorkspaceWindowViewModel window = new();
            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            manager.MinimizedWindows
                .ShouldNotContain(window, $"Sanity: Window should not be in {nameof(manager.MinimizedWindows)} before minimize.");

            _ = manager.MinimizeWindow(window);
            manager.MinimizedWindows
                .ShouldContain(window, $"Window should be in {nameof(manager.MinimizedWindows)} after minimize.");

            window.State
                .ShouldBe(WorkspaceWindowState.Minimized, $"Window {nameof(window.State)} should be {nameof(WorkspaceWindowState.Minimized)} after minimize.");

            manager.ShouldShowMinimizedWindows
                .ShouldBeTrue($"{nameof(manager.ShouldShowMinimizedWindows)} should be true when a window is minimized.");
        }

        [Fact]
        public void MinimizeWindow_ShouldReturnFalseForUnknownWindow()
        {
            WorkspaceWindowViewModel window = new();
            WorkspaceManager manager = new();

            Boolean result = manager.MinimizeWindow(window);
            result
                .ShouldBeFalse($"{nameof(manager.MinimizeWindow)} should return false for a window not in the manager.");

            manager.MinimizedWindows
                .ShouldNotContain(window, $"Window should not be in {nameof(manager.MinimizedWindows)} for an unknown window.");
        }

        [AvaloniaFact]
        public void MovePane_BetweenWindows_MovesTabToTargetWindow()
        {
            WorkspaceWindowViewModel sourceWindow = new();
            WorkspaceWindowViewModel targetWindow = new();

            WindowPaneViewModel pane1 = new() { Title = "pane1" };
            WindowPaneViewModel pane2 = new() { Title = "pane2" };

            WorkspaceManager manager = new();
            _ = manager.AddWindow(sourceWindow);
            _ = manager.AddWindow(targetWindow);
            _ = manager.AddPane(pane1);
            _ = manager.AddPane(pane2);

            pane1.RequestMove(targetWindow, 0);
            targetWindow.Tabs
                .ShouldContain(pane1, $"pane1 should be in the {nameof(targetWindow.Tabs)}.");

            sourceWindow.Tabs
                .ShouldNotContain(pane1, $"pane1 should no longer be in the {nameof(sourceWindow.Tabs)}.");

            sourceWindow.Tabs
                .ShouldContain(pane2, $"pane2 should remain in the {nameof(sourceWindow.Tabs)}.");
        }

        [AvaloniaFact]
        public void MovePane_FromLastTab_ClosesSourceWindow()
        {
            WorkspaceWindowViewModel sourceWindow = new();
            WorkspaceWindowViewModel targetWindow = new();

            WindowPaneViewModel pane1 = new() { Title = "pane1" };
            WindowPaneViewModel pane2 = new() { Title = "pane2" };

            WorkspaceManager manager = new();
            _ = manager.AddWindow(sourceWindow);
            _ = manager.AddWindow(targetWindow);
            _ = manager.AddPane(pane1);
            _ = manager.AddPane(pane2);

            pane1.RequestMove(targetWindow, 0);
            pane2.RequestMove(targetWindow, 1);
            targetWindow.Tabs
                .ShouldContain(pane1, $"pane1 should be in the {nameof(targetWindow.Tabs)}.");

            targetWindow.Tabs
                .ShouldContain(pane2, $"pane2 should be in the {nameof(targetWindow.Tabs)}.");

            manager.Windows
                .ShouldNotContain(sourceWindow, $"The {nameof(manager.Windows)} should not contain the source window when its last tab is moved out.");
        }

        [AvaloniaFact]
        public void MovePane_WithinWindow_ReordersTab()
        {
            WorkspaceWindowViewModel window = new();

            WindowPaneViewModel pane1 = new() { Title = "pane1" };
            WindowPaneViewModel pane2 = new() { Title = "pane2" };

            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            _ = manager.AddPane(pane1);
            _ = manager.AddPane(pane2);

            pane2.RequestMove(window, 0);
            window.Tabs[0]
                .ShouldBe(pane2, "pane2 should be first after the reorder.");

            window.Tabs[1]
                .ShouldBe(pane1, "pane1 should be second after the reorder.");
        }

        [AvaloniaFact]
        public void MoveWindow_AttachesFloatingWindowBeforeMoving()
        {
            WorkspaceManager source = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };
            WorkspaceManager target = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = source.AddPane(pane);

            source.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            window.IsFloating
                .ShouldBeTrue($"Sanity: the window should be {nameof(window.IsFloating)} before the move.");

            Boolean result = source.MoveWindow(window, target);
            Dispatcher.UIThread.RunJobs();

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.MoveWindow)} should succeed when moving a floating window.");

            window.IsFloating
                .ShouldBeFalse($"The window should be attached (not {nameof(window.IsFloating)}) after the move.");

            target.Windows
                .ShouldContain(window, $"The {nameof(target.Windows)} should contain the moved window.");
        }

        [Fact]
        public void MoveWindow_DoesNotRaiseCloseEvents()
        {
            WorkspaceManager source = new();
            WorkspaceManager target = new();
            WorkspaceWindowViewModel window = new();
            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = source.AddWindow(window);
            window.AddTab(pane);

            Boolean closingRaised = false;
            Boolean closedRaised = false;
            source.WindowClosing += (s, e) => closingRaised = true;
            source.WindowClosed += (s, e) => closedRaised = true;
            source.PaneClosing += (s, e) => closingRaised = true;
            source.PaneClosed += (s, e) => closedRaised = true;
            target.WindowClosing += (s, e) => closingRaised = true;
            target.WindowClosed += (s, e) => closedRaised = true;
            target.PaneClosing += (s, e) => closingRaised = true;
            target.PaneClosed += (s, e) => closedRaised = true;

            _ = source.MoveWindow(window, target);

            closingRaised
                .ShouldBeFalse($"A cross-workspace move should not raise any closing event; the window and its panes stay open.");

            closedRaised
                .ShouldBeFalse($"A cross-workspace move should not raise any closed event; the window and its panes stay open.");
        }

        [Fact]
        public void MoveWindow_HonorsWindowMovingCancellation()
        {
            WorkspaceManager source = new();
            WorkspaceManager target = new();
            WorkspaceWindowViewModel window = new();
            _ = source.AddWindow(window);
            source.WindowMoving += (_, eventArgs) => eventArgs.Cancel = true;

            Boolean result = source.MoveWindow(window, target);
            result
                .ShouldBeFalse($"{nameof(WorkspaceManager.MoveWindow)} should fail when {nameof(source.WindowMoving)} is cancelled.");

            source.Windows
                .ShouldContain(window, $"The window should remain in the source manager when {nameof(source.WindowMoving)} is cancelled.");

            target.Windows
                .ShouldNotContain(window, $"The window should not be added to the target manager when {nameof(source.WindowMoving)} is cancelled.");
        }

        [Fact]
        public void MoveWindow_RaisesMovingAndMovedOnSourceAndCreatedOnTarget()
        {
            WorkspaceManager source = new();
            WorkspaceManager target = new();
            WorkspaceWindowViewModel window = new();
            _ = source.AddWindow(window);

            Boolean movingRaised = false;
            Boolean movedRaised = false;
            Boolean createdRaised = false;
            source.WindowMoving += (s, e) => movingRaised = true;
            source.WindowMoved += (s, e) => movedRaised = true;
            target.WindowCreated += (s, e) => createdRaised = true;

            _ = source.MoveWindow(window, target);

            movingRaised
                .ShouldBeTrue($"{nameof(WorkspaceManager.WindowMoving)} should be raised on the source manager.");

            movedRaised
                .ShouldBeTrue($"{nameof(WorkspaceManager.WindowMoved)} should be raised on the source manager.");

            createdRaised
                .ShouldBeTrue($"{nameof(WorkspaceManager.WindowCreated)} should be raised on the target manager for the transferred window.");
        }

        [AvaloniaFact]
        public void MoveWindow_RestoresMinimizedWindowBeforeMoving()
        {
            WorkspaceManager source = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };
            WorkspaceManager target = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = source.AddPane(pane);
            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the pane should be in a {nameof(pane.Window)}.");

            window.State = WorkspaceWindowState.Minimized;

            Boolean result = source.MoveWindow(window, target);
            Dispatcher.UIThread.RunJobs();

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.MoveWindow)} should succeed when moving a minimized window.");

            window.State
                .ShouldBe(WorkspaceWindowState.Normal, $"The window should be restored to {nameof(WorkspaceWindowState.Normal)} before the move.");

            target.Windows
                .ShouldContain(window, $"The {nameof(target.Windows)} should contain the moved window.");
        }

        [Fact]
        public void MoveWindow_ReturnsFalseWhenSourceAndTargetAreTheSame()
        {
            WorkspaceManager manager = new();
            WorkspaceWindowViewModel window = new();
            _ = manager.AddWindow(window);

            Boolean result = manager.MoveWindow(window, manager);
            result
                .ShouldBeFalse($"{nameof(WorkspaceManager.MoveWindow)} should fail when the source and target are the same manager.");

            manager.Windows
                .ShouldContain(window, $"The window should remain in the manager when the move is rejected.");
        }

        [Fact]
        public void MoveWindow_ReturnsFalseWhenWindowIsAlreadyInTarget()
        {
            WorkspaceManager source = new();
            WorkspaceManager target = new();
            WorkspaceWindowViewModel window = new();
            _ = source.AddWindow(window);
            _ = target.AddWindow(window);

            Boolean result = source.MoveWindow(window, target);
            result
                .ShouldBeFalse($"{nameof(WorkspaceManager.MoveWindow)} should fail when the window is already owned by the target manager.");
        }

        [Fact]
        public void MoveWindow_ReturnsFalseWhenWindowIsNotInSource()
        {
            WorkspaceManager source = new();
            WorkspaceManager target = new();
            WorkspaceWindowViewModel window = new();
            _ = target.AddWindow(window);

            Boolean result = source.MoveWindow(window, target);
            result
                .ShouldBeFalse($"{nameof(WorkspaceManager.MoveWindow)} should fail when the window is not owned by the source manager.");
        }

        [AvaloniaFact]
        public void MoveWindow_TransfersWindowAndPanesToTarget()
        {
            WorkspaceManager source = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };
            WorkspaceManager target = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            WorkspaceWindowViewModel window = new();
            _ = source.AddWindow(window);
            window.AddTab(firstPane);
            window.AddTab(secondPane);

            Boolean result = source.MoveWindow(window, target);
            Dispatcher.UIThread.RunJobs();

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.MoveWindow)} should succeed when moving to a different manager.");

            source.Windows
                .ShouldNotContain(window, $"The {nameof(source.Windows)} should no longer contain the moved window.");

            target.Windows
                .ShouldContain(window, $"The {nameof(target.Windows)} should contain the moved window.");

            window.Tabs
                .ShouldContain(firstPane, $"The first pane should remain in the moved window's {nameof(window.Tabs)}.");

            window.Tabs
                .ShouldContain(secondPane, $"The second pane should remain in the moved window's {nameof(window.Tabs)}.");

            window.Manager
                .ShouldBe(target, $"The moved window's {nameof(window.Manager)} should reference the target manager.");
        }

        [Fact]
        public void PaneClosing_CancelPreventsClose()
        {
            WindowPaneViewModel pane = new() { Title = "Closeable" };
            WorkspaceManager manager = new();
            manager.AddPane(pane);

            Boolean closedRaised = false;
            manager.PaneClosing += (_, e) => e.Cancel = true;
            manager.PaneClosed += (_, _) => closedRaised = true;

            pane.CloseCommand.Execute(null);
            pane.Window
                .ShouldNotBeNull($"Pane should remain in a {nameof(pane.Window)} when closing is cancelled.");

            closedRaised
                .ShouldBeFalse($"{nameof(manager.PaneClosed)} should not be raised when closing is cancelled.");
        }

        [Fact]
        public void ReleaseWindow_RemovesWindowWithoutClosingPanes()
        {
            WorkspaceManager manager = new();
            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            WorkspaceWindowViewModel window = new();
            _ = manager.AddWindow(window);
            window.AddTab(pane);

            Boolean result = manager.ReleaseWindow(window);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.ReleaseWindow)} should succeed when the window is owned by the manager.");

            manager.Windows
                .ShouldNotContain(window, $"The {nameof(manager.Windows)} should no longer contain the released window.");

            window.Tabs
                .ShouldContain(pane, $"The pane should remain in the released window's {nameof(window.Tabs)}.");

            pane.Window
                .ShouldBe(window, $"The pane's {nameof(pane.Window)} should still reference the released window.");

            window.Manager
                .ShouldBeNull($"The released window's {nameof(window.Manager)} should be cleared.");
        }

        [Fact]
        public void ReleaseWindow_ReturnsFalseWhenWindowIsNotInSource()
        {
            WorkspaceManager manager = new();
            WorkspaceWindowViewModel window = new();

            Boolean result = manager.ReleaseWindow(window);
            result
                .ShouldBeFalse($"{nameof(WorkspaceManager.ReleaseWindow)} should fail when the window is not owned by the manager.");
        }

        [Fact]
        public void RemovePane_RemovesPaneFromPrimaryWorkspace()
        {
            WindowPaneViewModel pane = new() { Id = "pane1", Title = "Pane 1" };
            WorkspaceManager manager = new();
            _ = manager.AddPane(pane);

            Boolean result = manager.RemovePane(pane.Id);
            result
                .ShouldBeTrue($"{nameof(manager.RemovePane)} should succeed for pane in the manager.");

            manager.FindPane(pane.Id)
                .ShouldBeNull("Pane should no longer be found after removal.");
        }

        [Fact]
        public void RemovePane_ReturnsFalseWhenPaneNotFound()
        {
            WorkspaceManager manager = new();
            Boolean result = manager.RemovePane("nonexistent");
            result
                .ShouldBeFalse($"{nameof(manager.RemovePane)} should return false when pane id is not found.");
        }

        [Fact]
        public void RemovePane_ShouldCloseWindowOnLastPaneRemoved()
        {
            WindowPaneViewModel pane = new() { Title = "Removable Pane" };
            WorkspaceManager manager = new();
            _ = manager.AddPane(pane);
            manager.Windows.Count
                .ShouldBe(1, $"Sanity: Adding a pane should create a single window in the {nameof(manager.Windows)}.");

            Boolean result = manager.RemovePane(pane);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.RemovePane)} should succeed when pane is present.");

            pane.Window
                .ShouldBeNull($"Pane should be removed from a {nameof(pane.Window)}.");

            manager.Windows.Count
                .ShouldBe(0, $"Removing the last pane from a window should close the window in the {nameof(manager.Windows)}.");
        }

        [Fact]
        public void RemovePane_ShouldRemoveTabWhenPresentInWindow()
        {
            WindowPaneViewModel pane = new() { Title = "Removable Pane" };
            WindowPaneViewModel stayingTab = new() { Title = "Staying Pane" };
            WorkspaceManager manager = new();
            _ = manager.AddPane(pane);
            _ = manager.AddPane(stayingTab);

            Boolean result = manager.RemovePane(pane);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.RemovePane)} should succeed when pane is present.");

            pane.Window
                .ShouldBeNull($"Pane should be removed from a {nameof(pane.Window)}.");

            stayingTab.Window
                .ShouldNotBeNull($"The pane not removed should still be present in a {nameof(stayingTab.Window)}.");
        }

        [Fact]
        public void RemovePane_ShouldReturnTrueWhenTabNotPresent()
        {
            WindowPaneViewModel pane = new() { Title = "Missing Pane" };
            WorkspaceManager manager = new();

            Boolean result = manager.RemovePane(pane);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.RemovePane)} should return true even if pane is not present.");

            manager.FindPane(pane.Id)
                .ShouldBeNull($"Pane should not exist in the {nameof(WorkspaceManager)}.");
        }

        [AvaloniaFact]
        public void RestoreWindow_FloatingWindow_ReturnsParkedOsHostToSavedBounds()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, new PixelPoint(100, 50), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            _ = manager.MinimizeWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.Position
                .ShouldBe(new PixelPoint(-32000, -32000), $"Sanity: the OS host should be parked off-screen after the window is minimized.");

            _ = manager.RestoreWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.IsVisible
                .ShouldBeTrue($"Restoring the window should leave its OS host visible.");

            host.Position
                .ShouldBe(new PixelPoint(100, 50), $"Restoring the window should return its OS host to the position it had when it was parked.");

            host.Width
                .ShouldBe(300, $"Restoring the window should return its OS host to the width it had when it was parked.");

            host.Height
                .ShouldBe(200, $"Restoring the window should return its OS host to the height it had when it was parked.");

            host.WindowState
                .ShouldBe(WindowState.Normal, $"Restoring the window should leave its OS host in the {nameof(WindowState.Normal)} state.");
        }

        [Fact]
        public void RestoreWindow_ShouldRemoveWindowFromMinimizedWindows()
        {
            WorkspaceWindowViewModel window = new();
            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            _ = manager.MinimizeWindow(window);
            manager.MinimizedWindows
                .ShouldContain(window, $"Sanity: Window should be in {nameof(manager.MinimizedWindows)} before restore.");

            _ = manager.RestoreWindow(window);
            manager.MinimizedWindows
                .ShouldNotContain(window, $"Window should be removed from {nameof(manager.MinimizedWindows)} after restore.");

            window.State
                .ShouldBe(WorkspaceWindowState.Normal, $"Window {nameof(window.State)} should be {nameof(WorkspaceWindowState.Normal)} after restore.");

            manager.ShouldShowMinimizedWindows
                .ShouldBeFalse($"{nameof(manager.ShouldShowMinimizedWindows)} should be false after restoring the only minimized window.");
        }

        [AvaloniaFact]
        public void ShowWindow_FloatingWindow_ReturnsParkedOsHostToSavedBounds()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, new PixelPoint(100, 50), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the floated pane should be in a {nameof(pane.Window)}.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            _ = manager.HideWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.Position
                .ShouldBe(new PixelPoint(-32000, -32000), $"Sanity: the OS host should be parked off-screen after the window is hidden.");

            _ = manager.ShowWindow(window);
            Dispatcher.UIThread.RunJobs();

            host.IsVisible
                .ShouldBeTrue($"Showing the window should leave its OS host visible.");

            host.Position
                .ShouldBe(new PixelPoint(100, 50), $"Showing the window should return its OS host to the position it had when it was parked.");

            host.Width
                .ShouldBe(300, $"Showing the window should return its OS host to the width it had when it was parked.");

            host.Height
                .ShouldBe(200, $"Showing the window should return its OS host to the height it had when it was parked.");

            host.WindowState
                .ShouldBe(WindowState.Normal, $"Showing the window should leave its OS host in the {nameof(WindowState.Normal)} state.");
        }

        [AvaloniaFact]
        public void StackRequest_FromAttachedToFloating_MovesTabsToFloatingWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            WindowPaneViewModel thirdPane = new() { Id = "third", Title = "Third" };
            _ = manager.AddPane(firstPane);
            _ = manager.AddPane(secondPane);
            _ = manager.AddPane(thirdPane);

            WorkspaceWindowViewModel? allPanesWindow = firstPane.Window;
            allPanesWindow
                .ShouldNotBeNull("Sanity: the panes should be in a window.");

            // Split the third pane into its own window, then float it to create a floating
            // target window, leaving the other tabs in the manager.
            _ = manager.UnstackPane(allPanesWindow, thirdPane);
            manager.FloatWindow(thirdPane, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? targetWindow = thirdPane.Window;
            targetWindow
                .ShouldNotBeNull("Sanity: the floated pane should be in a floating window.");

            targetWindow.IsFloating
                .ShouldBeTrue($"Sanity: the target window should be {nameof(targetWindow.IsFloating)}.");

            Rect targetBounds = targetWindow.Bounds;
            WorkspaceWindowViewModel? sourceWindow = firstPane.Window;
            sourceWindow
                .ShouldNotBeNull("Sanity: the remaining panes should be in a window.");

            sourceWindow.Selected = secondPane;

            sourceWindow.RequestStack(targetWindow.Id);
            Dispatcher.UIThread.RunJobs();
            targetWindow.Tabs
                .ShouldContain(firstPane, $"The floating window's {nameof(targetWindow.Tabs)} should receive the source window's first tab.");

            targetWindow.Tabs
                .ShouldContain(secondPane, $"The floating window's {nameof(targetWindow.Tabs)} should receive the source window's second tab.");

            targetWindow.Tabs
                .ShouldContain(thirdPane, $"The floating window's {nameof(targetWindow.Tabs)} should retain its own tab.");

            targetWindow.Selected
                .ShouldBe(secondPane, $"The source window's selected tab should become the merged window's {nameof(targetWindow.Selected)}.");

            targetWindow.Bounds
                .ShouldBe(targetBounds, $"The target window's {nameof(targetWindow.Bounds)} should not change when stacked onto.");

            manager.Windows
                .ShouldNotContain(sourceWindow, $"The {nameof(manager.Windows)} should not contain the source window after its tabs are stacked.");
        }

        [AvaloniaFact]
        public void StackRequest_FromFloatingToAttached_MovesTabsToPrimaryWorkspace()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            WorkspaceWindowViewModel firstPaneWindow = new();
            _ = manager.AddWindow(firstPaneWindow);
            firstPaneWindow.AddTab(firstPane);
            WorkspaceWindowViewModel secondPaneWindow = new();
            _ = manager.AddWindow(secondPaneWindow);
            secondPaneWindow.AddTab(secondPane);

            // Float the second window to create a floating source window.
            manager.FloatWindow(secondPane, null, null);
            Dispatcher.UIThread.RunJobs();

            secondPaneWindow.IsFloating
                .ShouldBeTrue($"Sanity: the second window should be {nameof(secondPaneWindow.IsFloating)}.");

            secondPaneWindow.Selected = secondPane;

            WorkspaceWindowViewModel? targetWindow = firstPane.Window;
            targetWindow
                .ShouldNotBeNull("Sanity: the remaining pane should be in a manager window.");

            Rect targetBounds = targetWindow.Bounds;

            secondPaneWindow.RequestStack(targetWindow.Id);
            Dispatcher.UIThread.RunJobs();
            targetWindow.Tabs
                .ShouldContain(firstPane, $"The primary window's {nameof(targetWindow.Tabs)} should retain its own tab.");

            targetWindow.Tabs
                .ShouldContain(secondPane, $"The primary window's {nameof(targetWindow.Tabs)} should receive the floating window's tab.");

            targetWindow.Selected
                .ShouldBe(secondPane, $"The source window's selected tab should become the merged window's {nameof(targetWindow.Selected)}.");

            targetWindow.Bounds
                .ShouldBe(targetBounds, $"The target window's {nameof(targetWindow.Bounds)} should not change when stacked onto.");

            manager.Windows
                .ShouldNotContain(secondPaneWindow, $"The {nameof(manager.Windows)} should not contain the source floating window when its tabs are stacked.");
        }

        [AvaloniaFact]
        public void StackRequest_InAttachedWindow_MovesTabsToTargetWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            WindowPaneViewModel thirdPane = new() { Id = "third", Title = "Third" };
            _ = manager.AddPane(firstPane);
            _ = manager.AddPane(secondPane);
            _ = manager.AddPane(thirdPane);

            WorkspaceWindowViewModel? sourceWindow = firstPane.Window;
            sourceWindow
                .ShouldNotBeNull("Sanity: the panes should be in a window.");

            sourceWindow.Tabs.Count
                .ShouldBe(3, "Sanity: all panes should be tabs of the same window.");

            // Split the third pane into its own window to serve as the stack target.
            _ = manager.UnstackPane(sourceWindow, thirdPane);
            WorkspaceWindowViewModel? targetWindow = thirdPane.Window;
            targetWindow
                .ShouldNotBeNull("Sanity: the unstacked pane should be in a new window.");

            Rect targetBounds = targetWindow.Bounds;
            sourceWindow.Selected = secondPane;
            sourceWindow.RequestStack(targetWindow.Id);
            Dispatcher.UIThread.RunJobs();
            targetWindow.Tabs
                .ShouldContain(firstPane, $"The target window's {nameof(targetWindow.Tabs)} should receive the source window's first tab.");

            targetWindow.Tabs
                .ShouldContain(secondPane, $"The target window's {nameof(targetWindow.Tabs)} should receive the source window's second tab.");

            targetWindow.Tabs
                .ShouldContain(thirdPane, $"The target window's {nameof(targetWindow.Tabs)} should retain its own tab.");

            targetWindow.Tabs.Count
                .ShouldBe(3, $"The merged window's {nameof(targetWindow.Tabs)} should contain all three tabs.");

            targetWindow.Selected
                .ShouldBe(secondPane, $"The source window's selected tab should become the merged window's {nameof(targetWindow.Selected)}.");

            targetWindow.Bounds
                .ShouldBe(targetBounds, $"The target window's {nameof(targetWindow.Bounds)} should not change when stacked onto.");

            manager.Windows
                .ShouldNotContain(sourceWindow, $"The {nameof(manager.Windows)} should not contain the source window after its tabs are stacked.");
        }

        [AvaloniaFact]
        public void StackRequest_WithUnknownTargetWindowId_DoesNothing()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull("Sanity: the pane should be in a window.");

            window.RequestStack("does-not-exist");
            Dispatcher.UIThread.RunJobs();
            window.Tabs
                .ShouldContain(pane, $"The window's {nameof(window.Tabs)} should retain its tab when the target window does not exist.");

            manager.Windows.Count
                .ShouldBe(1, $"No windows should be created or closed in the {nameof(manager.Windows)} for an unknown target.");
        }

        [AvaloniaFact]
        public void UnstackRequest_InAttachedWindow_CreatesNewWindowInPrimaryWorkspace()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            _ = manager.AddPane(firstPane);
            _ = manager.AddPane(secondPane);

            WorkspaceWindowViewModel? sourceWindow = firstPane.Window;
            sourceWindow
                .ShouldNotBeNull("Sanity: the panes should be in a window.");

            sourceWindow.Tabs.Count
                .ShouldBe(2, "Sanity: both panes should be tabs of the same window.");

            sourceWindow.Selected = secondPane;

            sourceWindow.RequestUnstack(null, null);
            Dispatcher.UIThread.RunJobs();
            WorkspaceWindowViewModel? newWindow = secondPane.Window;
            newWindow
                .ShouldNotBeNull($"The unstacked pane should be in a {nameof(secondPane.Window)} after the request.");

            ReferenceEquals(newWindow, sourceWindow)
                .ShouldBeFalse($"The unstacked pane should be in a new {nameof(secondPane.Window)}, not the source window.");

            newWindow.Tabs
                .ShouldContain(secondPane, $"The new window's {nameof(newWindow.Tabs)} should contain the unstacked pane.");

            sourceWindow.Tabs
                .ShouldContain(firstPane, $"The source window's {nameof(sourceWindow.Tabs)} should retain the remaining tab.");

            sourceWindow.Tabs
                .ShouldNotContain(secondPane, $"The source window's {nameof(sourceWindow.Tabs)} should no longer contain the unstacked pane.");

            newWindow.Bounds
                .ShouldBe(sourceWindow.Bounds, $"The new window's {nameof(newWindow.Bounds)} should have the same geometry as the source window.");
        }

        [AvaloniaFact]
        public void UnstackRequest_InFloatingWindow_ClosesSourceWindowWhenEmptied()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel pane = new() { Id = "pane", Title = "Pane" };
            _ = manager.AddPane(pane);

            manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? floatingWindow = pane.Window;
            floatingWindow
                .ShouldNotBeNull("Sanity: the floated pane should be in a floating window.");

            floatingWindow.IsFloating
                .ShouldBeTrue($"Sanity: the window should be {nameof(floatingWindow.IsFloating)}.");

            floatingWindow.Selected = pane;

            floatingWindow.RequestUnstack(new PixelPoint(10, 10), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();
            manager.Windows
                .ShouldNotContain(floatingWindow, $"The {nameof(manager.Windows)} should not contain the source floating window when unstacking empties it.");

            WorkspaceWindowViewModel? newFloatingWindow = pane.Window;
            newFloatingWindow
                .ShouldNotBeNull($"The unstacked pane should be in a new floating {nameof(pane.Window)}.");

            newFloatingWindow.IsFloating
                .ShouldBeTrue($"The new window should be {nameof(newFloatingWindow.IsFloating)}.");
        }

        [AvaloniaFact]
        public void UnstackRequest_InFloatingWindow_CreatesNewFloatingWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstPane = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondPane = new() { Id = "second", Title = "Second" };
            WorkspaceWindowViewModel firstPaneWindow = new();
            _ = manager.AddWindow(firstPaneWindow);
            firstPaneWindow.AddTab(firstPane);
            firstPaneWindow.AddTab(secondPane);

            manager.FloatWindow(firstPane, null, null);
            Dispatcher.UIThread.RunJobs();

            firstPaneWindow.IsFloating
                .ShouldBeTrue($"Sanity: the first window should be {nameof(firstPaneWindow.IsFloating)}.");

            WorkspaceWindowViewModel? floatingWindow = firstPane.Window;
            floatingWindow
                .ShouldNotBeNull("Sanity: the floated pane should be in a floating window.");

            floatingWindow.Tabs.Count
                .ShouldBe(2, "Sanity: both panes should be tabs of the floating window.");

            floatingWindow.Selected = secondPane;

            Int32 floatingWindowCount = manager.Windows.Count(window => window.IsFloating);

            floatingWindow.RequestUnstack(new PixelPoint(10, 10), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();
            Int32 newFloatingWindowCount = manager.Windows.Count(window => window.IsFloating);
            newFloatingWindowCount
                .ShouldBe(floatingWindowCount + 1, $"Unstacking a tab in a floating window should create a new window in the {nameof(manager.FloatingWindows)}.");

            WorkspaceWindowViewModel? newFloatingWindow = secondPane.Window;
            newFloatingWindow
                .ShouldNotBeNull($"The unstacked pane should be in a floating {nameof(secondPane.Window)}.");

            ReferenceEquals(newFloatingWindow, floatingWindow)
                .ShouldBeFalse($"The unstacked pane should be in a new floating {nameof(secondPane.Window)}, not the source.");

            newFloatingWindow.IsFloating
                .ShouldBeTrue($"The new window should be {nameof(newFloatingWindow.IsFloating)}.");

            floatingWindow.Tabs
                .ShouldContain(firstPane, $"The source floating window's {nameof(floatingWindow.Tabs)} should retain the remaining tab.");

            IWindow? newOsWindow = manager.WindowManager.Windows.FirstOrDefault(window => ReferenceEquals(window.DataContext, newFloatingWindow));
            newOsWindow
                .ShouldNotBeNull("The new floating window should be hosted in a window.");
            newOsWindow.Width
                .ShouldBe(300, $"The new floating window should use the requested {nameof(newOsWindow.Width)}.");

            newOsWindow.Height
                .ShouldBe(200, $"The new floating window should use the requested {nameof(newOsWindow.Height)}.");
        }

        [Fact]
        public void WindowAttachRequested_RaisedWhenWindowRequestsAttach()
        {
            WorkspaceWindowViewModel window = new();
            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);

            WorkspaceWindowViewModel? attachedWindow = null;
            manager.WindowAttachRequested += (_, eventArgs) => attachedWindow = eventArgs.Window;

            window.RequestAttach();
            attachedWindow
                .ShouldBe(window, $"{nameof(manager.WindowAttachRequested)} should be raised with the requesting window.");
        }

        [AvaloniaFact]
        public void WindowFloatRequested_FloatsWindowAtRequestedLocationAndSize()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };
            WorkspaceWindowViewModel window = new();
            _ = manager.AddWindow(window);

            WorkspaceWindowViewModel? floatedWindow = null;
            manager.WindowFloatRequested += (_, eventArgs) => floatedWindow = eventArgs.Window;

            window.RequestFloat(new PixelPoint(120, 80), new Size(320, 240));
            Dispatcher.UIThread.RunJobs();

            floatedWindow
                .ShouldBe(window, $"{nameof(manager.WindowFloatRequested)} should be raised with the requesting window.");

            window.IsFloating
                .ShouldBeTrue($"The window should be {nameof(window.IsFloating)} after a float request.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("The floated window should be hosted in a new OS window.");

            host.Position
                .ShouldBe(new PixelPoint(120, 80), $"The floated window should be positioned at the requested {nameof(host.Position)}.");

            host.Width
                .ShouldBe(320, $"The floated window should use the requested {nameof(host.Width)}.");

            host.Height
                .ShouldBe(240, $"The floated window should use the requested {nameof(host.Height)}.");
        }

        [AvaloniaFact]
        public void WindowFloatRequested_WithoutLocationOrSize_UsesDefaults()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };
            WorkspaceWindowViewModel window = new();
            _ = manager.AddWindow(window);

            window.RequestFloat(null, null);
            Dispatcher.UIThread.RunJobs();

            window.IsFloating
                .ShouldBeTrue($"The window should be {nameof(window.IsFloating)} after a float request.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host
                .ShouldNotBeNull("The floated window should be hosted in a new OS window.");

            host.Width
                .ShouldBe(300, $"The floated window should use the default {nameof(host.Width)}.");

            host.Height
                .ShouldBe(200, $"The floated window should use the default {nameof(host.Height)}.");
        }

        /// <summary>
        /// IoC class so we can raise <see cref="WorkspaceManager"/> events directly.
        /// </summary>
        private sealed class TestWorkspaceManager : WorkspaceManager
        {
            public TestWorkspaceManager()
                : base()
            {
            }

            public void RaisePaneClosed(WindowPaneViewModel pane) => this.OnPaneClosed(new PaneClosedEventArgs(pane));

            public void RaisePaneMoved(WindowPaneViewModel pane, WorkspaceWindowViewModel? source, WorkspaceWindowViewModel? target, Int32? insertionIndex = null)
                => this.OnPaneMoved(new PaneMovedEventArgs(pane, source, target, insertionIndex));

            public void RaiseWindowCreated(WorkspaceWindowViewModel window) => this.OnWindowCreated(new WindowCreatedEventArgs(window));

            public void RaiseWindowClosed(WorkspaceWindowViewModel window) => this.OnWindowClosed(new WindowClosedEventArgs(window));

            public void RaiseWindowActivated(WorkspaceWindowViewModel window) => this.OnWindowActivated(new WindowActivatedEventArgs(window));

            public void RaiseWindowMinimized(WorkspaceWindowViewModel window) => this.OnWindowMinimized(new WindowMinimizedEventArgs(window));

            public void RaiseWindowMaximized(WorkspaceWindowViewModel window) => this.OnWindowMaximized(new WindowMaximizedEventArgs(window));

            public void RaiseWindowRestored(WorkspaceWindowViewModel window) => this.OnWindowRestored(new WindowRestoredEventArgs(window));

            public void RaiseWindowMoved(WorkspaceWindowViewModel window) => this.OnWindowMoved(new WindowMovedEventArgs(window));

            public void RaiseWindowResized(WorkspaceWindowViewModel window) => this.OnWindowResized(new WindowResizedEventArgs(window));
        }
    }
}
