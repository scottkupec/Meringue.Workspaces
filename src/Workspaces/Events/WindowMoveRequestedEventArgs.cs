// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>Provides data for the <see cref="WorkspaceWindowViewModel.MoveRequested"/> event.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowMoveRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="WindowMoveRequestedEventArgs"/> class.</summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting to be moved.</param>
        /// <param name="x">The requested workspace-relative X coordinate, or <c>null</c> for <c>auto</c>.</param>
        /// <param name="y">The requested workspace-relative Y coordinate, or <c>null</c> for <c>auto</c>.</param>
        public WindowMoveRequestedEventArgs(WorkspaceWindowViewModel window, Double? x, Double? y)
            : base(window)
        {
            this.X = x;
            this.Y = y;
        }

        /// <summary>Gets the requested workspace-relative X coordinate, or <c>null</c> for <c>auto</c>.</summary>
        public Double? X { get; }

        /// <summary>Gets the requested workspace-relative Y coordinate, or <c>null</c> for <c>auto</c>.</summary>
        public Double? Y { get; }

        /// <summary>Gets or sets a value indicating whether the move should be cancelled.</summary>
        /// <remarks>
        /// Set by a <see cref="Workspaces.Managers.WorkspaceManager"/> (or other handler)
        /// to veto the move. When <c>false</c> (the default), the requesting control applies the
        /// move to the view model.
        /// </remarks>
        public Boolean Cancel { get; set; }
    }
}
