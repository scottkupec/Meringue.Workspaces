// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
        /// Gets the dock control manager.
        /// </summary>
        public WorkspaceManager WorkspaceManager { get; }

        /// <summary>
        /// Gets "Now" as a string because I was tired of copying the full format around.
        /// </summary>
        private static String Now => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.CurrentCulture);

        /// <summary>
        /// Builds the initial layout.
        /// </summary>
        /// <returns>The dock control manager.</returns>
        private static WorkspaceManager BuildLayoutRoot()
        {
            // Create the dock control manager.
            WorkspaceManager layout = new();

            // Add an item to the left panel
            _ = layout.AddItem(
                new WindowPaneViewModel()
                {
                    Id = "1",
                    Title = "Left Item",
                    Context = new TextBlock { Text = "Left" },
                },
                preferredTabPanelId: "left");

            WindowPaneViewModel? cantCloseTool = layout.AddItem(
                new WindowPaneViewModel()
                {
                    Id = "2",
                    Title = "Center Item",
                    Context = new TextBlock { Text = "Center" },
                },
                preferredTabPanelId: "center");

            cantCloseTool!.DisableClose = true;
            cantCloseTool!.DisableHide = true;

            // Add two items to the right tab panel and stack them
            _ = layout.AddItem(
                new WindowPaneViewModel()
                {
                    Id = "3",
                    Title = "Right Item 1",
                    Context = new TextBlock { Text = "Right 1" },
                },
                preferredTabPanelId: "right");

            _ = layout.AddItem(
                new WindowPaneViewModel()
                {
                    Id = "4",
                    Title = "Right Item 2",
                    Context = new TextBlock { Text = "Right 2" },
                },
                preferredTabPanelId: "right");

            return layout;
        }

        /// <summary>
        /// Adds a new item to demonstrate layout changes.
        /// </summary>
        [RelayCommand]
        private void AddItem()
        {
            WindowPaneViewModel? newItem = this.WorkspaceManager.AddItem(
                new CustomToolViewModel()
                {
                    Id = $"item_{DateTime.Now.Ticks}",
                    Title = "New Item",
                    Context = new TextBlock { Text = $"Added item at {MainWindowViewModel.Now}" },
                },
                preferredTabPanelId: "right");

            this.StatusMessage = $"[{MainWindowViewModel.Now}] Added new item: {newItem?.Title}";
        }

        /// <summary>
        /// Handles items collection changes in the workspace.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="NotifyCollectionChangedEventArgs"/> for the event.</param>
        private void OnItemsChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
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

            this.StatusMessage = $"[{MainWindowViewModel.Now}] Items collection changed: {action} {eventArgs.NewItems?.Count ?? eventArgs.OldItems?.Count} item(s)";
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
            // Subscribe to the ItemsChanged event on the manager
            this.WorkspaceManager.ItemsChanged += this.OnItemsChanged;
            this.WorkspaceManager.PropertyChanged += this.OnManagerPropertyChanged;

            this.StatusMessage = $"[{MainWindowViewModel.Now}] Monitoring layout changes...";
        }
    }
}
