// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.Services;
using Meringue.Workspaces.UnitTests;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class WorkspaceControlTests
    {
        [AvaloniaFact]
        public void FloatItem_FloatsWindowInPrimaryWorkspace()
        {
            Window window = new();

            WindowPaneViewModel item = new()
            {
                Id = "item1",
                Title = "Item 1",
                Context = new Object(),
            };

            WorkspaceManager controlManager = MakeRoot();
            WorkspaceControl control = new()
            {
                DataContext = controlManager,
            };

            controlManager.AddItem(item);

            control.ApplyTemplate();

            Dispatcher.UIThread.RunJobs();

            window.Content = control;
            window.Show();

            controlManager.FindWindowContainingItem(item)
                .ShouldNotBeNull($"Sanity: '{nameof(item)}' should initially be in the manager.");

            controlManager.FloatItem(item, null, null);
            Dispatcher.UIThread.RunJobs();

            // Assert
            WorkspaceWindowViewModel? floatedWindow = controlManager.FindWindowContainingItem(item);
            floatedWindow.ShouldNotBeNull($"'{nameof(item)}' should remain in the manager when floated.");
            floatedWindow.IsFloating.ShouldBeTrue($"'{nameof(WorkspaceWindowViewModel.IsFloating)}' should be set when the window is floated.");

            controlManager.FloatingWindows.Contains(floatedWindow)
                .ShouldBeTrue($"'{nameof(item)}'s window should be in {nameof(WorkspaceManager.FloatingWindows)}.");
        }

        [AvaloniaFact]
        public void ManagerProperty_UpdatesWorkspaceBinding()
        {
            WorkspaceManager manager = new();
            WorkspaceControl control = new()
            {
                Manager = manager,
            };

            WorkspaceManager? boundManager = control.Manager;

            // Assert
            boundManager
                .ShouldBe(manager, $"{nameof(WorkspaceControl.Manager)} should reflect the assigned {nameof(WorkspaceManager)}.");
        }

        private static WorkspaceManager MakeRoot()
        {
            WorkspaceManager control = new();
            control.WindowManager = new WindowManager(new TestWindowFactory());
            return control;
        }
    }
}
