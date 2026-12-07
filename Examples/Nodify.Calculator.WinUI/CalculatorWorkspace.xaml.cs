using Microsoft.UI.Xaml.Controls;

namespace Nodify.Calculator.WinUI;

public sealed partial class CalculatorWorkspace : UserControl
{
    public CalculatorWorkspace()
    {
        InitializeComponent();
        CalculatorExample.Populate(Model.SelectedEditor!.Calculator);
    }

    public ApplicationViewModel Model { get; } = new();

    private void OnAddTab(TabView sender, object args) => Model.AddEditorCommand.Execute(null);

    private void OnCloseTab(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        if (args.Item is EditorViewModel editor)
            Model.CloseEditor(editor.Id);
    }
}
