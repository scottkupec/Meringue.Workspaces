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
using Avalonia.Media;
using Avalonia.VisualTree;
using Meringue.Workspaces.Events;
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
            WorkspaceWindowViewModel viewModel = new() { State = WorkspaceWindowState.Maximized };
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
        public void TitleBarDrag_OutsideThenBackInside_MovesWindowWithoutFloating()
        {
            (Window window, WorkspaceWindow workspaceWindow, Size canvasSize) = CreateCanvasWindow(0.1, 0.1, 0.4, 0.4);
            WorkspaceWindowViewModel viewModel = (WorkspaceWindowViewModel)workspaceWindow.DataContext!;

            WindowFloatRequestedEventArgs? floatArgs = null;
            viewModel.FloatRequested += (_, args) => floatArgs = args;

            // The window spans x 80-400, y 60-300; the title bar is its top 28px. Press at
            // the title bar's horizontal center, 14px down.
            Point start = new(240, 74);

            // Drag outside the canvas (beyond the OS window; the drag holds pointer capture
            // so moves keep arriving), then back inside before releasing.
            Point outside = new(900, 700);
            Point insideEnd = new(400, 300);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(outside);
            window.MouseMove(insideEnd);
            window.MouseUp(insideEnd, MouseButton.Left);

            floatArgs
                .ShouldBeNull($"Dragging outside the canvas and back inside should not raise {nameof(viewModel.FloatRequested)}.");

            Double expectedX = 0.1 + ((insideEnd.X - start.X) / canvasSize.Width);
            Double expectedY = 0.1 + ((insideEnd.Y - start.Y) / canvasSize.Height);

            viewModel.X
                .ShouldBe(expectedX, 0.001, $"A drag that ends inside the canvas should move the window as a normal in-canvas drag.");

            viewModel.Y
                .ShouldBe(expectedY, 0.001, $"A drag that ends inside the canvas should move the window as a normal in-canvas drag.");
        }

        [AvaloniaFact]
        public void TitleBarDrag_ReleasedOutsideCanvas_RequestsFloat()
        {
            (Window window, WorkspaceWindow workspaceWindow, Size canvasSize) = CreateCanvasWindow(0.1, 0.1, 0.4, 0.4);
            WorkspaceWindowViewModel viewModel = (WorkspaceWindowViewModel)workspaceWindow.DataContext!;

            WindowFloatRequestedEventArgs? floatArgs = null;
            viewModel.FloatRequested += (_, args) => floatArgs = args;

            // The window spans x 80-400, y 60-300; the title bar is its top 28px. Press at
            // the title bar's horizontal center, 14px down.
            Point start = new(240, 74);

            // Drag so the pointer ends outside the canvas (beyond the OS window; the drag
            // holds pointer capture so moves keep arriving).
            Point end = new(900, 700);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end);

            // While the pointer is outside the canvas, the preview follows the pointer unclamped.
            Double expectedX = 0.1 + ((end.X - start.X) / canvasSize.Width);
            Double expectedY = 0.1 + ((end.Y - start.Y) / canvasSize.Height);

            viewModel.X
                .ShouldBe(expectedX, 0.001, $"The preview should follow the pointer outside the canvas without clamping.");

            viewModel.Y
                .ShouldBe(expectedY, 0.001, $"The preview should follow the pointer outside the canvas without clamping.");

            window.MouseUp(end, MouseButton.Left);
            window.UpdateLayout();

            floatArgs
                .ShouldNotBeNull($"Releasing a title bar drag outside the canvas should raise {nameof(viewModel.FloatRequested)}.");

            // The window keeps the grab offset under the pointer, so at release its top-left
            // (where the preview is) is the floated window's location.
            PixelPoint expectedLocation = workspaceWindow.PointToScreen(new Point(0, 0));
            floatArgs.ScreenLocation
                .ShouldBe(expectedLocation, $"The floated window should be positioned where the preview is.");

            floatArgs.WindowSize
                .ShouldBe(new Size(320, 240), $"The floated window should use the preview's {nameof(floatArgs.WindowSize)}.");
        }

        [AvaloniaFact]
        public void TitleBar_UsesDistinctColor_WhenWindowIsActive()
        {
            (Window window, WorkspaceWindow workspaceWindow, Size _) = CreateCanvasWindow(0.25, 0.25, 0.5, 0.5);
            window.TryFindResource("WindowTitleBarColor", window.ActualThemeVariant, out Object? inactiveResource)
                .ShouldBeTrue("Sanity: The WindowTitleBarColor theme resource must be defined.");

            window.TryFindResource("WindowActiveTitleBarColor", window.ActualThemeVariant, out Object? activeResource)
                .ShouldBeTrue("Sanity: The WindowActiveTitleBarColor theme resource must be defined.");

            WorkspaceWindowViewModel viewModel = (WorkspaceWindowViewModel)workspaceWindow.DataContext!;
            Border titleBar = GetPart<Border>(workspaceWindow, "PART_TitleBar");
            Color inactiveColor = (Color)inactiveResource!;
            Color activeColor = (Color)activeResource!;

            ((ISolidColorBrush)titleBar.Background!).Color
                .ShouldBe(inactiveColor, "The title bar should use the default color while the window is inactive.");

            viewModel.IsActive = true;
            window.UpdateLayout();

            ((ISolidColorBrush)titleBar.Background!).Color
                .ShouldBe(activeColor, "The title bar should use the distinct active color while the window is active.");

            viewModel.IsActive = false;
            window.UpdateLayout();

            ((ISolidColorBrush)titleBar.Background!).Color
                .ShouldBe(inactiveColor, "The title bar should return to the default color when the window is deactivated.");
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
        public void TitleBarPress_ShowsDragGhost_UntilRelease()
        {
            WorkspaceManager manager = new();
            Workspace canvas = new() { Windows = manager.Windows };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.1, Y = 0.1, Width = 0.5, Height = 0.5, ZIndex = 0 };
            _ = manager.AddWindow(viewModel);
            window.UpdateLayout();

            WorkspaceWindow workspaceWindow = canvas.Children.OfType<WorkspaceWindow>().First();

            Point titleBarPoint = new((0.1 * 800) + 20, (0.1 * 600) + 14);
            window.MouseDown(titleBarPoint, MouseButton.Left);

            DragGhostWindow? ghost = workspaceWindow.DragGhost;
            ghost
                .ShouldNotBeNull($"A canvas-hosted move drag should show a drag ghost so the preview stays visible outside the source workspace.");

            ghost.Topmost
                .ShouldBeTrue($"The drag ghost should be topmost so it paints over adjacent workspaces.");

            ghost.ShowActivated
                .ShouldBeFalse($"The drag ghost should not steal activation from the window being dragged.");

            ghost.ShowInTaskbar
                .ShouldBeFalse($"The drag ghost should not appear in the taskbar.");

            window.MouseUp(titleBarPoint, MouseButton.Left);

            workspaceWindow.DragGhost
                .ShouldBeNull($"Releasing the drag should close the drag ghost.");
        }

        [AvaloniaFact]
        public void TitleBarDrag_GhostStaysOverClampedWindow()
        {
            (Window window, WorkspaceWindow workspaceWindow, Size canvasSize) = CreateCanvasWindow(0.25, 0.25, 0.5, 0.5);
            WorkspaceWindowViewModel viewModel = (WorkspaceWindowViewModel)workspaceWindow.DataContext!;

            // The window spans x 200-600, y 150-450. Press the title bar's horizontal midpoint,
            // 14px down (half the 28px title bar height).
            Point start = new((0.25 * canvasSize.Width) + (0.5 * canvasSize.Width / 2), (0.25 * canvasSize.Height) + 14);

            window.MouseDown(start, MouseButton.Left);

            DragGhostWindow? ghost = workspaceWindow.DragGhost;
            ghost
                .ShouldNotBeNull($"A canvas-hosted move drag should show a drag ghost.");

            PixelPoint ghostStart = ghost.Position;

            // Drag the pointer to x 700, still inside the 800px canvas. This pushes the window's
            // intended position (x 500) beyond the clamped maximum (x 400), so the window is held
            // at the canvas edge while the pointer keeps moving.
            Point end = new(700, start.Y);
            window.MouseMove(end);

            viewModel.X
                .ShouldBe(0.5, 0.001, $"Sanity: dragging inside the canvas should clamp the window at the canvas edge.");

            // The ghost must stay pinned to the clamped window position rather than follow the raw
            // pointer. The window moved 0.25 relative (200px) but the pointer moved 300px; a ghost
            // positioned from the raw pointer would sit 100px ahead, and the two previews would
            // read as a duplicated window.
            Int32 expectedX = (Int32)Math.Round(ghostStart.X + ((viewModel.X - 0.25) * canvasSize.Width));
            Int32 expectedY = (Int32)Math.Round(ghostStart.Y + ((viewModel.Y - 0.25) * canvasSize.Height));

            ghost.Position.X
                .ShouldBe(expectedX, $"The drag ghost must stay over the clamped window instead of running ahead of it with the raw pointer.");
            ghost.Position.Y
                .ShouldBe(expectedY, $"The drag ghost's vertical position must also stay pinned to the window.");

            window.MouseUp(end, MouseButton.Left);
        }

        [AvaloniaFact]
        public void TitleBarPress_DetachDuringDrag_ClosesDragGhost()
        {
            WorkspaceManager manager = new();
            Workspace canvas = new() { Windows = manager.Windows };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.1, Y = 0.1, Width = 0.5, Height = 0.5, ZIndex = 0 };
            _ = manager.AddWindow(viewModel);
            window.UpdateLayout();

            WorkspaceWindow workspaceWindow = canvas.Children.OfType<WorkspaceWindow>().First();

            Point titleBarPoint = new((0.1 * 800) + 20, (0.1 * 600) + 14);
            window.MouseDown(titleBarPoint, MouseButton.Left);

            workspaceWindow.DragGhost
                .ShouldNotBeNull($"A canvas-hosted move drag should show a drag ghost.");

            // Simulate the source canvas taking the window off the visual tree mid-drag, as a
            // cross-workspace move does. The ghost must close so it is not stranded on the
            // discarded control and left visible on screen.
            _ = canvas.Children.Remove(workspaceWindow);

            workspaceWindow.DragGhost
                .ShouldBeNull($"Detaching the window mid-drag should close the drag ghost instead of stranding it on the discarded control.");
        }

        [AvaloniaFact]
        public void TitleBarPress_MaximizedWindow_ShowsNoDragGhost()
        {
            WorkspaceManager manager = new();
            Workspace canvas = new() { Windows = manager.Windows };
            Window window = new() { Content = canvas, Height = 600, Width = 800 };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0, Y = 0, Width = 1, Height = 1, ZIndex = 0, State = WorkspaceWindowState.Maximized };
            _ = manager.AddWindow(viewModel);
            window.UpdateLayout();

            WorkspaceWindow workspaceWindow = canvas.Children.OfType<WorkspaceWindow>().First();

            Point titleBarPoint = new(20, 14);
            window.MouseDown(titleBarPoint, MouseButton.Left);

            workspaceWindow.DragGhost
                .ShouldBeNull($"A maximized window never moves during a drag, so no drag ghost should be shown.");

            window.MouseUp(titleBarPoint, MouseButton.Left);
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
            contextMenu
                .ShouldNotBeNull($"The title bar should have a {nameof(titleBar.ContextMenu)}");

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
            part
                .ShouldNotBeNull($"Sanity: The {name} part must be found for the test to be valid.");

            return part;
        }
    }
}
