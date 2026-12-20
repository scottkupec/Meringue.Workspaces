// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class WorkspaceWindowTests
    {
        [AvaloniaFact]
        public void ApplyTemplate_FindsExpectedParts()
        {
            WorkspaceWindow workspaceWindow = new() { DataContext = new WorkspaceWindowViewModel(), Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();

            workspaceWindow.GetVisualDescendants().OfType<Border>().Any(b => b.Name == "PART_TitleBar")
                .ShouldBeTrue("The title bar part should be present");

            workspaceWindow.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "PART_MaximizeButton")
                .ShouldBeTrue("The maximize button part should be present");

            workspaceWindow.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "PART_CloseButton")
                .ShouldBeTrue("The close button part should be present");

            workspaceWindow.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "PART_MinimizeButton")
                .ShouldBeTrue("The minimize button part should be present");
        }

        [AvaloniaFact]
        public void ApplyTemplate_TitleBarAllowsDrop()
        {
            WorkspaceWindow workspaceWindow = new() { DataContext = new WorkspaceWindowViewModel(), Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();

            Control titleBar = GetPart<Control>(workspaceWindow, "PART_TitleBar");

            DragDrop.GetAllowDrop(titleBar)
                .ShouldBeTrue($"The title bar's {nameof(DragDrop.GetAllowDrop)} should be true so tabs can be dropped on it.");
        }

        [AvaloniaFact]
        public void ApplyTemplate_TitleBarDescendantsAllowDrop()
        {
            WorkspaceWindow workspaceWindow = new() { DataContext = new WorkspaceWindowViewModel(), Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();
            window.UpdateLayout();

            Control titleBar = GetPart<Control>(workspaceWindow, "PART_TitleBar");

            // Avalonia only treats the innermost Interactive under the pointer as a drop target,
            // so every visual descendant of the title bar must allow drops.
            foreach (Visual descendant in titleBar.GetVisualDescendants())
            {
                if (descendant is Control control)
                {
                    DragDrop.GetAllowDrop(control)
                        .ShouldBeTrue($"Title bar descendants' {nameof(DragDrop.GetAllowDrop)} should be true so the innermost control is a valid target.");
                }
            }
        }

        [AvaloniaFact]
        public void CloseButton_Click_RequestsClose()
        {
            WorkspaceWindowViewModel viewModel = new();
            Boolean closeRequested = false;
            viewModel.CloseRequested += (_, _) => closeRequested = true;

            WorkspaceWindow workspaceWindow = new() { DataContext = viewModel, Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();

            Button closeButton = GetPart<Button>(workspaceWindow, "PART_CloseButton");
            closeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            closeRequested
                .ShouldBeTrue($"Clicking the close button should raise {nameof(viewModel.CloseRequested)}");
        }

        [AvaloniaFact]
        public void MinimizeButton_Click_RequestsMinimize()
        {
            WorkspaceWindowViewModel viewModel = new();
            Boolean minimizeRequested = false;
            viewModel.MinimizeRequested += (_, _) => minimizeRequested = true;

            WorkspaceWindow workspaceWindow = new() { DataContext = viewModel, Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();

            Button minimizeButton = GetPart<Button>(workspaceWindow, "PART_MinimizeButton");
            minimizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            minimizeRequested
                .ShouldBeTrue($"Clicking the minimize button should raise {nameof(viewModel.MinimizeRequested)}");
        }

        [AvaloniaFact]
        public void MaximizeButton_Click_WhenMaximized_RequestsRestore()
        {
            WorkspaceWindowViewModel viewModel = new() { State = WindowState.Maximized };
            Boolean maximizeRequested = false;
            Boolean restoreRequested = false;
            viewModel.MaximizeRequested += (_, _) => maximizeRequested = true;
            viewModel.RestoreRequested += (_, _) => restoreRequested = true;

            WorkspaceWindow workspaceWindow = new() { DataContext = viewModel, Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();

            Button maximizeButton = GetPart<Button>(workspaceWindow, "PART_MaximizeButton");
            maximizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            maximizeRequested
                .ShouldBeFalse($"Clicking the maximize button in the maximized state should not raise {nameof(viewModel.MaximizeRequested)}");

            restoreRequested
                .ShouldBeTrue($"Clicking the maximize button in the maximized state should raise {nameof(viewModel.RestoreRequested)}");
        }

        [AvaloniaFact]
        public void MaximizeButton_Click_RequestsMaximize()
        {
            WorkspaceWindowViewModel viewModel = new();
            Boolean maximizeRequested = false;
            Boolean restoreRequested = false;
            viewModel.MaximizeRequested += (_, _) => maximizeRequested = true;
            viewModel.RestoreRequested += (_, _) => restoreRequested = true;

            WorkspaceWindow workspaceWindow = new() { DataContext = viewModel, Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();

            Button maximizeButton = GetPart<Button>(workspaceWindow, "PART_MaximizeButton");
            maximizeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            maximizeRequested
                .ShouldBeTrue($"Clicking the maximize button in the normal state should raise {nameof(viewModel.MaximizeRequested)}");

            restoreRequested
                .ShouldBeFalse($"Clicking the maximize button in the normal state should not raise {nameof(viewModel.RestoreRequested)}");
        }

        [AvaloniaFact]
        public void PointerPressed_OnContent_ActivatesWindow()
        {
            WorkspaceWindowViewModel viewModel = new();
            Boolean activateRequested = false;
            viewModel.ActivateRequested += (_, _) => activateRequested = true;

            WorkspaceWindow workspaceWindow = new() { DataContext = viewModel, Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();

            Point center = workspaceWindow.GetTransformedBounds()!.Value.Bounds.Center;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);

            activateRequested
                .ShouldBeTrue($"Pressing the window content should raise {nameof(viewModel.ActivateRequested)}");
        }

        [AvaloniaFact]
        public void SouthEastGripDrag_ResizesWindow()
        {
            (Window window, WorkspaceWindow workspaceWindow, Size canvasSize) = CreateCanvasWindow(0.25, 0.25, 0.5, 0.5);
            WorkspaceWindowViewModel viewModel = (WorkspaceWindowViewModel)workspaceWindow.DataContext!;

            // The SE grip is an 8x8 border at the bottom-right corner of the window content.
            Double windowRight = (viewModel.X + viewModel.Width) * canvasSize.Width;
            Double windowBottom = (viewModel.Y + viewModel.Height) * canvasSize.Height;
            Point start = new(windowRight - 5, windowBottom - 5);
            Vector delta = new(80, 60);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start + delta);
            window.MouseUp(start + delta, MouseButton.Left);

            Double expectedWidth = 0.5 + (delta.X / canvasSize.Width);
            Double expectedHeight = 0.5 + (delta.Y / canvasSize.Height);

            viewModel.Height
                .ShouldBe(expectedHeight, 0.001, $"Dragging the SE grip should increase {nameof(viewModel.Height)}");

            viewModel.Width
                .ShouldBe(expectedWidth, 0.001, $"Dragging the SE grip should increase {nameof(viewModel.Width)}");
        }

        [AvaloniaFact]
        public void TitleBarClick_WithoutDrag_DoesNotRequestStack()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel source = new() { X = 0.1, Y = 0.1, Width = 0.4, Height = 0.4, ZIndex = 1 };
            WorkspaceWindowViewModel target = new() { X = 0.12, Y = 0.11, Width = 0.4, Height = 0.4, ZIndex = 0 };
            windows.Add(source);
            windows.Add(target);
            window.UpdateLayout();

            Boolean stackRequested = false;
            source.StackRequested += (_, _) => stackRequested = true;

            // Click the source title bar (in front) where it overlaps the target title bar.
            // The source title bar spans x 80-400, y 60-88; the target title bar spans
            // x 96-416, y 66-94, so (200, 76) is inside both.
            Point titleBarPoint = new(200, 76);
            window.MouseDown(titleBarPoint, MouseButton.Left);
            window.MouseUp(titleBarPoint, MouseButton.Left);

            stackRequested
                .ShouldBeFalse($"A title bar click without a drag should not raise {nameof(source.StackRequested)}.");
        }

        [AvaloniaFact]
        public void TitleBarDrag_DroppedOnOtherTitleBar_RequestsStack()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel source = new() { X = 0.1, Y = 0.1, Width = 0.4, Height = 0.4, ZIndex = 0 };
            WorkspaceWindowViewModel target = new() { X = 0.5, Y = 0.5, Width = 0.4, Height = 0.4, ZIndex = 1 };
            windows.Add(source);
            windows.Add(target);
            window.UpdateLayout();

            String? requestedTargetId = null;
            source.StackRequested += (_, args) => requestedTargetId = args.TargetWindowId;

            // Drag the source title bar so the pointer ends over the target title bar.
            // The target title bar spans x 400-720, y 300-328 in window coordinates.
            Point start = new((0.1 * 800) + 160, (0.1 * 600) + 14);
            Point end = new(500, 314);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end);
            window.MouseUp(end, MouseButton.Left);

            requestedTargetId
                .ShouldBe(target.Id, "Dropping a dragged title bar over another window's title bar should request a stack onto that window.");
        }

        [AvaloniaFact]
        public void TitleBarDrag_MovesWindow()
        {
            (Window window, WorkspaceWindow workspaceWindow, Size canvasSize) = CreateCanvasWindow(0.25, 0.25, 0.5, 0.5);
            WorkspaceWindowViewModel viewModel = (WorkspaceWindowViewModel)workspaceWindow.DataContext!;

            // The title bar sits at the top of the window; its center is at the window's
            // horizontal midpoint, 14px down (half the 28px title bar height).
            Double windowLeft = viewModel.X * canvasSize.Width;
            Double windowTop = viewModel.Y * canvasSize.Height;
            Double windowWidth = viewModel.Width * canvasSize.Width;
            Point start = new(windowLeft + (windowWidth / 2), windowTop + 14);
            Vector delta = new(80, 60);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start + delta);
            window.MouseUp(start + delta, MouseButton.Left);

            Double expectedX = 0.25 + (delta.X / canvasSize.Width);
            Double expectedY = 0.25 + (delta.Y / canvasSize.Height);

            viewModel.X
                .ShouldBe(expectedX, 0.001, $"Dragging the title bar should change {nameof(viewModel.X)}");

            viewModel.Y
                .ShouldBe(expectedY, 0.001, $"Dragging the title bar should change {nameof(viewModel.Y)}");
        }

        [AvaloniaFact]
        public void TitleBarDrop_MovesTabIntoWindowAndSelectsIt()
        {
            WorkspaceManager manager = new();
            WorkspaceWindowViewModel sourceWindow = new();
            WorkspaceWindowViewModel targetWindow = new();
            _ = manager.AddWindow(sourceWindow);
            _ = manager.AddWindow(targetWindow);

            WindowPaneViewModel pane = new() { Title = "Tab A" };
            pane.PreferredWindowId = sourceWindow.Id;
            _ = manager.AddPane(pane);

            sourceWindow.Tabs
                .ShouldContain(pane, $"Sanity: the pane should start in the {nameof(sourceWindow.Tabs)}.");

            WorkspaceWindow workspaceWindow = new() { DataContext = targetWindow, Height = 300, Width = 400 };

            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();
            window.UpdateLayout();

            Control titleBar = GetPart<Control>(workspaceWindow, "PART_TitleBar");

            DataTransferItem itemData = new();
            itemData.Set(WindowPaneViewModel.WindowPaneDragFormat, pane);

#pragma warning disable CA2000 // Avalonia disposes the DataTransfer. See remarks on https://github.com/AvaloniaUI/Avalonia/blob/main/src/Avalonia.Base/Input/IDataTransfer.cs
            DataTransfer dataTransfer = new();
            dataTransfer.Add(itemData);
#pragma warning restore CA2000 // Dispose objects before losing scope

            DragEventArgs overArgs = new(
                DragDrop.DragOverEvent,
                dataTransfer,
                titleBar,
                new Point(10, 10),
                KeyModifiers.None);
            titleBar.RaiseEvent(overArgs);

            overArgs.DragEffects
                .ShouldBe(DragDropEffects.Move, $"Dragging a tab over the title bar should offer {nameof(DragDropEffects.Move)}.");

            DragEventArgs dropArgs = new(
                DragDrop.DropEvent,
                dataTransfer,
                titleBar,
                new Point(10, 10),
                KeyModifiers.None);
            titleBar.RaiseEvent(dropArgs);

            targetWindow.Tabs
                .ShouldContain(pane, $"Dropping a tab on the title bar should add it to the {nameof(targetWindow.Tabs)}.");

            sourceWindow.Tabs
                .ShouldNotContain(pane, $"The tab should be removed from the {nameof(sourceWindow.Tabs)} after a title bar drop.");

            targetWindow.Selected
                .ShouldBe(pane, $"The dropped tab should be the {nameof(targetWindow.Selected)} of the target window.");
        }

        [AvaloniaFact]
        public void TitleBarPress_BringsWindowToFront()
        {
            Meringue.Workspaces.Managers.WorkspaceManager manager = new();
            Workspace canvas = new() { Windows = manager.Windows };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel back = new() { X = 0.1, Y = 0.1, Width = 0.5, Height = 0.5, ZIndex = 0 };
            WorkspaceWindowViewModel front = new() { X = 0.2, Y = 0.2, Width = 0.5, Height = 0.5, ZIndex = 1 };
            _ = manager.AddWindow(back);
            _ = manager.AddWindow(front);
            window.UpdateLayout();

            // Click the title bar of the back window in a region not covered by the front window.
            Point titleBarPoint = new((0.1 * 800) + 20, (0.1 * 600) + 14);
            window.MouseDown(titleBarPoint, MouseButton.Left);
            window.MouseUp(titleBarPoint, MouseButton.Left);

            back.ZIndex
                .ShouldBeGreaterThan(front.ZIndex, $"Pressing the title bar should raise {nameof(back.ZIndex)} above {nameof(front.ZIndex)}.");
        }

        [AvaloniaFact]
        public void TitleBarPress_RaisesActivateRequestedOnce()
        {
            Meringue.Workspaces.Managers.WorkspaceManager manager = new();
            Workspace canvas = new() { Windows = manager.Windows };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.1, Y = 0.1, Width = 0.5, Height = 0.5, ZIndex = 0 };
            _ = manager.AddWindow(viewModel);
            window.UpdateLayout();

            Int32 activateCount = 0;
            viewModel.ActivateRequested += (_, _) => activateCount++;

            Point titleBarPoint = new((0.1 * 800) + 20, (0.1 * 600) + 14);
            window.MouseDown(titleBarPoint, MouseButton.Left);
            window.MouseUp(titleBarPoint, MouseButton.Left);

            activateCount
                .ShouldBe(1, $"A single title bar press should raise {nameof(viewModel.ActivateRequested)} exactly once");
        }

        [AvaloniaFact]
        public void UpdateTitleBarMenuItems_WhenAttached_FloatEnabledAttachDisabled()
        {
            WorkspaceWindowViewModel viewModel = new();
            WorkspaceWindow workspaceWindow = new() { DataContext = viewModel, Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();
            window.UpdateLayout();

            Control titleBar = GetPart<Control>(workspaceWindow, "PART_TitleBar");
            ContextMenu contextMenu = titleBar.ContextMenu!;
            contextMenu.ShouldNotBeNull($"The title bar should have a {nameof(titleBar.ContextMenu)}");

            MenuItem floatItem = contextMenu.Items.OfType<MenuItem>().First(m => (String)m.Header! == "Detach");
            MenuItem attachItem = contextMenu.Items.OfType<MenuItem>().First(m => (String)m.Header! == "Attach");

            WorkspaceWindow.UpdateTitleBarMenuItems(false, floatItem, attachItem);

            attachItem.IsEnabled
                .ShouldBeFalse($"Attach {nameof(attachItem.IsEnabled)} should be false when the window is attached");

            floatItem.IsEnabled
                .ShouldBeTrue($"Detach {nameof(floatItem.IsEnabled)} should be true when the window is attached");
        }

        [AvaloniaFact]
        public void UpdateTitleBarMenuItems_WhenFloating_FloatDisabledAttachEnabled()
        {
            WorkspaceWindowViewModel viewModel = new();
            WorkspaceWindow workspaceWindow = new() { DataContext = viewModel, Height = 300, Width = 400 };
            Window window = new() { Content = workspaceWindow, Height = 600, Width = 800 };
            window.Show();
            window.UpdateLayout();

            Control titleBar = GetPart<Control>(workspaceWindow, "PART_TitleBar");
            ContextMenu contextMenu = titleBar.ContextMenu!;
            contextMenu
                .ShouldNotBeNull($"The title bar should have a {nameof(titleBar.ContextMenu)}");

            MenuItem floatItem = contextMenu.Items.OfType<MenuItem>().First(m => (String)m.Header! == "Detach");
            MenuItem attachItem = contextMenu.Items.OfType<MenuItem>().First(m => (String)m.Header! == "Attach");

            WorkspaceWindow.UpdateTitleBarMenuItems(true, floatItem, attachItem);

            attachItem.IsEnabled
                .ShouldBeTrue($"Attach {nameof(attachItem.IsEnabled)} should be true when the window is floating");

            floatItem.IsEnabled
                .ShouldBeFalse($"Detach {nameof(floatItem.IsEnabled)} should be false when the window is floating");
        }

        /// <summary>
        /// Hosts a single <see cref="WorkspaceWindow"/> in a <see cref="Workspace"/> that fills
        /// an 800x600 window, so the window is positioned at its workspace-relative bounds.
        /// </summary>
        /// <param name="x">The workspace-relative X.</param>
        /// <param name="y">The workspace-relative Y.</param>
        /// <param name="width">The workspace-relative width.</param>
        /// <param name="height">The workspace-relative height.</param>
        /// <returns>The window, the created window, and the canvas size.</returns>
        private static (Window Window, WorkspaceWindow WorkspaceWindow, Size CanvasSize) CreateCanvasWindow(Double x, Double y, Double width, Double height)
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = x, Y = y, Width = width, Height = height };
            windows.Add(viewModel);
            window.UpdateLayout();

            WorkspaceWindow workspaceWindow = canvas.Children.OfType<WorkspaceWindow>().First();
            return (window, workspaceWindow, canvas.Bounds.Size);
        }

        /// <summary>
        /// Finds a named template part among the visual descendants of a control.
        /// </summary>
        /// <typeparam name="T">The expected part type.</typeparam>
        /// <param name="root">The control to search.</param>
        /// <param name="name">The name of the part.</param>
        /// <returns>The named part.</returns>
        private static T GetPart<T>(Control root, String name)
            where T : Control
        {
            T? part = root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);
            part.ShouldNotBeNull($"Sanity: The {name} part must be found for the test to be valid.");
            return part;
        }
    }
}
