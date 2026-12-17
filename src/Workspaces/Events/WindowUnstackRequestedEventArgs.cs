// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Avalonia;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WorkspaceWindowViewModel.UnstackRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowUnstackRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowUnstackRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting the unstack.</param>
        /// <param name="screenLocation">
        /// The top-left position of the new window in screen coordinates, used when the new
        /// window should be floating.
        /// </param>
        /// <param name="windowSize">
        /// The size of the new window, used when the new window should be floating.
        /// </param>
        public WindowUnstackRequestedEventArgs(WorkspaceWindowViewModel window, PixelPoint? screenLocation, Size? windowSize)
            : base(window)
        {
            this.ScreenLocation = screenLocation;
            this.WindowSize = windowSize;
        }

        /// <summary>
        /// Gets the top-left position of the new window in screen coordinates, used when the
        /// new window should be floating.
        /// </summary>
        public PixelPoint? ScreenLocation { get; }

        /// <summary>
        /// Gets the size of the new window, used when the new window should be floating.
        /// </summary>
        public Size? WindowSize { get; }
    }
}
