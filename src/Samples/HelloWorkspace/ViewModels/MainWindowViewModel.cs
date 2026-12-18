// Copyright (C) Scott Kupec. All rights reserved.

using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using HelloWorkspace.Controls;
using Meringue.Workspaces;
using Meringue.Workspaces.Managers;

namespace HelloWorkspace.ViewModels
{
    /// <summary>
    /// The main view model that controls which view is currently displayed in the application.
    /// </summary>
    public partial class MainWindowViewModel : ObservableObject
    {
        /// <summary>Initializes a new instance of the <see cref="MainWindowViewModel"/> class.</summary>
        public MainWindowViewModel()
        {
            EventLogControl eventLog = new();
            this.WorkspaceManager = WindowManagerBuilder.Workspace(
                WindowManagerBuilder.Window(
                    "hello",
                    0.05,
                    0.05,
                    0.4,
                    0.4,
                    WindowManagerBuilder.Pane(
                        id: "hello-id",
                        title: "Hello Item",
                        context: new TextBlock { Text = "Hello", Margin = new Thickness(8) })),
                WindowManagerBuilder.Window(
                    "workspace",
                    0.5,
                    0.5,
                    0.4,
                    0.4,
                    WindowManagerBuilder.Pane(
                        id: "workspace-id",
                        title: "Workspace Item",
                        context: new TextBlock { Text = "Workspace", Margin = new Thickness(8) })),
                WindowManagerBuilder.Window(
                    "events",
                    0.05,
                    0.5,
                    0.4,
                    0.4,
                    WindowManagerBuilder.Pane(
                        id: "events-id",
                        title: "Event Log",
                        context: eventLog)));

            eventLog.DataContext = new EventLogViewModel(this.WorkspaceManager);
        }

        /// <summary>Gets the <see cref="WorkspaceManager"/> managing the control instance.</summary>
        public WorkspaceManager WorkspaceManager { get; }
    }
}
