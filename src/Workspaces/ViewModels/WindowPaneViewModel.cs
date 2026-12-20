// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Meringue.Workspaces.Controls;
using Meringue.Workspaces.Events;

namespace Meringue.Workspaces.ViewModels
{
    /// <summary>Defines the view model for use with <see cref="WindowPane"/>.</summary>
    // TODO: Review all ICommand's to cache the commands.  Make the corresponding Disable* properties
    //       observable so the commands can be updated as necessary.
    public partial class WindowPaneViewModel : ObservableObject
    {
        /// <summary>
        /// The <see cref="DataFormat{T}"/> for dragging a <see cref="WindowPaneViewModel"/> in Avalonia 12.
        /// </summary>
        public static readonly DataFormat<WindowPaneViewModel> WindowPaneDragFormat =
            DataFormat.CreateInProcessFormat<WindowPaneViewModel>("application/x-meringuewindowpane");

        /// <summary>Gets the close command.</summary>
        private readonly RelayCommand closeCommand;

        /// <summary>Gets the float command.</summary>
        private readonly RelayCommand floatCommand;

        /// <summary>Gets the make active command.</summary>
        private readonly RelayCommand makeActiveCommand;

        /// <summary>Gets the maximize command.</summary>
        private readonly RelayCommand maximizeCommand;

        /// <summary>Gets the unstack command.</summary>
        private readonly RelayCommand unstackCommand;

        /// <summary>Gets or sets the context of the current instance.</summary>
        /// <remarks>This is the app-specific control or templated view model being displayed.</remarks>
        [ObservableProperty]
        private Object? context;

        /// <summary>Gets or sets a value indicating whether the current instance blocks being closed.</summary>
        [ObservableProperty]
        private Boolean disableClose;

        /// <summary>Gets the title for the current instance.</summary>
        /// <remarks>
        /// This is displayed in the title bar, tab strip, and tab tile when minimized.  It
        /// may be truncated to fit available space in each of those cases.
        /// </remarks>
        [ObservableProperty]
        private String title = "[Untitled]";

        /// <summary>
        /// Gets or sets the <see cref="WorkspaceWindowViewModel"/> that currently contains the current instance as a tab.
        /// </summary>
        /// <remarks>
        /// <c>null</c> when the current instance is not part of any window (for example, while hidden or during
        /// transfer between workspaces). Minimize is a window-level operation, so the UI uses this
        /// reference to route minimize requests to the containing window.
        /// </remarks>
        [ObservableProperty]
        private WorkspaceWindowViewModel? window;

        /// <summary>
        /// Initializes a new instance of the <see cref="WindowPaneViewModel"/> class.
        /// </summary>
        public WindowPaneViewModel()
        {
            this.closeCommand = new RelayCommand(this.Close, () => !this.DisableClose);
            this.floatCommand = new RelayCommand(this.Float);
            this.makeActiveCommand = new RelayCommand(this.Activate);
            this.maximizeCommand = new RelayCommand(this.Maximize);
            this.unstackCommand = new RelayCommand(this.Unstack);
        }

        /// <summary>Occurs when a request is made to close the current instance.</summary>
        public event EventHandler<PaneCloseRequestedEventArgs>? CloseRequested;

        /// <summary>Occurs when a request is made to float the current instance.</summary>
        public event EventHandler<PaneFloatRequestedEventArgs>? FloatRequested;

        /// <summary>Occurs when a request is made to make the current instance the active pane.</summary>
        public event EventHandler<PaneActivateRequestedEventArgs>? MakeActiveRequested;

        /// <summary>Occurs when a request is made to maximize the current instance.</summary>
        public event EventHandler<PaneMaximizeRequestedEventArgs>? MaximizeRequested;

        /// <summary>Occurs when a request is made to move the current instance.</summary>
        public event EventHandler<PaneMoveRequestedEventArgs>? MoveRequested;

        /// <summary>Gets the command that requests the current instance be closed.</summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="CloseRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand CloseCommand => this.closeCommand;

        /// <summary>Gets the command that requests the current instance be floated.</summary>
        /// <remarks>
        /// UI-only binding surface. Programmatic use should prefer <see cref="RequestFloat"/>.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand FloatCommand => this.floatCommand;

        /// <summary>Gets or sets the id of the current instance.</summary>
        public String Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Gets the command that requests the current instance be makde the active pane.</summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="MakeActiveRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand MakeActiveCommand => this.makeActiveCommand;

        /// <summary>Gets the command that requests the current instance be maximized.</summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="MaximizeRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand MaximizeCommand => this.maximizeCommand;

        /// <summary>Gets the command that requests the current instance be unstacked from its containing window.</summary>
        /// <remarks>
        /// UI-only binding surface. Routes the request to the containing window via <see cref="Window"/>.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand UnstackCommand => this.unstackCommand;

        /// <summary>Gets a property dictionary usable for implementation specific purposes.</summary>
        public Dictionary<Object, Object> Tags { get; } = [];

        /// <summary>
        /// Gets or sets the id of the <see cref="WorkspaceWindowViewModel"/> that this pane should
        /// return to when re-added, or <c>null</c> if no preference is set.
        /// </summary>
        // TODO: Refactor tests so this is private.
        internal String? PreferredWindowId { get; set; }

        /// <summary>Requests that the current instance be floated.</summary>
        /// <param name="screenLocation">The top-left position of the floated window in screen coordinates. Optional.</param>
        /// <param name="windowSize">The size of the floating window. Optional.</param>
        [EditorBrowsable(EditorBrowsableState.Never)] // Intended for UI use only.
        public void RequestFloat(PixelPoint? screenLocation, Size? windowSize)
        {
            PaneFloatRequestedEventArgs args = new(this, screenLocation, windowSize);
            this.FloatRequested?.Invoke(this, args);
        }

        /// <summary>Requests a move to be performed on the current instance.</summary>
        /// <param name="targetWindow">The <see cref="WorkspaceWindowViewModel"/> representing the target of the move.</param>
        /// <param name="insertionIndex">The zero-based index at which the current instance should be inserted within the target window, if applicable.</param>
        [EditorBrowsable(EditorBrowsableState.Never)] // Intended for UI use only.
        public void RequestMove(WorkspaceWindowViewModel targetWindow, Int32? insertionIndex = null)
        {
            PaneMoveRequestedEventArgs moveEvent = new(
                this,
                this.Window,
                targetWindow,
                insertionIndex);
            this.MoveRequested?.Invoke(this, moveEvent);
        }

        /// <summary>Invokes the <see cref="MakeActiveRequested"/> event.</summary>
        private void Activate()
        {
            PaneActivateRequestedEventArgs args = new(this);
            this.MakeActiveRequested?.Invoke(this, args);
        }

        /// <summary>Invokes the <see cref="CloseRequested"/> event if <see cref="DisableClose"/> is <c>false</c>.</summary>
        private void Close()
        {
            if (!this.DisableClose)
            {
                PaneCloseRequestedEventArgs args = new(this);
                this.CloseRequested?.Invoke(this, args);
            }
        }

        /// <summary>Invokes the <see cref="FloatRequested"/> event.</summary>
        private void Float()
        {
            PaneFloatRequestedEventArgs args = new(this, null, null);
            this.FloatRequested?.Invoke(this, args);
        }

        /// <summary>Invokes the <see cref="MaximizeRequested"/> event.</summary>
        private void Maximize()
        {
            PaneMaximizeRequestedEventArgs args = new(this);
            this.MaximizeRequested?.Invoke(this, args);
        }

        /// <summary>Routes an unstack request to the containing window.</summary>
        private void Unstack()
        {
            this.Window?.RequestUnstack(null, null);
        }

        /// <inheritdoc/>
        partial void OnDisableCloseChanged(bool value)
        {
            closeCommand.NotifyCanExecuteChanged();
        }

        /// <inheritdoc/>
        partial void OnDisableCloseChanged(bool oldValue, bool newValue)
        {
            closeCommand.NotifyCanExecuteChanged();
        }
    }
}
