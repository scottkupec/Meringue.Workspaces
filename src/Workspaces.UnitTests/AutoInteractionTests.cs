// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Meringue.Workspaces.Controls;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class AutoInteractionTests
    {
        [Fact]
        public void ProgrammaticChange_DoesNotClearAutoFlags()
        {
            WorkspaceWindowViewModel viewModel = new()
            {
                X = 0.25,
                Y = 0.1,
                Width = 0.5,
                Height = 0.5,
                IsAutoX = true,
                IsAutoY = true,
                IsAutoWidth = true,
                IsAutoHeight = true,
            };

            viewModel.X = 0.5;
            viewModel.Y = 0.3;
            viewModel.Width = 0.4;
            viewModel.Height = 0.4;

            viewModel.IsAutoHeight
                .ShouldBe(true, $"A programmatic size change should not clear the auto height flag.");

            viewModel.IsAutoWidth
                .ShouldBe(true, $"A programmatic size change should not clear the auto width flag.");

            viewModel.IsAutoX
                .ShouldBe(true, $"A programmatic position change should not clear the auto X flag.");

            viewModel.IsAutoY
                .ShouldBe(true, $"A programmatic position change should not clear the auto Y flag.");
        }

        [AvaloniaFact]
        public void UserMove_ClearsAutoPositionFlags()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new()
            {
                X = 0.25,
                Y = 0.1,
                Width = 0.5,
                Height = 0.5,
                IsAutoX = true,
                IsAutoY = true,
            };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            AutoInteractionTests.InvokePrivate(child, "ApplyMove", 0.3, 0.4);

            viewModel.IsAutoY
                .ShouldBe(false, $"A user move should clear the auto Y flag.");

            viewModel.IsAutoX
                .ShouldBe(false, $"A user move should clear the auto X flag.");
        }

        [AvaloniaFact]
        public void UserResize_ClearsAutoSizeFlags()
        {
            ObservableCollection<WorkspaceWindowViewModel> windows = [];
            Workspace canvas = new() { Windows = windows, };
            Window window = new() { Content = canvas, Height = 600, Width = 800, };
            window.Show();

            WorkspaceWindowViewModel viewModel = new()
            {
                X = 0.1,
                Y = 0.1,
                Width = 0.5,
                Height = 0.5,
                IsAutoWidth = true,
                IsAutoHeight = true,
            };
            windows.Add(viewModel);

            WorkspaceWindow child = canvas.Children.OfType<WorkspaceWindow>().First();
            AutoInteractionTests.SetDragStartBounds(child, new Rect(0.1, 0.1, 0.5, 0.5));
            AutoInteractionTests.InvokePrivate(child, "ApplyResize", 0.0, 0.0);

            viewModel.IsAutoHeight
                .ShouldBe(false, $"A user resize should clear the auto height flag.");

            viewModel.IsAutoWidth
                .ShouldBe(false, $"A user resize should clear the auto width flag.");
        }

        /// <summary>Invokes a private instance method on the control by name.</summary>
        /// <param name="control">The <see cref="WorkspaceWindow"/> instance.</param>
        /// <param name="methodName">The name of the private method to invoke.</param>
        /// <param name="arguments">The arguments to pass to the method.</param>
        private static void InvokePrivate(WorkspaceWindow control, String methodName, params Object?[] arguments)
        {
            MethodInfo method = typeof(WorkspaceWindow).GetMethod(
                    methodName,
                    BindingFlags.NonPublic | BindingFlags.Instance)
                ?? throw new InvalidOperationException($"The {methodName} method was not found.");

            method.Invoke(control, arguments);
        }

        /// <summary>Sets the control's private drag-start bounds so a resize can be applied directly.</summary>
        /// <param name="control">The <see cref="WorkspaceWindow"/> to update.</param>
        /// <param name="bounds">The bounds to record as the drag start.</param>
        private static void SetDragStartBounds(WorkspaceWindow control, Rect bounds)
        {
            FieldInfo field = typeof(WorkspaceWindow).GetField(
                    "dragStartBounds",
                    BindingFlags.NonPublic | BindingFlags.Instance)
                ?? throw new InvalidOperationException("The dragStartBounds field was not found.");

            field.SetValue(control, bounds);
        }
    }
}
