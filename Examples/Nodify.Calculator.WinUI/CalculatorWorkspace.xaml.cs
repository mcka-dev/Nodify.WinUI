using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Nodify.Calculator.WinUI;

public sealed partial class CalculatorWorkspace : UserControl
{
    public CalculatorWorkspace()
    {
        InitializeComponent();
        CalculatorExample.Populate(Model.SelectedEditor!.Calculator);
        AddShortcut(VirtualKey.N, () => Model.AddEditorCommand.Execute(null));
        AddShortcut(VirtualKey.W, () =>
        {
            if (Model.SelectedEditor is { } editor)
                Model.CloseEditor(editor.Id);
        });
        AddShortcut(VirtualKey.T, () => RequestedTheme = ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark);
    }

    public ApplicationViewModel Model { get; } = new();

    private void AddShortcut(VirtualKey key, Action execute)
    {
        var shortcut = new KeyboardAccelerator { Key = key, Modifiers = VirtualKeyModifiers.Control };
        shortcut.Invoked += (_, args) =>
        {
            execute();
            args.Handled = true;
        };
        KeyboardAccelerators.Add(shortcut);
    }

    private void OnAddTab(TabView sender, object args) => Model.AddEditorCommand.Execute(null);

    private void OnCloseTab(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        if (args.Item is EditorViewModel editor)
            Model.CloseEditor(editor.Id);
    }
}
