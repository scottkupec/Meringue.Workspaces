// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Meringue.Workspaces.ViewModels;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.Services.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class WindowContextTests
    {
        [Fact]
        public void ClearPreferredTabPanelId_RemovesTag()
        {
            WindowPaneViewModel item = new();
            WindowContext.SetPreferredTabPanelId(item, "ToBeRemoved");

            WindowContext.ClearPreferredTabPanelId(item);
            String? returnedId = WindowContext.GetPreferredTabPanelId(item);

            returnedId
                .ShouldBeNull($"{nameof(WindowContext.GetPreferredTabPanelId)} should return null after {nameof(WindowContext.ClearPreferredTabPanelId)} is called.");
        }

        [Fact]
        public void GetPreferredTabPanelId_ReturnsNullWhenNotSet()
        {
            WindowPaneViewModel item = new();
            String? result = WindowContext.GetPreferredTabPanelId(item);

            result
                .ShouldBeNull($"{nameof(WindowContext.GetPreferredTabPanelId)} should return null when no value is set.");
        }

        [Fact]
        public void SetPreferredTabPanelId_CanBeRetrieved()
        {
            WindowPaneViewModel item = new();
            String expectedId = "TabPanel123";

            WindowContext.SetPreferredTabPanelId(item, expectedId);
            String? storedId = WindowContext.GetPreferredTabPanelId(item);

            storedId
                .ShouldNotBeNull($"An ID stored with {nameof(WindowContext.GetPreferredTabPanelId)} should be retrievable.");

            storedId
                .ShouldBe(expectedId, $"Tag value should match value used with {nameof(WindowContext.SetPreferredTabPanelId)}.");
        }
    }
}
