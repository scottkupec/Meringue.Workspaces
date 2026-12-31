// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Avalonia;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>Provides data for the <see cref="WorkspaceWindowViewModel.FloatRequested"/> event.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowFloatRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="WindowFloatRequestedEventArgs"/> class.</summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting to be floated.</param>
        /// <param name="screenLocation">
        /// The top-left position of the floated window in screen coordinates. If <c>null</c>, default OS positioning is used.
        /// </param>
        /// <param name="windowSize">The size of the floated window. If <c>null</c>, a default size is used.</param>
        public WindowFloatRequestedEventArgs(WorkspaceWindowViewModel window, PixelPoint? screenLocation, Size? windowSize)
            : base(window)
        {
            this.ScreenLocation = screenLocation;
            this.WindowSize = windowSize;
        }

        /// <summary>
        /// Gets the top-left position of the floated window in screen coordinates. If <c>null</c>,
        /// the default OS positioning is used.
        /// </summary>
        public PixelPoint? ScreenLocation { get; }

        /// <summary>Gets the size of the floated window. If <c>null</c>, a default size is used.</summary>
        public Size? WindowSize { get; }
    }
}
