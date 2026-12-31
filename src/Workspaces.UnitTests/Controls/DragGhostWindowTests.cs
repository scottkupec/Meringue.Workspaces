// Copyright (C) Scott Kupec. All rights reserved.

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class DragGhostWindowTests
    {
        [AvaloniaFact]
        public void Constructor_SnapshotsSourceWindowAtItsLayoutSize()
        {
            WorkspaceManager manager = new();
            Workspace canvas = new() { Windows = manager.Windows };
            Window owner = new() { Content = canvas, Height = 600, Width = 800 };
            owner.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.1, Y = 0.1, Width = 0.5, Height = 0.5 };
            _ = manager.AddWindow(viewModel);
            owner.UpdateLayout();

            WorkspaceWindow source = canvas.Children.OfType<WorkspaceWindow>().First();
            DragGhostWindow ghost = new(owner, source);
            ghost.CanResize
                .ShouldBeFalse($"The drag ghost should not be resizable.");

            ghost.Height
                .ShouldBe(source.Bounds.Height, $"The drag ghost window should match the source window's {nameof(ghost.Height)}.");

            ghost.ShowActivated
                .ShouldBeFalse($"The drag ghost should not steal activation from the window being dragged.");

            ghost.ShowInTaskbar
                .ShouldBeFalse($"The drag ghost should not appear in the taskbar.");

            ghost.Topmost
                .ShouldBeTrue($"The drag ghost should be topmost so it paints over adjacent workspaces.");

            ghost.TransparencyLevelHint
                .ShouldContain(WindowTransparencyLevel.Transparent, $"The drag ghost should be transparent so the snapshot's rounded corners show through.");

            ghost.Width
                .ShouldBe(source.Bounds.Width, $"The drag ghost window should match the source window's {nameof(ghost.Width)}.");

            Image? image = ghost.Content as Image;
            image
                .ShouldNotBeNull($"The drag ghost's content should be an {nameof(Image)} showing the snapshot.");

            image.Height
                .ShouldBe(source.Bounds.Height, $"The snapshot should display at the source window's layout {nameof(image.Height)}.");

            image.Source
                .ShouldNotBeNull($"The snapshot {nameof(image.Source)} should be set.");

            image.Width
                .ShouldBe(source.Bounds.Width, $"The snapshot should display at the source window's layout {nameof(image.Width)}.");
        }
    }
}
