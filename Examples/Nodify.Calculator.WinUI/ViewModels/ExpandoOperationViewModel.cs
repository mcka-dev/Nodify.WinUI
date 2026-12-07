using CommunityToolkit.Mvvm.Input;

namespace Nodify.Calculator;

public class ExpandoOperationViewModel : OperationViewModel
{
    private uint _minInput;
    private uint _maxInput = uint.MaxValue;

    public ExpandoOperationViewModel()
    {
        AddInputCommand = new RelayCommand(() => Input.Add(new ConnectorViewModel()), () => Input.Count < MaxInput);
        RemoveInputCommand = new RelayCommand(() => Input.RemoveAt(Input.Count - 1), () => Input.Count > MinInput);
        Input.CollectionChanged += (_, _) =>
        {
            AddInputCommand.NotifyCanExecuteChanged();
            RemoveInputCommand.NotifyCanExecuteChanged();
        };
    }

    public IRelayCommand AddInputCommand { get; }
    public IRelayCommand RemoveInputCommand { get; }

    public uint MinInput
    {
        get => _minInput;
        set
        {
            if (SetProperty(ref _minInput, value))
                RemoveInputCommand.NotifyCanExecuteChanged();
        }
    }

    public uint MaxInput
    {
        get => _maxInput;
        set
        {
            if (SetProperty(ref _maxInput, value))
                AddInputCommand.NotifyCanExecuteChanged();
        }
    }
}
