// Copyright (C) Scott Kupec. All rights reserved.

using Avalonia.Headless.XUnit;
using Shouldly;

namespace Meringue.Workspaces.Controls.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    // TODO: Render() tests.
    public sealed class TabReorderAdornerTests
    {
        [AvaloniaFact]
        public void SetVisible_UpdatesIsVisible()
        {
            TabReorderAdorner adorner = new();

            adorner.SetVisible(true);
            adorner.IsVisible
                .ShouldBeTrue($"{nameof(adorner.SetVisible)}(true) should set {nameof(adorner.IsVisible)} to true.");

            adorner.SetVisible(false);
            adorner.IsVisible
                .ShouldBeFalse($"{nameof(adorner.SetVisible)}(false) should set {nameof(adorner.IsVisible)} to false.");
        }
    }
}
