# Meringue.Workspaces

Meringue.Workspaces is a reusable C# and Avalonia 12 control that implements a simple window management
system.

## Features

- Window management control for Avalonia applications
- Event-driven MVVM architecture using CommunityToolkit.MVVM
- Modern UI with theming support

## Quick Start

1. Add Add the package to your Avalonia project in `Directory.Packages.props` or other mechanism.
1. Include the necessary theming in App.axaml
    ```xml
    <Application
      ...
      xmlns:meringue="clr-namespace:Meringue.Workspaces.Themes;assembly=Meringue.Workspaces">

      <Application.Styles>
        <meringue:WorkspaceTheme />
      </Application.Styles>
    </Application>
    ```
1. Use a `WorkspaceControl` instance as the root of the interface.
    ```xml
    <Window xmlns="https://github.com/avaloniaui"
            xmlns:meringue="clr-namespace:Meringue.Workspaces.Controls;assembly=Meringue.Workspaces"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
      ...

      <meringue:WorkspaceControl Manager="{Binding WorkspaceManager}" />

      ....
    </Window>
    ```
1. Add a WorkspaceManager in the code behind to manage the control:
    ```csharp
        public WorkspaceManager WorkspaceManager { get; }
    ```
1. Populate the `WorkspaceControl` with your items
    ```csharp
        this.WorkspaceManager.AddItem(
            new WorkspaceWindowViewModel()
            {
                Title = "First item",
                Context = /* your control or data context */,
            });
    ```

See the `Samples` projects for usage examples:
- `HelloWorkspace` - A basic `Workspace` setup.
- `LayoutMonitor` - A layout sample that monitors changes to the layout.

## Recent changes
- Version 0.0.1 - Initial version

## Development Status
Work in progress.

## License
See LICENSE in the repository root.
