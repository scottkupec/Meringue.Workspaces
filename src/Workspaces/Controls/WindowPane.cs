// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// Defines the visuals for a <see cref="WindowPaneViewModel"/>. Presented as the selected
    /// content of a <see cref="TabPanel"/> within a <see cref="WorkspaceWindow"/>; the window's
    /// title bar provides all chrome.
    /// </summary>
    public partial class WindowPane : ContentControl
    {
        /// <summary>Defines the <see cref="Title"/> property for binding.</summary>
        public static readonly StyledProperty<String> TitleProperty =
            AvaloniaProperty.Register<WindowPane, String>(nameof(Title));

        /// <summary>Gets or sets the title for the current instance.</summary>
        public String Title
        {
            get => this.GetValue(TitleProperty);
            set => this.SetValue(TitleProperty, value);
        }

        /// <inheritdoc/>
        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            this.AddHandler(InputElement.PointerPressedEvent, this.OnPointerPressed, handledEventsToo: true);
            this.AddHandler(InputElement.GotFocusEvent, this.OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        /// <summary>Handles the current instance getting focus.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="eventArgs">The event args.</param>
        private void OnGotFocus(Object? sender, RoutedEventArgs eventArgs)
        {
            if (this.DataContext is WindowPaneViewModel pane)
            {
                pane.MakeActiveCommand.Execute(null);
            }
        }

        /// <summary>Handles pointer pressed events to activate the current instance.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="eventArgs">The event args.</param>
        private void OnPointerPressed(Object? sender, PointerPressedEventArgs eventArgs)
        {
            if (this.DataContext is WindowPaneViewModel pane)
            {
                pane.MakeActiveCommand?.Execute(null);
            }
        }
    }
}
