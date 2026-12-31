// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// A canvas that hosts <see cref="WorkspaceWindow"/> children, one per <see cref="WorkspaceWindowViewModel"/>.
    /// </summary>
    /// <remarks>
    /// Window geometry is expressed in workspace-relative coordinates (fractions of the canvas).
    /// This control converts those to pixel positions whenever a window's bounds change or the
    /// canvas is resized. Minimized windows are hidden.
    /// </remarks>
    public class Workspace : Canvas
    {
        /// <summary>The minimum pixel dimension below which a debug message is reported.</summary>
        private const Double MinimumPixelSize = 30.0;

        /// <summary>Defines the style property for the <see cref="Windows"/> member.</summary>
        public static readonly StyledProperty<IReadOnlyList<WorkspaceWindowViewModel>> WindowsProperty =
            AvaloniaProperty.Register<Workspace, IReadOnlyList<WorkspaceWindowViewModel>>(nameof(Windows));

        /// <summary>Tracks windows whose <see cref="INotifyPropertyChanged.PropertyChanged"/> event is subscribed.</summary>
        private readonly HashSet<WorkspaceWindowViewModel> subscribedWindows = [];

        /// <summary>Tracks windows that have already been reported as smaller than <see cref="MinimumPixelSize"/>.</summary>
        private readonly HashSet<WorkspaceWindowViewModel> smallWindows = [];

        /// <summary>Maps each window view model to its <see cref="WorkspaceWindow"/> control.</summary>
        private readonly Dictionary<WorkspaceWindowViewModel, WorkspaceWindow> windowControls = [];

        /// <summary>The <see cref="Windows"/> collection currently subscribed to.</summary>
        private IReadOnlyList<WorkspaceWindowViewModel>? currentWindows;

        /// <summary>Initializes a new instance of the <see cref="Workspace"/> class.</summary>
        public Workspace()
        {
            _ = this.GetObservable(WindowsProperty).Subscribe(this.OnWindowsChanged);
            this.Windows = new ObservableCollection<WorkspaceWindowViewModel>();
        }

        /// <summary>Gets or sets the collection of window view models displayed on the canvas.</summary>
        /// <remarks>
        /// Adding or removing a <see cref="WorkspaceWindowViewModel"/> adds or removes the corresponding
        /// <see cref="WorkspaceWindow"/>. Setting the property replaces the displayed windows with the
        /// contents of the new collection.
        /// </remarks>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Bound property.")]
        public IReadOnlyList<WorkspaceWindowViewModel> Windows
        {
            get => this.GetValue(WindowsProperty);
            set => this.SetValue(WindowsProperty, value);
        }

        /// <inheritdoc/>
        protected override void OnSizeChanged(SizeChangedEventArgs e)
        {
            base.OnSizeChanged(e);

            foreach (KeyValuePair<WorkspaceWindowViewModel, WorkspaceWindow> pair in this.windowControls)
            {
                this.PositionWindow(pair.Key, pair.Value);
            }
        }

        /// <summary>
        /// Detaches a control and all of its descendants from their view models so that
        /// discarded template instances do not retain logical parenting claims on hosted
        /// controls.
        /// </summary>
        /// <param name="control">The control being discarded.</param>
        private static void ClearDataContexts(Control control)
        {
            foreach (StyledElement element in control.GetSelfAndVisualDescendants())
            {
                element.DataContext = null;
            }
        }

        /// <summary>
        /// Resolves the pixel width of a window for the canvas layout.
        /// </summary>
        /// <param name="window">The window view model.</param>
        /// <param name="control">The <see cref="WorkspaceWindow"/> being positioned.</param>
        /// <param name="canvasSize">The canvas size in pixels.</param>
        /// <returns>The pixel width to apply to the control.</returns>
        /// <remarks>
        /// An auto width extends the window to the workspace edge, so it tracks the canvas size
        /// as the workspace is resized. A move drag preview carries the window's relative
        /// coordinates outside the canvas (the preview follows the pointer 1:1 so a release
        /// outside the canvas can float the window at the pointer); the edge computation
        /// (1 - X) goes negative or collapses to zero there, so an out-of-range X keeps the
        /// pixel width the control last had.
        /// </remarks>
        private static Double ResolvePixelWidth(WorkspaceWindowViewModel window, WorkspaceWindow control, Size canvasSize)
        {
            if (!window.IsAutoWidth)
            {
                return window.Width * canvasSize.Width;
            }

            if (window.X is >= 0 and <= 1)
            {
                return (1.0 - window.X) * canvasSize.Width;
            }

            return Double.IsFinite(control.Width) ? control.Width : window.Width * canvasSize.Width;
        }

        /// <summary>
        /// Resolves the pixel height of a window for the canvas layout.
        /// </summary>
        /// <param name="window">The window view model.</param>
        /// <param name="control">The <see cref="WorkspaceWindow"/> being positioned.</param>
        /// <param name="canvasSize">The canvas size in pixels.</param>
        /// <returns>The pixel height to apply to the control.</returns>
        /// <remarks>
        /// Mirrors <see cref="ResolvePixelWidth"/> for the vertical axis: an out-of-range Y from
        /// a drag preview keeps the pixel height the control last had instead of computing a
        /// negative or collapsed auto height.
        /// </remarks>
        private static Double ResolvePixelHeight(WorkspaceWindowViewModel window, WorkspaceWindow control, Size canvasSize)
        {
            if (!window.IsAutoHeight)
            {
                return window.Height * canvasSize.Height;
            }

            if (window.Y is >= 0 and <= 1)
            {
                return (1.0 - window.Y) * canvasSize.Height;
            }

            return Double.IsFinite(control.Height) ? control.Height : window.Height * canvasSize.Height;
        }

        /// <summary>Creates and adds a <see cref="WorkspaceWindow"/> for the given view model.</summary>
        /// <param name="window">The window view model to display.</param>
        /// <remarks>
        /// Floating windows are hosted in their own OS window and are not rendered on this canvas,
        /// so they are skipped here.
        /// </remarks>
        private void AddWindow(WorkspaceWindowViewModel window)
        {
            // Subscribe for the lifetime of the window's presence in the collection so that a
            // change to the floating flag is detected even while the window is hosted in its own
            // OS window. The canvas control is only added when the window is not floating.
            if (this.subscribedWindows.Add(window))
            {
                window.PropertyChanged += this.OnWindowViewModelPropertyChanged;
            }

            if (window.IsFloating || this.windowControls.ContainsKey(window))
            {
                return;
            }

            WorkspaceWindow control = new()
            {
                DataContext = window,
            };

            this.windowControls[window] = control;
            this.Children.Add(control);
            this.PositionWindow(window, control);
        }

        /// <summary>
        /// Forces the compositor to repaint the canvas in the new z-order after a <see cref="WorkspaceWindowViewModel.ZIndex"/> change.
        /// </summary>
        /// <param name="window">The view model of the window whose z-order changed.</param>
        /// <param name="control">The <see cref="WorkspaceWindow"/> whose z-order changed.</param>
        /// <returns>A <see cref="Task"/> that completes when the opacity has been restored.</returns>
        /// <remarks>
        /// Workaround for Avalonia issue #21277: a runtime ZIndex change reorders the parent's
        /// composition children but does not mark the reordered region dirty, so the canvas keeps
        /// displaying the previous stacking order until an unrelated change (such as a drag)
        /// invalidates it. Nudging the opacity marks the visual dirty for the compositor; the
        /// canonical layout is re-applied on a later frame, and the 0.999 factor is imperceptible.
        /// </remarks>
        private async Task ForceZOrderRedrawAsync(WorkspaceWindowViewModel window, WorkspaceWindow control)
        {
            control.Opacity *= 0.999;

            await Task.Delay(50).ConfigureAwait(false);

            this.Dispatcher.Invoke(() => this.PositionWindow(window, control));
        }

        /// <summary>
        /// Handles a change to the <see cref="Windows"/> collection reference, resubscribing and
        /// re-syncing the displayed <see cref="WorkspaceWindow"/> controls.
        /// </summary>
        /// <param name="value">The new collection.</param>
        private void OnWindowsChanged(IReadOnlyList<WorkspaceWindowViewModel>? value)
        {
            if (value is null || ReferenceEquals(this.currentWindows, value))
            {
                return;
            }

            if (this.currentWindows is INotifyCollectionChanged currentNotify)
            {
                currentNotify.CollectionChanged -= this.OnWindowsCollectionChanged;
            }

            List<WorkspaceWindowViewModel> existing = [.. this.subscribedWindows];
            foreach (WorkspaceWindowViewModel window in existing)
            {
                this.RemoveWindow(window, unsubscribe: true);
            }

            this.currentWindows = value;

            if (value is INotifyCollectionChanged newNotify)
            {
                newNotify.CollectionChanged += this.OnWindowsCollectionChanged;
            }

            foreach (WorkspaceWindowViewModel window in value)
            {
                this.AddWindow(window);
            }
        }

        /// <summary>Handles additions and removals in the <see cref="Windows"/> collection.</summary>
        /// <param name="sender">The collection.</param>
        /// <param name="e">The <see cref="NotifyCollectionChangedEventArgs"/>.</param>
        private void OnWindowsCollectionChanged(Object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems is not null)
            {
                foreach (Object item in e.OldItems)
                {
                    if (item is WorkspaceWindowViewModel window)
                    {
                        this.RemoveWindow(window, unsubscribe: true);
                    }
                }
            }

            if (e.NewItems is not null)
            {
                foreach (Object item in e.NewItems)
                {
                    if (item is WorkspaceWindowViewModel window)
                    {
                        this.AddWindow(window);
                    }
                }
            }
        }

        /// <summary>Repositions a window when its view model raises a property change.</summary>
        /// <param name="sender">The view model that changed.</param>
        /// <param name="e">The <see cref="PropertyChangedEventArgs"/>.</param>
        private void OnWindowViewModelPropertyChanged(Object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not WorkspaceWindowViewModel window)
            {
                return;
            }

            // A change to the floating flag moves the window between this canvas and its own OS
            // window, so the canvas control must be added or removed rather than repositioned.
            if (e.PropertyName == nameof(WorkspaceWindowViewModel.IsFloating))
            {
                if (window.IsFloating)
                {
                    // Keep the PropertyChanged subscription so re-attaching is detected.
                    this.RemoveWindow(window, unsubscribe: false);
                }
                else
                {
                    this.AddWindow(window);
                }

                return;
            }

            if (this.windowControls.TryGetValue(window, out WorkspaceWindow? control))
            {
                this.PositionWindow(window, control);

                if (e.PropertyName == nameof(WorkspaceWindowViewModel.ZIndex))
                {
                    _ = this.ForceZOrderRedrawAsync(window, control);
                }
            }
        }

        /// <summary>Applies the view model's workspace-relative bounds to the control's pixel layout.</summary>
        /// <param name="window">The window view model.</param>
        /// <param name="control">The <see cref="WorkspaceWindow"/> to position.</param>
        private void PositionWindow(WorkspaceWindowViewModel window, WorkspaceWindow control)
        {
            Size canvasSize = this.Bounds.Size;

            Double pixelWidth = Workspace.ResolvePixelWidth(window, control, canvasSize);
            Double pixelHeight = Workspace.ResolvePixelHeight(window, control, canvasSize);

            // The position is not clamped: a drag preview carries the window outside the canvas
            // so the preview follows the pointer 1:1 and a release can float it at the pointer.
            Canvas.SetLeft(control, window.X * canvasSize.Width);
            Canvas.SetTop(control, window.Y * canvasSize.Height);
            control.Width = pixelWidth;
            control.Height = pixelHeight;

            this.ReportSmallWindow(window, pixelWidth, pixelHeight);

            // A minimized window is shown as a non-interactive, semi-transparent preview at its
            // restore location while the user hovers its taskbar entry. A hidden window is never
            // rendered on the canvas, regardless of its display state.
            Boolean isPreview = window.IsPreviewing && window.State == WorkspaceWindowState.Minimized;
            control.IsVisible = (window.State != WorkspaceWindowState.Minimized || isPreview) && !window.IsHidden;
            control.Opacity = isPreview ? GetPreviewOpacity() : 1.0;
            control.IsHitTestVisible = !isPreview;
            control.ZIndex = isPreview ? Int32.MaxValue : window.ZIndex;

            // Reads the preview opacity from the theme, falling back to a sensible default.
            static Double GetPreviewOpacity() => Application.Current?.TryFindResource("WorkspacePreviewTransparencyLevel", Application.Current?.ActualThemeVariant, out Object? resource) == true
                    && resource is Double opacity
                    ? opacity
                    : 0.7;
        }

        /// <summary>Removes the <see cref="WorkspaceWindow"/> for the given view model.</summary>
        /// <param name="window">The window view model to remove.</param>
        /// <param name="unsubscribe">
        /// <c>true</c> to also unsubscribe from the window's
        /// <see cref="INotifyPropertyChanged.PropertyChanged"/> event; otherwise, the subscription
        /// is kept so that a later change to the floating flag is still detected.
        /// </param>
        private void RemoveWindow(WorkspaceWindowViewModel window, Boolean unsubscribe)
        {
            if (this.windowControls.TryGetValue(window, out WorkspaceWindow? control))
            {
                // Discarded template instances are still bound to shared view models, and their
                // ContentPresenters hold logical parenting claims on any hosted item content
                // (for example, a control set on a WorkspaceWindowViewModel). In Avalonia 12 a
                // control's logical parent is only ever assigned while the control has no
                // parent, so a stale host will prevent live hosts from reparenting the control.
                // Reparenting a control whose logical parent chain is broken or orphaned makes
                // implicit theme lookup fail for the entire subtree, so all stale logical host
                // claims are released before the control is discarded.
                Workspace.ClearDataContexts(control);

                _ = this.Children.Remove(control);
                _ = this.windowControls.Remove(window);
            }

            if (unsubscribe && this.subscribedWindows.Remove(window))
            {
                window.PropertyChanged -= this.OnWindowViewModelPropertyChanged;
            }

            _ = this.smallWindows.Remove(window);
        }

        /// <summary>
        /// Reports a debug message when a window's rendered width or height falls below
        /// <see cref="MinimumPixelSize"/>.
        /// </summary>
        /// <param name="window">The window view model.</param>
        /// <param name="pixelWidth">The window's rendered width in pixels.</param>
        /// <param name="pixelHeight">The window's rendered height in pixels.</param>
        /// <remarks>
        /// A message is emitted once per window while it remains below the minimum; the message
        /// repeats only if the window grows back above the minimum and then shrinks again.
        /// </remarks>
        private void ReportSmallWindow(WorkspaceWindowViewModel window, Double pixelWidth, Double pixelHeight)
        {
            if (pixelWidth >= MinimumPixelSize && pixelHeight >= MinimumPixelSize)
            {
                _ = this.smallWindows.Remove(window);
                return;
            }

            if (!this.smallWindows.Add(window))
            {
                return;
            }

            if (pixelWidth < MinimumPixelSize)
            {
                Debug.WriteLine($"[Workspace] Window '{window.Id}' width {pixelWidth:F1}px is below the {MinimumPixelSize:F0}px minimum.");
            }

            if (pixelHeight < MinimumPixelSize)
            {
                Debug.WriteLine($"[Workspace] Window '{window.Id}' height {pixelHeight:F1}px is below the {MinimumPixelSize:F0}px minimum.");
            }
        }
    }
}
