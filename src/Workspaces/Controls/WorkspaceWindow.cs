// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.Services;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// A window on the workspace canvas: a titled, movable, resizable tab panel.
    /// </summary>
    /// <remarks>
    /// The <see cref="WorkspaceWindowViewModel"/> is expected to be the DataContext.
    /// Geometry is expressed in workspace-relative coordinates (fractions of the canvas); this
    /// control converts pointer deltas (pixels) to those units using its own rendered size.
    /// </remarks>
    public class WorkspaceWindow : TemplatedControl
    {
        /// <summary>
        /// The minimum workspace-relative size a window can be resized to.
        /// </summary>
        private const Double MinimumRelativeSize = 0.1;

        /// <summary>
        /// The minimum pixel size a floated window can be resized to.
        /// </summary>
        private const Double MinimumFloatingSize = 100;

        /// <summary>
        /// The minimum pixel distance a title bar drag must travel before a drop on another
        /// window's title bar is treated as a stack request rather than a simple click.
        /// </summary>
        private const Double StackDropMinimumDragDistance = 4;

        /// <summary>The current drag operation, if any.</summary>
        private DragMode dragMode = DragMode.None;

        /// <summary>The pointer position (in the drag coordinate space) at the start of the current drag.</summary>
        private Point dragStartPoint;

        /// <summary>The pointer's screen position at the start of the current drag.</summary>
        private PixelPoint dragStartScreenPoint;

        /// <summary>
        /// The stable coordinate space used to measure drag deltas. Measuring in the window's own
        /// space would move with the window and cause the drag to oscillate.
        /// </summary>
        private Visual? dragCoordinateSpace;

        /// <summary>The workspace-relative bounds captured at the start of the current drag.</summary>
        private Rect dragStartBounds;

        /// <summary>The floating window's position at the start of the current drag, when floating.</summary>
        private PixelPoint floatingStartPosition;

        /// <summary>The floating window's size at the start of the current drag, when floating.</summary>
        private Size floatingStartSize;

        /// <summary>The pointer's screen position at the start of the current floating drag.</summary>
        private PixelPoint floatingStartPointerScreen;

        /// <summary>The edge being dragged during a resize.</summary>
        private ResizeEdge resizeEdge = ResizeEdge.None;

        /// <summary>The <see cref="WorkspaceWindowViewModel"/> currently bound, if any.</summary>
        private WorkspaceWindowViewModel? boundWindow;

        /// <summary>The template name scope, available once the template is applied.</summary>
        private INameScope? templateNameScope;

        /// <summary>
        /// The part of the window currently being dragged, if any.
        /// </summary>
        private enum DragMode
        {
            /// <summary>No drag in progress.</summary>
            None,

            /// <summary>The window is being moved via the title bar.</summary>
            Move,

            /// <summary>The window is being resized via a grip.</summary>
            Resize,
        }

        /// <summary>
        /// Which edge or corner is being dragged during a resize.
        /// </summary>
        private enum ResizeEdge
        {
            /// <summary>No edge.</summary>
            None,

            /// <summary>The top edge.</summary>
            North,

            /// <summary>The bottom edge.</summary>
            South,

            /// <summary>The right edge.</summary>
            East,

            /// <summary>The left edge.</summary>
            West,

            /// <summary>The top-right corner.</summary>
            NorthEast,

            /// <summary>The top-left corner.</summary>
            NorthWest,

            /// <summary>The bottom-right corner.</summary>
            SouthEast,

            /// <summary>The bottom-left corner.</summary>
            SouthWest,
        }

        /// <summary>
        /// Enables or disables the title bar menu items based on whether the window
        /// is floating and how many tabs it hosts so that unavailable options are greyed out.
        /// </summary>
        /// <param name="isFloating">Whether the window is currently floating.</param>
        /// <param name="tabCount">The number of tabs the window currently hosts.</param>
        /// <param name="floatItem">The "Float" menu item.</param>
        /// <param name="attachItem">The "Attach" menu item.</param>
        /// <param name="unstackItem">The "Unstack" menu item.</param>
        internal static void UpdateTitleBarMenuItems(Boolean isFloating, Int32 tabCount, MenuItem floatItem, MenuItem attachItem, MenuItem unstackItem)
        {
            floatItem.IsEnabled = !isFloating;
            attachItem.IsEnabled = isFloating;
            unstackItem.IsEnabled = tabCount > 1;
        }

        /// <inheritdoc/>
        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            base.OnApplyTemplate(e);

            this.templateNameScope = e.NameScope;

            if (e.NameScope.Find<Control>("PART_TitleBar") is { } titleBar)
            {
                titleBar.AddHandler(PointerPressedEvent, this.OnTitleBarPointerPressed, RoutingStrategies.Tunnel);

                // Allow tabs to be dropped on the title bar to move them into this window.
                // Avalonia only treats the innermost Interactive under the pointer as a drop
                // target, so mark the title bar and every descendant (title text, buttons, ...)
                // as a valid drop target.
                WorkspaceWindow.SetAllowDropRecursive(titleBar);
                titleBar.AddHandler(DragDrop.DragOverEvent, this.OnTitleBarDragOver, handledEventsToo: true);
                titleBar.AddHandler(DragDrop.DropEvent, this.OnTitleBarDrop, handledEventsToo: true);
            }

            this.AttachResizeGrip(e.NameScope, "PART_ResizeN", ResizeEdge.North);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeS", ResizeEdge.South);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeE", ResizeEdge.East);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeW", ResizeEdge.West);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeNE", ResizeEdge.NorthEast);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeNW", ResizeEdge.NorthWest);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeSE", ResizeEdge.SouthEast);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeSW", ResizeEdge.SouthWest);

            if (this.DataContext is WorkspaceWindowViewModel window)
            {
                this.BindWindow(window);
            }
        }

        /// <inheritdoc/>
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            this.boundWindow = this.DataContext as WorkspaceWindowViewModel;

            if (this.boundWindow is not null && this.templateNameScope is not null)
            {
                this.BindWindow(this.boundWindow);
            }
        }

        /// <inheritdoc/>
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            base.OnPointerPressed(e);

            // A press that reaches the window (not consumed by a button or the title bar) activates it.
            if (!e.Handled && this.boundWindow is not null)
            {
                this.Activate();
            }
        }

        /// <inheritdoc/>
        protected override void OnPointerMoved(PointerEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            base.OnPointerMoved(e);

            this.OnDragPointerMoved(e);
        }

        /// <inheritdoc/>
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            base.OnPointerReleased(e);

            this.OnDragPointerReleased(e);
        }

        /// <summary>
        /// Clamps <paramref name="value"/> to the inclusive range [<paramref name="min"/>, <paramref name="max"/>].
        /// </summary>
        /// <param name="value">The value to clamp.</param>
        /// <param name="min">The minimum allowed value.</param>
        /// <param name="max">The maximum allowed value.</param>
        /// <returns>The clamped value.</returns>
        private static Double Clamp(Double value, Double min, Double max)
        {
            return max < min
                ? min
                : Math.Max(min, Math.Min(max, value));
        }

        /// <summary>
        /// Sets <see cref="DragDrop.AllowDropProperty"/> on the given control and all of its visual
        /// descendants so that any of them can serve as the innermost drop target.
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
        /// Computes the pointer's position in screen coordinates, which remains stable while the
        /// floating window moves or resizes under the pointer.
        /// </summary>
        /// <param name="window">The floating OS window.</param>
        /// <param name="e">The pointer event.</param>
        /// <returns>The pointer's position in screen coordinates.</returns>
        private static PixelPoint GetPointerScreenPosition(Window window, PointerEventArgs e)
        {
            Point pointerInWindow = e.GetPosition(window);

            return new PixelPoint(
                window.Position.X + (Int32)pointerInWindow.X,
                window.Position.Y + (Int32)pointerInWindow.Y);
        }

        /// <summary>
        /// Binds the window chrome buttons to the view model's request events.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to bind.</param>
        private void BindWindow(WorkspaceWindowViewModel window)
        {
            this.boundWindow = window;
            INameScope nameScope = this.templateNameScope!;

            if (nameScope.Find<Button>("PART_MinimizeButton") is { } minimizeButton)
            {
                // Minimize is a window-level operation in both attached and floating windows so
                // the minimized window appears in the workspace taskbar and can be restored.
                minimizeButton.Click += (_, _) => window.RequestMinimize();
            }

            if (nameScope.Find<Button>("PART_MaximizeButton") is { } maximizeButton)
            {
                maximizeButton.Click += (_, _) =>
                {
                    if (this.GetFloatingWindow() is { } floating)
                    {
                        floating.WindowState = floating.WindowState == Avalonia.Controls.WindowState.Maximized
                            ? Avalonia.Controls.WindowState.Normal
                            : Avalonia.Controls.WindowState.Maximized;
                    }
                    else if (window.State == WindowState.Maximized)
                    {
                        window.RequestRestore();
                    }
                    else
                    {
                        window.RequestMaximize();
                    }
                };
            }

            if (nameScope.Find<Button>("PART_CloseButton") is { } closeButton)
            {
                closeButton.Click += (_, _) =>
                {
                    if (this.GetFloatingWindow() is { } floating)
                    {
                        floating.Close();
                    }
                    else
                    {
                        window.RequestClose();
                    }
                };
            }

            this.AttachTitleBarContextMenu(nameScope, window);
        }

        /// <summary>
        /// Attaches a context menu to the window's title bar that offers to float the
        /// currently selected item.
        /// </summary>
        /// <param name="nameScope">The template name scope.</param>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> bound to the current instance.</param>
        private void AttachTitleBarContextMenu(INameScope nameScope, WorkspaceWindowViewModel window)
        {
            if (nameScope.Find<Control>("PART_TitleBar") is not { } titleBar)
            {
                return;
            }

            MenuItem floatItem = new()
            {
                Header = "Float",
            };
            floatItem.Click += (_, _) =>
            {
                // Floating an item that is already in a floating window is not useful.
                if (this.GetFloatingWindow() is not null)
                {
                    return;
                }

                if (window.Selected is { } selected)
                {
                    PixelPoint topLeft = this.PointToScreen(new Point(0, 0));
                    Size size = new(this.Bounds.Width, this.Bounds.Height);
                    selected.RequestFloat(topLeft, size);
                }
            };

            MenuItem attachItem = new()
            {
                Header = "Attach",
            };
            attachItem.Click += (_, _) =>
            {
                // Attaching only makes sense for a window that is currently floated.
                if (this.GetFloatingWindow() is not null)
                {
                    window.RequestAttach();
                }
            };

            MenuItem unstackItem = new()
            {
                Header = "Unstack",
            };
            unstackItem.Click += (_, _) =>
            {
                // Unstacking only makes sense when the window hosts more than one tab.
                if (window.Selected is not null && window.Tabs.Count > 1)
                {
                    // When floating, use the outer window position and size so the new
                    // floating window matches the host window rather than its client area.
                    if (this.GetFloatingWindow() is { } floating)
                    {
                        window.RequestUnstack(floating.Position, new Size(floating.Width, floating.Height));
                    }
                    else
                    {
                        PixelPoint topLeft = this.PointToScreen(new Point(0, 0));
                        Size size = new(this.Bounds.Width, this.Bounds.Height);
                        window.RequestUnstack(topLeft, size);
                    }
                }
            };

            ContextMenu contextMenu = new()
            {
                Items = { floatItem, attachItem, unstackItem },
            };
            contextMenu.Opened += (_, _) => WorkspaceWindow.UpdateTitleBarMenuItems(this.GetFloatingWindow() is not null, window.Tabs.Count, floatItem, attachItem, unstackItem);
            titleBar.ContextMenu = contextMenu;
        }

        /// <summary>
        /// Attaches the drag handlers for a resize grip.
        /// </summary>
        /// <param name="nameScope">The template name scope.</param>
        /// <param name="partName">The name of the grip part.</param>
        /// <param name="edge">The <see cref="ResizeEdge"/> the grip represents.</param>
        private void AttachResizeGrip(INameScope nameScope, String partName, ResizeEdge edge)
        {
            if (nameScope.Find<Control>(partName) is { } grip)
            {
                grip.AddHandler(PointerPressedEvent, this.OnResizeGripPointerPressed, RoutingStrategies.Tunnel);
                grip.Tag = edge;
            }
        }

        /// <summary>
        /// Begins a move drag when the title bar is pressed.
        /// </summary>
        /// <param name="sender">The title bar control.</param>
        /// <param name="e">The <see cref="PointerPressedEventArgs"/>.</param>
        private void OnTitleBarPointerPressed(Object? sender, PointerPressedEventArgs e)
        {
            if (this.boundWindow is null)
            {
                return;
            }

            // Let the window chrome buttons handle their own presses.
            if (e.Source is Visual source && (source is Button || source.FindAncestorOfType<Button>() is not null))
            {
                return;
            }

            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            this.Activate();
            this.BeginDrag(DragMode.Move, e);
            e.Handled = true;
        }

        /// <summary>
        /// Handles a drag over the title bar so a dragged tab offers a move effect.
        /// </summary>
        /// <param name="sender">The title bar control.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnTitleBarDragOver(Object? sender, DragEventArgs eventArgs)
        {
            if (this.boundWindow is not null && eventArgs.DataTransfer.Formats.Contains(WindowContext.WindowPaneDragFormat))
            {
                eventArgs.DragEffects = DragDropEffects.Move;
                eventArgs.Handled = true;
            }
        }

        /// <summary>
        /// Handles a tab dropped on the title bar by moving the tab into this window,
        /// selecting it, and activating the window.
        /// </summary>
        /// <param name="sender">The title bar control.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnTitleBarDrop(Object? sender, DragEventArgs eventArgs)
        {
            if (this.boundWindow is null || !eventArgs.DataTransfer.Formats.Contains(WindowContext.WindowPaneDragFormat))
            {
                return;
            }

            if (eventArgs.DataTransfer.TryGetValue(WindowContext.WindowPaneDragFormat) is { } item)
            {
                // Pass null for the source window so the manager resolves the window that
                // actually contains the dragged tab.
                item.RequestMove(null, this.boundWindow, null);
                this.boundWindow.Selected = item;
                this.Activate();
            }

            eventArgs.Handled = true;
        }

        /// <summary>
        /// Begins a resize drag when a resize grip is pressed.
        /// </summary>
        /// <param name="sender">The resize grip control.</param>
        /// <param name="e">The <see cref="PointerPressedEventArgs"/>.</param>
        private void OnResizeGripPointerPressed(Object? sender, PointerPressedEventArgs e)
        {
            if (this.boundWindow is null || sender is not Control grip || grip.Tag is not ResizeEdge edge)
            {
                return;
            }

            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            this.Activate();
            this.resizeEdge = edge;
            this.BeginDrag(DragMode.Resize, e);
            e.Handled = true;
        }

        /// <summary>
        /// Captures the pointer and records the starting state for a drag.
        /// </summary>
        /// <param name="mode">The <see cref="DragMode"/> being started.</param>
        /// <param name="e">The <see cref="PointerPressedEventArgs"/> that started the drag.</param>
        private void BeginDrag(DragMode mode, PointerPressedEventArgs e)
        {
            this.dragMode = mode;

            // Callers activate the window before starting a drag so that a single press
            // raises exactly one Activating/Activated pair.

            // Measure deltas in a stable space (the parent canvas) so that moving the window does
            // not shift the coordinate space under the pointer.
            Visual coordinateSpace = this.Parent as Visual ?? this;
            this.dragCoordinateSpace = coordinateSpace;
            this.dragStartPoint = e.GetPosition(coordinateSpace);
            this.dragStartScreenPoint = this.PointToScreen(e.GetPosition(this));
            this.dragStartBounds = this.boundWindow!.Bounds;

            if (this.GetFloatingWindow() is { } floating)
            {
                this.floatingStartPosition = floating.Position;
                this.floatingStartSize = new Size(floating.Width, floating.Height);
                this.floatingStartPointerScreen = GetPointerScreenPosition(floating, e);
            }

            e.Pointer.Capture(this);
        }

        /// <summary>
        /// Applies the in-progress drag to the view model.
        /// </summary>
        /// <param name="e">The <see cref="PointerEventArgs"/>.</param>
        private void OnDragPointerMoved(PointerEventArgs e)
        {
            if (this.dragMode == DragMode.None || this.boundWindow is null)
            {
                return;
            }

            Point current = e.GetPosition(this.dragCoordinateSpace ?? this);
            Double deltaX = current.X - this.dragStartPoint.X;
            Double deltaY = current.Y - this.dragStartPoint.Y;

            if (this.GetFloatingWindow() is { } floating)
            {
                PixelPoint pointerScreen = GetPointerScreenPosition(floating, e);
                Double screenDeltaX = pointerScreen.X - this.floatingStartPointerScreen.X;
                Double screenDeltaY = pointerScreen.Y - this.floatingStartPointerScreen.Y;
                this.ApplyFloatingDrag(floating, screenDeltaX, screenDeltaY);
                return;
            }

            (Double scaleWidth, Double scaleHeight) = this.GetScale();
            Double relativeDeltaX = scaleWidth > 0 ? deltaX / scaleWidth : 0;
            Double relativeDeltaY = scaleHeight > 0 ? deltaY / scaleHeight : 0;

            if (this.dragMode == DragMode.Move)
            {
                Double newX = Clamp(
                    this.dragStartBounds.X + relativeDeltaX,
                    0,
                    1 - this.boundWindow.Width);
                Double newY = Clamp(
                    this.dragStartBounds.Y + relativeDeltaY,
                    0,
                    1 - this.boundWindow.Height);

                this.ApplyMove(newX, newY);
            }
            else
            {
                this.ApplyResize(relativeDeltaX, relativeDeltaY);
            }
        }

        /// <summary>
        /// Ends the in-progress drag.
        /// </summary>
        /// <param name="e">The <see cref="PointerReleasedEventArgs"/>.</param>
        private void OnDragPointerReleased(PointerReleasedEventArgs e)
        {
            if (this.dragMode == DragMode.None)
            {
                return;
            }

            if (this.dragMode == DragMode.Move)
            {
                this.TryStackOnTitleBarDrop(e);
            }

            this.dragMode = DragMode.None;
            this.resizeEdge = ResizeEdge.None;
            this.dragCoordinateSpace = null;
            e.Pointer.Capture(null);
        }

        /// <summary>
        /// Requests that the current window's tabs be stacked onto another window when the
        /// title bar drag ends over that window's title bar.
        /// </summary>
        /// <param name="e">The <see cref="PointerReleasedEventArgs"/> ending the drag.</param>
        private void TryStackOnTitleBarDrop(PointerReleasedEventArgs e)
        {
            if (this.boundWindow is null)
            {
                return;
            }

            PixelPoint screenPoint = this.PointToScreen(e.GetPosition(this));
            Double deltaX = screenPoint.X - this.dragStartScreenPoint.X;
            Double deltaY = screenPoint.Y - this.dragStartScreenPoint.Y;
            Double distance = Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));

            // A press and release without meaningful movement is a click, not a drop.
            if (distance < StackDropMinimumDragDistance)
            {
                return;
            }

            if (this.FindStackTarget(screenPoint) is { } target)
            {
                this.boundWindow.RequestStack(target.Id);
            }
        }

        /// <summary>
        /// Finds the window whose title bar is under the specified screen point, if any.
        /// </summary>
        /// <remarks>
        /// When multiple windows' title bars contain the point, a window in a different
        /// top-level is preferred because it is physically on top of the current window.
        /// Otherwise, the window with the highest Z index is used.
        /// </remarks>
        /// <param name="screenPoint">The pointer position in screen coordinates.</param>
        /// <returns>The <see cref="WorkspaceWindowViewModel"/> under the point, or <c>null</c> if none.</returns>
        private WorkspaceWindowViewModel? FindStackTarget(PixelPoint screenPoint)
        {
            TopLevel? ownTopLevel = TopLevel.GetTopLevel(this);
            Point point = new(screenPoint.X, screenPoint.Y);
            WorkspaceWindowViewModel? best = null;
            Int32 bestZIndex = Int32.MinValue;

            foreach (WorkspaceWindow window in this.GetWorkspaceWindows())
            {
                if (ReferenceEquals(window, this) || window.boundWindow is null)
                {
                    continue;
                }

                if (window.GetTitleBarScreenRect() is not { } titleBarRect || !titleBarRect.Contains(point))
                {
                    continue;
                }

                if (!ReferenceEquals(TopLevel.GetTopLevel(window), ownTopLevel))
                {
                    return window.boundWindow;
                }

                if (window.boundWindow.ZIndex > bestZIndex)
                {
                    best = window.boundWindow;
                    bestZIndex = window.boundWindow.ZIndex;
                }
            }

            return best;
        }

        /// <summary>
        /// Gets the screen-space bounds of the current instance's title bar.
        /// </summary>
        /// <returns>The title bar bounds in screen coordinates, or <c>null</c> if the title bar is not available.</returns>
        private Rect? GetTitleBarScreenRect()
        {
            if (this.templateNameScope?.Find<Control>("PART_TitleBar") is not { } titleBar || titleBar.Bounds.Size == default)
            {
                return null;
            }

            // A title bar whose visual tree is detached (for example, because its floating host is
            // closing) cannot be projected to screen coordinates; PointToScreen would throw.
            if (!titleBar.IsAttachedToVisualTree())
            {
                return null;
            }

            PixelPoint origin = titleBar.PointToScreen(new Point(0, 0));
            return new Rect(origin.X, origin.Y, titleBar.Bounds.Width, titleBar.Bounds.Height);
        }

        /// <summary>
        /// Gets all <see cref="WorkspaceWindow"/> instances in the current top-level and in any
        /// floating windows managed by the owning <see cref="WorkspaceControl"/>.
        /// </summary>
        /// <returns>An enumerable of the <see cref="WorkspaceWindow"/> instances found.</returns>
        private IEnumerable<WorkspaceWindow> GetWorkspaceWindows()
        {
            TopLevel? ownTopLevel = TopLevel.GetTopLevel(this);

            if (ownTopLevel is not null)
            {
                foreach (WorkspaceWindow window in ownTopLevel.GetVisualDescendants().OfType<WorkspaceWindow>())
                {
                    yield return window;
                }
            }

            WindowManager? windowManager = this.FindWorkspaceControl()?.Manager?.WindowManager;

            if (windowManager is not null)
            {
                List<IWindow> windows = [];

                if (windowManager.MainWindow is { } mainWindow)
                {
                    windows.Add(mainWindow);
                }

                windows.AddRange(windowManager.Windows);

                foreach (IWindow window in windows)
                {
                    if (window is AvaloniaWindowAdapter { Window: { } avaloniaWindow } && !ReferenceEquals(avaloniaWindow, ownTopLevel))
                    {
                        foreach (WorkspaceWindow workspaceWindow in avaloniaWindow.GetVisualDescendants().OfType<WorkspaceWindow>())
                        {
                            yield return workspaceWindow;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Finds the <see cref="WorkspaceControl"/> that hosts the current instance, either as an
        /// ancestor (when attached) or in the owner of the floating window (when floating).
        /// </summary>
        /// <returns>The hosting <see cref="WorkspaceControl"/>, or <c>null</c> if none is found.</returns>
        private WorkspaceControl? FindWorkspaceControl()
        {
            return this.FindAncestorOfType<WorkspaceControl>() is { } workspaceControl
                ? workspaceControl
                : this.GetFloatingWindow()?.Owner?.GetVisualDescendants().OfType<WorkspaceControl>().FirstOrDefault();
        }

        /// <summary>
        /// Brings the window to the front and raises the activate request.
        /// </summary>
        private void Activate()
        {
            if (this.boundWindow is null)
            {
                return;
            }

            this.boundWindow.RequestActivate();
        }

        /// <summary>
        /// Raises the move request and applies it to the view model unless cancelled.
        /// </summary>
        /// <param name="x">The requested workspace-relative X.</param>
        /// <param name="y">The requested workspace-relative Y.</param>
        private void ApplyMove(Double x, Double y)
        {
            WorkspaceWindowViewModel window = this.boundWindow!;
            WindowMoveRequestedEventArgs args = window.RequestMove(x, y);

            if (!args.Cancel)
            {
                window.X = args.X;
                window.Y = args.Y;
            }
        }

        /// <summary>
        /// Raises the resize request and applies it to the view model unless cancelled.
        /// </summary>
        /// <param name="relativeDeltaX">The workspace-relative horizontal delta of the drag.</param>
        /// <param name="relativeDeltaY">The workspace-relative vertical delta of the drag.</param>
        private void ApplyResize(Double relativeDeltaX, Double relativeDeltaY)
        {
            WorkspaceWindowViewModel window = this.boundWindow!;
            Rect start = this.dragStartBounds;
            Double x = start.X;
            Double y = start.Y;
            Double width = start.Width;
            Double height = start.Height;

            switch (this.resizeEdge)
            {
                case ResizeEdge.North:
                    y = Clamp(y + relativeDeltaY, 0, start.Y + start.Height - MinimumRelativeSize);
                    height = start.Y + start.Height - y;
                    break;

                case ResizeEdge.South:
                    height = Clamp(height + relativeDeltaY, MinimumRelativeSize, 1 - start.Y);
                    break;

                case ResizeEdge.East:
                    width = Clamp(width + relativeDeltaX, MinimumRelativeSize, 1 - start.X);
                    break;

                case ResizeEdge.West:
                    x = Clamp(x + relativeDeltaX, 0, start.X + start.Width - MinimumRelativeSize);
                    width = start.X + start.Width - x;
                    break;

                case ResizeEdge.NorthEast:
                    y = Clamp(y + relativeDeltaY, 0, start.Y + start.Height - MinimumRelativeSize);
                    height = start.Y + start.Height - y;
                    width = Clamp(width + relativeDeltaX, MinimumRelativeSize, 1 - start.X);
                    break;

                case ResizeEdge.NorthWest:
                    x = Clamp(x + relativeDeltaX, 0, start.X + start.Width - MinimumRelativeSize);
                    width = start.X + start.Width - x;
                    y = Clamp(y + relativeDeltaY, 0, start.Y + start.Height - MinimumRelativeSize);
                    height = start.Y + start.Height - y;
                    break;

                case ResizeEdge.SouthEast:
                    width = Clamp(width + relativeDeltaX, MinimumRelativeSize, 1 - start.X);
                    height = Clamp(height + relativeDeltaY, MinimumRelativeSize, 1 - start.Y);
                    break;

                case ResizeEdge.SouthWest:
                    x = Clamp(x + relativeDeltaX, 0, start.X + start.Width - MinimumRelativeSize);
                    width = start.X + start.Width - x;
                    height = Clamp(height + relativeDeltaY, MinimumRelativeSize, 1 - start.Y);
                    break;

                case ResizeEdge.None:
                default:
                    break;
            }

            WindowResizeRequestedEventArgs args = window.RequestResize(width, height);

            if (!args.Cancel)
            {
                window.SetBounds(x, y, args.Width, args.Height);
            }
        }

        /// <summary>
        /// Computes the pixel scale of the canvas from the window's rendered size and relative bounds.
        /// </summary>
        /// <returns>A tuple of (pixels per relative unit horizontally, pixels per relative unit vertically).</returns>
        private (Double Width, Double Height) GetScale()
        {
            if (this.boundWindow is null)
            {
                return (1, 1);
            }

            Size rendered = this.Bounds.Size;

            Double scaleWidth = this.boundWindow.Width > 0 ? rendered.Width / this.boundWindow.Width : 1;
            Double scaleHeight = this.boundWindow.Height > 0 ? rendered.Height / this.boundWindow.Height : 1;

            return (scaleWidth, scaleHeight);
        }

        /// <summary>
        /// Gets the top-level <see cref="FloatingWindowHost"/> hosting the current instance, or <c>null</c>
        /// when hosted in the workspace canvas.
        /// </summary>
        /// <returns>The floating <see cref="FloatingWindowHost"/>, or <c>null</c> if not floating.</returns>
        private FloatingWindowHost? GetFloatingWindow()
        {
            return TopLevel.GetTopLevel(this) as FloatingWindowHost;
        }

        /// <summary>
        /// Applies a drag delta to a floating window, moving or resizing the OS window.
        /// </summary>
        /// <param name="window">The floating OS window.</param>
        /// <param name="deltaX">The horizontal drag delta in pixels.</param>
        /// <param name="deltaY">The vertical drag delta in pixels.</param>
        private void ApplyFloatingDrag(Window window, Double deltaX, Double deltaY)
        {
            if (this.dragMode == DragMode.Move)
            {
                window.Position = new PixelPoint(
                    this.floatingStartPosition.X + (Int32)Math.Round(deltaX),
                    this.floatingStartPosition.Y + (Int32)Math.Round(deltaY));
            }
            else
            {
                this.ApplyFloatingResize(window, deltaX, deltaY);
            }
        }

        /// <summary>
        /// Applies a resize drag delta to a floating window, adjusting the OS window's size and position.
        /// </summary>
        /// <param name="window">The floating OS window.</param>
        /// <param name="deltaX">The horizontal drag delta in pixels.</param>
        /// <param name="deltaY">The vertical drag delta in pixels.</param>
        private void ApplyFloatingResize(Window window, Double deltaX, Double deltaY)
        {
            Double startX = this.floatingStartPosition.X;
            Double startY = this.floatingStartPosition.Y;
            Double startWidth = this.floatingStartSize.Width;
            Double startHeight = this.floatingStartSize.Height;

            Double x = startX;
            Double y = startY;
            Double width = startWidth;
            Double height = startHeight;

            switch (this.resizeEdge)
            {
                case ResizeEdge.North:
                    y = Math.Min(startY + deltaY, startY + startHeight - MinimumFloatingSize);
                    height = startY + startHeight - y;
                    break;

                case ResizeEdge.South:
                    height = Math.Max(MinimumFloatingSize, startHeight + deltaY);
                    break;

                case ResizeEdge.East:
                    width = Math.Max(MinimumFloatingSize, startWidth + deltaX);
                    break;

                case ResizeEdge.West:
                    x = Math.Min(startX + deltaX, startX + startWidth - MinimumFloatingSize);
                    width = startX + startWidth - x;
                    break;

                case ResizeEdge.NorthEast:
                    y = Math.Min(startY + deltaY, startY + startHeight - MinimumFloatingSize);
                    height = startY + startHeight - y;
                    width = Math.Max(MinimumFloatingSize, startWidth + deltaX);
                    break;

                case ResizeEdge.NorthWest:
                    x = Math.Min(startX + deltaX, startX + startWidth - MinimumFloatingSize);
                    width = startX + startWidth - x;
                    y = Math.Min(startY + deltaY, startY + startHeight - MinimumFloatingSize);
                    height = startY + startHeight - y;
                    break;

                case ResizeEdge.SouthEast:
                    width = Math.Max(MinimumFloatingSize, startWidth + deltaX);
                    height = Math.Max(MinimumFloatingSize, startHeight + deltaY);
                    break;

                case ResizeEdge.SouthWest:
                    x = Math.Min(startX + deltaX, startX + startWidth - MinimumFloatingSize);
                    width = startX + startWidth - x;
                    height = Math.Max(MinimumFloatingSize, startHeight + deltaY);
                    break;

                case ResizeEdge.None:
                default:
                    break;
            }

            window.Width = width;
            window.Height = height;
            window.Position = new PixelPoint((Int32)Math.Round(x), (Int32)Math.Round(y));
        }
    }
}
