// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// A transient top-level window that displays a bitmap snapshot of a <see cref="WorkspaceWindow"/> while it
    /// is being dragged, so the preview stays visible when the drag crosses into an adjacent workspace or
    /// leaves the application window entirely.
    /// </summary>
    /// <remarks>
    /// A <see cref="WorkspaceWindow"/>'s in-canvas preview can never paint outside its own workspace, so use a
    /// borderless, non-activating, topmost window following the pointer.  Use a snapshot of the window at drag
    /// start - we don't try to live update it during the operation.
    /// </remarks>
    public sealed class DragGhostWindow : FloatingWindowHost
    {
        /// <summary>The snapshot displayed by the ghost window.</summary>
        private readonly RenderTargetBitmap snapshot;

        /// <summary>Initializes a new instance of the <see cref="DragGhostWindow"/> class.</summary>
        /// <param name="owner">The owning window.</param>
        /// <param name="source">The window being dragged to capture a snapshot of.</param>
        public DragGhostWindow(Window owner, WorkspaceWindow source)
            : base(owner)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentNullException.ThrowIfNull(source);

            // The base class centers the ghost on its owner; a drag ghost instead follows
            // the pointer, which the drag logic sets through Position on every move.
            this.WindowStartupLocation = WindowStartupLocation.Manual;

            // The window does not size to its content by default, so it is sized to the snapshot's layout
            // size; the borderless client area then matches the bitmap one-for-one.
            this.Width = source.Bounds.Width;
            this.Height = source.Bounds.Height;
            this.ShowActivated = false;
            this.ShowInTaskbar = false;
            this.Topmost = true;
            this.CanResize = false;
            this.Background = Brushes.Transparent;
            this.TransparencyLevelHint = [WindowTransparencyLevel.Transparent];

            this.snapshot = CaptureSnapshot(source);

            // Displayed at the source window's layout size so the bitmap, captured at the
            // host's pixel resolution, maps one-to-one onto screen pixels.
            this.Content = new Image
            {
                Source = this.snapshot,
                Width = source.Bounds.Width,
                Height = source.Bounds.Height,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false,
            };
        }

        /// <summary>Releases the snapshot when the ghost window closes.</summary>
        /// <param name="e">The event arguments.</param>
        protected override void OnClosed(EventArgs e)
        {
            this.snapshot.Dispose();
            base.OnClosed(e);
        }

        /// <summary>Captures a pixel-accurate bitmap of the source window.</summary>
        /// <param name="source">The window to capture.</param>
        /// <returns>The captured bitmap.</returns>
        private static RenderTargetBitmap CaptureSnapshot(WorkspaceWindow source)
        {
            Double scale = LayoutHelper.GetLayoutScale(source);
            Size size = source.Bounds.Size;

            PixelSize pixelSize = new(
                Math.Max(1, (Int32)Math.Ceiling(size.Width * scale)),
                Math.Max(1, (Int32)Math.Ceiling(size.Height * scale)));

            RenderTargetBitmap bitmap = new(pixelSize, new Vector(96 * scale, 96 * scale));
            bitmap.Render(source);
            return bitmap;
        }
    }
}
