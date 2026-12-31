// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Meringue.Workspaces.Managers;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class AutoLayoutTests
    {
        [Fact]
        public void AmbiguousAutoCoordinates_ProcessedInDefinitionOrder()
        {
            String firstWindowId = "first";
            String secondWindowId = "second";

            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    firstWindowId,
                    WorkspaceBuilder.Position(),
                    WorkspaceBuilder.Size(0.4, 0.3),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                WorkspaceBuilder.Window(
                    secondWindowId,
                    WorkspaceBuilder.Position(),
                    WorkspaceBuilder.Size(0.4, 0.3),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

            WorkspaceWindowViewModel first = manager.Windows.Single(w => w.Id == firstWindowId);
            first.X
                .ShouldBe(0.0, $"The first window should resolve to the origin in definition order.");

            first.Y
                .ShouldBe(0.0, $"The first window should resolve to the origin in definition order.");

            WorkspaceWindowViewModel second = manager.Windows.Single(w => w.Id == secondWindowId);
            second.X
                .ShouldBe(0.3, $"The second window should resolve to the right of the first.");

            second.Y
                .ShouldBe(0.0, $"The second window should share the row with the first when it fits.");
        }

        [Fact]
        public void AutoHeight_OverlappingColumn_BalancesAndEmitsDebugMessage()
        {
            DebugCapture capture = new();
            Trace.Listeners.Add(capture);

            try
            {
                WorkspaceManager manager = WorkspaceBuilder.Workspace(
                    WorkspaceBuilder.Window(
                        "one",
                        WorkspaceBuilder.Position(0.0, 0.0),
                        WorkspaceBuilder.Size(null, 0.4),
                        WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                    WorkspaceBuilder.Window(
                        "two",
                        WorkspaceBuilder.Position(0.1, 0.3),
                        WorkspaceBuilder.Size(null, 0.4),
                        WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

                WorkspaceWindowViewModel one = manager.Windows.Single(w => w.Id == "one");
                one.IsAutoHeight
                    .ShouldBeFalse($"A balanced window should have its auto height flag cleared.");

                one.Height
                    .ShouldBe(0.5, $"The column's auto-height windows should each get half the workspace height.");

                one.Y
                    .ShouldBe(0.0, $"The topmost balanced window should start at 0.");

                WorkspaceWindowViewModel two = manager.Windows.Single(w => w.Id == "two");
                two.IsAutoHeight
                    .ShouldBeFalse($"A balanced window should have its auto height flag cleared.");

                two.Height
                    .ShouldBe(0.5, $"The column's auto-height windows should each get half the workspace height.");

                two.Y
                    .ShouldBe(0.5, $"The second balanced window should start where the first ends.");

                capture.Messages
                    .ShouldContain(
                        message => message.Contains("auto-height", StringComparison.Ordinal),
                        $"A debug message should be emitted when multiple auto-height windows overlap.");
            }
            finally
            {
                Trace.Listeners.Remove(capture);
            }
        }

        [Fact]
        public void AutoHeight_SideBySide_AreNotBalanced()
        {
            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "left",
                    WorkspaceBuilder.Position(0.0, 0.0),
                    WorkspaceBuilder.Size(null, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                WorkspaceBuilder.Window(
                    "right",
                    WorkspaceBuilder.Position(0.5, 0.0),
                    WorkspaceBuilder.Size(null, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

            WorkspaceWindowViewModel left = manager.Windows.Single(w => w.Id == "left");
            left.IsAutoHeight
                .ShouldBeTrue($"Auto-height windows side by side should not be balanced.");

            WorkspaceWindowViewModel right = manager.Windows.Single(w => w.Id == "right");
            right.IsAutoHeight
                .ShouldBeTrue($"Auto-height windows side by side should not be balanced.");
        }

        [Fact]
        public void AutoWidth_DifferentRows_AreNotBalanced()
        {
            String topWindowId = "top";
            String bottomWindowId = "bottom";

            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    topWindowId,
                    WorkspaceBuilder.Position(0.0, 0.0),
                    WorkspaceBuilder.Size(0.4, null),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                WorkspaceBuilder.Window(
                    bottomWindowId,
                    WorkspaceBuilder.Position(0.0, 0.5),
                    WorkspaceBuilder.Size(0.4, null),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

            WorkspaceWindowViewModel top = manager.Windows.Single(w => w.Id == topWindowId);
            top.IsAutoWidth
                .ShouldBeTrue($"Auto-width windows in different rows should not be balanced.");

            WorkspaceWindowViewModel bottom = manager.Windows.Single(w => w.Id == bottomWindowId);
            bottom.IsAutoWidth
                .ShouldBeTrue($"Auto-width windows in different rows should not be balanced.");
        }

        [Fact]
        public void AutoWidth_SameRow_BalancesAndEmitsDebugMessage()
        {
            DebugCapture capture = new();
            Trace.Listeners.Add(capture);

            try
            {
                WorkspaceManager manager = WorkspaceBuilder.Workspace(
                    WorkspaceBuilder.Window(
                        "one",
                        WorkspaceBuilder.Position(0.0, 0.1),
                        WorkspaceBuilder.Size(0.4, null),
                        WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                    WorkspaceBuilder.Window(
                        "two",
                        WorkspaceBuilder.Position(0.3, 0.1),
                        WorkspaceBuilder.Size(0.4, null),
                        WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

                WorkspaceWindowViewModel one = manager.Windows.Single(w => w.Id == "one");
                one.IsAutoWidth
                    .ShouldBeFalse($"A balanced window should have its auto width flag cleared.");

                one.Width
                    .ShouldBe(0.5, $"The row's auto-width windows should each get half the workspace width.");

                one.X
                    .ShouldBe(0.0, $"The leftmost balanced window should start at 0.");

                WorkspaceWindowViewModel two = manager.Windows.Single(w => w.Id == "two");
                two.IsAutoWidth
                    .ShouldBeFalse($"A balanced window should have its auto width flag cleared.");

                two.Width
                    .ShouldBe(0.5, $"The row's auto-width windows should each get half the workspace width.");

                two.X
                    .ShouldBe(0.5, $"The second balanced window should start where the first ends.");

                capture.Messages
                    .ShouldContain(
                        message => message.Contains("auto-width", StringComparison.Ordinal),
                        $"A debug message should be emitted when a row has multiple auto-width windows.");
            }
            finally
            {
                Trace.Listeners.Remove(capture);
            }
        }

        [Fact]
        public void AutoX_FindsGapBetweenWindows()
        {
            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "left",
                    WorkspaceBuilder.Position(0.0, 0.1),
                    WorkspaceBuilder.Size(0.3, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                WorkspaceBuilder.Window(
                    "right",
                    WorkspaceBuilder.Position(0.6, 0.1),
                    WorkspaceBuilder.Size(0.4, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")),
                WorkspaceBuilder.Window(
                    "auto",
                    WorkspaceBuilder.Position(null, 0.1),
                    WorkspaceBuilder.Size(0.3, 0.2),
                    WorkspaceBuilder.Pane(null, "pane-3", "Pane Three")));

            WorkspaceWindowViewModel auto = manager.Windows.Single(w => w.Id == "auto");
            auto.X
                .ShouldBe(0.4, $"An auto X should resolve into the gap between the windows at 0.4 and 0.6.");
        }

        [Fact]
        public void AutoX_ResolvesToLeftOfOverlappingWindow()
        {
            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "fixed",
                    WorkspaceBuilder.Position(0.1, 0.1),
                    WorkspaceBuilder.Size(0.3, 0.3),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                WorkspaceBuilder.Window(
                    "auto",
                    WorkspaceBuilder.Position(null, 0.1),
                    WorkspaceBuilder.Size(0.3, 0.3),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

            WorkspaceWindowViewModel auto = manager.Windows.Single(w => w.Id == "auto");
            auto.IsAutoX
                .ShouldBeFalse($"The auto flag should be cleared after resolution.");

            auto.X
                .ShouldBe(0.4, $"An auto X should resolve to the right edge of the overlapping window at 0.1 + 0.3.");
        }

        [Fact]
        public void AutoX_ResolvesToZeroWhenNoOverlap()
        {
            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "fixed",
                    WorkspaceBuilder.Position(0.5, 0.1),
                    WorkspaceBuilder.Size(0.3, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                WorkspaceBuilder.Window(
                    "auto",
                    WorkspaceBuilder.Position(null, 0.1),
                    WorkspaceBuilder.Size(0.4, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

            WorkspaceWindowViewModel auto = manager.Windows.Single(w => w.Id == "auto");
            auto.X
                .ShouldBe(0.0, $"An auto X should resolve to 0 when the window does not overlap at 0.");
        }

        [Fact]
        public void AutoXAndAutoY_ResolveToOriginWhenAlone()
        {
            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "auto",
                    WorkspaceBuilder.Position(),
                    WorkspaceBuilder.Size(0.4, 0.3),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")));

            WorkspaceWindowViewModel auto = manager.Windows.Single(w => w.Id == "auto");
            auto.X
                .ShouldBe(0.0, $"An auto X with no other windows should resolve to 0.");

            auto.Y
                .ShouldBe(0.0, $"An auto Y with no other windows should resolve to 0.");
        }

        [Fact]
        public void AutoY_ResolvesBelowOverlappingWindow()
        {
            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    "fixed",
                    WorkspaceBuilder.Position(0.1, 0.2),
                    WorkspaceBuilder.Size(0.3, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-1", "Pane One")),
                WorkspaceBuilder.Window(
                    "auto",
                    WorkspaceBuilder.Position(0.1, null),
                    WorkspaceBuilder.Size(0.3, 0.4),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

            WorkspaceWindowViewModel auto = manager.Windows.Single(w => w.Id == "auto");
            auto.IsAutoY
                .ShouldBeFalse($"The auto flag should be cleared after resolution.");

            auto.Y
                .ShouldBe(0.5, $"An auto Y should resolve to the bottom edge of the overlapping window at 0.2 + 0.3.");
        }

        [Fact]
        public void FloatingWindows_AreIgnoredByResolution()
        {
            WorkspaceWindowViewModel floating = WorkspaceBuilder.Window(
                "floating",
                WorkspaceBuilder.Position(0.0, 0.0),
                WorkspaceBuilder.Size(1.0, 1.0),
                WorkspaceBuilder.Pane(null, "pane-1", "Pane One"));
            floating.IsFloating = true;

            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                floating,
                WorkspaceBuilder.Window(
                    "auto",
                    WorkspaceBuilder.Position(),
                    WorkspaceBuilder.Size(0.4, 0.3),
                    WorkspaceBuilder.Pane(null, "pane-2", "Pane Two")));

            WorkspaceWindowViewModel auto = manager.Windows.Single(w => w.Id == "auto");
            auto.X
                .ShouldBe(0.0, $"A floating window should not constrain an auto X.");

            auto.Y
                .ShouldBe(0.0, $"A floating window should not constrain an auto Y.");
        }

        [Fact]
        public void ThreeWindows_LayoutMatchesExpected()
        {
            String mainWindowId = "Main";
            String upperLeftWindowId = "UpperLeft";
            String upperRightWindowId = "UpperRight";

            // Ratios for a 1080x600 workspace:
            // Main:     x=auto, y=187,  width=auto, height=auto
            // Right:    x=540,  y=auto, width=auto, height=162
            // Left:     x=auto, y=auto, width=532,  height=164
            WorkspaceManager manager = WorkspaceBuilder.Workspace(
                WorkspaceBuilder.Window(
                    mainWindowId,
                    WorkspaceBuilder.Position(null, 187.0 / 600.0),
                    WorkspaceBuilder.Size(null, null),
                    WorkspaceBuilder.Pane(null, "main-pane-id", "Main")),
                WorkspaceBuilder.Window(
                    upperRightWindowId,
                    WorkspaceBuilder.Position(540.0 / 1080.0, null),
                    WorkspaceBuilder.Size(162.0 / 600.0, null),
                    WorkspaceBuilder.Pane(null, "right-pane-id", upperRightWindowId)),
                WorkspaceBuilder.Window(
                    upperLeftWindowId,
                    WorkspaceBuilder.Position(),
                    WorkspaceBuilder.Size(164.0 / 600.0, 532.0 / 1080.0),
                    WorkspaceBuilder.Pane(null, "left-pane-id", upperLeftWindowId)));

            WorkspaceWindowViewModel main = manager.Windows.Single(w => w.Id == mainWindowId);
            main.IsAutoHeight
                .ShouldBeTrue($"{mainWindowId} should extend to the bottom edge.");

            main.X
                .ShouldBe(0.0, $"{mainWindowId} should start at the left edge.");

            main.IsAutoWidth
                .ShouldBeTrue($"{mainWindowId} should extend to the right edge.");

            WorkspaceWindowViewModel upperRightWindow = manager.Windows.Single(w => w.Id == upperRightWindowId);
            upperRightWindow.IsAutoWidth
                .ShouldBeTrue($"{upperRightWindowId} should extend to the right edge.");

            upperRightWindow.X
                .ShouldBe(0.5, $"{upperRightWindowId} should keep its fixed X.");

            upperRightWindow.Y
                .ShouldBe(0.0, $"{upperRightWindowId} should start at the top edge.");

            WorkspaceWindowViewModel upperLeftWindow = manager.Windows.Single(w => w.Id == upperLeftWindowId);
            upperLeftWindow.X
                .ShouldBe(0.0, $"{upperLeftWindowId} should start at the left edge.");

            upperLeftWindow.Y
                .ShouldBe(0.0, $"{upperLeftWindowId} should start at the top edge.");
        }

        /// <summary>Captures <see cref="Debug"/> write-line messages for assertions.</summary>
        private sealed class DebugCapture : TraceListener
        {
            /// <summary>Gets the captured messages.</summary>
            public List<String> Messages { get; } = [];

            /// <inheritdoc/>
            public override void Write(String? message)
            {
            }

            /// <inheritdoc/>
            public override void WriteLine(String? message)
            {
                if (message is not null)
                {
                    this.Messages.Add(message);
                }
            }
        }
    }
}
