// Copyright (C) Scott Kupec. All rights reserved.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Meringue.Workspaces.Controls;
using Meringue.Workspaces.Events;

namespace Meringue.Workspaces.ViewModels
{
    /// <summary>
    /// Defines the view model for use with <see cref="WindowPane"/>.
    /// </summary>
    // TODO: Review all ICommand's to cache the commands.  Make the corresponding Disable* properties
    //       observable so the commands can be updated as necessary.
    public partial class WindowPaneViewModel : ObservableObject
    {
        /// <summary>
        /// Gets the close command.
        /// </summary>
        private readonly RelayCommand closeCommand;

        /// <summary>
        /// Gets the float command.
        /// </summary>
        private readonly RelayCommand floatCommand;

        /// <summary>
        /// Gets the hide command.
        /// </summary>
        private readonly RelayCommand hideCommand;

        /// <summary>
        /// Gets the make active command.
        /// </summary>
        private readonly RelayCommand makeActiveCommand;

        /// <summary>
        /// Gets the maximize command.
        /// </summary>
        private readonly RelayCommand maximizeCommand;

        /// <summary>
        /// Gets the show command.
        /// </summary>
        private readonly RelayCommand showCommand;

        /// <summary>
        /// Gets the unstack command.
        /// </summary>
        private readonly RelayCommand unstackCommand;

        /// <summary>
        /// Gets or sets the context of the item.
        /// </summary>
        /// <remarks>
        /// This is the control or templated view model being displayed.
        /// </remarks>
        [ObservableProperty]
        private Object? context;

        /// <summary>
        /// Gets the title for the item.
        /// </summary>
        /// <remarks>
        /// This is displayed in the title bar, item list, and tab tile when minimized.  It
        /// may be truncated to fit available space in each of those cases.
        /// </remarks>
        [ObservableProperty]
        private String title = "[Untitled]";

        /// <summary>
        /// Gets or sets a value indicating whether the item is currently active.
        /// </summary>
        [ObservableProperty]
        private Boolean active;

        /// <summary>
        /// Gets or sets a value indicating whether the item blocks being closed.
        /// </summary>
        [ObservableProperty]
        private Boolean disableClose;

        /// <summary>
        /// Gets or sets a value indicating whether the item blocks being hidden.
        /// </summary>
        [ObservableProperty]
        private Boolean disableHide;

        /// <summary>
        /// Gets or sets a value indicating whether the item blocks being maximized.
        /// </summary>
        [ObservableProperty]
        private Boolean disableMaximize;

        /// <summary>
        /// Gets or sets the <see cref="WorkspaceWindowViewModel"/> that currently contains the item as a tab.
        /// </summary>
        /// <remarks>
        /// <c>null</c> when the item is not part of any window (for example, while hidden or during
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
            this.closeCommand = new RelayCommand(this.CloseItem, () => !this.DisableClose);
            this.floatCommand = new RelayCommand(this.FloatItem);
            this.hideCommand = new RelayCommand(this.HideItem, () => !this.DisableHide);
            this.makeActiveCommand = new RelayCommand(this.MakeActive);
            this.maximizeCommand = new RelayCommand(this.MaximizeItem, () => !this.DisableMaximize);
            this.showCommand = new RelayCommand(this.ShowItem);
            this.unstackCommand = new RelayCommand(this.UnstackItem);
        }

        /// <summary>
        /// Occurs when a request is made to close this item.
        /// </summary>
        public event EventHandler<PaneCloseRequestedEventArgs>? CloseRequested;

        /// <summary>
        /// Occurs when a request is made to float this item.
        /// </summary>
        public event EventHandler<PaneFloatRequestedEventArgs>? FloatRequested;

        /// <summary>
        /// Occurs when a request is made to hide this item.
        /// </summary>
        public event EventHandler<PaneHideRequestedEventArgs>? HideRequested;

        /// <summary>
        /// Occurs when a request is made to make this item the active item.
        /// </summary>
        public event EventHandler<PaneActivateRequestedEventArgs>? MakeActiveRequested;

        /// <summary>
        /// Occurs when a request is made to maximize this item.
        /// </summary>
        public event EventHandler<PaneMaximizeRequestedEventArgs>? MaximizeRequested;

        /// <summary>
        /// Occurs when a request is made to move this item.
        /// </summary>
        public event EventHandler<PaneMoveRequestedEventArgs>? MoveRequested;

        /// <summary>
        /// Occurs when a request is made to show this item.
        /// </summary>
        public event EventHandler<PaneShowRequestedEventArgs>? ShowRequested;

        /// <summary>
        /// Gets the command that requests the item be closed.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="CloseRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand CloseCommand => this.closeCommand;

        /// <summary>
        /// Gets the command that requests the item be floated.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Programmatic use should prefer <see cref="RequestFloat"/>.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand FloatCommand => this.floatCommand;

        /// <summary>
        /// Gets the command that requests the item be hidden.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="HideRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand HideCommand => this.hideCommand;

        /// <summary>
        /// Gets or sets the id of the item.
        /// </summary>
        public String Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Gets the command that requests the item be makde the active item.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="MakeActiveRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand MakeActiveCommand => this.makeActiveCommand;

        /// <summary>
        /// Gets the command that requests the item be maximized.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="MaximizeRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand MaximizeCommand => this.maximizeCommand;

        /// <summary>
        /// Gets the command that requests the item be shown.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Use the <see cref="ShowRequested"/> event for programmatic requests.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand ShowCommand => this.showCommand;

        /// <summary>
        /// Gets the command that requests the item be unstacked from its containing window.
        /// </summary>
        /// <remarks>
        /// UI-only binding surface. Routes the request to the containing window via <see cref="Window"/>.
        /// </remarks>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public ICommand UnstackCommand => this.unstackCommand;

        /// <summary>
        /// Gets a property dictionary usable for implementation specific purposes.
        /// </summary>
        public Dictionary<Object, Object> Tags { get; } = [];

        /// <summary>
        /// Requests that the current item be floated.
        /// </summary>
        /// <param name="screenLocation">The top-left position of the floated window in screen coordinates. Optional.</param>
        /// <param name="windowSize">The size of the floating window. Optional.</param>
        [EditorBrowsable(EditorBrowsableState.Never)] // Intended for UI use only.
        public void RequestFloat(PixelPoint? screenLocation, Size? windowSize)
        {
            PaneFloatRequestedEventArgs args = new(this, screenLocation, windowSize);
            this.FloatRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Requests a move to be performed on the current instance.
        /// </summary>
        /// <param name="sourceWindow">The <see cref="WorkspaceWindowViewModel"/> that the item is being moved from, if known.</param>
        /// <param name="targetWindow">The <see cref="WorkspaceWindowViewModel"/> representing the target of the move.</param>
        /// <param name="insertionIndex">The zero-based index at which the item should be inserted within the target window, if applicable.</param>
        [EditorBrowsable(EditorBrowsableState.Never)] // Intended for UI use only.
        public void RequestMove(WorkspaceWindowViewModel? sourceWindow, WorkspaceWindowViewModel targetWindow, Int32? insertionIndex = null)
        {
            PaneMoveRequestedEventArgs moveEvent = new(
                this,
                sourceWindow,
                targetWindow,
                insertionIndex);
            this.MoveRequested?.Invoke(this, moveEvent);
        }

        /// <summary>
        /// Invokes the <see cref="CloseRequested"/> event if <see cref="DisableClose"/> is <c>false</c>.
        /// </summary>
        private void CloseItem()
        {
            if (!this.DisableClose)
            {
                PaneCloseRequestedEventArgs args = new(this);
                this.CloseRequested?.Invoke(this, args);
            }
        }

        /// <summary>
        /// Invokes the <see cref="FloatRequested"/> event.
        /// </summary>
        private void FloatItem()
        {
            PaneFloatRequestedEventArgs args = new(this, null, null);
            this.FloatRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Invokes the <see cref="HideRequested"/> event if <see cref="DisableHide"/> is <c>false</c>.
        /// </summary>
        private void HideItem()
        {
            if (!this.DisableHide)
            {
                PaneHideRequestedEventArgs args = new(this);
                this.HideRequested?.Invoke(this, args);
            }
        }

        /// <summary>
        /// Invokes the <see cref="MakeActiveRequested"/> event.
        /// </summary>
        private void MakeActive()
        {
            PaneActivateRequestedEventArgs args = new(this);
            this.MakeActiveRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Invokes the <see cref="MaximizeRequested"/> event if <see cref="DisableMaximize"/> is <c>false</c>.
        /// </summary>
        private void MaximizeItem()
        {
            if (!this.DisableMaximize)
            {
                PaneMaximizeRequestedEventArgs args = new(this);
                this.MaximizeRequested?.Invoke(this, args);
            }
        }

        /// <summary>
        /// Invokes the <see cref="ShowRequested"/> event.
        /// </summary>
        private void ShowItem()
        {
            PaneShowRequestedEventArgs args = new(this);
            this.ShowRequested?.Invoke(this, args);
        }

        /// <summary>
        /// Routes an unstack request to the containing window.
        /// </summary>
        private void UnstackItem()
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

        /// <inheritdoc/>
        partial void OnDisableHideChanged(bool value)
        {
            hideCommand.NotifyCanExecuteChanged();
        }

        /// <inheritdoc/>
        partial void OnDisableHideChanged(bool oldValue, bool newValue)
        {
            hideCommand.NotifyCanExecuteChanged();
        }

        /// <inheritdoc/>
        partial void OnDisableMaximizeChanged(bool value)
        {
            maximizeCommand.NotifyCanExecuteChanged();
        }

        /// <inheritdoc/>
        partial void OnDisableMaximizeChanged(bool oldValue, bool newValue)
        {
            maximizeCommand.NotifyCanExecuteChanged();
        }
    }
}
