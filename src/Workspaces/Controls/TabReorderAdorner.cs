// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// Adorner for showing a visual insert indicator between tabs when reordering.
    /// </summary>
    public class TabReorderAdorner : Control
    {
        /// <summary>The height of the insertion indicator for tab reorder drops.</summary>
        private const Double InsertIndicatorHeight = 1.125;

        /// <summary>Adjusts the vertical center of the indicator to account for control padding space.</summary>
        /// <remarks>lower value = higher on screen.</remarks>
        private const Double InsertIndicatorVerticalCenter = 0.3;

        /// <summary>The size for the <see cref="Pen"/> used to draw the highlight line.</summary>
        private const Int32 PenSize = 2;

        /// <summary>
        /// Initializes a new instance of the <see cref="TabReorderAdorner"/> class.
        /// </summary>
        public TabReorderAdorner()
        {
            this.IsHitTestVisible = false;
        }

        /// <summary>Gets or sets item in <see cref="TargetPanel"/> being hovered over.</summary>
        private Int32 HoverIndex { get; set; }

        /// <summary>Gets or sets the target tab strip being adorned.</summary>
        private TabPanel? TargetPanel { get; set; }

        /// <inheritdoc/>
        public override void Render(DrawingContext context)
        {
            base.Render(context);

            if (this.TargetPanel == null || this.TargetPanel.ItemCount == 0 || this.HoverIndex < 0 || context is null)
            {
                return;
            }

            if (this.TargetPanel.ContainerFromIndex(this.HoverIndex) is TabItem tabItem)
            {
                if (tabItem.Presenter is { } header)
                {
                    // Bounds of the header in its own local space.
                    Rect headerBounds = header.Bounds;

                    // Transform to panel space. The AdornedElement's RenderTransform
                    // maps panel space to screen, so we must NOT transform to 'this'
                    // (which would include that RenderTransform and double-apply the
                    // panel offset).
                    Matrix? transform = header.TransformToVisual(this.TargetPanel);
                    if (transform.HasValue)
                    {
                        Rect rectInPanel = new(
                            transform.Value.Transform(headerBounds.TopLeft),
                            transform.Value.Transform(headerBounds.BottomRight));

                        (Point lineStart, Point lineEnd) = this.GetHighlightLine(rectInPanel);
                        Pen pen = TabReorderAdorner.GetHighlightPen();
                        context.DrawLine(pen, lineStart, lineEnd);
                    }
                }
            }
        }

        /// <summary>Sets the value of <see cref="Visual.IsVisible"/> for the current instance.</summary>
        /// <param name="isVisible">The new value for the <see cref="Visual.IsVisible"/>.</param>
        /// <remarks>Added as a null-colaesce friendly setter.</remarks>
        public void SetVisible(Boolean isVisible)
        {
            this.IsVisible = isVisible;
        }

        /// <summary>
        /// Updates which tab panel and index we are highlighting.
        /// </summary>
        /// <param name="panel">The target tab panel.</param>
        /// <param name="index">The index to show the insert line at.</param>
        public void UpdateTarget(TabPanel panel, Int32 index)
        {
            this.TargetPanel = panel;
            this.HoverIndex = index;
            this.InvalidateVisual();
        }

        /// <summary>Gets <see cref="Pen"/> to use for drawing the highlight.</summary>
        /// <returns>The <see cref="Pen"/> to use.</returns>
        private static Pen GetHighlightPen()
        {
            Pen pen = new(Brushes.Gray, TabReorderAdorner.PenSize);

            if (Application.Current?.TryFindResource("WorkspaceAccentColor", Application.Current?.ActualThemeVariant, out Object? resource) == true)
            {
                System.Diagnostics.Debug.Assert(resource != null, $"Theme resource 'WorkspaceAccentColor' was not found.");

                if (resource is Color accentColor)
                {
                    pen = new Pen(new SolidColorBrush(accentColor), TabReorderAdorner.PenSize);
                }
            }

            return pen;
        }

        /// <summary>Gets the start and end <see cref="Point"/>s for the highlight line.</summary>
        /// <param name="itemRect">The rect surrounding the item being hovered over, in panel space.</param>
        /// <returns>The start and end <see cref="Point"/>s for the line to be drawn.</returns>
        private (Point Start, Point End) GetHighlightLine(Rect itemRect)
        {
            System.Diagnostics.Debug.Assert(this.TargetPanel != null, $"{nameof(TabReorderAdorner.GetHighlightLine)} called with null {nameof(this.TargetPanel)}.");

            if (this.TargetPanel == null)
            {
                return (default, default);
            }

            Point lineStart = default;
            Point lineEnd = default;

            switch (this.TargetPanel.TabStripPlacement)
            {
                case Dock.Top:
                case Dock.Bottom:
                    {
                        Double lineHeight = itemRect.Height * TabReorderAdorner.InsertIndicatorHeight;
                        Double centerY = itemRect.Top + (itemRect.Height * TabReorderAdorner.InsertIndicatorVerticalCenter);
                        Double halfHeight = lineHeight / 2;
                        Double x = itemRect.Left - TabReorderAdorner.PenSize;

                        lineStart = new(x, centerY - halfHeight);
                        lineEnd = new(x, centerY + halfHeight);
                    }

                    break;

                case Dock.Left:
                case Dock.Right:
                    {
                        Double lineWidth = itemRect.Width * 0.75;
                        Double centerX = itemRect.Left + (itemRect.Width / 2);
                        Double halfWidth = lineWidth / 2;

                        lineStart = new(centerX - halfWidth, itemRect.Top);
                        lineEnd = new(centerX + halfWidth, itemRect.Top);
                    }

                    break;

                default:
                    System.Diagnostics.Debug.Assert(false, $"Unknown {nameof(this.TargetPanel.TabStripPlacement)}.");
                    break;
            }

            return (lineStart, lineEnd);
        }
    }
}
