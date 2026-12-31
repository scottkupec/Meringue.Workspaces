// Copyright (C) Scott Kupec. All rights reserved.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Meringue.Workspaces.UnitTests;
using Shouldly;
using Xunit;

namespace Meringue.Workspaces.Services.UnitTests
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public sealed class WindowManagerTests
    {
        [AvaloniaFact]
        public void ClosedWindow_RaisedWithNonSelfSender_ShouldBeUnregistered()
        {
            WindowManager manager = new(new ForwardedClosedWindowFactory());

            IWindow window = manager.CreateWindow();
            manager.Windows
                .ShouldContain(window, $"{nameof(manager.Windows)} should contain the window before closing");

            window.Close();

            manager.Windows
                .ShouldNotContain(window, $"{nameof(manager.Windows)} should not contain the closed window even when {nameof(window.Closed)} is raised with a non-self sender");
        }

        [Fact]
        public void ClosedWindow_ShouldBeUnregistered()
        {
            WindowManager manager = new(new TestWindowFactory());

            IWindow window = manager.CreateWindow();
            manager.Windows
                .ShouldContain(window, $"{nameof(manager.Windows)} should contain the window before closing");

            window.Close();

            manager.Windows
                .ShouldNotContain(window, $"{nameof(manager.Windows)} should not contain the closed window");
        }

        [Fact]
        public void CreateWindow_ShouldRegisterChildWindow()
        {
            WindowManager manager = new(new TestWindowFactory());
            IWindow window = manager.CreateWindow();

            manager.Windows
                .ShouldContain(window, $"{nameof(WindowManager.CreateWindow)} should register the new window");

            window.IsVisible
                .ShouldBeFalse($"Newly created window should not have {nameof(window.IsVisible)} set until shown");
        }

        [Fact]
        public void MainWindow_ShouldMatchFactoryMainWindow()
        {
            TestWindowFactory factory = new();
            WindowManager manager = new(factory);

            manager.MainWindow
                .ShouldBe(factory.MainWindow, $"{nameof(WindowManager.ShowAll)} should return the {nameof(IWindowFactory.MainWindow)}");
        }

        [Fact]
        public void ShowAll_ShouldMakeAllWindowsVisible()
        {
            WindowManager manager = new(new TestWindowFactory());
            IWindow window1 = manager.CreateWindow();
            IWindow window2 = manager.CreateWindow();
            manager.ShowAll();

            window1.IsVisible
                .ShouldBeTrue($"{nameof(WindowManager.ShowAll)} should make '{nameof(window1)}' visible");

            window2.IsVisible
                .ShouldBeTrue($"{nameof(WindowManager.ShowAll)} should make '{nameof(window1)}' visible");
        }

        /// <summary>
        /// An <see cref="IWindow"/> that raises <see cref="Closed"/> with a sender other than itself,
        /// mimicking <see cref="AvaloniaWindowAdapter"/> which forwards the underlying window's event
        /// (whose sender is the raw window, not the adapter).
        /// </summary>
        private sealed class ForwardedClosedWindow : IWindow
        {
            /// <summary>Stands in for the underlying window that is the real <see cref="Closed"/> sender.</summary>
            private readonly Window underlyingWindow = new();

            /// <summary>
            /// Initializes a new instance of the <see cref="ForwardedClosedWindow"/> class.
            /// </summary>
            public ForwardedClosedWindow()
            {
                this.underlyingWindow.Closing += (_, args) => this.Closing?.Invoke(this.underlyingWindow, args);
            }

            /// <inheritdoc/>
            public event EventHandler? Closed;

            /// <inheritdoc/>
            public event EventHandler<WindowClosingEventArgs>? Closing;

            /// <inheritdoc/>
            public Rect Bounds { get; set; }

            /// <inheritdoc/>
            public Object? DataContext { get; set; }

            /// <inheritdoc/>
            public Boolean CanResize { get; set; }

            /// <inheritdoc/>
            public Object? Content { get; set; }

            /// <inheritdoc/>
            public Double Height { get; set; }

            /// <inheritdoc/>
            public Boolean IsActive { get; set; }

            /// <inheritdoc/>
            public Boolean IsVisible { get; set; }

            /// <inheritdoc/>
            public PixelPoint Position { get; set; }

            /// <inheritdoc/>
            public Boolean ShowInTaskbar { get; set; }

            /// <inheritdoc/>
            public String? Title { get; set; }

            /// <inheritdoc/>
            public Double Width { get; set; }

            /// <inheritdoc/>
            public WindowStartupLocation WindowStartupLocation { get; set; }

            /// <inheritdoc/>
            public Avalonia.Controls.WindowState WindowState { get; set; }

            /// <inheritdoc/>
            public void Activate() => this.IsActive = true;

            /// <inheritdoc/>
            public void Close()
            {
                this.IsVisible = false;
                this.Closed?.Invoke(this.underlyingWindow, EventArgs.Empty);
            }

            /// <inheritdoc/>
            public Boolean IsOnScreen(PixelRect rect) => true;

            /// <inheritdoc/>
            public void Show(IWindow? owner = null) => this.IsVisible = true;
        }

        /// <summary>
        /// An <see cref="IWindowFactory"/> that returns <see cref="ForwardedClosedWindow"/> instances.
        /// </summary>
        private sealed class ForwardedClosedWindowFactory : IWindowFactory
        {
            /// <inheritdoc/>
            public IWindow MainWindow { get; } = new ForwardedClosedWindow();

            /// <inheritdoc/>
            public IWindow CreateWindow() => new ForwardedClosedWindow();
        }
    }
}
