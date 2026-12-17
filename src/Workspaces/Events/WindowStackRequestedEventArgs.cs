// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WorkspaceWindowViewModel.StackRequested"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public class WindowStackRequestedEventArgs : WindowRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WindowStackRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="window">The <see cref="WorkspaceWindowViewModel"/> that is requesting the stack.</param>
        /// <param name="targetWindowId">
        /// The Id of the <see cref="WorkspaceWindowViewModel"/> to stack the current window's tabs onto.
        /// </param>
        public WindowStackRequestedEventArgs(WorkspaceWindowViewModel window, String targetWindowId)
            : base(window)
        {
            this.TargetWindowId = targetWindowId;
        }

        /// <summary>
        /// Gets the Id of the <see cref="WorkspaceWindowViewModel"/> to stack the current window's tabs onto.
        /// </summary>
        public String TargetWindowId { get; }
    }
}
