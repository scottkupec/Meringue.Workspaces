// Copyright (C) Scott Kupec. All rights reserved.

using Avalonia.Headless.XUnit;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class WindowPaneTests
    {
        [AvaloniaFact]
        public void TitleProperty_ShouldBindCorrectly()
        {
            WindowPane pane = new() { Height = 100, Title = "Test Title", Width = 200 };
            pane.Title
                .ShouldBe("Test Title", $"{nameof(WindowPane.Title)} should reflect the assigned value.");
        }
    }
}
