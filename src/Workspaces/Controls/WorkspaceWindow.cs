// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Meringue.Workspaces.Events;
using Meringue.Workspaces.Services;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Controls
{
    /// <summary>A window on the workspace canvas: a titled, movable, resizable tab panel.</summary>
    /// <remarks>
    /// The <see cref="WorkspaceWindowViewModel"/> is expected to be the DataContext.
    /// Geometry is expressed in workspace-relative coordinates (fractions of the canvas); this
    /// control converts pointer deltas (pixels) to those units using its own rendered size.
    /// </remarks>
    public class WorkspaceWindow : TemplatedControl
    {
        /// <summary>The minimum pixel size a floated window can be resized to.</summary>
        private const Double MinimumFloatingSize = 100;

        /// <summary>
        /// The minimum pixel distance a title bar drag must travel before a drop on another
        /// window's title bar is treated as a stack request rather than a simple click.
        /// </summary>
        private const Double StackDropMinimumDragDistance = 4;

        /// <summary>Defines the <see cref="IsActive"/> property for binding.</summary>
        public static readonly StyledProperty<Boolean> IsActiveProperty =
            AvaloniaProperty.Register<WorkspaceWindow, Boolean>(nameof(IsActive));

        /// <summary>The <see cref="WorkspaceWindowViewModel"/> currently bound, if any.</summary>
        private WorkspaceWindowViewModel? boundWindow;

        /// <summary>
        /// The stable coordinate space used to measure drag deltas. Measuring in the window's own
        /// space would move with the window and cause the drag to oscillate.
        /// </summary>
        private Visual? dragCoordinateSpace;

        /// <summary>The current drag operation, if any.</summary>
        private DragMode dragMode = DragMode.None;

        /// <summary>The pointer position (in the drag coordinate space) at the start of the current drag.</summary>
        private Point dragStartPoint;

        /// <summary>The pointer's screen position at the start of the current drag.</summary>
        private PixelPoint dragStartScreenPoint;

        /// <summary>The window's top-left screen position at the start of the current drag.</summary>
        private PixelPoint dragStartWindowScreenOrigin;

        /// <summary>The workspace-relative bounds captured at the start of the current drag.</summary>
        private Rect dragStartBounds;

        /// <summary>The pointer's screen position at the start of the current floating drag.</summary>
        private PixelPoint floatingStartPointerScreen;

        /// <summary>The floating window's position at the start of the current drag, when floating.</summary>
        private PixelPoint floatingStartPosition;

        /// <summary>The floating window's size at the start of the current drag, when floating.</summary>
        private Size floatingStartSize;

        /// <summary>The edge being dragged during a resize.</summary>
        private ResizeEdge resizeEdge = ResizeEdge.None;

        /// <summary>The template name scope, available once the template is applied.</summary>
        private INameScope? templateNameScope;

        /// <summary>The type of drag currently being done, if any.</summary>
        private enum DragMode
        {
            /// <summary>No drag in progress.</summary>
            None,

            /// <summary>The window is being moved via the title bar.</summary>
            Move,

            /// <summary>The window is being resized via a grip.</summary>
            Resize,
        }

        /// <summary>Which edge or corner is being dragged during a resize.</summary>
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
        /// Gets or sets a value indicating whether this window is the active window in its workspace.
        /// </summary>
        /// <remarks>
        /// Bound to <see cref="WorkspaceWindowViewModel.IsActive"/>. Consumers can style the active
        /// window, e.g. <c>&lt;Style Selector="workspaces|WorkspaceWindow[IsActive=true]"&gt;</c>.
        /// </remarks>
        public Boolean IsActive
        {
            get => this.GetValue(IsActiveProperty);
            set => this.SetValue(IsActiveProperty, value);
        }

        /// <summary>
        /// Gets the drag ghost window shown for the current drag, or <c>null</c> when no ghost
        /// is shown.
        /// </summary>
        /// <remarks>
        /// Exposed for tests so the ghost lifecycle can be observed without simulating the
        /// operating system's window manager.
        /// </remarks>
        // TODO: Remove once the ghost lifecycle is observable through public behavior.
        internal DragGhostWindow? DragGhost { get; private set; }

        /// <summary>
        /// Enables or disables the title bar menu items based on whether the window
        /// is floating so that unavailable options are greyed out.
        /// </summary>
        /// <param name="isFloating">Whether the window is currently floating.</param>
        /// <param name="floatItem">The "Detach" menu item.</param>
        /// <param name="attachItem">The "Attach" menu item.</param>
        // TODO: Refactor tests so this is private.
        internal static void UpdateTitleBarMenuItems(Boolean isFloating, MenuItem floatItem, MenuItem attachItem)
        {
            floatItem.IsEnabled = !isFloating;
            attachItem.IsEnabled = isFloating;
        }

        /// <summary>
        /// Gets the drag ghost window shown for the current drag, or <c>null</c> when no ghost
        /// is shown.
        /// </summary>
        /// <remarks>
        /// Exposed for tests so the ghost lifecycle can be observed without simulating the
        /// operating system's window manager.
        /// </remarks>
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
            this.AttachResizeGrip(e.NameScope, "PART_ResizeNE", ResizeEdge.NorthEast);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeE", ResizeEdge.East);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeSE", ResizeEdge.SouthEast);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeS", ResizeEdge.South);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeSW", ResizeEdge.SouthWest);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeW", ResizeEdge.West);
            this.AttachResizeGrip(e.NameScope, "PART_ResizeNW", ResizeEdge.NorthWest);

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

            if (this.boundWindow is not null)
            {
                // Bind IsActive to DataContext.IsActive. Binding tracks DataContext changes
                // automatically, so we don't need to unbind manually.
                _ = this.Bind(
                    WorkspaceWindow.IsActiveProperty,
                    new Binding(nameof(WorkspaceWindowViewModel.IsActive)));

                if (this.templateNameScope is not null)
                {
                    this.BindWindow(this.boundWindow);
                }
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
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            base.OnPointerReleased(e);

            this.OnDragPointerReleased(e);
        }

        /// <inheritdoc/>
        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);

            // A lost capture ends the drag without a release event, so the drag state and the
            // ghost window shown for a move drag must be cleaned up here. The release path has
            // already cleared the drag state by the time it drops the capture, which makes this
            // a no-op for normal drags.
            this.dragMode = DragMode.None;
            this.resizeEdge = ResizeEdge.None;
            this.dragCoordinateSpace = null;
            this.CloseDragGhost();
        }

        /// <inheritdoc/>
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);

            // A drag in progress is abandoned if this control is taken off the visual tree before
            // a release arrives (for example, when a cross-workspace move removes the window from
            // the source canvas). Clear the drag state and close the ghost window here so a ghost
            // cannot be stranded on a discarded control and stay visible on screen.
            if (this.dragMode != DragMode.None)
            {
                this.dragMode = DragMode.None;
                this.resizeEdge = ResizeEdge.None;
                this.dragCoordinateSpace = null;
                this.CloseDragGhost();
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
        /// Finds the <see cref="WorkspaceControl"/> whose rendered bounds contain the specified
        /// screen point, searching every visible top-level window in the application.
        /// </summary>
        /// <param name="screenPoint">The pointer position in screen coordinates.</param>
        /// <returns>The <see cref="WorkspaceControl"/> under the point, or <c>null</c> if none.</returns>
        private static WorkspaceControl? FindWorkspaceControlUnderPointer(PixelPoint screenPoint)
        {
            Point point = new(screenPoint.X, screenPoint.Y);

            if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime lifetime)
            {
                return null;
            }

            foreach (Window window in lifetime.Windows)
            {
                if (!window.IsVisible)
                {
                    continue;
                }

                foreach (WorkspaceControl control in window.GetSelfAndVisualDescendants().OfType<WorkspaceControl>())
                {
                    if (!control.IsAttachedToVisualTree() || control.Bounds.Size == default)
                    {
                        continue;
                    }

                    PixelPoint origin = control.PointToScreen(new Point(0, 0));
                    Rect rect = new(origin.X, origin.Y, control.Bounds.Width, control.Bounds.Height);

                    if (rect.Contains(point))
                    {
                        return control;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Centers a moved window on the drop point within the target workspace's canvas.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that was moved.</param>
        /// <param name="target">The <see cref="WorkspaceControl"/> the window was moved to.</param>
        /// <param name="screenPoint">The drop point in screen coordinates.</param>
        private static void PositionWindowAtDropPoint(WorkspaceWindowViewModel window, WorkspaceControl target, PixelPoint screenPoint)
        {
            Workspace? canvas = target.GetVisualDescendants().OfType<Workspace>().FirstOrDefault();

            if (canvas is null || canvas.Bounds.Size == default)
            {
                return;
            }

            Point local = canvas.PointToClient(screenPoint);
            Double relativeX = local.X / canvas.Bounds.Width;
            Double relativeY = local.Y / canvas.Bounds.Height;

            window.X = Math.Clamp(relativeX - (window.Width / 2), 0, 1 - window.Width);
            window.Y = Math.Clamp(relativeY - (window.Height / 2), 0, 1 - window.Height);
        }

        /// <summary>Brings the window to the front and raises the activate request.</summary>
        private void Activate() => this.boundWindow?.RequestActivate();

        /// <summary>Applies a drag delta to a floating window, moving or resizing the OS window.</summary>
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

        /// <summary>Applies a resize drag delta to a floating window, adjusting the OS window's size and position.</summary>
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

        /// <summary>Raises the move request and applies it to the view model unless cancelled.</summary>
        /// <param name="x">The requested workspace-relative X.</param>
        /// <param name="y">The requested workspace-relative Y.</param>
        private void ApplyMove(Double x, Double y)
        {
            WorkspaceWindowViewModel window = this.boundWindow!;
            WindowMoveRequestedEventArgs args = window.RequestMove(x, y);

            if (!args.Cancel)
            {
                window.IsAutoX = false;
                window.IsAutoY = false;
                window.X = x;
                window.Y = y;
            }
        }

        /// <summary>Raises the resize request and applies it to the view model unless cancelled.</summary>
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
                    y = Math.Clamp(y + relativeDeltaY, 0, start.Y + start.Height - WorkspaceWindowViewModel.MinimumRelativeSize);
                    height = start.Y + start.Height - y;
                    break;

                case ResizeEdge.South:
                    height = Math.Clamp(height + relativeDeltaY, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - start.Y);
                    break;

                case ResizeEdge.East:
                    width = Math.Clamp(width + relativeDeltaX, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - start.X);
                    break;

                case ResizeEdge.West:
                    x = Math.Clamp(x + relativeDeltaX, 0, start.X + start.Width - WorkspaceWindowViewModel.MinimumRelativeSize);
                    width = start.X + start.Width - x;
                    break;

                case ResizeEdge.NorthEast:
                    y = Math.Clamp(y + relativeDeltaY, 0, start.Y + start.Height - WorkspaceWindowViewModel.MinimumRelativeSize);
                    height = start.Y + start.Height - y;
                    width = Math.Clamp(width + relativeDeltaX, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - start.X);
                    break;

                case ResizeEdge.NorthWest:
                    x = Math.Clamp(x + relativeDeltaX, 0, start.X + start.Width - WorkspaceWindowViewModel.MinimumRelativeSize);
                    width = start.X + start.Width - x;
                    y = Math.Clamp(y + relativeDeltaY, 0, start.Y + start.Height - WorkspaceWindowViewModel.MinimumRelativeSize);
                    height = start.Y + start.Height - y;
                    break;

                case ResizeEdge.SouthEast:
                    width = Math.Clamp(width + relativeDeltaX, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - start.X);
                    height = Math.Clamp(height + relativeDeltaY, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - start.Y);
                    break;

                case ResizeEdge.SouthWest:
                    x = Math.Clamp(x + relativeDeltaX, 0, start.X + start.Width - WorkspaceWindowViewModel.MinimumRelativeSize);
                    width = start.X + start.Width - x;
                    height = Math.Clamp(height + relativeDeltaY, WorkspaceWindowViewModel.MinimumRelativeSize, 1 - start.Y);
                    break;

                case ResizeEdge.None:
                default:
                    break;
            }

            WindowResizeRequestedEventArgs args = window.RequestResize(width, height);

            if (!args.Cancel)
            {
                window.SetBounds(x, y, width, height);
            }
        }

        /// <summary>Attaches the drag handlers for a resize grip.</summary>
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
        /// Attaches a context menu to the window's title bar that offers to float the currently selected item.
        /// </summary>
        /// <param name="nameScope">The template name scope.</param>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> bound to the current instance.</param>
        private void AttachTitleBarContextMenu(INameScope nameScope, WorkspaceWindowViewModel window)
        {
            if (nameScope.Find<Control>("PART_TitleBar") is not { } titleBar)
            {
                return;
            }

            MenuItem floatItem = new() { Header = "Detach" };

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

            MenuItem attachItem = new() { Header = "Attach" };

            attachItem.Click += (_, _) =>
            {
                // Attaching only makes sense for a window that is currently floated.
                if (this.GetFloatingWindow() is not null)
                {
                    window.RequestAttach();
                }
            };

            ContextMenu contextMenu = new()
            {
                Items = { floatItem, attachItem },
            };
            contextMenu.Opened += (_, _) => WorkspaceWindow.UpdateTitleBarMenuItems(this.GetFloatingWindow() is not null, floatItem, attachItem);
            titleBar.ContextMenu = contextMenu;
        }

        /// <summary>Captures the pointer and records the starting state for a drag.</summary>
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
            this.dragStartWindowScreenOrigin = this.PointToScreen(new Point(0, 0));
            this.dragStartBounds = this.boundWindow!.Bounds;

            if (this.GetFloatingWindow() is { } floating)
            {
                this.floatingStartPosition = floating.Position;
                this.floatingStartSize = new Size(floating.Width, floating.Height);
                this.floatingStartPointerScreen = GetPointerScreenPosition(floating, e);
            }

            e.Pointer.Capture(this);

            // Canvas-hosted move drags also show a drag ghost: the in-canvas preview cannot
            // paint beyond the source workspace, so a borderless topmost window carrying a
            // snapshot of the dragged window keeps the preview visible while the drag
            // crosses into an adjacent workspace or leaves the application window. A
            // floating drag is already hosted by a top-level OS window.
            if (mode == DragMode.Move && this.GetFloatingWindow() is null)
            {
                this.CreateDragGhost();
            }
        }

        /// <summary>Binds the window chrome buttons to the view model's request events.</summary>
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

        /// <summary>Finds the window whose title bar is under the specified screen point, if any.</summary>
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
        /// Gets the top-level <see cref="FloatingWindowHost"/> hosting the current instance, or <c>null</c>
        /// when hosted in the workspace canvas.
        /// </summary>
        /// <returns>The floating <see cref="FloatingWindowHost"/>, or <c>null</c> if not floating.</returns>
        private FloatingWindowHost? GetFloatingWindow() => TopLevel.GetTopLevel(this) as FloatingWindowHost;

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

        /// <summary>Gets the screen-space bounds of the current instance's title bar.</summary>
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
        /// Determines whether the pointer position for the given event is inside the workspace
        /// canvas, so an in-progress drag can be told apart from a drag-to-float.
        /// </summary>
        /// <param name="e">The <see cref="PointerEventArgs"/> to inspect.</param>
        /// <returns><c>true</c> when the pointer is inside the canvas; otherwise <c>false</c>.</returns>
        private Boolean IsPointerInsideCanvas(PointerEventArgs e)
        {
            if (this.dragCoordinateSpace is not Workspace canvas)
            {
                return true;
            }

            return canvas.Bounds.Contains(e.GetPosition(canvas));
        }

        /// <summary>
        /// Creates and shows the drag ghost window for the current move drag so the dragged
        /// window's preview stays visible outside the source workspace.
        /// </summary>
        /// <remarks>
        /// The ghost is skipped when the window is maximized, because a maximized window never
        /// moves during a drag, or when it has not been laid out, because there is nothing to
        /// capture yet.
        /// </remarks>
        private void CreateDragGhost()
        {
            // A ghost left over from an earlier interrupted drag would otherwise be orphaned when
            // this reference is overwritten, so close any existing ghost before creating a new one.
            this.CloseDragGhost();

            if (this.boundWindow is null
                || this.boundWindow.State == WindowState.Maximized
                || TopLevel.GetTopLevel(this) is not Window owner
                || this.Bounds.Size is not { Width: > 0, Height: > 0 })
            {
                return;
            }

            this.DragGhost = new DragGhostWindow(owner, this);

            // Start the ghost exactly over the dragged window so it does not flash at the
            // screen origin before the first pointer move repositions it.
            this.DragGhost.Position = this.dragStartWindowScreenOrigin;
            this.DragGhost.Show();
        }

        /// <summary>
        /// Updates the drag ghost's position so it stays exactly over the dragged window.
        /// </summary>
        /// <param name="x">The window's current workspace-relative X, after clamping.</param>
        /// <param name="y">The window's current workspace-relative Y, after clamping.</param>
        /// <remarks>
        /// The ghost is positioned from the window's intended position rather than from the raw
        /// pointer. When the in-canvas clamp holds the window at the canvas edge, positioning
        /// the ghost from the raw pointer would let it run ahead of the window, and the two
        /// previews read as a duplicated window; deriving the ghost's position from the same
        /// clamped coordinates the window uses keeps them aligned. Because the scale is the
        /// canvas size, an unclamped drag still tracks the pointer 1:1.
        /// </remarks>
        private void UpdateDragGhostPosition(Double x, Double y)
        {
            if (this.DragGhost is not { } ghost)
            {
                return;
            }

            (Double scaleWidth, Double scaleHeight) = this.GetScale();

            ghost.Position = new PixelPoint(
                (Int32)Math.Round(this.dragStartWindowScreenOrigin.X + ((x - this.dragStartBounds.X) * scaleWidth)),
                (Int32)Math.Round(this.dragStartWindowScreenOrigin.Y + ((y - this.dragStartBounds.Y) * scaleHeight)));
        }

        /// <summary>Closes the drag ghost window, if one was shown for the current drag.</summary>
        private void CloseDragGhost()
        {
            if (this.DragGhost is { } ghost)
            {
                this.DragGhost = null;
                ghost.Close();
            }
        }

        /// <summary>Applies the in-progress drag to the view model.</summary>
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
                Double newX = this.dragStartBounds.X + relativeDeltaX;
                Double newY = this.dragStartBounds.Y + relativeDeltaY;

                // While the pointer is inside the canvas, the window is clamped to the canvas.
                // Outside, the preview follows the pointer 1:1 so a release can float the
                // window at the pointer location. Maximized windows never move.
                if (this.boundWindow.State == WindowState.Maximized || this.IsPointerInsideCanvas(e))
                {
                    newX = Math.Clamp(newX, 0, 1 - this.boundWindow.Width);
                    newY = Math.Clamp(newY, 0, 1 - this.boundWindow.Height);
                }

                this.ApplyMove(newX, newY);

                // Position the ghost from the applied (possibly clamped) window position so it
                // never runs ahead of the window when the clamp holds it at the canvas edge.
                this.UpdateDragGhostPosition(this.boundWindow.X, this.boundWindow.Y);
            }
            else
            {
                this.ApplyResize(relativeDeltaX, relativeDeltaY);
            }
        }

        /// <summary>Ends the in-progress drag.</summary>
        /// <param name="e">The <see cref="PointerReleasedEventArgs"/>.</param>
        private void OnDragPointerReleased(PointerReleasedEventArgs e)
        {
            if (this.dragMode == DragMode.None)
            {
                return;
            }

            if (this.dragMode == DragMode.Move)
            {
                // Claim the drop in priority order: stacking onto another window in the same
                // workspace, then moving to another workspace, then floating. The first handler to
                // claim the drop wins, so a cross-workspace drop is not floated by the fallback.
                if (!this.TryStackOnTitleBarDrop(e)
                    && !this.TryMoveToWorkspaceOnRelease(e))
                {
                    _ = this.TryFloatOnOutsideRelease(e);
                }
            }

            this.dragMode = DragMode.None;
            this.resizeEdge = ResizeEdge.None;
            this.dragCoordinateSpace = null;
            this.CloseDragGhost();
            e.Pointer.Capture(null);
        }

        /// <summary>Begins a resize drag when a resize grip is pressed.</summary>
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

        /// <summary>Handles a drag over the title bar so a dragged tab offers a move effect.</summary>
        /// <param name="sender">The title bar control.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnTitleBarDragOver(Object? sender, DragEventArgs eventArgs)
        {
            if (this.boundWindow is not null && eventArgs.DataTransfer.Formats.Contains(WindowPaneViewModel.WindowPaneDragFormat))
            {
                eventArgs.DragEffects = DragDropEffects.Move;
                eventArgs.Handled = true;
            }
        }

        /// <summary>
        /// Handles a tab dropped on the title bar by moving the tab into this window, selecting it, and activating the window.
        /// </summary>
        /// <param name="sender">The title bar control.</param>
        /// <param name="eventArgs">The <see cref="DragEventArgs"/> for the event.</param>
        private void OnTitleBarDrop(Object? sender, DragEventArgs eventArgs)
        {
            if (this.boundWindow is null || !eventArgs.DataTransfer.Formats.Contains(WindowPaneViewModel.WindowPaneDragFormat))
            {
                return;
            }

            if (eventArgs.DataTransfer.TryGetValue(WindowPaneViewModel.WindowPaneDragFormat) is { } pane)
            {
                pane.RequestMove(this.boundWindow);
                this.boundWindow.Selected = pane;
                this.Activate();
            }

            eventArgs.Handled = true;
        }

        /// <summary>Begins a move drag when the title bar is pressed.</summary>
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
        /// Floats the current window at the pointer location when a title bar drag ends outside
        /// the workspace canvas.
        /// </summary>
        /// <param name="e">The <see cref="PointerReleasedEventArgs"/> that ended the drag.</param>
        /// <returns><c>true</c> when a float request was made; otherwise <c>false</c>.</returns>
        private Boolean TryFloatOnOutsideRelease(PointerReleasedEventArgs e)
        {
            if (this.boundWindow is not { } window
                || window.State == WindowState.Maximized
                || this.GetFloatingWindow() is not null
                || this.IsPointerInsideCanvas(e))
            {
                return false;
            }

            // Position the floated window where the preview is: the release point offset by
            // the grab offset captured at the start of the drag, so the title bar stays under
            // the pointer.
            PixelPoint releaseScreen = this.PointToScreen(e.GetPosition(this));
            PixelPoint location = new(
                releaseScreen.X - (this.dragStartScreenPoint.X - this.dragStartWindowScreenOrigin.X),
                releaseScreen.Y - (this.dragStartScreenPoint.Y - this.dragStartWindowScreenOrigin.Y));

            window.RequestFloat(location, this.Bounds.Size);
            return true;
        }

        /// <summary>
        /// Requests that the current window's tabs be stacked onto another window when the
        /// title bar drag ends over that window's title bar.
        /// </summary>
        /// <param name="e">The <see cref="PointerReleasedEventArgs"/> ending the drag.</param>
        /// <returns><c>true</c> if a stack request was made; otherwise <c>false</c>.</returns>
        private Boolean TryStackOnTitleBarDrop(PointerReleasedEventArgs e)
        {
            if (this.boundWindow is null)
            {
                return false;
            }

            PixelPoint screenPoint = this.PointToScreen(e.GetPosition(this));
            Double deltaX = screenPoint.X - this.dragStartScreenPoint.X;
            Double deltaY = screenPoint.Y - this.dragStartScreenPoint.Y;
            Double distance = Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));

            // A press and release without meaningful movement is a click, not a drop.
            if (distance < StackDropMinimumDragDistance)
            {
                return false;
            }

            // Only claim the drop as a stack when the target is owned by the same manager; a
            // stack request across managers is a no-op, so let a cross-workspace drop fall
            // through to the whole-window move instead.
            if (this.FindStackTarget(screenPoint) is { } target
                && ReferenceEquals(target.Manager, this.boundWindow.Manager))
            {
                this.boundWindow.RequestStack(target.Id);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Moves the current window to another workspace when the title bar drag ends over that
        /// workspace's canvas, without stacking the window's tabs.
        /// </summary>
        /// <remarks>
        /// The drop point is hit-tested against every <see cref="WorkspaceControl"/> in the
        /// application; when the hit control is owned by a different
        /// <see cref="Managers.WorkspaceManager"/> than the current window, the window is moved
        /// there and repositioned at the drop point. Claiming the drop prevents the float fallback
        /// from running for a cross-workspace release.
        /// </remarks>
        /// <param name="e">The <see cref="PointerReleasedEventArgs"/> ending the drag.</param>
        /// <returns><c>true</c> when the window was moved to another workspace; otherwise <c>false</c>.</returns>
        private Boolean TryMoveToWorkspaceOnRelease(PointerReleasedEventArgs e)
        {
            if (this.boundWindow is not { } window || window.Manager is not { } sourceManager)
            {
                return false;
            }

            PixelPoint screenPoint = this.PointToScreen(e.GetPosition(this));
            Double deltaX = screenPoint.X - this.dragStartScreenPoint.X;
            Double deltaY = screenPoint.Y - this.dragStartScreenPoint.Y;
            Double distance = Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));

            // A press and release without meaningful movement is a click, not a drop.
            if (distance < StackDropMinimumDragDistance)
            {
                return false;
            }

            if (WorkspaceWindow.FindWorkspaceControlUnderPointer(screenPoint) is not { } target
                || target.Manager is not { } targetManager
                || ReferenceEquals(targetManager, sourceManager))
            {
                return false;
            }

            // MoveWindow removes this control from the source canvas (or clears the floating
            // host's DataContexts), which nulls this.boundWindow; the captured view model is
            // used to reposition the window after the move.
            if (sourceManager.MoveWindow(window, targetManager))
            {
                WorkspaceWindow.PositionWindowAtDropPoint(window, target, screenPoint);
                return true;
            }

            return false;
        }
    }
}
