// Copyright (C) Scott Kupec. All rights reserved.

using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class WorkspaceTests
    {
        [AvaloniaFact]
        public void AddWindow_CreatesAttachedWindowChild()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new();
            windows.Add(viewModel);

            WorkspaceWindow? child = canvas.Children.OfType<WorkspaceWindow>().FirstOrDefault();
            child
                .ShouldNotBeNull($"Adding a window view model should create a {nameof(WorkspaceWindow)} child");

            child.DataContext
                .ShouldBe(viewModel, $"The {nameof(WorkspaceWindow)} child should be bound to its view model");
        }

        [AvaloniaFact]
        public void MinimizedWindow_IsHidden()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { State = WorkspaceWindowState.Minimized, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.IsVisible
                .ShouldBeFalse($"A minimized window should have {nameof(child.IsVisible)} false");

            viewModel.State = WorkspaceWindowState.Normal;
            child.IsVisible
                .ShouldBeTrue($"A restored window should have {nameof(child.IsVisible)} true");
        }

        [AvaloniaFact]
        public void PositionWindow_AppliesBounds()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { Height = 0.5, Width = 0.5, X = 0.25, Y = 0.25 };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Width
                .ShouldBe(400, $"The {nameof(child.Width)} should be 50% of the 800px canvas");

            child.Height
                .ShouldBe(300, $"The {nameof(child.Height)} should be 50% of the 600px canvas");

            Canvas.GetLeft(child)
                .ShouldBe(200, $"The {nameof(Canvas.GetLeft)} should be 25% of the 800px canvas");

            Canvas.GetTop(child)
                .ShouldBe(150, $"The {nameof(Canvas.GetTop)} should be 25% of the 600px canvas");
        }

        [AvaloniaFact]
        public void PositionWindow_AutoDimension_DraggedOutsideCanvas_KeepsLastPixelSize()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { IsAutoWidth = true, IsAutoHeight = true, X = 0.25, Y = 0.25, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Width
                .ShouldBe(600, $"An auto-width window at X = 0.25 should be 75% of the 800px canvas wide");
            child.Height
                .ShouldBe(450, $"An auto-height window at Y = 0.25 should be 75% of the 600px canvas tall");

            // Simulate a move drag preview carried outside the canvas, as happens when a drag
            // crosses into an adjacent workspace: relative coordinates past the workspace edge
            // used to make the auto dimension computation negative and throw when assigned to
            // the control.
            viewModel.X = 1.2;
            viewModel.Y = 1.42;

            child.Width
                .ShouldBe(600, $"An out-of-range drag should keep the last pixel {nameof(child.Width)} instead of going negative or collapsing");
            child.Height
                .ShouldBe(450, $"An out-of-range drag should keep the last pixel {nameof(child.Height)} instead of going negative or collapsing");

            Canvas.GetTop(child)
                .ShouldBe(1.42 * 600, $"The drag preview position should still follow the pointer 1:1 outside the canvas");
        }

        [AvaloniaFact]
        public void RemoveWindow_RemovesChild()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new();
            windows.Add(viewModel);
            canvas.Children.OfType<WorkspaceWindow>().Count()
                .ShouldBe(1, $"The {nameof(WorkspaceWindow)} should be added to {nameof(canvas.Children)}");

            windows.Remove(viewModel);

            canvas.Children.OfType<WorkspaceWindow>().Count()
                .ShouldBe(0, $"Removing the view model should remove the {nameof(WorkspaceWindow)} child");
        }

        [AvaloniaFact]
        public void ZIndex_Applied()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { ZIndex = 5, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.ZIndex
                .ShouldBe(5, $"The window {nameof(child.ZIndex)} should match the view model");
        }

        [AvaloniaFact]
        public async Task ZIndex_Change_NudgesOpacityToForceCompositorRedraw()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { Height = 0.5, Width = 0.5, X = 0.25, Y = 0.25, ZIndex = 0, };
            windows.Add(viewModel);

            WorkspaceWindow control = canvas.Children.OfType<WorkspaceWindow>().First(c => ReferenceEquals(c.DataContext, viewModel));
            control.Opacity
                .ShouldBe(1.0, $"The window {nameof(control.Opacity)} should start fully opaque");

            viewModel.ZIndex = 1;
            control.Opacity
                .ShouldBeLessThan(1.0, $"The {nameof(control.Opacity)} should be nudged below 1.0 to force a compositor redraw");

            await Task.Delay(200).ConfigureAwait(false);

            await Dispatcher.UIThread.InvokeAsync(
                () => control.Opacity
                    .ShouldBe(1.0, $"The {nameof(control.Opacity)} should be restored to fully opaque after the redraw"));
        }

        [AvaloniaFact]
        public void ZIndex_Change_RaisesWindowAboveOverlappingWindow()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            // Two fully overlapping windows; 'first' starts on top (higher ZIndex).
            WorkspaceWindowViewModel first = new() { Height = 0.5, Width = 0.5, X = 0.25, Y = 0.25, ZIndex = 1, };
            WorkspaceWindowViewModel second = new() { Height = 0.5, Width = 0.5, X = 0.25, Y = 0.25, ZIndex = 0, };
            windows.Add(first);
            windows.Add(second);

            WorkspaceWindow firstControl = canvas.Children.OfType<WorkspaceWindow>().First(c => ReferenceEquals(c.DataContext, first));
            WorkspaceWindow secondControl = canvas.Children.OfType<WorkspaceWindow>().First(c => ReferenceEquals(c.DataContext, second));

            firstControl.ZIndex
                .ShouldBe(1, $"The first window should start with {nameof(firstControl.ZIndex)} 1");

            secondControl.ZIndex
                .ShouldBe(0, $"The second window should start with {nameof(secondControl.ZIndex)} 0");

            firstControl.ZIndex
                .ShouldBeGreaterThan(secondControl.ZIndex, $"The {nameof(firstControl.ZIndex)} should start above the {nameof(secondControl.ZIndex)}");

            // Raising the second window's ZIndex should reorder it above the first.
            second.ZIndex = 2;

            secondControl.ZIndex
                .ShouldBe(2, $"The raised window's control {nameof(secondControl.ZIndex)} should be updated");

            secondControl.ZIndex
                .ShouldBeGreaterThan(firstControl.ZIndex, $"After the {nameof(secondControl.ZIndex)} change, the raised window should be above the first");
        }
    }
}
