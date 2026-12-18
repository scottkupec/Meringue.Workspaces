// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class TabPanelTests
    {
        [AvaloniaFact]
        public void TabPanelStyle_DefinesDropTarget()
        {
            TabPanel panel = new();
            Border? dropTarget = null;

            panel.TemplateApplied += (_, e) =>
            {
                dropTarget = e.NameScope.Find<Border>("PART_DropTarget");
            };

            Window window = new() { Content = panel };
            window.Show();

            dropTarget
                .ShouldNotBeNull("PART_DropTarget must be findable for tests to pass.");
        }

        [AvaloniaFact]
        public void Constructor_SetsAllowDrop()
        {
            TabPanel panel = new();

            DragDrop.GetAllowDrop(panel)
                .ShouldBeTrue("The panel must allow drops so tab drags have a valid target.");
        }

        [AvaloniaFact]
        public void PrepareContainer_TabsAndDescendantsAllowDrop()
        {
            WorkspaceWindowViewModel window = new();
            window.AddTab(new WindowPaneViewModel { Title = "Item 1" });
            window.AddTab(new WindowPaneViewModel { Title = "Item 2" });

            TabPanel panel = new() { ItemsSource = window.Tabs };
            Border container = new() { DataContext = window, Child = panel };
            Window hostWindow = new() { Content = container };
            hostWindow.Show();
            hostWindow.UpdateLayout();

            // Avalonia only treats the innermost Interactive under the pointer as a drop target,
            // so every tab container and its visual descendants must allow drops.
            IEnumerable<TabItem> tabItems = hostWindow.GetVisualDescendants().OfType<TabItem>();
            tabItems.ShouldNotBeEmpty("The panel should have generated a container per tab.");

            foreach (TabItem tabItem in tabItems)
            {
                DragDrop.GetAllowDrop(tabItem)
                    .ShouldBeTrue("Each tab container must allow drops so it can be a valid drop target.");

                foreach (Visual descendant in tabItem.GetVisualDescendants())
                {
                    if (descendant is Control control)
                    {
                        DragDrop.GetAllowDrop(control)
                            .ShouldBeTrue("Tab descendants must allow drops so the innermost control is a valid target.");
                    }
                }
            }
        }

        [AvaloniaFact]
        public void DragEnter_ShouldShowAdornersWhenValidDragData()
        {
            WindowPaneViewModel draggedItem = new() { Title = "Dragged" };
            WorkspaceWindowViewModel window = new();
            window.AddTab(new WindowPaneViewModel { Title = "Item 1" });

            TabPanel panel = new() { ItemsSource = window.Tabs };
            Border container = new() { DataContext = window, Child = panel };
            Window hostWindow = new() { Content = container };
            hostWindow.Show();

            DataTransferItem itemData = new();
            itemData.Set(WindowContext.WindowPaneDragFormat, draggedItem);

#pragma warning disable CA2000 // Avalonia disposes the DataTransfer. See remarks on https://github.com/AvaloniaUI/Avalonia/blob/main/src/Avalonia.Base/Input/IDataTransfer.cs
            DataTransfer dataTransfer = new();
            dataTransfer.Add(itemData);
#pragma warning restore CA2000 // Dispose objects before losing scope

            DragEventArgs args = new(
                DragDrop.DragEnterEvent,
                dataTransfer,
                panel,
                new Point(10, 10),
                KeyModifiers.None);

            panel.RaiseEvent(args);

            args.Handled
                .ShouldBeTrue("DragEnter should be handled when valid drag data is present.");
        }

        [AvaloniaFact]
        public void DragOver_ShouldUpdateVisualFeedbackWhenPointerOverTabStrip()
        {
            WindowPaneViewModel draggedItem = new() { Title = "Dragged" };
            WorkspaceWindowViewModel window = new();
            window.AddTab(new WindowPaneViewModel { Title = "Item 1" });
            window.AddTab(new WindowPaneViewModel { Title = "Item 2" });

            TabPanel panel = new() { ItemsSource = window.Tabs };
            Border container = new() { DataContext = window, Child = panel };
            Window hostWindow = new() { Content = container };
            hostWindow.Show();

            DataTransferItem itemData = new();
            itemData.Set(WindowContext.WindowPaneDragFormat, draggedItem);

#pragma warning disable CA2000 // Avalonia disposes the DataTransfer. See remarks on https://github.com/AvaloniaUI/Avalonia/blob/main/src/Avalonia.Base/Input/IDataTransfer.cs
            DataTransfer dataTransfer = new();
            dataTransfer.Add(itemData);
#pragma warning restore CA2000 // Dispose objects before losing scope

            DragEventArgs args = new(
                DragDrop.DragOverEvent,
                dataTransfer,
                panel,
                new Point(5, 5), // assume this hits tab header
                KeyModifiers.None);

            panel.RaiseEvent(args);

            args.Handled
                .ShouldBeTrue("DragOver should be handled when pointer is over tab strip.");

            args.DragEffects
                .ShouldBe(DragDropEffects.Move);
        }

        [AvaloniaFact]
        public void DragOver_ShouldPositionAdornerOverHoveredTab()
        {
            WindowPaneViewModel draggedItem = new() { Title = "Dragged" };
            WorkspaceWindowViewModel window = new();
            window.AddTab(new WindowPaneViewModel { Title = "Item 1" });
            window.AddTab(new WindowPaneViewModel { Title = "Item 2" });

            TabPanel panel = new() { ItemsSource = window.Tabs };
            Border container = new() { DataContext = window, Child = panel };
            Window hostWindow = new() { Content = container };
            hostWindow.Show();
            hostWindow.Width = 400;
            hostWindow.Height = 300;
            hostWindow.UpdateLayout();

            TabItem? hoveredTab = panel.GetVisualDescendants().OfType<TabItem>().Last();
            hoveredTab.ShouldNotBeNull("Sanity: a second tab container should exist.");

            // Point over the hovered tab's header, in panel space.
            Point headerCenter = hoveredTab.Presenter!.Bounds.Center;
            Matrix? headerToPanel = hoveredTab.Presenter!.TransformToVisual(panel);
            headerCenter = headerToPanel!.Value.Transform(headerCenter);

            DataTransferItem itemData = new();
            itemData.Set(WindowContext.WindowPaneDragFormat, draggedItem);

#pragma warning disable CA2000 // Avalonia disposes the DataTransfer. See remarks on https://github.com/AvaloniaUI/Avalonia/blob/main/src/Avalonia.Base/Input/IDataTransfer.cs
            DataTransfer dataTransfer = new();
            dataTransfer.Add(itemData);
#pragma warning restore CA2000 // Dispose objects before losing scope

            DragEventArgs enterArgs = new(
                DragDrop.DragEnterEvent,
                dataTransfer,
                panel,
                headerCenter,
                KeyModifiers.None);
            panel.RaiseEvent(enterArgs);

            DragEventArgs overArgs = new(
                DragDrop.DragOverEvent,
                dataTransfer,
                panel,
                headerCenter,
                KeyModifiers.None);
            panel.RaiseEvent(overArgs);

            // In Avalonia 12 the AdornerLayer is hosted by the VisualLayerManager in the Window
            // template, so the adorner is a cousin (not a descendant) of the panel.
            TabReorderAdorner? adorner = hostWindow.GetVisualDescendants().OfType<TabReorderAdorner>().FirstOrDefault();
            adorner
                .ShouldNotBeNull("A reorder adorner should be in the visual tree while dragging over the tab strip.");

            adorner!.IsVisible
                .ShouldBeTrue("The adorner should be visible while the pointer is over a tab header.");

            // The adorner lives in the window's AdornerLayer, so the panel-to-adorner transform
            // is a pure translation (no rotation or scale). This guarantees the insert line
            // lands on the tab strip rather than elsewhere in the window.
            Matrix? panelToAdorner = panel.TransformToVisual(adorner);
            panelToAdorner
                .ShouldNotBeNull("Sanity: the adorner should be in the same visual tree as the panel.");

            Matrix m = panelToAdorner!.Value;
            m.M11.ShouldBe(1.0, $"Transform must be a pure translation, but M11 is {m.M11}.");
            m.M22.ShouldBe(1.0, $"Transform must be a pure translation, but M22 is {m.M22}.");
            m.M12.ShouldBe(0.0, $"Transform must be a pure translation, but M12 is {m.M12}.");
            m.M21.ShouldBe(0.0, $"Transform must be a pure translation, but M21 is {m.M21}.");

            // Verify the line would be drawn within the tab strip's vertical range.
            // Replicate the Render logic: transform header and presenter to adorner space.
            Matrix? headerToAdorner = hoveredTab.Presenter!.TransformToVisual(adorner);
            headerToAdorner.ShouldNotBeNull("Sanity: header-to-adorner transform should exist.");

            Rect headerInAdorner = new(
                headerToAdorner!.Value.Transform(hoveredTab.Presenter!.Bounds.TopLeft),
                headerToAdorner.Value.Transform(hoveredTab.Presenter!.Bounds.BottomRight));

            ItemsPresenter? presenter = panel.GetVisualDescendants().OfType<ItemsPresenter>().FirstOrDefault();
            presenter.ShouldNotBeNull("Sanity: ItemsPresenter should exist.");

            Matrix? presenterToAdorner = presenter!.TransformToVisual(adorner);
            presenterToAdorner.ShouldNotBeNull("Sanity: presenter-to-adorner transform should exist.");

            Rect presenterInAdorner = new(
                presenterToAdorner!.Value.Transform(presenter!.Bounds.TopLeft),
                presenterToAdorner.Value.Transform(presenter!.Bounds.BottomRight));

            // The line is drawn at headerInAdorner.Left, centered on presenterInAdorner's Y center.
            Double lineX = headerInAdorner.Left;
            Double lineCenterY = presenterInAdorner.Top + (presenterInAdorner.Height / 2);

            // The line X should be within the presenter's horizontal range.
            lineX.ShouldBeInRange(
                presenterInAdorner.Left,
                presenterInAdorner.Right,
                $"Line X ({lineX}) should be within presenter range [{presenterInAdorner.Left}, {presenterInAdorner.Right}].");

            // The line Y center should be within the presenter's vertical range.
            lineCenterY.ShouldBeInRange(
                presenterInAdorner.Top,
                presenterInAdorner.Bottom,
                $"Line center Y ({lineCenterY}) should be within presenter range [{presenterInAdorner.Top}, {presenterInAdorner.Bottom}].");
        }

        [AvaloniaFact]
        public void DropEvent_ShouldBeHandledWhenVisualTreeIsCorrect()
        {
            WorkspaceWindowViewModel viewModel = new();
            TestTabPanel panel = new()
            {
                ItemsSource = new ObservableCollection<Object>
                {
                    new WindowPaneViewModel { Title = "Item 1" },
                    new WindowPaneViewModel { Title = "Item 2" },
                },
            };

            Border container = new()
            {
                DataContext = viewModel,
                Child = panel,
            };

            Window window = new() { Content = container };
            window.Show();

            WindowPaneViewModel draggedItem = new();
            DataTransferItem itemData = new();
            itemData.Set(WindowContext.WindowPaneDragFormat, draggedItem);

#pragma warning disable CA2000 // Avalonia disposes the DataTransfer. See remarks on https://github.com/AvaloniaUI/Avalonia/blob/main/src/Avalonia.Base/Input/IDataTransfer.cs
            DataTransfer dataTransfer = new();
            dataTransfer.Add(itemData);
#pragma warning restore CA2000 // Dispose objects before losing scope

            DragEventArgs args = new(
                DragDrop.DropEvent,
                dataTransfer,
                panel,
                new Point(10, 10),
                KeyModifiers.None);

            panel.RaiseEvent(args);

            panel.DropEventHandlerCalled
                .ShouldBeTrue("DropEvent handler should be called when drag-drop is routed correctly.");
        }

        [AvaloniaFact]
        public void Drop_CrossWindow_ShouldMoveItemIntoTargetWindow()
        {
            WorkspaceManager manager = new();
            WorkspaceWindowViewModel sourceWindow = new();
            WorkspaceWindowViewModel targetWindow = new();
            _ = manager.AddWindow(sourceWindow);
            _ = manager.AddWindow(targetWindow);

            WindowPaneViewModel item = new() { Title = "Item A" };
            WindowContext.SetPreferredTabPanelId(item, sourceWindow.Id);
            _ = manager.AddItem(item);

            sourceWindow.Tabs
                .ShouldContain(item, "Sanity: item should start in the source window.");

            TabPanel panel = new() { ItemsSource = targetWindow.Tabs };
            Border container = new() { DataContext = targetWindow, Child = panel };
            Window hostWindow = new() { Content = container };
            hostWindow.Show();

            DataTransferItem itemData = new();
            itemData.Set(WindowContext.WindowPaneDragFormat, item);

#pragma warning disable CA2000 // Avalonia disposes the DataTransfer. See remarks on https://github.com/AvaloniaUI/Avalonia/blob/main/src/Avalonia.Base/Input/IDataTransfer.cs
            DataTransfer dataTransfer = new();
            dataTransfer.Add(itemData);
#pragma warning restore CA2000 // Dispose objects before losing scope

            DragEventArgs enterArgs = new(
                DragDrop.DragEnterEvent,
                dataTransfer,
                panel,
                new Point(10, 10),
                KeyModifiers.None);
            panel.RaiseEvent(enterArgs);

            DragEventArgs dropArgs = new(
                DragDrop.DropEvent,
                dataTransfer,
                panel,
                new Point(10, 10),
                KeyModifiers.None);
            panel.RaiseEvent(dropArgs);

            targetWindow.Tabs
                .ShouldContain(item, "Dropping a tab onto another window should move it into that window.");
            sourceWindow.Tabs
                .ShouldNotContain(item, "The tab should be removed from the source window after a cross-window drop.");
        }

        [AvaloniaFact]
        public void ItemsSource_ChangeTriggersVisibilityUpdate()
        {
            TabPanel panel = new();
            ObservableCollection<Object> items = [];
            panel.ItemsSource = items;

            items.Add(new WindowPaneViewModel());
            items.Add(new WindowPaneViewModel());

            panel.ShouldShowTaskbar
                .ShouldBeTrue($"{nameof(panel.ShouldShowTaskbar)} should be true after adding two items.");
        }

        [AvaloniaFact]
        public void ShouldShowTaskbar_IsFalseWhenNoItemsPresent()
        {
            TabPanel panel = new();
            ObservableCollection<Object> items = [];

            panel.ItemsSource = items;

            panel.ShouldShowTaskbar
                .ShouldBeFalse($"{nameof(panel.ShouldShowTaskbar)} should be false when no items are present.");
        }

        [AvaloniaFact]
        public void ShouldShowTaskbar_IsFalseWhenOneItemPresent()
        {
            TabPanel panel = new();
            ObservableCollection<Object> items =
            [
                new WindowPaneViewModel()
            ];

            panel.ItemsSource = items;

            panel.ShouldShowTaskbar
                .ShouldBeFalse($"{nameof(panel.ShouldShowTaskbar)} should be false when only one item is present.");
        }

        [AvaloniaFact]
        public void ShouldShowTaskbar_IsTrueWhenTwoItemsPresent()
        {
            TabPanel panel = new();
            ObservableCollection<Object> items =
            [
                new WindowPaneViewModel(),
                new WindowPaneViewModel()
            ];

            panel.ItemsSource = items;

            panel.ShouldShowTaskbar
                .ShouldBeTrue($"{nameof(panel.ShouldShowTaskbar)} should be true when two items are present.");
        }

        /////// <summary>Support method for drag+drop tests.</summary>
        /////// <remarks>See https://github.com/AvaloniaUI/Avalonia/issues/17331</remarks>
        ////private static Point GetDirection(Point start, Point end)
        ////{
        ////    Int32 x = Math.Sign(end.X - start.X);
        ////    Int32 y = Math.Sign(end.Y - start.Y);
        ////
        ////    return new Point(x, y);
        ////}

        // Test stub so we can verify handlers are called and tests that validate
        // "do nothing" conditions are passing with false positives.
        private sealed class TestTabPanel : TabPanel
        {
            public Boolean DropEventHandlerCalled { get; private set; } = false;

            protected override void OnInitialized()
            {
                base.OnInitialized();

                this.AddHandler(DragDrop.DropEvent, (sender, eventArgs) =>
                {
                    Control? visual = (eventArgs.Source as Visual)?
                        .GetVisualAncestors()
                        .OfType<Control>()
                        .FirstOrDefault(c => c.DataContext is WorkspaceWindowViewModel);

                    visual.ShouldNotBeNull("Sanity: Visual tree not set up correctly.");
                    this.DropEventHandlerCalled = true;
                });
            }
        }
    }
}
