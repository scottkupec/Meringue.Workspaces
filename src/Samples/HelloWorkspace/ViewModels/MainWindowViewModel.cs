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

            // The geometry below is expressed in workspace-relative ratios. The pixel values from
            // the design (a 1080x600 workspace) are converted to ratios here, since the
            // application is responsible for that conversion. A null coordinate or dimension is
            // "auto": an auto X/Y snaps to the nearest non-overlapping edge and an auto width/
            // height extends to the right/bottom edge of the workspace.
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
                    "room",
                    WorkspaceBuilder.Position(540.0 / 1080.0, null),
                    WorkspaceBuilder.Size(162.0 / 600.0, null),
                    WorkspaceBuilder.Pane(
                        id: "room-id",
                        title: "Room",
                        context: new TextBlock { Text = "Room", Margin = new Thickness(8) })),
                WorkspaceBuilder.Window(
                    "thoughts",
                    WorkspaceBuilder.Position(null, null),
                    WorkspaceBuilder.Size(164.0 / 600.0, 532.0 / 1080.0),
                    WorkspaceBuilder.Pane(
                        id: "thoughts-id",
                        title: "Thoughts",
                        context: new TextBlock { Text = "Thoughts", Margin = new Thickness(8) })));

            this.WorkspaceManagerToo = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "secondary",
                    WorkspaceBuilder.Position(0.05, 0.05),
                    WorkspaceBuilder.Size(0.4, 0.4),
                    WorkspaceBuilder.Pane(
                        id: "secondary-id",
                        title: "Secondary Pane",
                        context: new TextBlock { Text = "This is in a second workspace", Margin = new Thickness(8) })));

            eventLog.DataContext = new EventLogViewModel(this.WorkspaceManager);
        }

        /// <summary>Gets the <see cref="WorkspaceManager"/> managing the control instance.</summary>
        public WorkspaceManager WorkspaceManager { get; }

        /// <summary>Gets the second <see cref="WorkspaceManager"/> managing the control instance.</summary>
        public WorkspaceManager WorkspaceManagerToo { get; }
    }
}
