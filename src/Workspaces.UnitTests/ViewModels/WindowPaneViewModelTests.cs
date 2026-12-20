// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.Events;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.ViewModels.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class WindowPaneViewModelTests
    {
        [Fact]
        public void CloseCommand_ShouldNotExecuteWhenDisableCloseIsTrue()
        {
            WindowPaneViewModel pane = new() { DisableClose = true };
            Boolean eventRaised = false;
            pane.CloseRequested += (_, _) => eventRaised = true;

            Boolean canExecute = pane.CloseCommand.CanExecute(null);
            pane.CloseCommand.Execute(null);

            canExecute
                .ShouldBeFalse($"{nameof(pane.CloseCommand)} should not be executable when {nameof(pane.DisableClose)} is true");

            eventRaised
                .ShouldBeFalse($"{nameof(pane.CloseRequested)} event should not be raised");
        }

        [Fact]
        public void CloseCommand_ShouldRaiseCloseRequestedWhenDisableCloseIsFalse()
        {
            WindowPaneViewModel pane = new() { DisableClose = false };
            PaneCloseRequestedEventArgs? receivedArgs = null;
            pane.CloseRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = pane.CloseCommand.CanExecute(null);
            pane.CloseCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(pane.CloseCommand)} should be executable when {nameof(pane.DisableClose)} is false");

            receivedArgs
                .ShouldNotBeNull($"{nameof(pane.CloseRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(pane, $"{nameof(PaneClosedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
        }

        [Fact]
        public void Constructor_SetsDefaults()
        {
            WindowPaneViewModel viewModel = new();
            viewModel.Context
                .ShouldBeNull($"The default value for {nameof(WindowPaneViewModel.Context)} should be correct");

            viewModel.Title
                .ShouldBe("[Untitled]", $"The default value for {nameof(WindowPaneViewModel.Title)} should be correct");

            Guid.TryParse(viewModel.Id, out _)
                .ShouldBeTrue($"The default value for {nameof(WindowPaneViewModel.Id)} should be correct");
        }

        [Fact]
        public void Context_AssignmentPreservesValue()
        {
            WindowPaneViewModel viewModel = new();
            Object content = new { Message = "Hello" };
            viewModel.Context = content;

            viewModel.Context
                .ShouldBe(content, $"Assignment of {nameof(viewModel.Context)} should preserve the value set");
        }

        [Fact]
        public void FloatCommand_ShouldRaiseFloatRequested()
        {
            WindowPaneViewModel pane = new();
            PaneFloatRequestedEventArgs? receivedArgs = null;
            pane.FloatRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = pane.FloatCommand.CanExecute(null);
            pane.FloatCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(pane.FloatCommand)} should be executable");

            receivedArgs
                .ShouldNotBeNull($"{nameof(pane.FloatRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(pane, $"{nameof(PaneFloatRequestedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
        }

        [Fact]
        public void Id_AssignmentPreservesValue()
        {
            String id = "custom-pane-id";
            WindowPaneViewModel viewModel = new() { Id = id };
            viewModel.Id
                .ShouldBe(id, $"Assignment of {nameof(viewModel.Id)} should preserve the value set");
        }

        [Fact]
        public void MaximizeCommand_ShouldRaiseMaximizeRequested()
        {
            WindowPaneViewModel pane = new();
            PaneMaximizeRequestedEventArgs? receivedArgs = null;
            pane.MaximizeRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = pane.MaximizeCommand.CanExecute(null);
            pane.MaximizeCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(pane.MaximizeCommand)} should be executable");

            receivedArgs
                .ShouldNotBeNull($"{nameof(pane.MaximizeRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(pane, $"{nameof(PaneMaximizeRequestedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
        }

        [Fact]
        public void Title_AssignmentPreservesValue()
        {
            String title = "Pane Title";
            WindowPaneViewModel viewModel = new() { Title = title };

            viewModel.Title
                .ShouldBe(title, $"Assignment of {nameof(viewModel.Title)} should preserve the value set");
        }

        [Fact]
        public void Window_DefaultsToNull()
        {
            WindowPaneViewModel viewModel = new();
            viewModel.Window
                .ShouldBeNull($"{nameof(WindowPaneViewModel.Window)} should be null until the pane is added to a window");
        }

        [Fact]
        public void Window_AssignmentPreservesValue()
        {
            WindowPaneViewModel viewModel = new();
            WorkspaceWindowViewModel window = new();
            viewModel.Window = window;

            viewModel.Window
                .ShouldBe(window, $"Assignment of {nameof(viewModel.Window)} should preserve the value set");
        }
    }
}
