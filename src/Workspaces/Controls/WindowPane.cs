// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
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
        /// <summary>Defines the <see cref="IsActive"/> property for binding.</summary>
        public static readonly StyledProperty<Boolean> IsActiveProperty =
            AvaloniaProperty.Register<WindowPane, Boolean>(nameof(IsActive));

        /// <summary>Defines the <see cref="Title"/> property for binding.</summary>
        public static readonly StyledProperty<String> TitleProperty =
            AvaloniaProperty.Register<WindowPane, String>(nameof(Title));

        /// <summary>
        /// Gets or sets a value indicating whether or not the item is active.
        /// </summary>
        public Boolean IsActive
        {
            get => this.GetValue(IsActiveProperty);
            set => this.SetValue(IsActiveProperty, value);
        }

        /// <summary>
        /// Gets or sets the title for the item.
        /// </summary>
        public String Title
        {
            get => this.GetValue(TitleProperty);
            set => this.SetValue(TitleProperty, value);
        }

        /// <inheritdoc/>
        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            this.AddHandler(InputElement.PointerPressedEvent, this.OnDockItemPointerPressed, handledEventsToo: true);
            this.AddHandler(InputElement.GotFocusEvent, this.OnDockItemGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        /// <inheritdoc/>
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (this.DataContext is WindowPaneViewModel)
            {
                // Bind IsActive to DataContext.Active. Binding tracks DataContext changes automatically,
                // so we don't need to unbind manually.
                _ = this.Bind(
                    WindowPane.IsActiveProperty,
                    new Binding(nameof(WindowPaneViewModel.Active)));
            }
        }

        /// <summary>
        /// Handles the item getting focus.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="eventArgs">The event args.</param>
        private void OnDockItemGotFocus(Object? sender, RoutedEventArgs eventArgs)
        {
            if (this.DataContext is WindowPaneViewModel item)
            {
                item.MakeActiveCommand.Execute(null);
            }
        }

        /// <summary>
        /// Handles pointer pressed events to activate the item.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="eventArgs">The event args.</param>
        private void OnDockItemPointerPressed(Object? sender, PointerPressedEventArgs eventArgs)
        {
            if (this.DataContext is WindowPaneViewModel item)
            {
                item.MakeActiveCommand?.Execute(null);
            }
        }
    }
}
