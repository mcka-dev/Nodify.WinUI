using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Nodify.StateMachine.WinUI;

public sealed partial class StateMachineInspector : ObservableObject
{
    private readonly StateMachineViewModel _graph;
    private StateViewModel? _selectedState;

    [ObservableProperty]
    public partial TransitionViewModel? SelectedTransition { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<BlackboardKeyEditorViewModel> StateBindings { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<BlackboardKeyEditorViewModel> TransitionBindings { get; private set; }

    public StateMachineInspector(StateMachineViewModel graph)
    {
        _graph = graph;
        StateBindings = Array.Empty<BlackboardKeyEditorViewModel>();
        TransitionBindings = Array.Empty<BlackboardKeyEditorViewModel>();
        _graph.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(_graph.SelectedState))
                return;
            if (_selectedState != null)
                _selectedState.PropertyChanged -= OnActionChanged;
            _selectedState = _graph.SelectedState;
            if (_selectedState != null)
                _selectedState.PropertyChanged += OnActionChanged;
            StateBindings = MakeEditors(_selectedState?.Action);
        };
    }

    partial void OnSelectedTransitionChanged(TransitionViewModel? oldValue, TransitionViewModel? newValue)
    {
        if (oldValue != null)
            oldValue.PropertyChanged -= OnConditionChanged;
        if (newValue != null)
            newValue.PropertyChanged += OnConditionChanged;
        TransitionBindings = MakeEditors(newValue?.Condition);
    }

    private void OnActionChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(StateViewModel.Action))
            StateBindings = MakeEditors(_selectedState?.Action);
    }

    private void OnConditionChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(TransitionViewModel.Condition))
            TransitionBindings = MakeEditors(SelectedTransition?.Condition);
    }

    private IReadOnlyList<BlackboardKeyEditorViewModel> MakeEditors(BlackboardItemViewModel? item) =>
        item == null ? Array.Empty<BlackboardKeyEditorViewModel>() :
        item.Input.Select(key => MakeEditor(key, true)).Concat(item.Output.Select(key => MakeEditor(key, false))).ToArray();

    private BlackboardKeyEditorViewModel MakeEditor(BlackboardKeyViewModel key, bool input) => new()
    {
        AvailableKeys = _graph.Blackboard.Keys,
        Target = key,
        CanChangeInputType = input,
        CanChangeKeyType = key.CanChangeType
    };
}
