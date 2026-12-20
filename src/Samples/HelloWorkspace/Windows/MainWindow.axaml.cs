// Copyright (C) Scott Kupec. All rights reserved.

using Avalonia.Controls;
using HelloWorkspace.ViewModels;

namespace HelloWorkspace.Windows
{
    /// <summary>The top level window for the application.</summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MainWindow"/> class.
        /// </summary>
        public MainWindow()
        {
            this.InitializeComponent();
            this.DataContext = new MainWindowViewModel();
        }
    }
}
