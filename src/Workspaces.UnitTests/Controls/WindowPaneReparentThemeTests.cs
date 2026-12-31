// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.Services;
using Meringue.Workspaces.UnitTests;
using Meringue.Workspaces.ViewModels;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    /// <summary>Regression tests verifying that window content remains templated after reparenting.</summary>
    /// <remarks>
    /// In Avalonia 12 a control's logical parent is only ever assigned while the control
    /// has no logical parent. When a <see cref="WorkspaceControl"/> is moved or an window is floated, the discarded
    /// <see cref="WorkspaceWindow"/> template instances still hold binding connections to the shared view models,
    /// and their ContentPresenters retain the logical parenting on hosted window content. That prevents lives hosts
    /// from reparenting the content. When the stale tree is detached the content is left with a broken parent chain
    /// which makes implicit theme lookup fail.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class WindowPaneReparentThemeTests
    {
        [AvaloniaFact]
        public void AttachWindow_ContentReparentsToCanvas()
        {
            TestVariables testVariables = new();

            TextBox textBox = new() { Text = "hello", };
            WindowPaneViewModel pane = new() { Id = "t1", Title = "Tab 1", Context = textBox, };

            testVariables.Manager.AddPane(pane);

            testVariables.MainWindow.Content = new WorkspaceControl
            {
                Manager = testVariables.Manager,
                DataContext = testVariables.Manager,
            };

            WindowPaneReparentThemeTests.LayoutWindow(testVariables.MainWindow);

            // Float the window, then re-attach it, and verify the content is reparented to the canvas.
            testVariables.Manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            FloatingWindowHost? floatWindow = testVariables.WindowFactory.LastCreated;
            floatWindow
                .ShouldNotBeNull($"{nameof(floatWindow)} should have been created.");

            WorkspaceWindowViewModel? window = floatWindow.DataContext as WorkspaceWindowViewModel;
            window
                .ShouldNotBeNull($"DataContext should be a {nameof(WorkspaceWindowViewModel)}.");

            WindowPaneReparentThemeTests.LayoutWindow(floatWindow);

            testVariables.Manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();

            window.IsFloating
                .ShouldBeFalse($"The {nameof(window.IsFloating)} should be false after re-attaching.");

            WindowPaneReparentThemeTests.LayoutWindow(testVariables.MainWindow);

            testVariables.MainWindow.GetSelfAndVisualDescendants().OfType<TextBox>().Count()
                .ShouldBe(
                    1,
                    $"{nameof(testVariables.MainWindow)} should host the {nameof(textBox)} content exactly once after re-attaching.");

            floatWindow.GetSelfAndVisualDescendants()
                .ShouldNotContain(
                    textBox,
                    $"{nameof(floatWindow)} should no longer host the {nameof(textBox)} content after re-attaching.");

            textBox.Template
                .ShouldNotBeNull($"{nameof(textBox)} should remain templated after re-attaching.");

            ((ILogical)textBox).IsAttachedToLogicalTree
                .ShouldBeTrue($"{nameof(textBox)} should remain in the logical tree after re-attaching.");
        }

        [AvaloniaFact]
        public void AttachWindow_SurvivesSynchronousLayoutPassDuringActivation()
        {
            TestVariables testVariables = new();

            TextBox textBox = new() { Text = "hello", };
            WindowPaneViewModel pane = new() { Id = "t1", Title = "Tab 1", Context = textBox, };

            testVariables.Manager.AddPane(pane);

            testVariables.MainWindow.Content = new WorkspaceControl
            {
                Manager = testVariables.Manager,
                DataContext = testVariables.Manager,
            };

            WindowPaneReparentThemeTests.LayoutWindow(testVariables.MainWindow);

            // Float the window and materialize the floating host's template so the pane content
            // is hosted by the host's ContentPresenter.
            testVariables.Manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            FloatingWindowHost? floatWindow = testVariables.WindowFactory.LastCreated;
            floatWindow
                .ShouldNotBeNull($"{nameof(floatWindow)} should have been created.");

            WorkspaceWindowViewModel? window = floatWindow.DataContext as WorkspaceWindowViewModel;
            window
                .ShouldNotBeNull($"DataContext should be a {nameof(WorkspaceWindowViewModel)}.");

            WindowPaneReparentThemeTests.LayoutWindow(floatWindow);

            // A WindowActivating subscriber that forces a synchronous layout pass (mirroring an
            // ItemsControl.ScrollIntoView in the sample) used to throw because the canvas's new
            // WorkspaceWindow template applied while the pane content still had a visual parent.
            testVariables.Manager.WindowActivating += (_, _) =>
            {
                WindowPaneReparentThemeTests.LayoutWindow(testVariables.MainWindow);
            };

            testVariables.Manager.AttachWindow(window);
            Dispatcher.UIThread.RunJobs();

            window.IsFloating
                .ShouldBeFalse($"The {nameof(window.IsFloating)} should be false after re-attaching.");

            testVariables.MainWindow.GetSelfAndVisualDescendants().OfType<TextBox>().Count()
                .ShouldBe(
                    1,
                    $"{nameof(testVariables.MainWindow)} should host the {nameof(textBox)} content exactly once after re-attaching.");

            textBox.Template
                .ShouldNotBeNull($"{nameof(textBox)} should remain templated after re-attaching.");
        }

        [AvaloniaFact]
        public void FloatWindow_ContentRemainsTemplated()
        {
            TestVariables testVariables = new();

            TextBox textBox = new() { Text = "hello", };
            WindowPaneViewModel pane = new() { Id = "t1", Title = "Tab 1", Context = textBox, };

            testVariables.Manager.AddPane(pane);

            testVariables.MainWindow.Content = new WorkspaceControl
            {
                Manager = testVariables.Manager,
                DataContext = testVariables.Manager,
            };

            WindowPaneReparentThemeTests.LayoutWindow(testVariables.MainWindow);

            testVariables.Manager.FloatWindow(pane, null, null);
            Dispatcher.UIThread.RunJobs();

            FloatingWindowHost? floatWindow = testVariables.WindowFactory.LastCreated;

            floatWindow
                .ShouldNotBeNull($"{nameof(floatWindow)} should have been created.");

            WorkspaceWindowViewModel? newWindow = floatWindow.DataContext as WorkspaceWindowViewModel;
            newWindow
                .ShouldNotBeNull($"DataContext should be a {nameof(WorkspaceWindowViewModel)}.");

            newWindow.Tabs
                .ShouldContain(pane, $"The pane should be in the {nameof(newWindow.Tabs)} of the floating window.");

            newWindow.IsFloating
                .ShouldBeTrue($"The {nameof(newWindow.IsFloating)} should be true for the floating window.");

            // Lay out the floating window so its template is materialized before inspecting the tree.
            WindowPaneReparentThemeTests.LayoutWindow(floatWindow);

            WorkspaceWindow? workspaceWindow = floatWindow.GetSelfAndVisualDescendants().OfType<WorkspaceWindow>().FirstOrDefault();
            workspaceWindow
                .ShouldNotBeNull($"{nameof(WorkspaceWindow)} should be in the floating window's visual tree.");

            floatWindow.GetSelfAndVisualDescendants().OfType<TextBox>().Count()
                .ShouldBe(1, $"{nameof(floatWindow)} should host the  {nameof(textBox)} content exactly once.");

            testVariables.MainWindow.GetSelfAndVisualDescendants()
                .ShouldNotContain(textBox, $"{nameof(testVariables.MainWindow)} should no longer host the {nameof(textBox)} content.");

            textBox.Template
                .ShouldNotBeNull($"{nameof(textBox)} should remain templated after floating.");

            ((ILogical)textBox).IsAttachedToLogicalTree
                .ShouldBeTrue($"{nameof(textBox)} should remain in the logical tree after floating.");
        }

        [AvaloniaFact]
        public void MoveWindow_ContentReparentsToTargetCanvas()
        {
            Window mainWindow = new() { Width = 800, Height = 600 };
            mainWindow.Show();

            WorkspaceManager source = new()
            {
                WindowManager = new WindowManager(new FloatingWindowFactory(mainWindow)),
            };
            WorkspaceManager target = new()
            {
                WindowManager = new WindowManager(new FloatingWindowFactory(mainWindow)),
            };

            TextBox textBox = new() { Text = "hello", };
            WindowPaneViewModel pane = new() { Id = "t1", Title = "Tab 1", Context = textBox, };
            _ = source.AddPane(pane);

            WorkspaceControl sourceControl = new() { Manager = source, DataContext = source };
            WorkspaceControl targetControl = new() { Manager = target, DataContext = target };
            Grid.SetColumn(targetControl, 1);

            mainWindow.Content = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,*"),
                Children = { sourceControl, targetControl },
            };

            WindowPaneReparentThemeTests.LayoutWindow(mainWindow);

            WorkspaceWindowViewModel? window = pane.Window;
            window
                .ShouldNotBeNull($"Sanity: the pane should be in a {nameof(pane.Window)}.");

            Boolean result = source.MoveWindow(window, target);
            result
                .ShouldBeTrue($"{nameof(WorkspaceManager.MoveWindow)} should succeed when moving to a second workspace.");

            Dispatcher.UIThread.RunJobs();

            WindowPaneReparentThemeTests.LayoutWindow(mainWindow);

            targetControl.GetSelfAndVisualDescendants().OfType<TextBox>().Count()
                .ShouldBe(1, $"The target {nameof(WorkspaceControl)} should host the {nameof(textBox)} content exactly once after the move.");

            sourceControl.GetSelfAndVisualDescendants()
                .ShouldNotContain(textBox, $"The source {nameof(WorkspaceControl)} should no longer host the {nameof(textBox)} content after the move.");

            textBox.Template
                .ShouldNotBeNull($"{nameof(textBox)} should remain templated after the move.");
        }

        private static void LayoutWindow(Window window)
        {
            Dispatcher.UIThread.RunJobs();
            Size size = new(800, 600);
            window.Measure(size);
            window.Arrange(new Rect(size));
            Dispatcher.UIThread.RunJobs();
        }

        private sealed class TestVariables
        {
            public TestVariables()
            {
                this.MainWindow = new() { Width = 800, Height = 600 };
                this.WindowFactory = new(this.MainWindow);
                this.Manager = new();
                this.Manager.WindowManager = new WindowManager(this.WindowFactory);
                this.MainWindow.Show();
            }

            public Window MainWindow { get; init; }

            public WorkspaceManager Manager { get; }

            public FloatingWindowFactory WindowFactory { get; }
        }

        private sealed class FloatingWindowFactory : IWindowFactory
        {
            private readonly Window owner;

            public FloatingWindowFactory(Window owner)
            {
                this.owner = owner;
            }

            public FloatingWindowHost? LastCreated { get; private set; }

            public IWindow MainWindow => new AvaloniaWindowAdapter(this.owner);

            public IWindow CreateWindow()
            {
                this.LastCreated = new FloatingWindowHost(this.owner);
                return new AvaloniaWindowAdapter(this.LastCreated);
            }
        }
    }
}
