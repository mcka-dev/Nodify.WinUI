using System;
using System.Linq;
using CommunityToolkit.Mvvm.Input;

namespace Nodify.Calculator;

public class ApplicationViewModel : ObservableObject
{
    private EditorViewModel? _selectedEditor;
    private bool _autoSelectNewEditor = true;

    public ApplicationViewModel()
    {
        AddEditorCommand = new RelayCommand(AddEditor);
        CloseEditorCommand = new RelayCommand<Guid>(CloseEditor,
            id => Editors.Any(editor => editor.Id == id));
        Editors.WhenAdded(OnEditorAdded).WhenRemoved(OnEditorRemoved);
        AddEditor();
    }

    public NodifyObservableCollection<EditorViewModel> Editors { get; } = new();
    public IRelayCommand AddEditorCommand { get; }
    public IRelayCommand<Guid> CloseEditorCommand { get; }

    public EditorViewModel? SelectedEditor
    {
        get => _selectedEditor;
        set => SetProperty(ref _selectedEditor, value);
    }

    public bool AutoSelectNewEditor
    {
        get => _autoSelectNewEditor;
        set => SetProperty(ref _autoSelectNewEditor, value);
    }

    private void AddEditor() => Editors.Add(new EditorViewModel { Name = $"Editor {Editors.Count + 1}" });

    public void CloseEditor(Guid id) => Editors.RemoveOne(editor => editor.Id == id);

    private void OnEditorAdded(EditorViewModel editor)
    {
        if (AutoSelectNewEditor || Editors.Count == 1)
            SelectedEditor = editor;
        editor.OnOpenInnerCalculator += OnOpenInnerCalculator;
        CloseEditorCommand.NotifyCanExecuteChanged();
    }

    private void OnEditorRemoved(EditorViewModel editor)
    {
        editor.OnOpenInnerCalculator -= OnOpenInnerCalculator;
        foreach (var child in Editors.Where(candidate => candidate.Parent == editor).ToArray())
            Editors.Remove(child);

        if (SelectedEditor == editor)
            SelectedEditor = editor.Parent != null && Editors.Contains(editor.Parent) ? editor.Parent : Editors.LastOrDefault();
        CloseEditorCommand.NotifyCanExecuteChanged();
    }

    private void OnOpenInnerCalculator(EditorViewModel parentEditor, CalculatorViewModel calculator)
    {
        var editor = Editors.FirstOrDefault(e => e.Calculator == calculator);
        if (editor != null)
        {
            SelectedEditor = editor;
            return;
        }

        Editors.Add(new EditorViewModel
        {
            Parent = parentEditor,
            Calculator = calculator,
            Name = $"[Inner] Editor {Editors.Count + 1}"
        });
    }
}
