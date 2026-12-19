// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.Services;
using Meringue.Workspaces.UnitTests;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.Managers.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class WorkspaceManagerTests
    {
        [Fact]
        public void ActivePane_SetClearsPreviousItemActiveFlag()
        {
            WindowPaneViewModel item1 = new() { Title = "Item1" };
            WindowPaneViewModel item2 = new() { Title = "Item2" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item1);
            _ = manager.AddItem(item2);
            manager.ActivePane = item1;

            manager.ActivePane = item2;

            item1.Active.ShouldBeFalse("Previous active item should have Active flag cleared.");
            item2.Active.ShouldBeTrue("New active item should have Active flag set.");
        }

        [Fact]
        public void ActivePane_SetToNullClearsActiveFlag()
        {
            WindowPaneViewModel item = new() { Title = "Item" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);
            manager.ActivePane = item;

            manager.ActivePane = null;

            item.Active.ShouldBeFalse("Active flag should be cleared when ActivePane is set to null.");
            manager.ActivePane.ShouldBeNull("ActivePane should be null.");
        }

        [Fact]
        public void ActivePane_SetUpdatesItemActiveFlag()
        {
            WindowPaneViewModel item1 = new() { Title = "Item1" };
            WindowPaneViewModel item2 = new() { Title = "Item2" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item1);
            _ = manager.AddItem(item2);

            manager.ActivePane = item1;

            item1.Active.ShouldBeTrue("Active item should have Active flag set.");
            item2.Active.ShouldBeFalse("Inactive item should not have Active flag set.");
        }

        [Fact]
        public void AddItem_ShouldInsertItemUsingPreferredPanelId()
        {
            WindowPaneViewModel item = new() { Title = "Preferred Tab" };
            WorkspaceWindowViewModel preferredWindow = new() { Id = "anywindow" };
            WorkspaceManager manager = new();
            _ = manager.AddWindow(preferredWindow);
            WindowContext.SetPreferredTabPanelId(item, preferredWindow.Id);

            Boolean result = manager.AddItem(item);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddItem)} should succeed when preferred window ID is set.");

            manager.FindWindowContainingPane(item)
                .ShouldBe(preferredWindow, $"Item should be inserted into preferred {nameof(WorkspaceWindowViewModel)}.");

            WindowContext.GetPreferredTabPanelId(item)
                .ShouldBeNull("PreferredTabPanelId should be cleared after insertion.");
        }

        [Fact]
        public void AddItem_ShouldInsertItembWhenNoPreferredPanelId()
        {
            WindowPaneViewModel item = new() { Title = "Tab Without Preference" };
            WorkspaceManager manager = new();

            Boolean result = manager.AddItem(item);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddItem)} should succeed when no preferred window ID is set.");

            manager.FindWindowContainingPane(item)
                .ShouldNotBeNull($"Item should be inserted into a {nameof(WorkspaceWindowViewModel)}.");

            WindowContext.GetPreferredTabPanelId(item)
                .ShouldBeNull("PreferredTabPanelId should be cleared after insertion.");
        }

        [Fact]
        public void AddItem_ShouldInsertItembWhenPreferredPanelIsNotPresent()
        {
            WindowPaneViewModel item = new() { Title = "Tab With Missing Preference" };
            WorkspaceManager manager = new();
            WindowContext.SetPreferredTabPanelId(item, "not-present-window");

            Boolean result = manager.AddItem(item);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddItem)} should succeed when the preferred window is not present.");

            manager.FindWindowContainingPane(item)
                .ShouldNotBeNull($"Item should be inserted into a {nameof(WorkspaceWindowViewModel)}.");

            WindowContext.GetPreferredTabPanelId(item)
                .ShouldBeNull("PreferredTabPanelId should be cleared after insertion.");
        }

        [Fact]
        public void AddItem_ShouldCreateWindowWhenNoWindowsExist()
        {
            WindowPaneViewModel item = new() { Title = "Fallback Tab Item" };
            WorkspaceManager manager = new();

            manager.Windows.Count
                .ShouldBe(0, $"Sanity: Initial workspace should not contain any {nameof(WorkspaceWindowViewModel)}.");

            Boolean result = manager.AddItem(item);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.AddItem)} should succeed even when no windows exist.");

            WorkspaceWindowViewModel? insertedWindow = manager.FindWindowContainingPane(item);

            insertedWindow
                .ShouldNotBeNull($"Workspace should contain a new {nameof(WorkspaceWindowViewModel)}.");

            insertedWindow.Tabs
                .ShouldContain(item, $"New {nameof(WorkspaceWindowViewModel)} should contain the inserted tab.");
        }

        [Fact]
        public void CloseItem_RemovesItemFromHiddenItems()
        {
            WindowPaneViewModel item = new()
            {
                Id = "close1",
                Title = "Closable",
                Context = new Object(),
            };

            WindowContext.AddItemState(item, ItemState.Hidden);

            WorkspaceManager manager = new();
            manager.AddItem(item);

            manager.HiddenPanes
                .ShouldContain(item, $"Item should be in {nameof(manager.HiddenPanes)} before CloseCommand is executed.");

            item.CloseCommand.Execute(null);

            manager.HiddenPanes
                .ShouldNotContain(item, $"Item should be removed from {nameof(manager.HiddenPanes)} after CloseCommand is executed.");
        }

        [Fact]
        public void CloseItem_RemovesItemFromItems()
        {
            WindowPaneViewModel item = new()
            {
                Id = "close1",
                Title = "Closable",
                Context = new Object(),
            };

            WorkspaceManager manager = new();
            manager.AddItem(item);

            manager.Items
                .ShouldContain(item, $"Item should be in {nameof(manager.Items)} before CloseCommand is executed.");

            item.CloseCommand.Execute(null);

            manager.Items
                .ShouldNotContain(item, $"Item should be removed from {nameof(manager.Items)} after CloseCommand is executed.");
        }

        [Fact]
        public void HideItem_MovesItemFromWindowToHiddenItems()
        {
            WindowPaneViewModel item = new() { Title = "Test Item" };
            WorkspaceManager manager = new();
            manager.AddItem(item);

            manager.HiddenPanes
                .ShouldNotContain(item, $"Item should not be in {nameof(WorkspaceManager.HiddenPanes)} initially.");

            manager.FindWindowContainingPane(item)
                .ShouldNotBeNull($"Item should be in a window initially.");

            item.HideCommand.Execute(null);

            manager.HiddenPanes
                .ShouldContain(item, $"Item should be in {nameof(WorkspaceManager.HiddenPanes)} after hide command.");

            manager.FindWindowContainingPane(item)
                .ShouldBeNull($"Item should no longer be in a window after hiding.");
        }

        [Fact]
        public void ItemClosing_CancelPreventsClose()
        {
            WindowPaneViewModel item = new() { Title = "Closeable" };
            WorkspaceManager manager = new();
            manager.AddItem(item);

            Boolean closedRaised = false;
            manager.PaneClosing += (_, e) => e.Cancel = true;
            manager.PaneClosed += (_, _) => closedRaised = true;

            item.CloseCommand.Execute(null);

            manager.Items.ShouldContain(item, "Item should remain in the manager when closing is cancelled.");
            closedRaised.ShouldBeFalse("ItemClosed should not be raised when closing is cancelled.");
        }

        [Fact]
        public void ItemHiding_CancelPreventsHide()
        {
            WindowPaneViewModel item = new() { Title = "Hideable" };
            WorkspaceManager manager = new();
            manager.AddItem(item);

            Boolean hiddenRaised = false;
            manager.PaneHiding += (_, e) => e.Cancel = true;
            manager.PaneHidden += (_, _) => hiddenRaised = true;

            item.HideCommand.Execute(null);

            manager.Items.ShouldContain(item, "Item should remain in the manager when hiding is cancelled.");
            manager.HiddenPanes.ShouldNotContain(item, "Item should not be moved to hidden items when hiding is cancelled.");
            hiddenRaised.ShouldBeFalse("ItemHidden should not be raised when hiding is cancelled.");
        }

        [Fact]
        public void MakeActiveRequested_CancelPreventsActivation()
        {
            WindowPaneViewModel item = new() { Title = "Item" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);

            manager.PaneActivating += (_, e) => e.Cancel = true;

            item.MakeActiveCommand.Execute(null);

            manager.ActivePane.ShouldBeNull("ActivePane should remain null when activation is cancelled.");
            item.Active.ShouldBeFalse("Item Active flag should remain false when activation is cancelled.");
        }

        [Fact]
        public void MakeActiveRequested_IgnoresItemNotInWorkspace()
        {
            WindowPaneViewModel itemInWorkspace = new() { Title = "In" };
            WindowPaneViewModel itemOutside = new() { Title = "Out" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(itemInWorkspace);

            Boolean activatingRaised = false;
            manager.PaneActivating += (_, _) => activatingRaised = true;

            // Simulate request for item not in workspace
            itemOutside.MakeActiveCommand.Execute(null);

            activatingRaised.ShouldBeFalse("ItemActivating should not be raised for item not in workspace.");
            manager.ActivePane.ShouldBeNull("ActivePane should remain null.");
        }

        [Fact]
        public void MakeActiveRequested_RaisesItemActivatingAndItemActivated()
        {
            WindowPaneViewModel item = new() { Title = "Item" };
            WorkspaceWindowViewModel window = new();

            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            _ = manager.AddItem(item);

            PaneActivatingEventArgs? activatingArgs = null;
            PaneActivatedEventArgs? activatedArgs = null;
            manager.PaneActivating += (_, e) => activatingArgs = e;
            manager.PaneActivated += (_, e) => activatedArgs = e;

            item.MakeActiveCommand.Execute(null);

            activatingArgs.ShouldNotBeNull("ItemActivating should be raised.");
            activatingArgs.Pane.ShouldBe(item, "ItemActivating args should reference the activated item.");
            activatingArgs.Cancel.ShouldBeFalse("ItemActivating should not be cancelled by default.");

            activatedArgs.ShouldNotBeNull("ItemActivated should be raised.");
            activatedArgs.Pane.ShouldBe(item, "ItemActivated args should reference the activated item.");

            manager.ActivePane.ShouldBe(item, "Manager ActivePane should be set after activation request.");
            item.Active.ShouldBeTrue("Item Active flag should be true after activation.");
        }

        [Fact]
        public void MakeActiveRequested_AlreadyActivePane_RaisesNoEvents()
        {
            WindowPaneViewModel item = new() { Title = "Item" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);

            Int32 activatingCount = 0;
            Int32 activatedCount = 0;
            manager.PaneActivating += (_, _) => activatingCount++;
            manager.PaneActivated += (_, _) => activatedCount++;

            // Simulate the pane requesting activation twice (pointer press followed by the
            // focus change that follows it).
            item.MakeActiveCommand.Execute(null);
            item.MakeActiveCommand.Execute(null);

            activatingCount.ShouldBe(1, "ItemActivating should only be raised for the initial activation.");
            activatedCount.ShouldBe(1, "ItemActivated should only be raised for the initial activation.");
            manager.ActivePane.ShouldBe(item, "Manager ActivePane should remain the activated item.");
        }

        [AvaloniaFact]
        public void MoveItem_BetweenWindows_MovesTabToTargetWindow()
        {
            WorkspaceWindowViewModel sourceWindow = new();
            WorkspaceWindowViewModel targetWindow = new();

            WindowPaneViewModel item1 = new() { Title = "item1" };
            WindowPaneViewModel item2 = new() { Title = "item2" };

            WorkspaceManager manager = new();
            _ = manager.AddWindow(sourceWindow);
            _ = manager.AddWindow(targetWindow);
            _ = manager.AddItem(item1);
            _ = manager.AddItem(item2);

            item1.RequestMove(sourceWindow, targetWindow, 0);

            targetWindow.Tabs
                .ShouldContain(item1, "item1 should be in the target window.");
            sourceWindow.Tabs
                .ShouldNotContain(item1, "item1 should no longer be in the source window.");
            sourceWindow.Tabs
                .ShouldContain(item2, "item2 should remain in the source window.");
        }

        [AvaloniaFact]
        public void MoveItem_WithinWindow_ReordersTab()
        {
            WorkspaceWindowViewModel window = new();

            WindowPaneViewModel item1 = new() { Title = "item1" };
            WindowPaneViewModel item2 = new() { Title = "item2" };

            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            _ = manager.AddItem(item1);
            _ = manager.AddItem(item2);

            item2.RequestMove(window, window, 0);

            window.Tabs[0]
                .ShouldBe(item2, "item2 should be first after the reorder.");
            window.Tabs[1]
                .ShouldBe(item1, "item1 should be second after the reorder.");
        }

        [AvaloniaFact]
        public void MoveItem_FromLastTab_ClosesSourceWindow()
        {
            WorkspaceWindowViewModel sourceWindow = new();
            WorkspaceWindowViewModel targetWindow = new();

            WindowPaneViewModel item1 = new() { Title = "item1" };
            WindowPaneViewModel item2 = new() { Title = "item2" };

            WorkspaceManager manager = new();
            _ = manager.AddWindow(sourceWindow);
            _ = manager.AddWindow(targetWindow);
            _ = manager.AddItem(item1);
            _ = manager.AddItem(item2);

            item1.RequestMove(sourceWindow, targetWindow, 0);
            item2.RequestMove(sourceWindow, targetWindow, 1);

            targetWindow.Tabs
                .ShouldContain(item1, "item1 should be in the target window.");
            targetWindow.Tabs
                .ShouldContain(item2, "item2 should be in the target window.");
            manager.Windows
                .ShouldNotContain(sourceWindow, "The source window should close when its last tab is moved out.");
        }

        [Fact]
        public void RemoveItem_ShouldCloseWindowOnLastItemRemoved()
        {
            WindowPaneViewModel item = new() { Title = "Removable Item" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);

            manager.Windows.Count
                .ShouldBe(1, "Sanity: Adding an item should create a single window.");

            Boolean result = manager.RemovePane(item);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.RemovePane)} should succeed when item is present.");

            manager.FindWindowContainingPane(item)
                .ShouldBeNull($"Item should be removed from a window.");

            manager.Windows.Count
                .ShouldBe(0, "Removing the last item from a window should close the window.");
        }

        [Fact]
        public void RemoveItem_ShouldRemoveTabWhenPresentInWindow()
        {
            WindowPaneViewModel item = new() { Title = "Removable Item" };
            WindowPaneViewModel stayingTab = new() { Title = "Staying Item" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);
            _ = manager.AddItem(stayingTab);

            Boolean result = manager.RemovePane(item);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.RemovePane)} should succeed when item is present.");

            manager.FindWindowContainingPane(item)
                .ShouldBeNull($"Item should be removed from a window.");

            manager.FindWindowContainingPane(stayingTab)
                .ShouldNotBeNull("The item not removed should still be present in a window.");
        }

        [Fact]
        public void RemoveItem_ShouldReturnTrueWhenTabNotPresent()
        {
            WindowPaneViewModel item = new() { Title = "Missing Item" };
            WorkspaceManager manager = new();

            Boolean result = manager.RemovePane(item);

            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.RemovePane)} should return true even if item is not present.");

            manager.FindPane(item.Id)
                .ShouldBeNull($"Item should not exist in the {nameof(WorkspaceManager)}.");
        }

        [Fact]
        public void RemoveItem_RemovesActivePaneAndClearsActivePane()
        {
            WindowPaneViewModel activeItem = new() { Title = "Active" };
            WindowPaneViewModel otherItem = new() { Title = "Other" };
            WorkspaceWindowViewModel window = new();

            WorkspaceManager manager = new();
            _ = manager.AddWindow(window);
            _ = manager.AddItem(activeItem);
            _ = manager.AddItem(otherItem);
            manager.ActivePane = activeItem;

            Boolean result = manager.RemovePane(activeItem);

            result.ShouldBeTrue("RemoveItem should succeed for active item.");
            manager.ActivePane.ShouldBeNull("ActivePane should be cleared when active item is removed.");
            manager.FindPane(otherItem.Id).ShouldNotBeNull("Other item should remain.");
        }

        [Fact]
        public void RemoveItem_RemovesItemFromHiddenCollection()
        {
            WindowPaneViewModel item = new() { Title = "Hidden" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);
            item.HideCommand.Execute(null);

            manager.HiddenPanes.ShouldContain(item, "Item should be hidden.");

            Boolean result = manager.RemovePane(item);

            result.ShouldBeTrue("RemoveItem should succeed for hidden item.");
            manager.HiddenPanes.ShouldNotContain(item, "Item should be removed from hidden collection.");
            manager.FindPane(item.Id).ShouldBeNull("Item should not be found after removal.");
        }

        [Fact]
        public void ShowItem_MovesItemBackToWorkspace()
        {
            WindowPaneViewModel item = new()
            {
                Id = "show2",
                Title = "Showable Secondary",
                Context = new Object(),
            };

            WorkspaceManager manager = new();
            WindowContext.AddItemState(item, ItemState.Hidden);
            manager.AddItem(item);

            manager.HiddenPanes
                .ShouldContain(item, "Sanity: Item should be in HiddenItems before ShowCommand is executed.");

            manager.Items
                .ShouldNotContain(item, "Sanity: Item should not be in the manager before ShowCommand is executed.");

            item.ShowCommand.Execute(null);

            manager.HiddenPanes
                .ShouldNotContain(item, "Item should be removed from HiddenItems after ShowCommand is executed.");

            manager.Items
                .ShouldContain(item, "Item should be added back to the manager after ShowCommand is executed.");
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
                .ShouldBe(WindowState.Minimized, "Window state should be Minimized after minimize.");

            manager.ShouldShowMinimizedWindows
                .ShouldBeTrue($"{nameof(manager.ShouldShowMinimizedWindows)} should be true when a window is minimized.");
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
                .ShouldBe(WindowState.Normal, "Window state should be Normal after restore.");

            manager.ShouldShowMinimizedWindows
                .ShouldBeFalse($"{nameof(manager.ShouldShowMinimizedWindows)} should be false after restoring the only minimized window.");
        }

        [Fact]
        public void MinimizeWindow_ShouldReturnFalseForUnknownWindow()
        {
            WorkspaceWindowViewModel window = new();
            WorkspaceManager manager = new();

            Boolean result = manager.MinimizeWindow(window);

            result.ShouldBeFalse("MinimizeWindow should return false for a window not in the manager.");
            manager.MinimizedWindows
                .ShouldNotContain(window, $"Window should not be in {nameof(manager.MinimizedWindows)} for an unknown window.");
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
                .ShouldBe(window, "WindowAttachRequested should be raised with the requesting window.");
        }

        [Fact]
        public void FindItem_LocatesItemInPrimaryWorkspace()
        {
            WindowPaneViewModel item = new()
            {
                Id = "findme",
                Title = "Find Me",
                Context = new Object(),
            };

            WorkspaceManager manager = new();
            _ = manager.AddItem(item);

            WindowPaneViewModel? found = manager.FindPane("findme");

            found.ShouldBe(item, "FindItem should return the item from the manager.");
        }

        [Fact]
        public void FindItem_LocatesHiddenItem()
        {
            WindowPaneViewModel item = new()
            {
                Id = "hidden-item",
                Title = "Hidden",
            };

            WorkspaceManager manager = new();
            _ = manager.AddItem(item);

            item.HideCommand.Execute(null);

            WindowPaneViewModel? found = manager.FindPane("hidden-item");

            found.ShouldBe(item, "FindItem should locate a hidden item via HiddenItems enumeration.");
        }

        [Fact]
        public void FindItem_ReturnsNullWhenNotFound()
        {
            WorkspaceManager manager = new();
            WindowPaneViewModel? found = manager.FindPane("does-not-exist");
            found.ShouldBeNull("FindItem should return null when the item id is not found in the primary or hidden collections.");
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

            manager.HiddenItemsChanged += Handler;
            manager.HiddenItemsChanged -= Handler;
            manager.ItemsChanged += Handler;
            manager.ItemsChanged -= Handler;
        }

        [Fact]
        public void LayoutChangedRaised_WhenItemClosed()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            manager.LayoutChanged += (_, _) => raised = true;
            WindowPaneViewModel item = new() { Id = "item1" };

            manager.RaiseItemClosed(item);

            raised.ShouldBeTrue("LayoutChanged should be raised when item is closed.");
        }

        [Fact]
        public void LayoutChangedRaised_WhenItemHidden()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            manager.LayoutChanged += (_, _) => raised = true;
            WindowPaneViewModel item = new() { Id = "item1" };

            manager.RaiseItemHidden(item);

            raised.ShouldBeTrue("LayoutChanged should be raised when item is hidden.");
        }

        [Fact]
        public void LayoutChangedRaised_WhenItemMoved()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            manager.LayoutChanged += (_, _) => raised = true;
            WindowPaneViewModel item = new() { Id = "item1" };
            WorkspaceWindowViewModel source = new();
            WorkspaceWindowViewModel target = new();

            manager.RaiseItemMoved(item, source, target, 0);

            raised.ShouldBeTrue("LayoutChanged should be raised when item is moved.");
        }

        [Fact]
        public void LayoutChangedRaised_WhenItemShown()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            manager.LayoutChanged += (_, _) => raised = true;
            WindowPaneViewModel item = new() { Id = "item1" };

            manager.RaiseItemShown(item);

            raised.ShouldBeTrue("LayoutChanged should be raised when item is shown.");
        }

        [Fact]
        public void EventAccessors_MultipleSubscribersReceiveEvents()
        {
            TestWorkspaceManager manager = new();
            WindowPaneViewModel item = new() { Id = "item1" };
            Int32 callCount = 0;
            manager.PaneClosed += (_, _) => callCount++;
            manager.PaneClosed += (_, _) => callCount++;

            manager.RaiseItemClosed(item);

            callCount.ShouldBe(2, "Multiple subscribers should each receive the event.");
        }

        [Fact]
        public void EventForwarded_WhenItemClosed()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WindowPaneViewModel item = new() { Id = "item1" };
            manager.PaneClosed += (_, _) => raised = true;

            manager.RaiseItemClosed(item);

            raised.ShouldBeTrue("ItemClosed should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenItemHidden()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WindowPaneViewModel item = new() { Id = "item1" };
            manager.PaneHidden += (_, _) => raised = true;

            manager.RaiseItemHidden(item);

            raised.ShouldBeTrue("ItemHidden should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenItemMoved()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WindowPaneViewModel item = new() { Id = "item1" };
            WorkspaceWindowViewModel source = new();
            WorkspaceWindowViewModel target = new();
            manager.PaneMoved += (_, _) => raised = true;

            manager.RaiseItemMoved(item, source, target, 0);

            raised.ShouldBeTrue("ItemMoved should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenItemShown()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WindowPaneViewModel item = new() { Id = "item1" };
            manager.PaneShown += (_, _) => raised = true;

            manager.RaiseItemShown(item);

            raised.ShouldBeTrue("ItemShown should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowCreated()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowCreated += (_, _) => raised = true;

            manager.RaiseWindowCreated(window);

            raised.ShouldBeTrue("WindowCreated should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowClosed()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowClosed += (_, _) => raised = true;

            manager.RaiseWindowClosed(window);

            raised.ShouldBeTrue("WindowClosed should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowActivated()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowActivated += (_, _) => raised = true;

            manager.RaiseWindowActivated(window);

            raised.ShouldBeTrue("WindowActivated should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowMinimized()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowMinimized += (_, _) => raised = true;

            manager.RaiseWindowMinimized(window);

            raised.ShouldBeTrue("WindowMinimized should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowMaximized()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowMaximized += (_, _) => raised = true;

            manager.RaiseWindowMaximized(window);

            raised.ShouldBeTrue("WindowMaximized should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowRestored()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowRestored += (_, _) => raised = true;

            manager.RaiseWindowRestored(window);

            raised.ShouldBeTrue("WindowRestored should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowMoved()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowMoved += (_, _) => raised = true;

            manager.RaiseWindowMoved(window);

            raised.ShouldBeTrue("WindowMoved should be raised on the control manager.");
        }

        [Fact]
        public void EventForwarded_WhenWindowResized()
        {
            TestWorkspaceManager manager = new();
            Boolean raised = false;
            WorkspaceWindowViewModel window = new();
            manager.WindowResized += (_, _) => raised = true;

            manager.RaiseWindowResized(window);

            raised.ShouldBeTrue("WindowResized should be raised on the control manager.");
        }

        [Fact]
        public void HiddenItems_PropertyChanged_RaisedWhenChanged()
        {
            WorkspaceManager manager = new();
            WindowPaneViewModel item = new() { Id = "item1", Title = "Item 1" };
            _ = manager.AddItem(item);
            String? changedProperty = null;
            manager.PropertyChanged += (_, e) => changedProperty = e.PropertyName;

            item.HideCommand.Execute(null);

            changedProperty.ShouldBe(nameof(WorkspaceManager.HiddenPanes), "PropertyChanged should be raised for HiddenItems.");
        }

        [Fact]
        public void HiddenItemsChanged_ForwardedFromPrimaryWorkspace()
        {
            WorkspaceManager manager = new();
            WindowPaneViewModel item = new() { Id = "item1", Title = "Item 1" };
            _ = manager.AddItem(item);
            Boolean raised = false;
            manager.HiddenItemsChanged += (_, _) => raised = true;

            item.HideCommand.Execute(null);

            raised.ShouldBeTrue("HiddenItemsChanged should be raised when hidden items change.");
        }

        [Fact]
        public void Items_PropertyChanged_RaisedWhenChanged()
        {
            WorkspaceManager manager = new();
            WindowPaneViewModel item = new() { Id = "item1", Title = "Item 1" };
            manager.AddItem(item);
            String? changedProperty = null;
            manager.PropertyChanged += (_, e) => changedProperty = e.PropertyName;

            item.CloseCommand.Execute(null);

            changedProperty.ShouldBe(nameof(WorkspaceManager.Items), "PropertyChanged should be raised for Items.");
        }

        [Fact]
        public void ItemsChanged_ForwardedFromPrimaryWorkspace()
        {
            WorkspaceManager manager = new();
            WindowPaneViewModel item = new() { Id = "item1", Title = "Item 1" };
            manager.AddItem(item);
            Boolean raised = false;
            manager.ItemsChanged += (_, _) => raised = true;

            item.CloseCommand.Execute(null);

            raised.ShouldBeTrue("ItemsChanged should be raised when items change.");
        }

        [AvaloniaFact]
        public void DockWindow_RemovesWindowFromFloatingState()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };
            _ = manager.AddItem(item);

            manager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = manager.FindWindowContainingPane(item);
            window.ShouldNotBeNull("Sanity: the floated item should be in a window.");
            window.IsFloating.ShouldBeTrue("Sanity: the window should be floating.");

            manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();

            window.IsFloating.ShouldBeFalse("The window should no longer be floating after docking.");
            manager.Items.ShouldContain(item, "The item should remain in the manager after docking.");
        }

        [AvaloniaFact]
        public void CloseFloatingWindow_ClosesWindowAndPanes()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };
            _ = manager.AddItem(item);

            manager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = manager.FindWindowContainingPane(item);
            window.ShouldNotBeNull("Sanity: the floated item should be in a window.");
            window.IsFloating.ShouldBeTrue("Sanity: the window should be floating.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host.ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            host.Close();
            Dispatcher.UIThread.RunJobs();

            manager.Windows.ShouldNotContain(window, "Closing the floating OS window should close the workspace window.");
            manager.Items.ShouldNotContain(item, "Closing the floating OS window should close the pane.");
            manager.HiddenPanes.ShouldNotContain(item, "Closing the floating OS window should not hide the pane.");
        }

        [AvaloniaFact]
        public void CloseFloatingWindow_WithDisableCloseTab_CancelsClose()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel item = new() { Id = "item", Title = "Item", DisableClose = true };
            _ = manager.AddItem(item);

            manager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = manager.FindWindowContainingPane(item);
            window.ShouldNotBeNull("Sanity: the floated item should be in a window.");
            window.IsFloating.ShouldBeTrue("Sanity: the window should be floating.");

            IWindow? host = manager.WindowManager.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            host.ShouldNotBeNull("Sanity: the floating window should have an OS host.");

            host.Close();
            Dispatcher.UIThread.RunJobs();

            window.IsFloating.ShouldBeTrue("Closing should be cancelled when a tab has DisableClose set.");
            manager.Items.ShouldContain(item, "The pane should remain open when a tab has DisableClose set.");
        }

        [AvaloniaFact]
        public void FloatItem_StillWorksAfterFloatAndDockCycle()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };
            _ = manager.AddItem(item);

            manager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = manager.FindWindowContainingPane(item);
            window.ShouldNotBeNull("Sanity: the item should be in a window.");
            window.IsFloating.ShouldBeTrue("Sanity: the window should be floating after the first float.");

            manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();

            window.IsFloating.ShouldBeFalse("The window should be docked after re-attach.");

            manager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            window.IsFloating.ShouldBeTrue("The window should be floating again after the second float.");
        }

        [AvaloniaFact]
        public void FloatItem_FloatsEntireWindowNotJustRequestedTab()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstItem = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondItem = new() { Id = "second", Title = "Second" };
            _ = manager.AddItem(firstItem);
            _ = manager.AddItem(secondItem);

            WorkspaceWindowViewModel? sourceWindow = manager.FindWindowContainingPane(firstItem);
            sourceWindow.ShouldNotBeNull("Sanity: the items should be in a window.");
            sourceWindow.Tabs.ShouldContain(secondItem, "Sanity: both items should be tabs of the same window.");

            manager.FloatItem(firstItem, null, null);
            Dispatcher.UIThread.RunJobs();

            sourceWindow.IsFloating.ShouldBeTrue($"{nameof(WorkspaceManagerTestExtensions.FloatItem)} should float the whole window, not just the requested tab.");
            sourceWindow.Tabs.ShouldContain(firstItem, "The floated window should retain the requested tab.");
            sourceWindow.Tabs.ShouldContain(secondItem, "The floated window should retain the other tab.");
            manager.Items.ShouldContain(firstItem, "The floated window's tabs should remain in the manager.");
            manager.Items.ShouldContain(secondItem, "The floated window's tabs should remain in the manager.");
            sourceWindow.Selected
                .ShouldBe(firstItem, "The requested item should be the selected tab of the floated window.");
        }

        [AvaloniaFact]
        public void DockWindow_PlacesItemsInNewWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            // Create an existing window with one item.
            WindowPaneViewModel existingItem = new() { Id = "existing", Title = "Existing" };
            WorkspaceWindowViewModel existingItemWindow = new();
            _ = manager.AddWindow(existingItemWindow);
            existingItemWindow.AddTab(existingItem);

            // Create a second item in its own window and float it.
            WindowPaneViewModel floatedItem = new() { Id = "floated", Title = "Floated" };
            WorkspaceWindowViewModel floatedItemWindow = new();
            _ = manager.AddWindow(floatedItemWindow);
            floatedItemWindow.AddTab(floatedItem);

            manager.FloatItem(floatedItem, null, null);
            Dispatcher.UIThread.RunJobs();

            floatedItemWindow.IsFloating.ShouldBeTrue("Sanity: the floated window should be floating.");

            // Dock the floating window.
            manager.AttachWindow(floatedItemWindow);
            Dispatcher.UIThread.RunJobs();

            // The floated item should be in a new window, not merged into the existing tab stack.
            WorkspaceWindowViewModel? existingWindow = manager.FindWindowContainingPane(existingItem);
            WorkspaceWindowViewModel? floatedWindow = manager.FindWindowContainingPane(floatedItem);

            existingWindow.ShouldNotBeNull("Sanity: the existing item should be in a window.");
            floatedWindow.ShouldNotBeNull("The floated item should be in a window after docking.");
            Boolean isDifferentWindow = !ReferenceEquals(existingWindow, floatedWindow);
            isDifferentWindow.ShouldBeTrue("The floated item should be in a new window, not merged into the existing tab stack.");
        }

        [AvaloniaFact]
        public void DockWindow_PreservesFloatingWindowPixelSize()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
                WorkspaceSizeProvider = () => new Size(1200, 800),
            };

            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };
            _ = manager.AddItem(item);

            manager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? window = manager.FindWindowContainingPane(item);
            window.ShouldNotBeNull("Sanity: the floated item should be in a window.");
            window.IsFloating.ShouldBeTrue("Sanity: the window should be floating.");

            IWindow? floatingWindow = manager.WindowManager.Windows
                .FirstOrDefault(w => ReferenceEquals(w.DataContext, window));
            floatingWindow.ShouldNotBeNull("Sanity: a floating OS window should exist for the floating window.");

            // Simulate the user resizing the floating window.
            floatingWindow.Width = 600;
            floatingWindow.Height = 400;

            manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();

            window.Width.ShouldBe(0.5, "The docked window width should be the floating window's pixel width relative to the canvas width.");
            window.Height.ShouldBe(0.5, "The docked window height should be the floating window's pixel height relative to the canvas height.");
        }

        [AvaloniaFact]
        public void DockWindow_BringsDockedWindowToFront()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstItem = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondItem = new() { Id = "second", Title = "Second" };
            WorkspaceWindowViewModel firstItemWindow = new();
            _ = manager.AddWindow(firstItemWindow);
            firstItemWindow.AddTab(firstItem);
            WorkspaceWindowViewModel secondItemWindow = new();
            _ = manager.AddWindow(secondItemWindow);
            secondItemWindow.AddTab(secondItem);

            // Activate the first window so it has the highest z-index.
            _ = manager.ActivateWindow(firstItemWindow);

            // Float the second window and re-dock it.
            manager.FloatItem(secondItem, null, null);
            Dispatcher.UIThread.RunJobs();

            secondItemWindow.IsFloating.ShouldBeTrue("Sanity: the second window should be floating.");

            manager.AttachWindow(secondItemWindow);
            Dispatcher.UIThread.RunJobs();

            Int32 maxOtherZIndex = manager.Windows
                .Where(window => !ReferenceEquals(window, secondItemWindow))
                .Select(window => window.ZIndex)
                .DefaultIfEmpty(-1)
                .Max();
            secondItemWindow.ZIndex.ShouldBeGreaterThan(maxOtherZIndex, "The docked window should be in front of all other windows.");
        }

        [AvaloniaFact]
        public void UnstackRequest_InAttachedWindow_CreatesNewWindowInPrimaryWorkspace()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstItem = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondItem = new() { Id = "second", Title = "Second" };
            _ = manager.AddItem(firstItem);
            _ = manager.AddItem(secondItem);

            WorkspaceWindowViewModel? sourceWindow = manager.FindWindowContainingPane(firstItem);
            sourceWindow.ShouldNotBeNull("Sanity: the items should be in a window.");
            sourceWindow.Tabs.Count.ShouldBe(2, "Sanity: both items should be tabs of the same window.");
            sourceWindow.Selected = secondItem;

            sourceWindow.RequestUnstack(null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? newWindow = manager.FindWindowContainingPane(secondItem);
            newWindow.ShouldNotBeNull("The unstacked item should be in a window after the request.");
            ReferenceEquals(newWindow, sourceWindow).ShouldBeFalse("The unstacked item should be in a new window, not the source window.");
            newWindow.Tabs.ShouldContain(secondItem, "The new window should contain the unstacked item.");
            sourceWindow.Tabs.ShouldContain(firstItem, "The source window should retain the remaining tab.");
            sourceWindow.Tabs.ShouldNotContain(secondItem, "The source window should no longer contain the unstacked item.");
            newWindow.Bounds.ShouldBe(sourceWindow.Bounds, "The new window should have the same geometry as the source window.");
        }

        [AvaloniaFact]
        public void UnstackRequest_InFloatingWindow_CreatesNewFloatingWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstItem = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondItem = new() { Id = "second", Title = "Second" };
            WorkspaceWindowViewModel firstItemWindow = new();
            _ = manager.AddWindow(firstItemWindow);
            firstItemWindow.AddTab(firstItem);
            firstItemWindow.AddTab(secondItem);

            manager.FloatItem(firstItem, null, null);
            Dispatcher.UIThread.RunJobs();

            firstItemWindow.IsFloating.ShouldBeTrue("Sanity: the first window should be floating.");

            WorkspaceWindowViewModel? floatingWindow = manager.FindWindowContainingPane(firstItem);
            floatingWindow.ShouldNotBeNull("Sanity: the floated item should be in a floating window.");
            floatingWindow.Tabs.Count.ShouldBe(2, "Sanity: both items should be tabs of the floating window.");
            floatingWindow.Selected = secondItem;

            Int32 floatingWindowCount = manager.Windows.Count(window => window.IsFloating);

            floatingWindow.RequestUnstack(new PixelPoint(10, 10), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            Int32 newFloatingWindowCount = manager.Windows.Count(window => window.IsFloating);
            newFloatingWindowCount.ShouldBe(floatingWindowCount + 1, "Unstacking a tab in a floating window should create a new floating window.");
            WorkspaceWindowViewModel? newFloatingWindow = manager.FindWindowContainingPane(secondItem);
            newFloatingWindow.ShouldNotBeNull("The unstacked item should be in a floating window.");
            ReferenceEquals(newFloatingWindow, floatingWindow).ShouldBeFalse("The unstacked item should be in a new floating window, not the source.");
            newFloatingWindow.IsFloating.ShouldBeTrue("The new window should be floating.");
            floatingWindow.Tabs.ShouldContain(firstItem, "The source floating window should retain the remaining tab.");
            IWindow? newOsWindow = manager.WindowManager.Windows
                .FirstOrDefault(window => ReferenceEquals(window.DataContext, newFloatingWindow));
            newOsWindow.ShouldNotBeNull("The new floating window should be hosted in a window.");
            newOsWindow.Width.ShouldBe(300, "The new floating window should use the requested width.");
            newOsWindow.Height.ShouldBe(200, "The new floating window should use the requested height.");
        }

        [AvaloniaFact]
        public void UnstackRequest_InFloatingWindow_ClosesSourceWindowWhenEmptied()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };
            _ = manager.AddItem(item);

            manager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? floatingWindow = manager.FindWindowContainingPane(item);
            floatingWindow.ShouldNotBeNull("Sanity: the floated item should be in a floating window.");
            floatingWindow.IsFloating.ShouldBeTrue("Sanity: the window should be floating.");
            floatingWindow.Selected = item;

            floatingWindow.RequestUnstack(new PixelPoint(10, 10), new Size(300, 200));
            Dispatcher.UIThread.RunJobs();

            manager.Windows.ShouldNotContain(floatingWindow, "The source floating window should be closed when unstacking empties it.");
            WorkspaceWindowViewModel? newFloatingWindow = manager.FindWindowContainingPane(item);
            newFloatingWindow.ShouldNotBeNull("The unstacked item should be in a new floating window.");
            newFloatingWindow.IsFloating.ShouldBeTrue("The new window should be floating.");
        }

        [AvaloniaFact]
        public void StackRequest_InAttachedWindow_MovesTabsToTargetWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstItem = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondItem = new() { Id = "second", Title = "Second" };
            WindowPaneViewModel thirdItem = new() { Id = "third", Title = "Third" };
            _ = manager.AddItem(firstItem);
            _ = manager.AddItem(secondItem);
            _ = manager.AddItem(thirdItem);

            WorkspaceWindowViewModel? sourceWindow = manager.FindWindowContainingPane(firstItem);
            sourceWindow.ShouldNotBeNull("Sanity: the items should be in a window.");
            sourceWindow.Tabs.Count.ShouldBe(3, "Sanity: all items should be tabs of the same window.");

            // Split the third item into its own window to serve as the stack target.
            _ = manager.UnstackPane(sourceWindow, thirdItem);
            WorkspaceWindowViewModel? targetWindow = manager.FindWindowContainingPane(thirdItem);
            targetWindow.ShouldNotBeNull("Sanity: the unstacked item should be in a new window.");
            Rect targetBounds = targetWindow.Bounds;

            sourceWindow.Selected = secondItem;
            sourceWindow.RequestStack(targetWindow.Id);
            Dispatcher.UIThread.RunJobs();

            targetWindow.Tabs.ShouldContain(firstItem, "The target window should receive the source window's first tab.");
            targetWindow.Tabs.ShouldContain(secondItem, "The target window should receive the source window's second tab.");
            targetWindow.Tabs.ShouldContain(thirdItem, "The target window should retain its own tab.");
            targetWindow.Tabs.Count.ShouldBe(3, "The merged window should contain all three tabs.");
            targetWindow.Selected.ShouldBe(secondItem, "The source window's selected tab should become the merged window's selected tab.");
            targetWindow.Bounds.ShouldBe(targetBounds, "The target window's geometry should not change when stacked onto.");
            manager.Windows.ShouldNotContain(sourceWindow, "The source window should be closed after its tabs are stacked.");
        }

        [AvaloniaFact]
        public void StackRequest_FromAttachedToFloating_MovesTabsToFloatingWindow()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstItem = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondItem = new() { Id = "second", Title = "Second" };
            WindowPaneViewModel thirdItem = new() { Id = "third", Title = "Third" };
            _ = manager.AddItem(firstItem);
            _ = manager.AddItem(secondItem);
            _ = manager.AddItem(thirdItem);

            WorkspaceWindowViewModel? allItemsWindow = manager.FindWindowContainingPane(firstItem);
            allItemsWindow.ShouldNotBeNull("Sanity: the items should be in a window.");

            // Split the third item into its own window, then float it to create a floating
            // target window, leaving the other tabs in the manager.
            _ = manager.UnstackPane(allItemsWindow, thirdItem);
            manager.FloatItem(thirdItem, null, null);
            Dispatcher.UIThread.RunJobs();

            WorkspaceWindowViewModel? targetWindow = manager.FindWindowContainingPane(thirdItem);
            targetWindow.ShouldNotBeNull("Sanity: the floated item should be in a floating window.");
            targetWindow.IsFloating.ShouldBeTrue("Sanity: the target window should be floating.");
            Rect targetBounds = targetWindow.Bounds;

            WorkspaceWindowViewModel? sourceWindow = manager.FindWindowContainingPane(firstItem);
            sourceWindow.ShouldNotBeNull("Sanity: the remaining items should be in a window.");
            sourceWindow.Selected = secondItem;

            sourceWindow.RequestStack(targetWindow.Id);
            Dispatcher.UIThread.RunJobs();

            targetWindow.Tabs.ShouldContain(firstItem, "The floating window should receive the source window's first tab.");
            targetWindow.Tabs.ShouldContain(secondItem, "The floating window should receive the source window's second tab.");
            targetWindow.Tabs.ShouldContain(thirdItem, "The floating window should retain its own tab.");
            targetWindow.Selected.ShouldBe(secondItem, "The source window's selected tab should become the merged window's selected tab.");
            targetWindow.Bounds.ShouldBe(targetBounds, "The target window's geometry should not change when stacked onto.");
            manager.Windows.ShouldNotContain(sourceWindow, "The source window should be closed after its tabs are stacked.");
        }

        [AvaloniaFact]
        public void StackRequest_FromFloatingToAttached_MovesTabsToPrimaryWorkspace()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel firstItem = new() { Id = "first", Title = "First" };
            WindowPaneViewModel secondItem = new() { Id = "second", Title = "Second" };
            WorkspaceWindowViewModel firstItemWindow = new();
            _ = manager.AddWindow(firstItemWindow);
            firstItemWindow.AddTab(firstItem);
            WorkspaceWindowViewModel secondItemWindow = new();
            _ = manager.AddWindow(secondItemWindow);
            secondItemWindow.AddTab(secondItem);

            // Float the second window to create a floating source window.
            manager.FloatItem(secondItem, null, null);
            Dispatcher.UIThread.RunJobs();

            secondItemWindow.IsFloating.ShouldBeTrue("Sanity: the second window should be floating.");
            secondItemWindow.Selected = secondItem;

            WorkspaceWindowViewModel? targetWindow = manager.FindWindowContainingPane(firstItem);
            targetWindow.ShouldNotBeNull("Sanity: the remaining item should be in a manager window.");
            Rect targetBounds = targetWindow.Bounds;

            secondItemWindow.RequestStack(targetWindow.Id);
            Dispatcher.UIThread.RunJobs();

            targetWindow.Tabs.ShouldContain(firstItem, "The primary window should retain its own tab.");
            targetWindow.Tabs.ShouldContain(secondItem, "The primary window should receive the floating window's tab.");
            targetWindow.Selected.ShouldBe(secondItem, "The source window's selected tab should become the merged window's selected tab.");
            targetWindow.Bounds.ShouldBe(targetBounds, "The target window's geometry should not change when stacked onto.");
            manager.Windows.ShouldNotContain(secondItemWindow, "The source floating window should be closed when its tabs are stacked.");
        }

        [AvaloniaFact]
        public void StackRequest_WithUnknownTargetWindowId_DoesNothing()
        {
            WorkspaceManager manager = new()
            {
                WindowManager = new WindowManager(new TestWindowFactory()),
            };

            WindowPaneViewModel item = new() { Id = "item", Title = "Item" };
            _ = manager.AddItem(item);

            WorkspaceWindowViewModel? window = manager.FindWindowContainingPane(item);
            window.ShouldNotBeNull("Sanity: the item should be in a window.");

            window.RequestStack("does-not-exist");
            Dispatcher.UIThread.RunJobs();

            window.Tabs.ShouldContain(item, "The window should retain its tab when the target window does not exist.");
            manager.Windows.Count.ShouldBe(1, "No windows should be created or closed for an unknown target.");
        }

        [Fact]
        public void RemoveItem_RemovesItemFromPrimaryWorkspace()
        {
            WindowPaneViewModel item = new() { Id = "item1", Title = "Item 1" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);

            Boolean result = manager.RemovePane(item.Id);

            result.ShouldBeTrue("RemoveItem should succeed for item in the manager.");
            manager.FindPane(item.Id).ShouldBeNull("Item should no longer be found after removal.");
        }

        [Fact]
        public void RemoveItem_ReturnsFalseWhenItemNotFound()
        {
            WorkspaceManager manager = new();
            Boolean result = manager.RemovePane("nonexistent");
            result.ShouldBeFalse("RemoveItem should return false when item id is not found.");
        }

        [Fact]
        public void ActivePane_ClearedWhenRemovedItemIsActive()
        {
            WindowPaneViewModel item = new() { Id = "active", Title = "Active" };
            WindowPaneViewModel other = new() { Id = "other", Title = "Other" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);
            _ = manager.AddItem(other);

            manager.ActivePane = item;
            manager.ActivePane.ShouldBe(item, "Manager active item should mirror workspace active item.");

            Boolean removed = manager.RemovePane(item.Id);

            removed.ShouldBeTrue("RemoveItem should succeed.");
            manager.ActivePane.ShouldBeNull("Manager active item should be cleared when active item is removed.");
        }

        [Fact]
        public void ActivePane_PropagatesWhenWorkspaceActivePaneChanges()
        {
            WindowPaneViewModel item1 = new() { Id = "1" };
            WindowPaneViewModel item2 = new() { Id = "2" };
            WorkspaceManager manager = new();

            manager.ActivePane = item1;
            manager.ActivePane.ShouldBe(item1, "Manager active item should mirror workspace active item.");

            manager.ActivePane = item2;
            manager.ActivePane.ShouldBe(item2, "Manager active item should update when workspace active item changes.");
        }

        [Fact]
        public void ActivePane_ClearedWhenPrimaryWorkspaceActivePaneSetToNull()
        {
            WindowPaneViewModel item = new() { Id = "item" };
            WorkspaceManager manager = new();
            _ = manager.AddItem(item);

            manager.ActivePane = item;

            manager.ActivePane = null;

            manager.ActivePane.ShouldBeNull("Active item should be cleared when set to null.");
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

            public void RaiseItemClosed(WindowPaneViewModel item) => this.OnPaneClosed(new PaneClosedEventArgs(item));

            public void RaiseItemHidden(WindowPaneViewModel item) => this.OnPaneHidden(new PaneHiddenEventArgs(item));

            public void RaiseItemMoved(WindowPaneViewModel item, WorkspaceWindowViewModel? source, WorkspaceWindowViewModel? target, Int32? insertionIndex = null)
                => this.OnPaneMoved(new PaneMovedEventArgs(item, source, target, insertionIndex));

            public void RaiseItemShown(WindowPaneViewModel item) => this.OnPaneShown(new PaneShownEventArgs(item));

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
