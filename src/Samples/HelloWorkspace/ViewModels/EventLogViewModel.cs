// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Meringue.Workspaces.Managers;

namespace HelloWorkspace.ViewModels
{
    /// <summary>
    /// A view model that subscribes to all <see cref="WorkspaceManager"/> events and
    /// displays them as a rolling log of the most recent lines.
    /// </summary>
    public class EventLogViewModel : ObservableObject
    {
        /// <summary>The maximum number of log lines to retain.</summary>
        private const Int32 MaxLines = 100;

        /// <summary>
        /// Initializes a new instance of the <see cref="EventLogViewModel"/> class.
        /// </summary>
        /// <param name="manager">The <see cref="WorkspaceManager"/> whose events are logged.</param>
        public EventLogViewModel(WorkspaceManager manager)
        {
            ArgumentNullException.ThrowIfNull(manager);
            this.Manager = manager;
            this.Subscribe();
        }

        /// <summary>Gets the most recent log lines, with the newest line last.</summary>
        public ObservableCollection<String> Lines { get; } = [];

        /// <summary>Gets the <see cref="WorkspaceManager"/> whose events are logged.</summary>
        private WorkspaceManager Manager { get; }

        /// <summary>Subscribes to every event raised by the <see cref="Manager"/>.</summary>
        private void Subscribe()
        {
            // Pane events.
            this.Manager.ItemActivated += (sender, e) => this.Log("Pane", "Activated", e.Pane.Id);
            this.Manager.ItemActivating += (sender, e) => this.Log("Pane", "Activating", e.Pane.Id);
            this.Manager.ItemClosed += (sender, e) => this.Log("Pane", "Closed", e.Pane.Id);
            this.Manager.ItemClosing += (sender, e) => this.Log("Pane", "Closing", e.Pane.Id);
            this.Manager.ItemHidden += (sender, e) => this.Log("Pane", "Hidden", e.Pane.Id);
            this.Manager.ItemHiding += (sender, e) => this.Log("Pane", "Hiding", e.Pane.Id);
            this.Manager.ItemMoved += (sender, e) => this.Log("Pane", "Moved", e.Pane.Id);
            this.Manager.ItemMoving += (sender, e) => this.Log("Pane", "Moving", e.Pane.Id);
            this.Manager.ItemShown += (sender, e) => this.Log("Pane", "Shown", e.Pane.Id);
            this.Manager.ItemShowing += (sender, e) => this.Log("Pane", "Showing", e.Pane.Id);
            this.Manager.ItemMinimizing += (sender, e) => this.Log("Pane", "Minimizing", e.Pane.Id);
            this.Manager.ItemMinimized += (sender, e) => this.Log("Pane", "Minimized", e.Pane.Id);
            this.Manager.ItemMaximizing += (sender, e) => this.Log("Pane", "Maximizing", e.Pane.Id);
            this.Manager.ItemMaximized += (sender, e) => this.Log("Pane", "Maximized", e.Pane.Id);
            this.Manager.ItemRestoring += (sender, e) => this.Log("Pane", "Restoring", e.Pane.Id);
            this.Manager.ItemRestored += (sender, e) => this.Log("Pane", "Restored", e.Pane.Id);
            this.Manager.ItemResizing += (sender, e) => this.Log("Pane", "Resizing", e.Pane.Id);
            this.Manager.ItemResized += (sender, e) => this.Log("Pane", "Resized", e.Pane.Id);
            this.Manager.ItemStacking += (sender, e) => this.Log("Pane", "Stacking", e.Pane.Id);
            this.Manager.ItemStacked += (sender, e) => this.Log("Pane", "Stacked", e.Pane.Id);
            this.Manager.ItemUnstacking += (sender, e) => this.Log("Pane", "Unstacking", e.Pane.Id);
            this.Manager.ItemUnstacked += (sender, e) => this.Log("Pane", "Unstacked", e.Pane.Id);
            this.Manager.ItemFloatRequested += (sender, e) => this.Log("Pane", "FloatRequested", e.Pane.Id);

            // Window events.
            this.Manager.WindowCreated += (sender, e) => this.Log("Window", "Created", e.Window.Id);
            this.Manager.WindowClosing += (sender, e) => this.Log("Window", "Closing", e.Window.Id);
            this.Manager.WindowClosed += (sender, e) => this.Log("Window", "Closed", e.Window.Id);
            this.Manager.WindowActivating += (sender, e) => this.Log("Window", "Activating", e.Window.Id);
            this.Manager.WindowActivated += (sender, e) => this.Log("Window", "Activated", e.Window.Id);
            this.Manager.WindowMinimizing += (sender, e) => this.Log("Window", "Minimizing", e.Window.Id);
            this.Manager.WindowMinimized += (sender, e) => this.Log("Window", "Minimized", e.Window.Id);
            this.Manager.WindowMaximizing += (sender, e) => this.Log("Window", "Maximizing", e.Window.Id);
            this.Manager.WindowMaximized += (sender, e) => this.Log("Window", "Maximized", e.Window.Id);
            this.Manager.WindowRestoring += (sender, e) => this.Log("Window", "Restoring", e.Window.Id);
            this.Manager.WindowRestored += (sender, e) => this.Log("Window", "Restored", e.Window.Id);
            this.Manager.WindowMoving += (sender, e) => this.Log("Window", "Moving", e.Window.Id);
            this.Manager.WindowMoved += (sender, e) => this.Log("Window", "Moved", e.Window.Id);
            this.Manager.WindowResizing += (sender, e) => this.Log("Window", "Resizing", e.Window.Id);
            this.Manager.WindowResized += (sender, e) => this.Log("Window", "Resized", e.Window.Id);
            this.Manager.WindowAttachRequested += (sender, e) => this.Log("Window", "AttachRequested", e.Window.Id);
            this.Manager.WindowUnstackRequested += (sender, e) => this.Log("Window", "UnstackRequested", e.Window.Id);
            this.Manager.WindowStackRequested += (sender, e) => this.Log("Window", "StackRequested", e.Window.Id);
            this.Manager.WindowMoveRequested += (sender, e) => this.Log("Window", "MoveRequested", e.Window.Id);
            this.Manager.WindowResizeRequested += (sender, e) => this.Log("Window", "ResizeRequested", e.Window.Id);
            this.Manager.WindowStacking += (sender, e) => this.Log("Window", "Stacking", e.Window.Id);
            this.Manager.WindowStacked += (sender, e) => this.Log("Window", "Stacked", e.Window.Id);
            this.Manager.WindowUnstacking += (sender, e) => this.Log("Window", "Unstacking", e.Window.Id);
            this.Manager.WindowUnstacked += (sender, e) => this.Log("Window", "Unstacked", e.Window.Id);
            this.Manager.WindowHiding += (sender, e) => this.Log("Window", "Hiding", e.Window.Id);
            this.Manager.WindowHidden += (sender, e) => this.Log("Window", "Hidden", e.Window.Id);
            this.Manager.WindowShowing += (sender, e) => this.Log("Window", "Showing", e.Window.Id);
            this.Manager.WindowShown += (sender, e) => this.Log("Window", "Shown", e.Window.Id);

            // Layout events.
            this.Manager.LayoutChanged += (sender, e) => this.Log("Layout", "Changed");
        }

        /// <summary>
        /// Appends a log line in the format
        /// <c>[timestamp] [category][verb] id</c>, trimming the collection to the
        /// most recent <see cref="MaxLines"/> lines.
        /// </summary>
        /// <param name="category">The event category: Pane, Window, or Layout.</param>
        /// <param name="verb">The event verb, for example Activated or Closing.</param>
        /// <param name="id">The item or window id from the event args, if present.</param>
        private void Log(String category, String verb, String? id = null)
        {
            String timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
            String line = id is null
                ? $"[{timestamp}] [{category}][{verb}]"
                : $"[{timestamp}] [{category}][{verb}] {id}";

            this.Lines.Add(line);

            while (this.Lines.Count > MaxLines)
            {
                this.Lines.RemoveAt(0);
            }
        }
    }
}
