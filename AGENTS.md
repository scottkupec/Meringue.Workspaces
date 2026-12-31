# Meringue.Workspaces Copilot Instructions

## Overview
Meringue.Workspaces is a reusable C# and Avalonia 12 control that implements a simple window docking system.  It utilizes
an event-driven MVVM architecture. The project follows strict coding conventions, comprehensive documentation standards,
and uses modern .NET patterns including dependency injection, async/await, and nullable reference types.

## Development Environment

### Programming Languages
- **Primary**: C# (.NET 10)
- **UI Framework**: Avalonia 12 (XAML for UI definitions)
- **Testing**: XUnit
- **Assertions**: Shouldly

### Solution Structure
```
src/Meringue.Workspaces.slnx
├── src/Workspaces (Meringue.Workspaces - Main control)
├── src/Workspaces.UnitTests (Meringue.Workspaces.UnitTests - Unit tests for the control)
└── src/Samples (Sample applications demonstrating the control)
    ├── HelloWorkspace
    ├── LayoutMonitor
    └── ThemeTest
```

### Key Namespaces
Main Namespaces
1. Meringue.Workspaces.Controls (User Interface Components)
    • Core UI controls
    • Key Components:
        • WorkspaceControl - Root control managing the entire interface
        • Workspace - Primary workspace area where windows are displayed
        • Various visual elements for tabs, drag-and-drop, and layout
2. Meringue.Workspaces.Events (Event Handling)
    • Event argument classes for operations
3. Meringue.Workspaces.Managers (Core Management Logic)
    • Business logic for managing operations
    • Key Classes:
        • WorkspaceManager - Manages the overall control
4. Meringue.Workspaces.Services (Infrastructure Services)
    • Supporting services and adapters
    • Key Interfaces:
        • IWindow, IWindowFactory
    • Abstractions: Window management and serialization capabilities
5. Meringue.Workspaces.ViewModels (ViewModel Layer)
    • MVVM view models for data binding
    • Purpose: Bridge between UI and business logic using CommunityToolkit.MVVM
6. Meringue.Workspaces.Themes (Styling)
    • Contains theming resources for the control
7. Meringue.Workspaces.Behaviors (UI Behaviors)
    • Avalonia behaviors for interactive UI elements (e.g., HoverPreviewBehavior)

## Code Style Conventions

### General Formatting
- **Indentation**: 4 spaces, never tabs
- **Line length**: Aim for <120 characters, wrap when necessary
- **Braces**: Opening braces always on a new line, closing braces on new line. Braces are not optional for control structures.
- `accessibility static readonly` member ordering pattern

### File Structure
- XML header: Never include (per StyleCop configuration)
- Copyright header: Mandatory at top of each file
- File must end with newline character

### Using Directives
- System namespaces first
- Alphabetically sorted
- `ImplicitUsings` disabled - be explicit about all imports

### Variable Naming
- `PascalCase` for types and methods
- `camelCase` for variables and parameters  
- `Uppercase` for constants (full uppercase with underscores)
- Avoid Hungarian notation per StyleCop configuration

### Code Documentation
- **Mandatory**: XML documentation for all public/protected/internal members
- **Required**: `<summary>`, `<param>`, `<returns>` for methods
- **Required**: `<remarks>` for complex logic or non-obvious design decisions
- `<see cref="..."/>` for referencing other types/members
- `<exception>` for methods that throw exceptions

### Exception Handling
- Use null-coalescing throw (`?? throw new ArgumentNullException(nameof(x))`) for argument validation
- Throw specific exception types, not generic exceptions
- Document thrown exceptions in XML comments
- Catch specific exceptions rather than catching all exceptions

## Architectural Patterns

### Async Programming
- `async/await` pattern extensively used
- `ConfigureAwait(false)` required for all library code
- `Task.Run` only for CPU-bound operations, not I/O
- cancellation tokens required for long-running operations

### Error Handling
- Proper disposal patterns using `IDisposable` for resource cleanup

## Framework Specific Patterns

### Avalonia UI
- MVVM pattern using CommunityToolkit.MVVM

### Nullable Reference Types
- Enabled project-wide via Directory.Build.props
- Proper null checks required
- Avoid null-forgiving operators (`!`) - prefer conditional access
- Document nullability in XML comments where appropriate

## General guidelines
- Prefer clean, readable code over clever, compact code.
- Do not use 'var'
- private properties are preferred over fields
- Give class members the least accessibility (private, protected, public) that meets the design needs.

## Testing Conventions

### Test Structure
- XUnit testing framework
- Assertions use Shouldly and should always include an assert mesage.
- Tests organized by feature area
- `[Fact]` attribute for test methods
- Test classes should use the attribute `[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]`

### Mocking
- `Moq` for interface mocking
- In-memory implementations for concrete classes
- Isolation of dependencies for unit testing
- Use MockBehavior.Strict
- Verify all setups

## Build System

### MSBuild Configuration
- Directory.Build.props enforces project settings:
  - `Nullable: enable`
  - `ImplicitUsings: disable`
  - `net10.0` target framework
- StyleCop integration for code analysis
- Custom build targets in `/build/environment/`

## Dos and Don'ts
- ✅ Use `ReadOnlyMemory<T>` for buffer parameters
- ✅ Throw specific exceptions, document them
- ✅ Use `ConfigureAwait(false)` consistently
- ✅ Follow the member ordering pattern
- ✅ Give class members the least accessibility (private, protected, public) that meets the design needs.
- ❌ Don't use `var`
- ❌ Don't use `static` for services - prefer DI
- ❌ Don't catch generic `Exception` types
- ❌ Don't use null-forgiving operators without justification

## Common Pitfalls

### Threading
- UI thread affinity with `[STAThread]`
- Async operations must not block UI thread
- Proper synchronization for shared state

### Memory Management
- Avoid premature optimization - measure before optimizing

## Performance Considerations
- Prefer `Span<T>` and `Memory<T>` for zero-copy operations
- Use `ValueTask` for hot paths with frequent synchronous completion
- Consider `CollectionsMarshal.AsSpan` for ultra-hot collection iteration
- Benchmark before applying micro-optimizations

## Key Files to Reference
- `/build/environment/AnalysisRules.prod` - Production code analysis rules
- `/build/environment/AnalysisRules.test` - Test code analysis rules
- `/build/environment/stylecop.json` - StyleCop configuration
- `/src/Directory.Build.props` - Common MSBuild settings

## OpenCode Build & Verification Commands
- OpenCode runs outside Visual Studio and cannot see live IDE diagnostics. After ANY code edit or refactor, run:
  `dotnet build Meringue.Workspaces.slnx --no-restore`
- Fix all compiler and StyleCop warnings/errors before completing your turn.
- Run unit tests when changing core logic or view models:
  `dotnet test src\Workspaces.UnitTests\Meringue.Workspaces.UnitTests.csproj --no-build`
  
## Ignored Paths
- Never read, search, or edit `artifacts/`, `.vs/`, `bin/`, `obj/`, `packages/`, `TestResults/`, `*.user`, or generated `*.g.cs` / `*.Designer.cs` files.

## Refactoring Workflow
- Before editing files in a multi-file refactor, delegate codebase discovery and reference tracing to the `explore` subagent.
