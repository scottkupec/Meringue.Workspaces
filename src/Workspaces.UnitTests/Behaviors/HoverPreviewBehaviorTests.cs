// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.Behaviors.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class HoverPreviewBehaviorTests
    {
        [AvaloniaFact]
        public void EnableHoverTracking_TogglesEventHandlers()
        {
            Button control = new();

            HoverPreviewBehavior.SetEnableHoverTracking(control, true);
            HoverPreviewBehavior.GetEnableHoverTracking(control)
                .ShouldBeTrue("EnableHoverTracking should be true after setting.");

            HoverPreviewBehavior.SetEnableHoverTracking(control, false);
            HoverPreviewBehavior.GetEnableHoverTracking(control)
                .ShouldBeFalse("EnableHoverTracking should be false after disabling.");
        }

        [AvaloniaFact]
        public async Task HoverTracking_ClearsPreviewing_OnPointerExit()
        {
            WindowPaneViewModel item = new();
            (_, WorkspaceWindowViewModel window) = HoverPreviewBehaviorTests.CreateWorkspaceWithMinimizedWindow(item);

            Button control = new()
            {
                DataContext = window,
            };

            HoverPreviewBehavior.SetEnableHoverTracking(control, true);

            Panel host = new()
            {
                Width = 100,
                Height = 100,
                Children = { control },
            };

            host.Measure(Size.Infinity);
            host.Arrange(new Rect(0, 0, 100, 100));

            PointerEventArgs enterArgs = HoverPreviewBehaviorTests.CreatePointerEvent(control, host, InputElement.PointerEnteredEvent);
            await Dispatcher.UIThread.InvokeAsync(() => control.RaiseEvent(enterArgs));

            await Task.Delay(5).ConfigureAwait(false);

            PointerEventArgs exitArgs = HoverPreviewBehaviorTests.CreatePointerEvent(control, host, InputElement.PointerExitedEvent);
            await Dispatcher.UIThread.InvokeAsync(() => control.RaiseEvent(exitArgs));

            await Task.Delay(400).ConfigureAwait(false);

            window.IsPreviewing
                .ShouldBeFalse("IsPreviewing should be cleared after pointer exit.");
        }

        [AvaloniaFact]
        public async Task HoverTracking_DoesNotSetPreviewing_IfWindowNotMinimized()
        {
            WindowPaneViewModel item = new();
            WorkspaceManager manager = new();
            WorkspaceWindowViewModel window = new();
            _ = manager.AddWindow(window);
            window.AddTab(item);

            Button control = new()
            {
                DataContext = window,
            };

            HoverPreviewBehavior.SetEnableHoverTracking(control, true);

            Panel host = new()
            {
                Width = 100,
                Height = 100,
                Children = { control },
            };

            host.Measure(Size.Infinity);
            host.Arrange(new Rect(0, 0, 100, 100));

            PointerEventArgs enterArgs = HoverPreviewBehaviorTests.CreatePointerEvent(control, host, InputElement.PointerEnteredEvent);
            await Dispatcher.UIThread.InvokeAsync(() => control.RaiseEvent(enterArgs));

            await Task.Delay(500).ConfigureAwait(false);

            window.IsPreviewing
                .ShouldBeFalse("IsPreviewing should not be set if the window is not minimized.");
        }

        [AvaloniaFact]
        public async Task HoverTracking_SetsPreviewing_AfterDelay()
        {
            WindowPaneViewModel item = new();
            (_, WorkspaceWindowViewModel window) = HoverPreviewBehaviorTests.CreateWorkspaceWithMinimizedWindow(item);

            Button control = new()
            {
                DataContext = window,
            };

            HoverPreviewBehavior.SetEnableHoverTracking(control, true);

            Panel host = new()
            {
                Width = 100,
                Height = 100,
                Children = { control },
            };

            host.Measure(Size.Infinity);
            host.Arrange(new Rect(0, 0, 100, 100));

            PointerEventArgs enterArgs = HoverPreviewBehaviorTests.CreatePointerEvent(control, host, InputElement.PointerEnteredEvent);
            await Dispatcher.UIThread.InvokeAsync(() => control.RaiseEvent(enterArgs));

            await Task.Delay(500).ConfigureAwait(false);

            window.IsPreviewing
                .ShouldBeTrue("IsPreviewing should be set after the hover delay for a minimized window.");
        }

        private static PointerEventArgs CreatePointerEvent(Control target, Visual root, RoutedEvent routedEvent)
        {
            PointerPointProperties properties = new();
            using Pointer pointer = new(0, PointerType.Mouse, true);
            Point position = new(10, 10);
            UInt64 timestamp = 0;

            return new PointerEventArgs(
                routedEvent,
                target,
                pointer,
                root,
                position,
                timestamp,
                properties,
                KeyModifiers.None);
        }

        private static (WorkspaceManager Manager, WorkspaceWindowViewModel Window) CreateWorkspaceWithMinimizedWindow(WindowPaneViewModel item)
        {
            WorkspaceManager manager = new();
            WorkspaceWindowViewModel window = new();
            _ = manager.AddWindow(window);
            window.AddTab(item);
            _ = manager.MinimizeWindow(window);
            manager.MinimizedWindows.Count
                .ShouldBe(1, "Window should be in MinimizedWindows.");

            return (manager, window);
        }
    }
}
