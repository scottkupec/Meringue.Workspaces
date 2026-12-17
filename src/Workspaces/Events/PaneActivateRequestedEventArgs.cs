// Copyright (C) Scott Kupec. All rights reserved.

using System.ComponentModel;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Events
{
    /// <summary>
    /// Provides data for the <see cref="WindowPaneViewModel.MakeActiveCommand"/> event.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class PaneActivateRequestedEventArgs : PaneRequestEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaneActivateRequestedEventArgs"/> class.
        /// </summary>
        /// <param name="item">The <see cref="WindowPaneViewModel"/> that is requesting to be activated.</param>
        public PaneActivateRequestedEventArgs(WindowPaneViewModel item)
            : base(item)
        {
        }
    }
}
