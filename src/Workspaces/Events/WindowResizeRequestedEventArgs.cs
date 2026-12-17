// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>Provides data for the <see cref="WorkspaceWindowViewModel.ResizeRequested"/> event.</summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowResizeRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="WindowResizeRequestedEventArgs"/> class.</summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting to be resized.</param>
        /// <param name="width">The requested workspace-relative width, or <c>null</c> for <c>auto</c>.</param>
        /// <param name="height">The requested workspace-relative height, or <c>null</c> for <c>auto</c>.</param>
        public WindowResizeRequestedEventArgs(WorkspaceWindowViewModel window, Double? width, Double? height)
            : base(window)
        {
            this.Width = width;
            this.Height = height;
        }

        /// <summary>Gets the requested workspace-relative width, or <c>null</c> for <c>auto</c>.</summary>
        public Double? Width { get; }

        /// <summary>Gets the requested workspace-relative height, or <c>null</c> for <c>auto</c>.</summary>
        public Double? Height { get; }

        /// <summary>Gets or sets a value indicating whether the resize should be cancelled.</summary>
        /// <remarks>
        /// Set by a <see cref="Workspaces.Managers.WorkspaceManager"/> (or other handler)
        /// to veto the resize. When <c>false</c> (the default), the requesting control applies the
        /// resize to the view model.
        /// </remarks>
        public Boolean Cancel { get; set; }
    }
}
