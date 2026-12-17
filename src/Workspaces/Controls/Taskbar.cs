// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using CommunityToolkit.Mvvm.Input;
using Meringue.Workspaces.ViewModels;

namespace Meringue.Workspaces.Controls
{
    /// <summary>
    /// A control that displays a bar of minimized <see cref="WorkspaceWindowViewModel"/>s, allowing
    /// the user to restore them.
    /// </summary>
    /// <remarks>
    /// The <see cref="Taskbar"/> is typically docked along an edge of the workspace and
    /// presents one entry per minimized window. Selecting an entry invokes the
    /// <see cref="WindowSelectedCommand"/> with the corresponding window as the parameter.
    /// </remarks>
    public class Taskbar : TemplatedControl
    {
        /// <summary>
        /// Identifies the <see cref="DockEdge"/> StyledProperty.
        /// </summary>
        public static readonly StyledProperty<Dock?> DockEdgeProperty =
            AvaloniaProperty.Register<Taskbar, Dock?>(
                nameof(DockEdge),
                defaultValue: null);

        /// <summary>
        /// Identifies the <see cref="ShouldRotate"/> StyledProperty.
        /// </summary>
        public static readonly StyledProperty<Boolean?> ShouldRotateProperty =
            AvaloniaProperty.Register<Taskbar, Boolean?>(
                nameof(ShouldRotate),
                defaultValue: null);

        /// <summary>
        /// Identifies the <see cref="Windows"/> StyledProperty.
        /// </summary>
        public static readonly StyledProperty<IEnumerable<WorkspaceWindowViewModel>?> WindowsProperty =
            AvaloniaProperty.Register<Taskbar, IEnumerable<WorkspaceWindowViewModel>?>(
                nameof(Windows),
                defaultValue: null);

        /// <summary>
        /// Gets or sets the edge of the workspace the taskbar is docked against.
        /// </summary>
        public Dock? DockEdge
        {
            get => this.GetValue(DockEdgeProperty);
            set => this.SetValue(DockEdgeProperty, value);
        }

        /// <summary>
        /// Gets or sets a value indicating whether the window headers should be rotated.
        /// </summary>
        public Boolean? ShouldRotate
        {
            get => this.GetValue(ShouldRotateProperty);
            set => this.SetValue(ShouldRotateProperty, value);
        }

        /// <summary>
        /// Gets or sets the collection of minimized windows to display.
        /// </summary>
        public IEnumerable<WorkspaceWindowViewModel>? Windows
        {
            get => this.GetValue(WindowsProperty);
            set => this.SetValue(WindowsProperty, value);
        }

        /// <summary>
        /// Gets or sets the command executed when a window is selected.
        /// </summary>
        /// <remarks>
        /// The default command restores the selected window by invoking its
        /// <see cref="WorkspaceWindowViewModel.RequestRestore"/> method.
        /// </remarks>
        public ICommand WindowSelectedCommand { get; set; } = new RelayCommand<WorkspaceWindowViewModel>(
            window => window?.RequestRestore());
    }
}
