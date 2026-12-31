// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Meringue.Workspaces.Controls;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Behaviors
{
    /// <summary>
    /// Provides an attached behavior that tracks pointer hover state  and sets <see cref="WorkspaceWindowViewModel.IsPreviewing"/>
    /// when hovering a minimized window in the <see cref="Taskbar"/> so the window is shown as a preview at its
    /// restore location.
    /// </summary>
    internal static class HoverPreviewBehavior
    {
        /// <summary>
        /// How long to wait until showing the hover-over control.  The delay is somewhat arbitrary
        /// but the value should be large enough that the hover control does not pop up on casual
        /// mouse over and small enough the user isn't left waiting for it.
        /// </summary>
        private const Int32 HoverDelayMs = 400;

        /// <summary>
        /// Identifies the <see cref="EnableHoverTrackingProperty"/> attached property.
        /// When set to <c>true</c>, the control will listen for pointer events and
        /// update <c>IsHovered</c> on its <see cref="StyledElement.DataContext"/> if applicable.
        /// </summary>
        public static readonly AttachedProperty<Boolean> EnableHoverTrackingProperty =
            AvaloniaProperty.RegisterAttached<Control, Control, Boolean>("EnableHoverTracking");

        /// <summary>
        /// An attached property that stores a <see cref="CancellationTokenSource"/> used to manage delayed hover activation per control.
        /// </summary>
        /// <remarks>
        /// This token is created when a pointer enters a control and is used to delay setting
        /// <c>HoveredTab</c> until the user has hovered for a short duration. It is canceled if the pointer exits
        /// before the delay completes. This property ensures that hover state is tracked independently per control.
        /// </remarks>
        public static readonly AttachedProperty<CancellationTokenSource?> HoverTokenProperty =
            AvaloniaProperty.RegisterAttached<Control, CancellationTokenSource?>("HoverToken", typeof(HoverPreviewBehavior));

        /// <summary>
        /// Initializes static members of the <see cref="HoverPreviewBehavior"/> class.
        /// Subscribes to changes on <see cref="EnableHoverTrackingProperty"/>.
        /// </summary>
        static HoverPreviewBehavior()
            => HoverPreviewBehavior.EnableHoverTrackingProperty.Changed.Subscribe(HoverPreviewBehavior.OnEnableHoverTrackingChanged);

        /// <summary>
        /// Gets the value of the <see cref="EnableHoverTrackingProperty"/> attached property.
        /// </summary>
        /// <param name="element">The control to read the property from.</param>
        /// <returns><c>true</c> if hover tracking is enabled; otherwise, <c>false</c>.</returns>
        public static Boolean GetEnableHoverTracking(AvaloniaObject element) => element.GetValue(EnableHoverTrackingProperty);

        /// <summary>
        /// Gets the hover delay token associated with the specified control.
        /// </summary>
        /// <param name="control">The control whose hover token is being retrieved.</param>
        /// <returns>
        /// The <see cref="CancellationTokenSource"/> associated with the control, or <c>null</c> if none is set.
        /// </returns>
        public static CancellationTokenSource? GetHoverToken(Control control) => control.GetValue(HoverTokenProperty);

        /// <summary>
        /// Sets the value of the <see cref="EnableHoverTrackingProperty"/> attached property.
        /// </summary>
        /// <param name="element">The control to set the property on.</param>
        /// <param name="value"><c>true</c> to enable hover tracking; otherwise, <c>false</c>.</param>
        public static void SetEnableHoverTracking(AvaloniaObject element, Boolean value) => element.SetValue(EnableHoverTrackingProperty, value);

        /// <summary>
        /// Sets the hover delay token for the specified control.
        /// </summary>
        /// <param name="control">The control to associate with the hover token.</param>
        /// <param name="value">The <see cref="CancellationTokenSource"/> to assign.</param>
        public static void SetHoverToken(Control control, CancellationTokenSource? value) => control.SetValue(HoverTokenProperty, value);

        /// <summary>
        /// Called when <see cref="EnableHoverTrackingProperty"/> changes.
        /// Attaches or detaches pointer event handlers based on the new value.
        /// </summary>
        /// <param name="args">The property change event arguments.</param>
        private static void OnEnableHoverTrackingChanged(AvaloniaPropertyChangedEventArgs args)
        {
            if (args.Sender is Control control)
            {
                control.PointerEntered -= HoverPreviewBehavior.OnPointerEnteredAsync;
                control.PointerExited -= HoverPreviewBehavior.OnPointerExited;

                if (args.NewValue is true)
                {
                    control.PointerEntered += HoverPreviewBehavior.OnPointerEnteredAsync;
                    control.PointerExited += HoverPreviewBehavior.OnPointerExited;
                }
            }
        }

        /// <summary>
        /// Handles the <see cref="InputElement.PointerEntered"/> event.
        /// Sets <see cref="WorkspaceWindowViewModel.IsPreviewing"/> on the control's <see cref="StyledElement.DataContext"/> if it is a minimized
        /// <see cref="WorkspaceWindowViewModel"/>.
        /// </summary>
        /// <param name="sender">The control that raised the event.</param>
        /// <param name="eventArgs">The pointer event arguments.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "Disposal owned by OnPointerExited.")]
        private static async void OnPointerEnteredAsync(Object? sender, PointerEventArgs eventArgs)
        {
            if (sender is Control control && control.DataContext is WorkspaceWindowViewModel window)
            {
                CancellationTokenSource? oldTokenSource = HoverPreviewBehavior.GetHoverToken(control);

                if (oldTokenSource is not null)
                {
                    await oldTokenSource.CancelAsync().ConfigureAwait(true);
                }

                CancellationTokenSource tokenSource = new();
                HoverPreviewBehavior.SetHoverToken(control, tokenSource);

                try
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(HoverPreviewBehavior.HoverDelayMs), tokenSource.Token).ConfigureAwait(false);

                    if (!tokenSource.Token.IsCancellationRequested)
                    {
                        await Dispatcher.UIThread.InvokeAsync(
                            () =>
                            {
                                if (window.State == WorkspaceWindowState.Minimized)
                                {
                                    window.IsPreviewing = true;
                                }
                            });
                    }
                }
                catch (TaskCanceledException)
                {
                    // Hover was interrupted — no action needed
                }
            }
        }

        /// <summary>
        /// Handles the <see cref="InputElement.PointerExited"/> event.
        /// Clears <see cref="WorkspaceWindowViewModel.IsPreviewing"/> if the control's
        /// <see cref="StyledElement.DataContext"/> is a <see cref="WorkspaceWindowViewModel"/>.
        /// </summary>
        /// <param name="sender">The control that raised the event.</param>
        /// <param name="eventArgs">The pointer event arguments.</param>
        private static void OnPointerExited(Object? sender, PointerEventArgs eventArgs)
        {
            if (sender is Control control && control.DataContext is WorkspaceWindowViewModel window)
            {
                CancellationTokenSource? tokenSource = HoverPreviewBehavior.GetHoverToken(control);

                if (tokenSource is not null)
                {
                    tokenSource.Cancel();
                    tokenSource.Dispose();
                }

                HoverPreviewBehavior.SetHoverToken(control, null);

                window.IsPreviewing = false;
            }
        }
    }
}
