// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// A specialized <see cref="TabControl"/> for stacking <see cref="WindowPane"/>s in <see cref="WorkspaceWindow"/>s.
    /// </summary>
    public class TabPanel : TabControl
    {
        /// <summary>
        /// Defines the style property for the <see cref="ShouldShowTaskbar"/> member.
        /// </summary>
        public static readonly StyledProperty<Boolean> ShouldShowTaskbarProperty =
            AvaloniaProperty.Register<TabPanel, Boolean>(nameof(ShouldShowTaskbar));

        /// <summary>Initializes a new instance of the <see cref="TabPanel"/> class.</summary>
        public TabPanel()
        {
            // Use Single selection mode (not the TabControl default of AlwaysSelected) so that
            // clearing the selection (SelectedIndex = -1) is honored. This allows the window to
            // release the selected item's content visual while minimized, letting the hover
            // preview host it without a visual double-parenting conflict.
            this.SelectionMode = SelectionMode.Single;

            // Allow this panel (including its tab strip) to be a drop target for tab drags.
            DragDrop.SetAllowDrop(this, true);

            this.SubscribeToItemsCollection();

            // Set initial value (in case items exist from XAML or template initialization)
            this.UpdateTabStripVisibility();

            // In case the entire ItemsSource is replaced.
            _ = this.GetObservable(ItemsSourceProperty)
                .Subscribe(_ =>
                {
                    this.SubscribeToItemsCollection();
                    this.UpdateTabStripVisibility();
                });
        }

        /// <summary>
        /// Gets or sets a value indicating whether the corresponding <see cref="TabStrip"/> should
        /// be displayed.
        /// </summary>
        public Boolean ShouldShowTaskbar
        {
            get => this.GetValue(ShouldShowTaskbarProperty);
            set => this.SetValue(ShouldShowTaskbarProperty, value);
        }

        /// <summary>
        /// Gets or sets the last <see cref="TabPanel"/> that the pointer was last over in order to work around
        /// OnDragLeave not always being called.
        /// </summary>
        private static TabPanel? LastPanelOver { get; set; }

        /// <summary>
        /// Gets or sets the collection of items currently subscribed to.
        /// </summary>
        private INotifyCollectionChanged? CurrentItemsCollection { get; set; }

        /// <summary>Gets or sets the <see cref="DragContext"/> for a pointer press that may become a drag.</summary>
        private DragContext? DragOperationContext { get; set; }

        /// <summary>Gets or sets the <see cref="DropContext"/> for a drag operation in progress.</summary>
        private DropContext? DropOperationContext { get; set; }

        /// <inheritdoc/>
        protected override void ClearContainerForItemOverride(Control element)
        {
            if (element is TemplatedControl templatedControl)
            {
                templatedControl.TemplateApplied -= this.OnTabItemTemplateApplied;
            }

            base.ClearContainerForItemOverride(element);
        }

        /// <inheritdoc/>
        protected override void OnInitialized()
        {
            base.OnInitialized();

            this.AddHandler(DragDrop.DragEnterEvent, this.OnDragEnter, handledEventsToo: true);
            this.AddHandler(DragDrop.DragLeaveEvent, this.OnDragLeave, handledEventsToo: true);
            this.AddHandler(DragDrop.DragOverEvent, this.OnDragOver, handledEventsToo: true);
            this.AddHandler(DragDrop.DropEvent, this.OnTabDropped, handledEventsToo: true);
            this.AddHandler(Avalonia.Input.InputElement.PointerMovedEvent, this.OnPanelPointerMovedAsync, handledEventsToo: true);
            this.AddHandler(Avalonia.Input.InputElement.PointerPressedEvent, this.OnPanelPointerPressed, handledEventsToo: true);
            this.AddHandler(Avalonia.Input.InputElement.PointerReleasedEvent, this.OnPanelPointerReleased, handledEventsToo: true);
        }

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(Control element, Object? item, Int32 index)
        {
            base.PrepareContainerForItemOverride(element, item, index);

            // Avalonia only treats the innermost Interactive under the pointer as a drop target,
            // so mark the tab (and its descendants, once templated) as valid drop targets. This
            // lets a tab be dropped on another tab (re-order) or on a tab in a different window.
            TabPanel.SetAllowDropRecursive(element);
            if (element is TemplatedControl templatedControl)
            {
                templatedControl.TemplateApplied += this.OnTabItemTemplateApplied;
            }
        }

        /// <summary>
        /// Sets <see cref="DragDrop.AllowDropProperty"/> on the given control and all of its visual descendants so
        /// that any of them can serve as the innermost drop target.
        /// </summary>
        /// <param name="root">The root control to mark as a drop target.</param>
        private static void SetAllowDropRecursive(Control root)
        {
            DragDrop.SetAllowDrop(root, true);

            foreach (Visual child in root.GetVisualDescendants())
            {
                if (child is Control childControl)
                {
                    DragDrop.SetAllowDrop(childControl, true);
                }
            }
        }

        /// <summary>
        /// Initiates a drag-and-drop operation for the specified <see cref="WindowPaneViewModel"/> tab.
        /// This method packages the tab into a <see cref="DataTransfer"/> and begins the drag operation
        /// using Avalonia's <see cref="DragDrop.DoDragDropAsync"/> API.
        /// </summary>
        /// <param name="item">The tab view model being dragged.</param>
        /// <param name="eventArgs">The pointer event that triggered the drag, used to anchor the drag context.</param>
        /// <returns><c>true</c> on success; otherwise, <c>false</c>.</returns>
        private static async Task<Boolean> TryStartDragAsync(WindowPaneViewModel item, PointerPressedEventArgs eventArgs)
        {
            // Create the application specific DataTransferItem.
            DataTransferItem itemData = new();
            itemData.Set(WindowContext.WindowPaneDragFormat, item);

            // Build the drag payload and attach application data.
#pragma warning disable CA2000 // Avalonia disposes the DataTransfer. See remarks on https://github.com/AvaloniaUI/Avalonia/blob/main/src/Avalonia.Base/Input/IDataTransfer.cs
            DataTransfer dataTransfer = new();
            dataTransfer.Add(itemData);
#pragma warning restore CA2000 // Dispose objects before losing scope

            // Start async drag operation
            DragDropEffects result = await DragDrop.DoDragDropAsync(
                eventArgs,
                dataTransfer,
                DragDropEffects.Move).ConfigureAwait(false);

            // Return true if a move actually occurred
            return result.HasFlag(DragDropEffects.Move);
        }

        /// <summary>Called when starting to drag into a control.</summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnDragEnter(Object? sender, DragEventArgs eventArgs)
        {
            // HACK: OnDragLeave is not always called when the pointer leaves a control, so we need to manually
            //       clean up the previous panel's adorners.
            TabPanel.LastPanelOver?.OnDragLeave(sender, eventArgs);
            TabPanel.LastPanelOver = this;

            if (eventArgs.DataTransfer.Formats.Contains(WindowContext.WindowPaneDragFormat))
            {
                this.DropOperationContext ??= new DropContext(this, eventArgs);
                this.DropOperationContext.ShowAdorners();
                eventArgs.Handled = true;
            }
        }

        /// <summary>Called when no longer dragging a tab over the current control.</summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnDragLeave(Object? sender, DragEventArgs eventArgs)
        {
            this.DropOperationContext?.RemoveAdorners();
            this.DropOperationContext = null;
        }

        /// <summary>Called when dragging a tab over the current control.</summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnDragOver(Object? sender, DragEventArgs eventArgs)
        {
            if (eventArgs.DataTransfer.Formats.Contains(WindowContext.WindowPaneDragFormat))
            {
                Point pointerPosition = eventArgs.GetPosition(this);

                // Only handle the event if the pointer is actually over this panel
                if (this.Bounds.Contains(pointerPosition))
                {
                    this.DropOperationContext?.UpdateVisualFeedback(pointerPosition);
                    eventArgs.DragEffects = DragDropEffects.Move;
                    eventArgs.Handled = true;
                }
            }
        }

        /// <summary>Called when the item collection has changes.</summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="NotifyCollectionChangedEventArgs"/> for the event.</param>
        private void OnItemsCollectionChanged(Object? sender, NotifyCollectionChangedEventArgs eventArgs)
            => this.UpdateTabStripVisibility();

        /// <summary>Processes <see cref="PointerEventArgs"/> events when the pointer is moved over the panel.</summary>
        /// <param name="sender">The sender of the event args.</param>
        /// <param name="eventArgs">The arguments for the event.</param>
        private async void OnPanelPointerMovedAsync(Object? sender, PointerEventArgs eventArgs)
        {
            // Only start drag for the tab that was initially pressed
            if (this.DragOperationContext is not { } initiation || initiation.SourceTab.DataContext is not WindowPaneViewModel pane)
            {
                return;
            }

            if (eventArgs.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                Point position = eventArgs.GetPosition(this);
                Point delta = position - initiation.StartPoint;

                // Only start drag if moved beyond a threshold
                if (!initiation.IsDragging && (Math.Abs(delta.X) > 4 || Math.Abs(delta.Y) > 4))
                {
                    initiation.IsDragging = true;
                    _ = await TabPanel.TryStartDragAsync(pane, initiation.EventArgs).ConfigureAwait(false);
                }
            }
        }

        /// <summary>Processes <see cref="PointerPressedEventArgs"/> events when the pointer is pressed on the panel.</summary>
        /// <param name="sender">The sender of the event args.</param>
        /// <param name="eventArgs">The arguments for the event.</param>
        private void OnPanelPointerPressed(Object? sender, PointerPressedEventArgs eventArgs)
        {
            if (!eventArgs.GetCurrentPoint(this).Properties.IsLeftButtonPressed || eventArgs.Source is not Visual sourceVisual)
            {
                return;
            }

            TabItem? tabItem = sourceVisual.FindAncestorOfType<TabItem>();
            if (tabItem is null || tabItem.DataContext is not WindowPaneViewModel)
            {
                return;
            }

            Point position = eventArgs.GetPosition(this);
            this.DragOperationContext = new DragContext(tabItem, position, eventArgs);
        }

        /// <summary>Processes <see cref="PointerReleasedEventArgs"/> events when the pointer is released.</summary>
        /// <param name="sender">The sender of the event args.</param>
        /// <param name="eventArgs">The arguments for the event.</param>
        private void OnPanelPointerReleased(Object? sender, PointerReleasedEventArgs eventArgs)
        {
            // Reset drag state on release
            this.DragOperationContext = null;
        }

        /// <summary>Called when dropping a tab onto the current control.</summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnTabDropped(Object? sender, DragEventArgs eventArgs)
        {
            if (this.DropOperationContext?.IsValid is true)
            {
                if (!this.DropOperationContext.TryReorder())
                {
                    this.DropOperationContext.DropPanel();

                    if (this is SelectingItemsControl selecting)
                    {
                        selecting.SelectedItem = this.DropOperationContext.DraggedTab;
                    }
                }
            }

            this.DropOperationContext?.RemoveAdorners();
            this.DropOperationContext = null;
        }

        /// <summary>
        /// Marks the tab item and all of its visual descendants as valid drop targets after its
        /// template is applied.
        /// </summary>
        /// <param name="sender">The tab item whose template was applied.</param>
        /// <param name="eventArgs">The <see cref="TemplateAppliedEventArgs"/> for the event.</param>
        private void OnTabItemTemplateApplied(Object? sender, TemplateAppliedEventArgs eventArgs)
        {
            if (sender is Control control)
            {
                TabPanel.SetAllowDropRecursive(control);
            }
        }

        /// <summary>Maintains the event subscription for the items collection.</summary>
        private void SubscribeToItemsCollection()
        {
            this.CurrentItemsCollection?.CollectionChanged -= this.OnItemsCollectionChanged;
            this.CurrentItemsCollection = this.ItemsSource as INotifyCollectionChanged;
            this.CurrentItemsCollection?.CollectionChanged += this.OnItemsCollectionChanged;
        }

        /// <summary>
        /// Keeps <see cref="TabPanel.ShouldShowTaskbar"/> current as items are added or removed
        /// from the collection.
        /// </summary>
        private void UpdateTabStripVisibility()
            => this.ShouldShowTaskbar = this.Items.Count >= 2;

        /// <summary>
        /// Tracks the pointer press that may become a drag operation, from the initial
        /// <see cref="PointerPressedEventArgs"/> until the pointer is released or the drag starts.
        /// </summary>
        private class DragContext
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="DragContext"/> class.
            /// </summary>
            /// <param name="sourceTab">The tab item where the pointer was initially pressed.</param>
            /// <param name="startPoint">The point where the pointer was initially clicked.</param>
            /// <param name="eventArgs">The pointer pressed event args captured at drag start.</param>
            public DragContext(TabItem sourceTab, Point startPoint, PointerPressedEventArgs eventArgs)
            {
                this.SourceTab = sourceTab;
                this.StartPoint = startPoint;
                this.EventArgs = eventArgs;
                this.IsDragging = false;
            }

            /// <summary>Gets the pointer pressed event args captured at drag start.</summary>
            public PointerPressedEventArgs EventArgs { get; }

            /// <summary>Gets or sets a value indicating whether a drag operation is currently in effect.</summary>
            public Boolean IsDragging { get; set; }

            /// <summary>Gets the tab item where the pointer was initially pressed.</summary>
            public TabItem SourceTab { get; }

            /// <summary>Gets the point where the pointer was initially clicked.</summary>
            public Point StartPoint { get; }
        }

        /// <summary>
        /// Represents the full context of a drag-and-drop operation within a <see cref="TabPanel"/>.
        /// Combines logical state (dragged tab, target node, drop index) with visual feedback (adorners).
        /// Used to coordinate drop behavior and visuals across the drop lifecycle.
        /// </summary>
        private class DropContext
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="DropContext"/> class using the drag event data.
            /// </summary>
            /// <param name="owner">The parent <see cref="TabPanel"/> initiating the drag.</param>
            /// <param name="eventArgs">The drag event arguments containing the drag data and pointer position.</param>
            public DropContext(TabPanel owner, DragEventArgs eventArgs)
            {
                this.Owner = owner;

                this.DraggedTab = eventArgs.DataTransfer.TryGetValue(WindowContext.WindowPaneDragFormat);
                this.DropIndex = this.HitTestTabIndex(eventArgs.GetPosition(owner));
                this.TargetWindow = DropContext.GetTargetWindow(eventArgs);
            }

            /// <summary>Gets the tab being dragged, if available.</summary>
            public WindowPaneViewModel? DraggedTab { get; }

            /// <summary>Gets the index of the tab under the pointer, if applicable.</summary>
            public Int32? DropIndex { get; private set; }

            /// <summary>Gets the target window where the dragged tab may be dropped.</summary>
            public WorkspaceWindowViewModel? TargetWindow { get; }

            /// <summary>Gets a value indicating whether the drag operation is valid and actionable.</summary>
            public Boolean IsValid => this.DraggedTab != null && this.TargetWindow != null;

            /// <summary>
            /// Gets the parent <see cref="TabPanel"/> that initiated the drag operation.
            /// Used to access visual elements, adorners, and hit testing logic during the drag.
            /// </summary>
            private TabPanel Owner { get; }

            /// <summary>Gets or sets the overlay used when dropping to a specific tab position.</summary>
            private TabReorderAdorner? ReorderAdorner { get; set; }

            /// <summary>
            /// Attempts to drop the dragged tab into the panel using the current drop zone and orientation.
            /// Raises a move request on the dragged tab.
            /// </summary>
            public void DropPanel()
            {
                if (this.DraggedTab is null || this.TargetWindow is null)
                {
                    return;
                }

                Int32? insertionIndex = this.DropIndex.HasValue && !this.TargetWindow.Tabs.Contains(this.DraggedTab)
                    ? this.DropIndex.Value
                    : null;

                // Pass null for the source window so the manager resolves the window that actually
                // contains the dragged tab. The owner panel is the drop target, not the source, so
                // using its DataContext would make source and target identical and break transfers.
                this.DraggedTab.RequestMove(null, this.TargetWindow, insertionIndex);
            }

            /// <summary>Removes drag adorners from the visual tree and clears their state.</summary>
            public void RemoveAdorners()
            {
                if (this.ReorderAdorner is { Parent: Panel adornerParent })
                {
                    _ = adornerParent.Children.Remove(this.ReorderAdorner);
                }

                this.ReorderAdorner = null;
            }

            /// <summary>
            /// Ensures that drag adorners are created and made visible.
            /// This method is safe to call multiple times and will not duplicate adorners.
            /// </summary>
            public void ShowAdorners()
            {
                this.EnsureAdorners();
                this.ReorderAdorner?.SetVisible(true);
            }

            /// <summary>Attempts to reorder the dragged tab within the target tab node.</summary>
            /// <returns><c>true</c> if the tab was successfully moved to a new index; otherwise, <c>false</c>.</returns>
            public Boolean TryReorder()
            {
                if (this.DraggedTab is not null && this.TargetWindow is not null && this.DropIndex.HasValue)
                {
                    // Pass null for the source window so the manager resolves the window that actually
                    // contains the dragged tab. This also allows a drop on a tab header to transfer the
                    // tab into a different window (creating a stack) rather than only reordering.
                    this.DraggedTab.RequestMove(null, this.TargetWindow, this.DropIndex.Value);
                    return true;
                }
                else
                {
                    return false;
                }
            }

            /// <summary>
            /// Updates the visibility and target of drag adorners based on the current pointer position.
            /// Determines whether the pointer is over the tab strip or the panel body.
            /// </summary>
            /// <param name="pointerPosition">The pointer position relative to the <see cref="TabPanel"/>.</param>
            public void UpdateVisualFeedback(Point pointerPosition)
            {
                ItemsPresenter? itemsPresenter = this.Owner.GetVisualDescendants().OfType<ItemsPresenter>().FirstOrDefault();
                if (itemsPresenter != null && itemsPresenter.Bounds.Contains(pointerPosition))
                {
                    this.ReorderAdorner?.SetVisible(true);

                    Int32? hoverIndex = this.HitTestTabIndex(pointerPosition);
                    this.DropIndex = hoverIndex;

                    if (hoverIndex is not null)
                    {
                        this.ReorderAdorner?.UpdateTarget(this.Owner, hoverIndex.Value);
                    }
                    else
                    {
                        this.ReorderAdorner?.SetVisible(false);
                    }
                }
                else
                {
                    this.ReorderAdorner?.SetVisible(false);
                    this.DropIndex = null;
                }
            }

            /// <summary>
            /// Attempts to locate the target <see cref="WorkspaceWindowViewModel"/> from the drag event's visual source.
            /// </summary>
            /// <param name="eventArgs">The drag event arguments.</param>
            /// <returns>The target window if found; otherwise, <c>null</c>.</returns>
            private static WorkspaceWindowViewModel? GetTargetWindow(DragEventArgs eventArgs)
            {
                return (eventArgs.Source as Visual)?
                    .GetVisualAncestors()
                    .OfType<Control>()
                    .Select(c => c.DataContext)
                    .OfType<WorkspaceWindowViewModel>()
                    .FirstOrDefault();
            }

            /// <summary>
            /// Ensures that drag-and-drop adorners are created and added to the visual tree.
            /// This method is safe to call multiple times and will not duplicate adorners.
            /// </summary>
            private void EnsureAdorners()
            {
                // In Avalonia 12 the AdornerLayer is hosted by the VisualLayerManager in the
                // Window template. GetAdornerLayer walks ancestors (and, as a fallback, the
                // top-level's descendants) to locate it.
                AdornerLayer? layer = AdornerLayer.GetAdornerLayer(this.Owner);

                if (layer is not null && this.ReorderAdorner == null)
                {
                    this.ReorderAdorner = new TabReorderAdorner();

                    // Setting AdornedElement causes the AdornerLayer to align the adorner's
                    // coordinate space with the panel via RenderTransform. Drawing code can
                    // then use panel-relative coordinates without manual transform math.
                    AdornerLayer.SetAdornedElement(this.ReorderAdorner, this.Owner);
                    AdornerLayer.SetIsClipEnabled(this.ReorderAdorner, false);
                    layer.Children.Add(this.ReorderAdorner);
                }
            }

            /// <summary>
            /// Returns the tab index in the tab strip under the pointer, or -1 if none.
            /// </summary>
            /// <param name="pointerPosition">Position relative to the tab strip.</param>
            /// <returns>
            /// The zero-based index of the tab under the pointer, or <c>-1</c> if no tab is under the pointer.
            /// </returns>
            private Int32? HitTestTabIndex(Point pointerPosition)
            {
                if (this.Owner.GetVisualDescendants().FirstOrDefault(v => v is ItemsPresenter) is not ItemsPresenter itemsPresenter)
                {
                    return null;
                }

                for (Int32 i = 0; i < this.Owner.ItemCount; i++)
                {
                    if (this.Owner.ContainerFromIndex(i) is TabItem tabItem)
                    {
                        if (tabItem.Presenter is { } headerControl)
                        {
                            // Bounds relative to TabControl
                            Rect headerRect = headerControl.Bounds;
                            Matrix? transform = headerControl.TransformToVisual(this.Owner);
                            if (transform.HasValue)
                            {
                                Point topLeft = transform.Value.Transform(headerRect.TopLeft);
                                Point bottomRight = transform.Value.Transform(headerRect.BottomRight);
                                headerRect = new Rect(topLeft, bottomRight);
                            }

                            if (headerRect.Contains(pointerPosition))
                            {
                                return i;
                            }
                        }
                    }
                }

                return null; // no tab under pointer
            }
        }
    }
}
