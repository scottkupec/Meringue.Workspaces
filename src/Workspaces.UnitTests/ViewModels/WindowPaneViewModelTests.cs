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
            WindowPaneViewModel item = new() { DisableClose = true };
            Boolean eventRaised = false;

            item.CloseRequested += (_, _) => eventRaised = true;

            Boolean canExecute = item.CloseCommand.CanExecute(null);
            item.CloseCommand.Execute(null);

            canExecute
                .ShouldBeFalse($"{nameof(item.CloseCommand)} should not be executable when {nameof(item.DisableClose)} is true");

            eventRaised
                .ShouldBeFalse($"{nameof(item.CloseRequested)} event should not be raised");
        }

        [Fact]
        public void CloseCommand_ShouldRaiseCloseRequestedWhenDisableCloseIsFalse()
        {
            WindowPaneViewModel item = new() { DisableClose = false };
            PaneCloseRequestedEventArgs? receivedArgs = null;

            item.CloseRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = item.CloseCommand.CanExecute(null);
            item.CloseCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(item.CloseCommand)} should be executable when {nameof(item.DisableClose)} is false");

            receivedArgs
                .ShouldNotBeNull($"{nameof(item.CloseRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(item, $"{nameof(PaneClosedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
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
            WindowPaneViewModel item = new();
            PaneFloatRequestedEventArgs? receivedArgs = null;

            item.FloatRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = item.FloatCommand.CanExecute(null);
            item.FloatCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(item.FloatCommand)} should be executable");

            receivedArgs
                .ShouldNotBeNull($"{nameof(item.FloatRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(item, $"{nameof(PaneFloatRequestedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
        }

        [Fact]
        public void HideCommand_ShouldNotExecuteWhenDisableHideIsTrue()
        {
            WindowPaneViewModel item = new() { DisableHide = true };
            Boolean eventRaised = false;

            item.HideRequested += (_, _) => eventRaised = true;

            Boolean canExecute = item.HideCommand.CanExecute(null);
            item.HideCommand.Execute(null);

            canExecute
                .ShouldBeFalse($"{nameof(item.HideCommand)} should not be executable when {nameof(item.DisableHide)} is true");

            eventRaised
                .ShouldBeFalse($"{nameof(item.HideRequested)} event should not be raised");
        }

        [Fact]
        public void HideCommand_ShouldRaiseHideRequestedWhenDisableHideIsFalse()
        {
            WindowPaneViewModel item = new() { DisableHide = false };
            PaneHideRequestedEventArgs? receivedArgs = null;

            item.HideRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = item.HideCommand.CanExecute(null);
            item.HideCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(item.HideCommand)} should be executable when {nameof(item.DisableHide)} is false");

            receivedArgs
                .ShouldNotBeNull($"{nameof(item.HideRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(item, $"{nameof(PaneHideRequestedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
        }

        [Fact]
        public void Id_AssignmentPreservesValue()
        {
            String id = "custom-item-id";

            WindowPaneViewModel viewModel = new()
            {
                Id = id,
            };

            viewModel.Id
                .ShouldBe(id, $"Assignment of {nameof(viewModel.Id)} should preserve the value set");
        }

        [Fact]
        public void MaximizeCommand_ShouldNotExecuteWhenDisableMaximizeIsTrue()
        {
            WindowPaneViewModel item = new() { DisableMaximize = true };
            Boolean eventRaised = false;

            item.MaximizeRequested += (_, _) => eventRaised = true;

            Boolean canExecute = item.MaximizeCommand.CanExecute(null);
            item.MaximizeCommand.Execute(null);

            canExecute
                .ShouldBeFalse($"{nameof(item.MaximizeCommand)} should not be executable when {nameof(item.DisableMaximize)} is true");

            eventRaised
                .ShouldBeFalse($"{nameof(item.MaximizeRequested)} event should not be raised");
        }

        [Fact]
        public void MaximizeCommand_ShouldRaiseMaximizeRequestedWhenDisableMaximizeIsFalse()
        {
            WindowPaneViewModel item = new() { DisableMaximize = false };
            PaneMaximizeRequestedEventArgs? receivedArgs = null;

            item.MaximizeRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = item.MaximizeCommand.CanExecute(null);
            item.MaximizeCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(item.MaximizeCommand)} should be executable when {nameof(item.DisableMaximize)} is false");

            receivedArgs
                .ShouldNotBeNull($"{nameof(item.MaximizeRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(item, $"{nameof(PaneMaximizeRequestedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
        }

        [Fact]
        public void Window_DefaultsToNull()
        {
            WindowPaneViewModel viewModel = new();

            viewModel.Window
                .ShouldBeNull($"{nameof(WindowPaneViewModel.Window)} should be null until the item is added to a window");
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

        [Fact]
        public void ShowCommand_ShouldRaiseShowRequested()
        {
            WindowPaneViewModel item = new();
            PaneShowRequestedEventArgs? receivedArgs = null;

            item.ShowRequested += (_, args) => receivedArgs = args;

            Boolean canExecute = item.ShowCommand.CanExecute(null);
            item.ShowCommand.Execute(null);

            canExecute
                .ShouldBeTrue($"{nameof(item.ShowCommand)} should be executable");

            receivedArgs
                .ShouldNotBeNull($"{nameof(item.ShowRequested)} event should be raised");

            receivedArgs.Pane
                .ShouldBe(item, $"{nameof(PaneShowRequestedEventArgs)} should reference the correct {nameof(WindowPaneViewModel)}");
        }

        [Fact]
        public void Title_AssignmentPreservesValue()
        {
            String title = "Item Title";

            WindowPaneViewModel viewModel = new()
            {
                Title = title,
            };

            viewModel.Title
                .ShouldBe(title, $"Assignment of {nameof(viewModel.Title)} should preserve the value set");
        }
    }
}
