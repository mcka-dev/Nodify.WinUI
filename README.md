# Nodify.WinUI <img src="icon.png" width="96" alt="Nodify logo" align="right">

[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

A WinUI 3 port of [Nodify by miroiu](https://github.com/miroiu/nodify), a collection of controls for building MVVM node editors. Create graphs with custom nodes, ports, and connections, and navigate them with zoom, pan, and a minimap. The editor supports selection, keyboard navigation, configurable gestures, and light and dark themes.

The WinUI port is in development and is available from source. For WPF, see the [upstream Nodify NuGet package](https://www.nuget.org/packages/Nodify/).

## Requirements and dependencies

| Component | Version or configuration | Used by |
| --- | --- | --- |
| .NET SDK | 10.0 | Library, examples, and contract checks |
| Windows SDK target | `10.0.26100.0` (`net10.0-windows10.0.26100.0`) | WinUI projects |
| Windows App SDK | `Microsoft.WindowsAppSDK` 2.7.0 (WinUI 3) | Library, examples, and WinUI contract client |
| MVVM Toolkit | `CommunityToolkit.Mvvm` 8.4.2 | Examples and WinUI contract client |
| StringMath | `StringMath` 4.1.3 | Calculator |
| FluentIcons | `FluentIcons.Common` 2.0.320 | Workflow |
| Observable collections | `ObservableCollections` and `ObservableCollections.R3` 3.3.4 | Workflow |
| R3 | `R3` 1.3.0 | Workflow |
| CsWin32 | `Microsoft.Windows.CsWin32` 0.3.275 | WinUI contract client |

The example apps run unpackaged on Windows x64 and include the Windows App SDK runtime. The projects declare Windows 10 version 2004 (build 19041) as their minimum target.

## Build and run

From the repository root on Windows, build the solution and run an example.

```powershell
dotnet build Nodify.WinUI.slnx -c Release -p:Platform=x64
dotnet run --project Examples/Nodify.Playground.WinUI/Nodify.Playground.WinUI.csproj -c Release --no-build
```

To use Nodify in a WinUI app, add a project reference to [Nodify.WinUI.csproj](Nodify.WinUI/Nodify.WinUI.csproj) and use `xmlns:nodify="using:Nodify"` to reference the controls in XAML. Default styles load automatically.

## WinUI examples

### Calculator

Connect arithmetic operations and see the result update as you change the input values. [Source](Examples/Nodify.Calculator.WinUI)

![Calculator updates the sum as an input changes](Screenshots/WinUI-Calculator.gif)

### Shapes

Draw and arrange shapes, connect them, and undo changes. [Source](Examples/Nodify.Shapes.WinUI)

![Shapes canvas in WinUI](Screenshots/WinUI-Shapes.gif)

### Playground

Explore graph editing, connection routing, node templates, and editor settings. [Source](Examples/Nodify.Playground.WinUI)

![Playground updates the graph as editor settings change](Screenshots/WinUI-Playground.gif)

### State Machine

Run, pause, and stop a state machine while following its active path and blackboard values. [Source](Examples/Nodify.StateMachine.WinUI)

![State Machine execution highlights active states and transitions](Screenshots/WinUI-StateMachine.gif)

### Workflow

Explore a CI/CD pipeline by opening nested workflows and returning through the breadcrumbs. [Source](Examples/Nodify.Workflow.WinUI)

![Workflow Designer opens a nested workflow and returns to the parent](Screenshots/WinUI-Workflow.gif)

## Documentation and contributing

- [Upstream WPF wiki](https://github.com/miroiu/nodify/wiki), [contribution guide](CONTRIBUTING.md), and [license](LICENSE)
