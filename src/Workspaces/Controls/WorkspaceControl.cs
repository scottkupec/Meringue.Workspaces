// Copyright (C) Scott Kupec. All rights reserved.

using System.Linq;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Meringue.Workspaces.Managers;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// Root control that presents the dock workspace as its visual and contains a <see cref="WorkspaceManager"/>
    /// to manage it along with any floating windows it creates.
    /// </summary>
    public class WorkspaceControl : TemplatedControl
    {
        /// <summary>Defines the <see cref="Manager"/> property for binding.</summary>
        public static readonly StyledProperty<WorkspaceManager?> ManagerProperty =
            AvaloniaProperty.Register<WorkspaceControl, WorkspaceManager?>(nameof(Manager));

        /// <summary>
        /// Initializes static members of the <see cref="WorkspaceControl"/> class.
        /// </summary>
        static WorkspaceControl()
        {
            _ = ManagerProperty.Changed.AddClassHandler<WorkspaceControl>((sender, eventArgs) =>
            {
                if (eventArgs.NewValue is WorkspaceManager manager)
                {
                    manager.PrimaryWorkspaceSizeProvider = sender.GetPrimaryWorkspaceCanvasSize;
                }
            });
        }

        /// <summary>
        /// Gets or sets the <see cref="WorkspaceManager"/> used to manage the associated dock workspace.
        /// </summary>
        public WorkspaceManager? Manager
        {
            get => this.GetValue(ManagerProperty);
            set => this.SetValue(ManagerProperty, value);
        }

        /// <summary>
        /// Gets the current pixel size of the primary workspace canvas.
        /// </summary>
        /// <returns>
        /// The canvas size, or <see cref="Size"/>.Empty if the canvas has not been created yet.
        /// </returns>
        private Size GetPrimaryWorkspaceCanvasSize()
        {
            return this.GetVisualDescendants()
                .OfType<Workspace>()
                .FirstOrDefault()?.Bounds.Size ?? default;
        }
    }
}
