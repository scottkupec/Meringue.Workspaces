// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Meringue.Workspaces;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;

namespace LayoutMonitor.ViewModels
{
    /// <summary>
    /// The main view model that controls which view is currently displayed in the application.
    /// </summary>
    public partial class MainWindowViewModel : ObservableObject
    {
        /// <summary>
        /// Gets or sets the status message showing layout changes.
        /// </summary>
        [ObservableProperty]
        private String statusMessage = $"[{MainWindowViewModel.Now}] Layout monitoring initialized";

        /// <summary>Initializes a new instance of the <see cref="MainWindowViewModel"/> class.</summary>
        public MainWindowViewModel()
        {
            this.WorkspaceManager = BuildLayoutRoot();

            // Subscribe to layout change events
            this.SetupLayoutMonitoring();
        }

        /// <summary>
        /// Gets the workspace manager.
        /// </summary>
        public WorkspaceManager WorkspaceManager { get; }

        /// <summary>
        /// Gets "Now" as a string because I was tired of copying the full format around.
        /// </summary>
        private static String Now => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.CurrentCulture);

        /// <summary>
        /// Builds the initial layout.
        /// </summary>
        /// <returns>The workspace manager.</returns>
        private static WorkspaceManager BuildLayoutRoot()
        {
            WindowPaneViewModel? cantCloseTool = new()
            {
                Id = "2",
                Title = "Center Pane",
                Context = new TextBlock { Text = "Center (Close disabled)" },
            };

            cantCloseTool.DisableClose = true;

            return WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    id: "left",
                    WorkspaceBuilder.Position(0, 0.1),
                    WorkspaceBuilder.Size(0.25, 0.25),
                    WorkspaceBuilder.Pane(
                        context: new TextBlock { Text = "Left Pane" },
                        id: "1",
                        title: "Left Pane")),
                WorkspaceBuilder.Window(
                    id: "center",
                    WorkspaceBuilder.Position(0.25, 0),
                    WorkspaceBuilder.Size(0.5, 0.5),
                    cantCloseTool),
                WorkspaceBuilder.Window(
                    id: "right",
                    WorkspaceBuilder.Position(0.75, 0.25),
                    WorkspaceBuilder.Size(0.25, 0.25),
                    WorkspaceBuilder.Pane(
                        context: new TextBlock { Text = "Right Pane 1" },
                        id: "3",
                        title: "Right Pane 1"),
                    WorkspaceBuilder.Pane(
                        context: new TextBlock { Text = "Right Pane 2" },
                        id: "4",
                        title: "Right Pane 2")));
        }

        /// <summary>
        /// Adds a new pane to demonstrate layout changes.
        /// </summary>
        [RelayCommand]
        private void AddPane()
        {
            WindowPaneViewModel newPane = new CustomToolViewModel()
            {
                Id = $"pane_{DateTime.Now.Ticks}",
                Title = "New Pane",
                Context = new TextBlock { Text = $"Added pane at {MainWindowViewModel.Now}" },
            };

            WorkspaceWindowViewModel? target = this.WorkspaceManager.FindWindow("right") ?? this.WorkspaceManager.CascadeWindows();
            target.AddTab(newPane);

            this.StatusMessage = $"[{MainWindowViewModel.Now}] Added new pane: {newPane.Title}";
        }

        /// <summary>
        /// Handles windows collection changes in the workspace.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="NotifyCollectionChangedEventArgs"/> for the event.</param>
        private void OnWindowsChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            String action = eventArgs.Action switch
            {
                NotifyCollectionChangedAction.Add => "Added",
                NotifyCollectionChangedAction.Remove => "Removed",
                NotifyCollectionChangedAction.Replace => "Replaced",
                NotifyCollectionChangedAction.Move => "Moved",
                NotifyCollectionChangedAction.Reset => "Reset",
                _ => "Unknown",
            };

            this.StatusMessage = $"[{MainWindowViewModel.Now}] Windows collection changed: {action} {eventArgs.NewItems?.Count ?? eventArgs.OldItems?.Count} window(s)";
        }

        /// <summary>
        /// Handles property changes on the manager.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="PropertyChangedEventArgs"/> for the event.</param>
        private void OnManagerPropertyChanged(Object? sender, PropertyChangedEventArgs eventArgs)
        {
            if (eventArgs.PropertyName == nameof(Meringue.Workspaces.Managers.WorkspaceManager.Windows))
            {
                this.StatusMessage = $"[{MainWindowViewModel.Now}] Windows collection changed";
            }
        }

        /// <summary>
        /// Sets up monitoring for layout changes.
        /// </summary>
        private void SetupLayoutMonitoring()
        {
            // Subscribe to the WindowsChanged event on the manager
            this.WorkspaceManager.WindowsChanged += this.OnWindowsChanged;
            this.WorkspaceManager.PropertyChanged += this.OnManagerPropertyChanged;

            this.StatusMessage = $"[{MainWindowViewModel.Now}] Monitoring layout changes...";
        }
    }
}
