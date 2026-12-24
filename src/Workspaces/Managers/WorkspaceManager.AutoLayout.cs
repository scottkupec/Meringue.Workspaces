// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Managers
{
    /// <summary>
    /// Implements auto-layout resolution for windows whose geometry was declared as
    /// <c>auto</c> via the <see cref="WorkspaceBuilder"/>.
    /// </summary>
    /// <remarks>
    /// Auto coordinates are resolved when the window is added to the workspace, in
    /// definition order, and again whenever <c>auto</c> is re-enabled at runtime via
    /// <see cref="WorkspaceManager.MoveWindow(WorkspaceWindowViewModel, Double?, Double?)"/>
    /// or <see cref="WorkspaceManager.ResizeWindow(WorkspaceWindowViewModel, Double?, Double?)"/>:
    /// <list type="bullet">
    /// <item>An <c>auto</c> X starts as far left as possible without overlapping another window.</item>
    /// <item>An <c>auto</c> Y starts as far up as possible without overlapping another window.</item>
    /// <item>An <c>auto</c> width extends to the right edge of the workspace (dynamic, at render time).</item>
    /// <item>An <c>auto</c> height extends to the bottom edge of the workspace (dynamic, at render time).</item>
    /// </list>
    /// When a row contains more than one auto-width window, or more than one auto-height window
    /// whose overlap is unavoidable, the conflicting windows are balanced (the available space
    /// is divided equally) and a debug message is emitted.
    /// </remarks>
    public partial class WorkspaceManager
    {
        /// <summary>
        /// Tolerance used when comparing workspace-relative edges so that windows whose edges
        /// merely touch are not treated as overlapping despite floating-point rounding.
        /// </summary>
        private const Double EdgeTolerance = 1e-9;

        /// <summary>
        /// Resolves the auto geometry of a window.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> to resolve.</param>
        /// <remarks>
        /// Called when a window is added to the workspace and when <c>auto</c> geometry is
        /// re-enabled at runtime. Auto X and Y are resolved to concrete workspace-relative
        /// values based on the windows already in the workspace. Auto width and height are
        /// left dynamic (they extend to the workspace edge at render time) unless a balance
        /// fallback converts them to fixed values. Floating windows do not participate.
        /// </remarks>
        internal void ResolveAutoLayout(WorkspaceWindowViewModel window)
        {
            ArgumentNullException.ThrowIfNull(window);

            if (window.IsFloating)
            {
                window.IsAutoX = false;
                window.IsAutoY = false;
                return;
            }

            if (window.IsAutoX)
            {
                window.X = this.FindLeftmostPosition(window);
                window.IsAutoX = false;
            }

            if (window.IsAutoY)
            {
                window.Y = this.FindTopmostPosition(window);
                window.IsAutoY = false;
            }

            this.BalanceAutoWidthRow(window);
            this.BalanceAutoHeightColumn(window);
        }

        /// <summary>Gets the window's effective height, extending auto heights to the bottom edge.</summary>
        /// <param name="window">The window.</param>
        /// <returns>The workspace-relative height.</returns>
        private static Double EffectiveHeight(WorkspaceWindowViewModel window) => window.IsAutoHeight ? 1.0 - window.Y : window.Height;

        /// <summary>Gets the window's effective width, extending auto widths to the right edge.</summary>
        /// <param name="window">The window.</param>
        /// <returns>The workspace-relative width.</returns>
        private static Double EffectiveWidth(WorkspaceWindowViewModel window) => window.IsAutoWidth ? 1.0 - window.X : window.Width;

        /// <summary>
        /// Rounds a workspace-relative value to remove floating-point noise from arithmetic while
        /// preserving the precision of user-specified ratios.
        /// </summary>
        /// <param name="value">The value to round.</param>
        /// <returns>The rounded value.</returns>
        private static Double Snap(Double value) => Math.Round(value, 9);

        /// <summary>Determines whether two windows' X ranges overlap (touching edges do not count).</summary>
        /// <param name="a">The first window.</param>
        /// <param name="b">The second window.</param>
        /// <returns><c>true</c> if the X ranges overlap; otherwise, <c>false</c>.</returns>
        private static Boolean XRangesOverlap(WorkspaceWindowViewModel a, WorkspaceWindowViewModel b)
            => a.X < b.X + EffectiveWidth(b) - EdgeTolerance && b.X < a.X + EffectiveWidth(a) - EdgeTolerance;

        /// <summary>Determines whether two windows' Y ranges overlap (touching edges do not count).</summary>
        /// <param name="a">The first window.</param>
        /// <param name="b">The second window.</param>
        /// <returns><c>true</c> if the Y ranges overlap; otherwise, <c>false</c>.</returns>
        private static Boolean YRangesOverlap(WorkspaceWindowViewModel a, WorkspaceWindowViewModel b)
            => a.Y < b.Y + EffectiveHeight(b) - EdgeTolerance && b.Y < a.Y + EffectiveHeight(a) - EdgeTolerance;

        /// <summary>
        /// Balances a column that contains more than one auto-height window whose overlap is
        /// unavoidable by dividing the available vertical space equally among them.
        /// </summary>
        /// <param name="window">The auto-height window that was just added.</param>
        /// <remarks>
        /// Auto-height windows extend to the bottom edge, so two of them overlap whenever
        /// their X ranges overlap. The available space is the full workspace height minus the
        /// total height of the fixed-height windows whose X range overlaps the group's. The
        /// auto-height windows are placed top to bottom from the top edge in Y order
        /// (definition order breaks ties) and their auto flag is cleared.
        /// </remarks>
        private void BalanceAutoHeightColumn(WorkspaceWindowViewModel window)
        {
            if (!window.IsAutoHeight)
            {
                return;
            }

            List<WorkspaceWindowViewModel> group =
                [window, .. this.windows.Where(o => !ReferenceEquals(o, window) && !o.IsFloating && o.IsAutoHeight && XRangesOverlap(window, o))];

            if (group.Count < 2)
            {
                return;
            }

            Debug.WriteLine($"[Workspace] Multiple auto-height windows overlap: {String.Join(", ", group.Select(w => w.Id))}. Balancing.");

            Double fixedTotal = this.windows
                .Where(o => !ReferenceEquals(o, window) && !o.IsFloating && !o.IsAutoHeight && XRangesOverlap(window, o))
                .Sum(o => o.Height);

            Double share = Math.Max(0.0, 1.0 - fixedTotal) / group.Count;
            Double cursor = 0.0;

            List<WorkspaceWindowViewModel> ordered = [.. group];
            ordered.Sort((a, b) =>
            {
                Int32 result = a.Y.CompareTo(b.Y);
                return result != 0 ? result : this.windows.IndexOf(a).CompareTo(this.windows.IndexOf(b));
            });

            foreach (WorkspaceWindowViewModel member in ordered)
            {
                member.Y = cursor;
                member.Height = share;
                member.IsAutoHeight = false;
                cursor += share;
            }
        }

        /// <summary>
        /// Balances a row that contains more than one auto-width window by dividing the
        /// available horizontal space equally among them.
        /// </summary>
        /// <param name="window">The auto-width window that was just added.</param>
        /// <remarks>
        /// A row is the set of windows whose Y ranges overlap the given window's Y range. The
        /// available space is the full workspace width minus the total width of the row's
        /// fixed-width windows. The auto-width windows are placed side by side from the left
        /// edge in X order (definition order breaks ties) and their auto flag is cleared.
        /// </remarks>
        private void BalanceAutoWidthRow(WorkspaceWindowViewModel window)
        {
            if (!window.IsAutoWidth)
            {
                return;
            }

            List<WorkspaceWindowViewModel> group =
                [window, .. this.windows.Where(o => !ReferenceEquals(o, window) && !o.IsFloating && o.IsAutoWidth && YRangesOverlap(window, o))];

            if (group.Count < 2)
            {
                return;
            }

            Debug.WriteLine($"[Workspace] Multiple auto-width windows in row: {String.Join(", ", group.Select(w => w.Id))}. Balancing.");

            Double fixedTotal = this.windows
                .Where(o => !ReferenceEquals(o, window) && !o.IsFloating && !o.IsAutoWidth && YRangesOverlap(window, o))
                .Sum(o => o.Width);

            Double share = Math.Max(0.0, 1.0 - fixedTotal) / group.Count;
            Double cursor = 0.0;

            List<WorkspaceWindowViewModel> ordered = [.. group];
            ordered.Sort((a, b) =>
            {
                Int32 result = a.X.CompareTo(b.X);
                return result != 0 ? result : this.windows.IndexOf(a).CompareTo(this.windows.IndexOf(b));
            });

            foreach (WorkspaceWindowViewModel member in ordered)
            {
                member.X = cursor;
                member.Width = share;
                member.IsAutoWidth = false;
                cursor += share;
            }
        }

        /// <summary>
        /// Finds the leftmost X position at which the window does not overlap any other window.
        /// </summary>
        /// <param name="window">The window whose auto X is being resolved.</param>
        /// <returns>The resolved workspace-relative X coordinate.</returns>
        /// <remarks>
        /// Candidate positions are 0, each overlapping window's right edge, and each
        /// overlapping window's left edge minus the window's width. Candidates are tried in
        /// ascending order and the first without overlap wins. When no candidate is free, the
        /// largest candidate is used.
        /// </remarks>
        private Double FindLeftmostPosition(WorkspaceWindowViewModel window)
        {
            Double width = EffectiveWidth(window);
            List<Double> candidates = [0.0];

            foreach (WorkspaceWindowViewModel other in this.Others(window))
            {
                if (!YRangesOverlap(window, other))
                {
                    continue;
                }

                candidates.Add(Snap(other.X + EffectiveWidth(other)));
                Double gap = Snap(other.X - width);
                if (gap > 0.0)
                {
                    candidates.Add(gap);
                }
            }

            candidates.Sort();

            foreach (Double candidate in candidates)
            {
                Double x = Math.Clamp(candidate, 0.0, 1.0 - width);
                if (!this.OverlapsAny(window, x, window.Y))
                {
                    return x;
                }
            }

            return Math.Clamp(candidates.Max(), 0.0, 1.0 - width);
        }

        /// <summary>
        /// Finds the topmost Y position at which the window does not overlap any other window.
        /// </summary>
        /// <param name="window">The window whose auto Y is being resolved.</param>
        /// <returns>The resolved workspace-relative Y coordinate.</returns>
        /// <remarks>
        /// Candidate positions are 0, each overlapping window's bottom edge, and each
        /// overlapping window's top edge minus the window's height. Candidates are tried in
        /// ascending order and the first without overlap wins. When no candidate is free, the
        /// largest candidate is used.
        /// </remarks>
        private Double FindTopmostPosition(WorkspaceWindowViewModel window)
        {
            Double height = EffectiveHeight(window);
            List<Double> candidates = [0.0];

            foreach (WorkspaceWindowViewModel other in this.Others(window))
            {
                if (!XRangesOverlap(window, other))
                {
                    continue;
                }

                candidates.Add(Snap(other.Y + EffectiveHeight(other)));
                Double gap = Snap(other.Y - height);
                if (gap > 0.0)
                {
                    candidates.Add(gap);
                }
            }

            candidates.Sort();

            foreach (Double candidate in candidates)
            {
                Double y = Math.Clamp(candidate, 0.0, 1.0 - height);
                if (!this.OverlapsAny(window, window.X, y))
                {
                    return y;
                }
            }

            return Math.Clamp(candidates.Max(), 0.0, 1.0 - height);
        }

        /// <summary>
        /// Determines whether the window, placed at the given position, overlaps any other window.
        /// </summary>
        /// <param name="window">The window being placed.</param>
        /// <param name="x">The candidate workspace-relative X coordinate.</param>
        /// <param name="y">The candidate workspace-relative Y coordinate.</param>
        /// <returns><c>true</c> if the window overlaps another window; otherwise, <c>false</c>.</returns>
        /// <remarks>Touching edges do not count as overlap.</remarks>
        private Boolean OverlapsAny(WorkspaceWindowViewModel window, Double x, Double y)
        {
            Double width = EffectiveWidth(window);
            Double height = EffectiveHeight(window);

            foreach (WorkspaceWindowViewModel other in this.Others(window))
            {
                if (x < other.X + EffectiveWidth(other) - EdgeTolerance
                    && other.X < x + width - EdgeTolerance
                    && y < other.Y + EffectiveHeight(other) - EdgeTolerance
                    && other.Y < y + height - EdgeTolerance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets the other (non-floating) windows in the workspace, in definition order.</summary>
        /// <param name="window">The window to exclude.</param>
        /// <returns>The remaining windows.</returns>
        private IEnumerable<WorkspaceWindowViewModel> Others(WorkspaceWindowViewModel window)
        {
            return this.windows.Where(o => !ReferenceEquals(o, window) && !o.IsFloating);
        }
    }
}
