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
            this.WorkspaceManager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "hello",
                    WorkspaceBuilder.Position(0.05, 0.05),
                    WorkspaceBuilder.Size(0.4, 0.4),
                    WorkspaceBuilder.Pane(
                        id: "hello-id",
                        title: "Hello Item",
                        context: new TextBlock { Text = "Hello", Margin = new Thickness(8) })),
                WorkspaceBuilder.Window(
                    "workspace",
                    WorkspaceBuilder.Position(0.5, 0.5),
                    WorkspaceBuilder.Size(0.4, 0.4),
                    WorkspaceBuilder.Pane(
                        id: "workspace-id",
                        title: "Workspace Item",
                        context: new TextBlock { Text = "Workspace", Margin = new Thickness(8) })),
                WorkspaceBuilder.Window(
                    "events",
                    WorkspaceBuilder.Position(0.05, 0.5),
                    WorkspaceBuilder.Size(0.4, 0.4),
                    WorkspaceBuilder.Pane(
                        id: "events-id",
                        title: "Event Log",
                        context: eventLog)));

            eventLog.DataContext = new EventLogViewModel(this.WorkspaceManager);
        }

        /// <summary>Gets the <see cref="WorkspaceManager"/> managing the control instance.</summary>
        public WorkspaceManager WorkspaceManager { get; }
    }
}
