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

            // The geometry below is expressed in workspace-relative ratios.
            this.WorkspaceManager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "main",
                    WorkspaceBuilder.Position(null, 187.0 / 600.0),
                    WorkspaceBuilder.Size(null, null),
                    WorkspaceBuilder.Pane(
                        id: "main-id",
                        title: "Main",
                        context: eventLog)),
                WorkspaceBuilder.Window(
                    "right",
                    WorkspaceBuilder.Position(540.0 / 1080.0, null),
                    WorkspaceBuilder.Size(162.0 / 600.0, null),
                    WorkspaceBuilder.Pane(
                        id: "right-id",
                        title: "Right",
                        context: new TextBlock { Text = "Right", Margin = new Thickness(8) })),
                WorkspaceBuilder.Window(
                    "left",
                    WorkspaceBuilder.Position(null, null),
                    WorkspaceBuilder.Size(164.0 / 600.0, 532.0 / 1080.0),
                    WorkspaceBuilder.Pane(
                        id: "left-id",
                        title: "Left",
                        context: new TextBlock { Text = "Left", Margin = new Thickness(8) })));

            // A second, independent workspace beside the first. Windows can be dragged from one
            // workspace to the other by their title bar; the event log shows the transfer.
            this.WorkspaceManagerToo = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "secondary",
                    WorkspaceBuilder.Position(0.05, 0.05),
                    WorkspaceBuilder.Size(0.4, 0.4),
                    WorkspaceBuilder.Pane(
                        id: "secondary-id",
                        title: "Secondary Pane",
                        context: new TextBlock { Text = "This is in a second workspace", Margin = new Thickness(8) })));

            eventLog.DataContext = new EventLogViewModel(this.WorkspaceManager, this.WorkspaceManagerToo);
        }

        /// <summary>Gets the <see cref="WorkspaceManager"/> managing the control instance.</summary>
        public WorkspaceManager WorkspaceManager { get; }

        /// <summary>Gets the second <see cref="WorkspaceManager"/> managing the control instance.</summary>
        public WorkspaceManager WorkspaceManagerToo { get; }
    }
}
