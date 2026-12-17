// Copyright (C) Scott Kupec. All rights reserved.

using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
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
            this.WorkspaceManager = WindowManagerBuilder.Workspace(
                WindowManagerBuilder.Window(
                    "hello",
                    0.05,
                    0.05,
                    0.4,
                    0.4,
                    WindowManagerBuilder.Item(
                        id: "hello-id",
                        title: "Hello Item",
                        context: new TextBlock { Text = "Hello", Margin = new Thickness(8) })),
                WindowManagerBuilder.Window(
                    "dock",
                    0.5,
                    0.5,
                    0.4,
                    0.4,
                    WindowManagerBuilder.Item(
                        id: "workspace-id",
                        title: "Workspace Item",
                        context: new TextBlock { Text = "Workspace", Margin = new Thickness(8) })));
        }

        /// <summary>Gets the <see cref="WorkspaceManager"/> managing the dock control instance.</summary>
        public WorkspaceManager WorkspaceManager { get; }
    }
}
