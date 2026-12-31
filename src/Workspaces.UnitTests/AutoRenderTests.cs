// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Meringue.Workspaces.Controls;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class AutoRenderTests
    {
        [AvaloniaFact]
        public void AutoHeight_ExtendsToBottomEdge()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.1, Y = 0.5, Width = 0.5, Height = 0.5, IsAutoHeight = true, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Height
                .ShouldBe(300, $"An auto height should extend from Y 0.5 to the bottom edge of the 600px canvas");
        }

        [AvaloniaFact]
        public async Task AutoHeight_TracksCanvasResize()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.1, Y = 0.5, Width = 0.5, Height = 0.5, IsAutoHeight = true, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Height
                .ShouldBe(300, $"An auto height should extend from Y 0.5 to the bottom edge of the 600px canvas");

            window.Height = 1000;
            await PumpDispatcherAsync().ConfigureAwait(false);

            await Dispatcher.UIThread.InvokeAsync(
                () => child.Height
                    .ShouldBe(500, $"An auto height should track the bottom edge when the canvas is resized to 1000px"));
        }

        [AvaloniaFact]
        public void AutoWidth_ExtendsToRightEdge()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.25, Y = 0.1, Width = 0.5, Height = 0.5, IsAutoWidth = true, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Width
                .ShouldBe(600, $"An auto width should extend from X 0.25 to the right edge of the 800px canvas");
        }

        [AvaloniaFact]
        public async Task AutoWidth_TracksCanvasResize()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.25, Y = 0.1, Width = 0.5, Height = 0.5, IsAutoWidth = true, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Width
                .ShouldBe(600, $"An auto width should extend from X 0.25 to the right edge of the 800px canvas");

            window.Width = 1200;
            await PumpDispatcherAsync().ConfigureAwait(false);

            await Dispatcher.UIThread.InvokeAsync(
                () => child.Width
                    .ShouldBe(900, $"An auto width should track the right edge when the canvas is resized to 1200px"));
        }

        [AvaloniaFact]
        public void FixedWidth_IsNotAffectedByAuto()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new() { X = 0.25, Y = 0.1, Width = 0.5, Height = 0.5, };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            child.Width
                .ShouldBe(400, $"A fixed width should be 50% of the 800px canvas");
        }

        [AvaloniaFact]
        public void NormalWindow_DoesNotEmitDebugMessage()
        {
            DebugCapture capture = new();
            Trace.Listeners.Add(capture);

            try
            {
                ObservableCollection<WorkspaceWindowViewModel> windows = [];
                Workspace canvas = new() { Windows = windows, };
                Window window = new() { Content = canvas, Height = 600, Width = 800, };
                window.Show();

                WorkspaceWindowViewModel viewModel = new() { Id = "normal", X = 0.1, Y = 0.1, Width = 0.5, Height = 0.5, };
                windows.Add(viewModel);

                capture.Messages
                    .ShouldNotContain(
                        message => message.Contains("normal", StringComparison.Ordinal),
                        $"A window at or above the 30px minimum should not emit a debug message.");
            }
            finally
            {
                Trace.Listeners.Remove(capture);
            }
        }

        [AvaloniaFact]
        public void SmallWindow_EmitsDebugMessage()
        {
            DebugCapture capture = new();
            Trace.Listeners.Add(capture);

            try
            {
                ObservableCollection<WorkspaceWindowViewModel> windows = [];
                Workspace canvas = new() { Windows = windows, };
                Window window = new() { Content = canvas, Height = 600, Width = 800, };
                window.Show();

                // 0.01 * 800 = 8px wide, below the 30px minimum.
                WorkspaceWindowViewModel viewModel = new() { Id = "tiny", X = 0.1, Y = 0.1, Width = 0.01, Height = 0.5, };
                windows.Add(viewModel);

                capture.Messages
                    .ShouldContain(
                        message => message.Contains("tiny", StringComparison.Ordinal) && message.Contains("width", StringComparison.Ordinal),
                        $"A window narrower than 30px should emit a debug message about its width.");
            }
            finally
            {
                Trace.Listeners.Remove(capture);
            }
        }

        [AvaloniaFact]
        public void SmallWindow_MessageEmittedOnceWhileBelowMinimum()
        {
            DebugCapture capture = new();
            Trace.Listeners.Add(capture);

            try
            {
                ObservableCollection<WorkspaceWindowViewModel> windows = [];
                Workspace canvas = new() { Windows = windows, };
                Window window = new() { Content = canvas, Height = 600, Width = 800, };
                window.Show();

                WorkspaceWindowViewModel viewModel = new() { Id = "tiny", X = 0.1, Y = 0.1, Width = 0.01, Height = 0.5, };
                windows.Add(viewModel);

                // Trigger additional layout passes while the window stays below the minimum.
                viewModel.X = 0.15;
                viewModel.X = 0.2;

                Int32 count = capture.Messages.Count(m => m.Contains("tiny", StringComparison.Ordinal) && m.Contains("width", StringComparison.Ordinal));
                count
                    .ShouldBe(1, $"The small-width debug message should be emitted once while the window stays below the minimum.");
            }
            finally
            {
                Trace.Listeners.Remove(capture);
            }
        }

        /// <summary>
        /// Pumps the UI dispatcher so pending headless layout passes complete.
        /// </summary>
        /// <returns>A <see cref="Task"/> that completes when the dispatcher has been pumped.</returns>
        private static async Task PumpDispatcherAsync()
        {
            for (Int32 i = 0; i < 10; i++)
            {
                await Dispatcher.UIThread.InvokeAsync(() => { });
            }
        }

        /// <summary>Captures <see cref="Debug"/> write-line messages for assertions.</summary>
        private sealed class DebugCapture : TraceListener
        {
            /// <summary>Gets the captured messages.</summary>
            public List<String> Messages { get; } = [];

            /// <inheritdoc/>
            public override void Write(String? message)
            {
            }

            /// <inheritdoc/>
            public override void WriteLine(String? message)
            {
                if (message is not null)
                {
                    this.Messages.Add(message);
                }
            }
        }
    }
}
