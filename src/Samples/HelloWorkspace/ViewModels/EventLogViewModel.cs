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
        /// <param name="managers">The <see cref="WorkspaceManager"/> instances whose events are logged.</param>
        public EventLogViewModel(params WorkspaceManager[] managers)
        {
            ArgumentNullException.ThrowIfNull(managers);

            foreach (WorkspaceManager manager in managers)
            {
                ArgumentNullException.ThrowIfNull(manager);
                this.Subscribe(manager);
            }
        }

        /// <summary>Gets the most recent log lines, with the newest line last.</summary>
        public ObservableCollection<String> Lines { get; } = [];

        /// <summary>
        /// Subscribes to every event raised by the specified manager.
        /// </summary>
        /// <param name="manager">The <see cref="WorkspaceManager"/> whose events are logged.</param>
        private void Subscribe(WorkspaceManager manager)
        {
            // Pane events.
            manager.PaneClosed += (sender, e) => this.Log("Pane", "Closed", e.Pane.Id);
            manager.PaneClosing += (sender, e) => this.Log("Pane", "Closing", e.Pane.Id);
            manager.PaneFloatRequested += (sender, e) => this.Log("Pane", "FloatRequested", e.Pane.Id);
            manager.PaneMoved += (sender, e) => this.Log("Pane", "Moved", e.Pane.Id);
            manager.PaneMoving += (sender, e) => this.Log("Pane", "Moving", e.Pane.Id);
            manager.PaneMaximized += (sender, e) => this.Log("Pane", "Maximized", e.Pane.Id);
            manager.PaneMaximizing += (sender, e) => this.Log("Pane", "Maximizing", e.Pane.Id);
            manager.PaneMinimized += (sender, e) => this.Log("Pane", "Minimized", e.Pane.Id);
            manager.PaneMinimizing += (sender, e) => this.Log("Pane", "Minimizing", e.Pane.Id);
            manager.PaneRestored += (sender, e) => this.Log("Pane", "Restored", e.Pane.Id);
            manager.PaneRestoring += (sender, e) => this.Log("Pane", "Restoring", e.Pane.Id);
            manager.PaneResized += (sender, e) => this.Log("Pane", "Resized", e.Pane.Id);
            manager.PaneResizing += (sender, e) => this.Log("Pane", "Resizing", e.Pane.Id);
            manager.PaneStacked += (sender, e) => this.Log("Pane", "Stacked", e.Pane.Id);
            manager.PaneStacking += (sender, e) => this.Log("Pane", "Stacking", e.Pane.Id);
            manager.PaneUnstacked += (sender, e) => this.Log("Pane", "Unstacked", e.Pane.Id);
            manager.PaneUnstacking += (sender, e) => this.Log("Pane", "Unstacking", e.Pane.Id);

            // Window events.
            manager.WindowActivated += (sender, e) => this.Log("Window", "Activated", e.Window.Id);
            manager.WindowActivating += (sender, e) => this.Log("Window", "Activating", e.Window.Id);
            manager.WindowAttachRequested += (sender, e) => this.Log("Window", "AttachRequested", e.Window.Id);
            manager.WindowClosed += (sender, e) => this.Log("Window", "Closed", e.Window.Id);
            manager.WindowClosing += (sender, e) => this.Log("Window", "Closing", e.Window.Id);
            manager.WindowCreated += (sender, e) => this.Log("Window", "Created", e.Window.Id);
            manager.WindowHidden += (sender, e) => this.Log("Window", "Hidden", e.Window.Id);
            manager.WindowHiding += (sender, e) => this.Log("Window", "Hiding", e.Window.Id);
            manager.WindowMaximized += (sender, e) => this.Log("Window", "Maximized", e.Window.Id);
            manager.WindowMaximizing += (sender, e) => this.Log("Window", "Maximizing", e.Window.Id);
            manager.WindowMinimized += (sender, e) => this.Log("Window", "Minimized", e.Window.Id);
            manager.WindowMinimizing += (sender, e) => this.Log("Window", "Minimizing", e.Window.Id);
            manager.WindowMoved += (sender, e) => this.Log("Window", "Moved", e.Window.Id);
            manager.WindowMoveRequested += (sender, e) => this.Log("Window", "MoveRequested", e.Window.Id);
            manager.WindowMoving += (sender, e) => this.Log("Window", "Moving", e.Window.Id);
            manager.WindowResized += (sender, e) => this.Log("Window", "Resized", e.Window.Id);
            manager.WindowResizeRequested += (sender, e) => this.Log("Window", "ResizeRequested", e.Window.Id);
            manager.WindowResizing += (sender, e) => this.Log("Window", "Resizing", e.Window.Id);
            manager.WindowRestored += (sender, e) => this.Log("Window", "Restored", e.Window.Id);
            manager.WindowRestoring += (sender, e) => this.Log("Window", "Restoring", e.Window.Id);
            manager.WindowShowing += (sender, e) => this.Log("Window", "Showing", e.Window.Id);
            manager.WindowShown += (sender, e) => this.Log("Window", "Shown", e.Window.Id);
            manager.WindowStacked += (sender, e) => this.Log("Window", "Stacked", e.Window.Id);
            manager.WindowStacking += (sender, e) => this.Log("Window", "Stacking", e.Window.Id);
            manager.WindowStackRequested += (sender, e) => this.Log("Window", "StackRequested", e.Window.Id);
            manager.WindowUnstacked += (sender, e) => this.Log("Window", "Unstacked", e.Window.Id);
            manager.WindowUnstacking += (sender, e) => this.Log("Window", "Unstacking", e.Window.Id);
            manager.WindowUnstackRequested += (sender, e) => this.Log("Window", "UnstackRequested", e.Window.Id);

            // Layout events.
            manager.LayoutChanged += (sender, e) => this.Log("Layout", "Changed");
        }

        /// <summary>
        /// Appends a log line in the format
        /// <c>[timestamp] [category][verb] id</c>, trimming the collection to the
        /// most recent <see cref="MaxLines"/> lines.
        /// </summary>
        /// <param name="category">The event category: Pane, Window, or Layout.</param>
        /// <param name="verb">The event verb, for example Activated or Closing.</param>
        /// <param name="id">The pane or window id from the event args, if present.</param>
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
