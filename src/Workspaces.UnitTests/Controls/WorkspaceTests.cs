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
        public void AddWindow_CreatesDockWindowChild()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new();
            windows.Add(viewModel);

            WorkspaceWindow? child = canvas.Children.OfType<WorkspaceWindow>().FirstOrDefault();
            child.ShouldNotBeNull("Adding a window view model should create a DockWindow child");
            child.DataContext.ShouldBe(viewModel, "The DockWindow child should be bound to its view model");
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
            canvas.Children.OfType<WorkspaceWindow>().Count().ShouldBe(1, "The window should be added");

            windows.Remove(viewModel);

            canvas.Children.OfType<WorkspaceWindow>().Count().ShouldBe(0, "Removing the view model should remove the DockWindow child");
        }

        [AvaloniaFact]
        public void PositionWindow_AppliesBounds()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new()
            {
                Height = 0.5,
                Width = 0.5,
                X = 0.25,
                Y = 0.25,
            };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Width.ShouldBe(400, "The window width should be 50% of the 800px canvas");
            child.Height.ShouldBe(300, "The window height should be 50% of the 600px canvas");
            Canvas.GetLeft(child).ShouldBe(200, "The window left should be 25% of the 800px canvas");
            Canvas.GetTop(child).ShouldBe(150, "The window top should be 25% of the 600px canvas");
        }

        [AvaloniaFact]
        public void MinimizedWindow_IsHidden()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { State = WindowState.Minimized, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.IsVisible.ShouldBeFalse("A minimized window should be hidden");

            viewModel.State = WindowState.Normal;
            child.IsVisible.ShouldBeTrue("A restored window should be visible");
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
            child.ZIndex.ShouldBe(5, "The window ZIndex should match the view model");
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

            firstControl.ZIndex.ShouldBe(1, "The first window should start with ZIndex 1");
            secondControl.ZIndex.ShouldBe(0, "The second window should start with ZIndex 0");
            firstControl.ZIndex.ShouldBeGreaterThan(secondControl.ZIndex, "The first window should start above the second");

            // Raising the second window's ZIndex should reorder it above the first.
            second.ZIndex = 2;

            secondControl.ZIndex.ShouldBe(2, "The raised window's control ZIndex should be updated");
            secondControl.ZIndex.ShouldBeGreaterThan(firstControl.ZIndex, "After the ZIndex change, the raised window should be above the first");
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
            control.Opacity.ShouldBe(1.0, "The window should start fully opaque");

            viewModel.ZIndex = 1;

            control.Opacity.ShouldBeLessThan(1.0, "The opacity should be nudged below 1.0 to force a compositor redraw");

            await Task.Delay(200).ConfigureAwait(false);

            await Dispatcher.UIThread.InvokeAsync(() => control.Opacity.ShouldBe(1.0, "The opacity should be restored to fully opaque after the redraw"));
        }
    }
}
