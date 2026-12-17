// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Services
{
    /// <summary>
    /// Monitors a collection of <see cref="WorkspaceWindowViewModel"/> instances for
    /// <see cref="WindowPaneViewModel"/> instances being added to or removed from the windows'
    /// tab collections. Provides callbacks for hooking and unhooking individual panes.
    /// </summary>
    internal sealed class WindowMonitor
    {
        /// <summary>The collections of windows currently being monitored.</summary>
        private readonly HashSet<IReadOnlyList<WorkspaceWindowViewModel>> monitoredCollections = [];

        /// <summary>Initializes a new instance of the <see cref="WindowMonitor"/> class.</summary>
        /// <param name="hookPaneCallback">
        /// Action invoked for every <see cref="WindowPaneViewModel"/> added to a monitored window.
        /// </param>
        /// <param name="unhookPaneCallback">
        /// Action invoked when a <see cref="WindowPaneViewModel"/> is removed from a monitored window.
        /// </param>
        public WindowMonitor(Action<WindowPaneViewModel>? hookPaneCallback, Action<WindowPaneViewModel>? unhookPaneCallback)
        {
            this.HookPaneCallback = hookPaneCallback;
            this.UnhookPaneCallback = unhookPaneCallback;
        }

        /// <summary>Gets the action to be called when a <see cref="WindowPaneViewModel"/> is added to a window.</summary>
        private Action<WindowPaneViewModel>? HookPaneCallback { get; }

        /// <summary>Gets the action to be called when a <see cref="WindowPaneViewModel"/> is removed from a window.</summary>
        private Action<WindowPaneViewModel>? UnhookPaneCallback { get; }

        /// <summary>
        /// Begins monitoring a collection of <see cref="WorkspaceWindowViewModel"/> instances, applying
        /// hooks to all existing and future <see cref="WindowPaneViewModel"/> instances. Additional
        /// collections can be monitored concurrently; use <see cref="UnmonitorCollection"/> to stop
        /// monitoring a single collection or <see cref="Unmonitor"/> to stop monitoring all of them.
        /// </summary>
        /// <param name="windows">The collection of windows to monitor.</param>
        public void Monitor(IReadOnlyList<WorkspaceWindowViewModel> windows) => this.MonitorCollection(windows);

        /// <summary>
        /// Begins monitoring a collection of <see cref="WorkspaceWindowViewModel"/> instances without
        /// stopping monitoring of any other collection.
        /// </summary>
        /// <param name="windows">The collection of windows to monitor.</param>
        public void MonitorCollection(IReadOnlyList<WorkspaceWindowViewModel> windows)
        {
            ArgumentNullException.ThrowIfNull(windows);

            if (!this.monitoredCollections.Add(windows))
            {
                return;
            }

            if (windows is INotifyCollectionChanged notify)
            {
                notify.CollectionChanged += this.OnWindowsCollectionChanged;
            }

            foreach (WorkspaceWindowViewModel window in windows)
            {
                this.HookWindow(window);
            }
        }

        /// <summary>Stops monitoring all collections of windows.</summary>
        public void Unmonitor()
        {
            foreach (IReadOnlyList<WorkspaceWindowViewModel> windows in this.monitoredCollections.ToList())
            {
                this.UnmonitorCollection(windows);
            }
        }

        /// <summary>
        /// Stops monitoring a single collection of windows, leaving any other monitored collections untouched.
        /// </summary>
        /// <param name="windows">The collection of windows to stop monitoring.</param>
        public void UnmonitorCollection(IReadOnlyList<WorkspaceWindowViewModel> windows)
        {
            if (windows is null || !this.monitoredCollections.Remove(windows))
            {
                return;
            }

            if (windows is INotifyCollectionChanged notify)
            {
                notify.CollectionChanged -= this.OnWindowsCollectionChanged;
            }

            foreach (WorkspaceWindowViewModel window in windows)
            {
                this.UnhookWindow(window);
            }
        }

        /// <summary>Attaches subscriptions to a single <see cref="WorkspaceWindowViewModel"/>.</summary>
        /// <param name="window">The window to hook.</param>
        private void HookWindow(WorkspaceWindowViewModel window)
        {
            window.TabsChanged += this.OnWindowTabsCollectionChanged;

            foreach (WindowPaneViewModel pane in window.Tabs)
            {
                this.HookPaneCallback?.Invoke(pane);
            }
        }

        /// <summary>Handles collection changes in the monitored windows collection.</summary>
        /// <param name="sender">The source of the event (the windows collection).</param>
        /// <param name="eventArgs">The event data describing the collection change.</param>
        private void OnWindowsCollectionChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            if (eventArgs.NewItems != null)
            {
                foreach (WorkspaceWindowViewModel window in eventArgs.NewItems)
                {
                    this.HookWindow(window);
                }
            }

            if (eventArgs.OldItems != null)
            {
                foreach (WorkspaceWindowViewModel window in eventArgs.OldItems)
                {
                    this.UnhookWindow(window);
                }
            }
        }

        /// <summary>Handles collection changes in a window's tab collection.</summary>
        /// <param name="sender">The source of the event (a window's tab collection).</param>
        /// <param name="eventArgs">The event data describing the collection change.</param>
        private void OnWindowTabsCollectionChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            if (eventArgs.NewItems != null)
            {
                foreach (WindowPaneViewModel pane in eventArgs.NewItems)
                {
                    this.HookPaneCallback?.Invoke(pane);
                }
            }

            if (eventArgs.OldItems != null)
            {
                foreach (WindowPaneViewModel pane in eventArgs.OldItems)
                {
                    this.UnhookPaneCallback?.Invoke(pane);
                }
            }
        }

        /// <summary>Detaches subscriptions from a single <see cref="WorkspaceWindowViewModel"/>.</summary>
        /// <param name="window">The window to unhook.</param>
        private void UnhookWindow(WorkspaceWindowViewModel window)
        {
            window.TabsChanged -= this.OnWindowTabsCollectionChanged;

            foreach (WindowPaneViewModel pane in window.Tabs)
            {
                this.UnhookPaneCallback?.Invoke(pane);
            }
        }
    }
}
