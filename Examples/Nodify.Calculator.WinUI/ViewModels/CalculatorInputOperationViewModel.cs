using CommunityToolkit.Mvvm.Input;

namespace Nodify.Calculator;

public class CalculatorInputOperationViewModel : OperationViewModel
{
    public CalculatorInputOperationViewModel()
    {
        AddOutputCommand = new RelayCommand(AddOutput, () => Output.Count < 10);
        RemoveOutputCommand = new RelayCommand(() => Output.RemoveAt(Output.Count - 1), () => Output.Count > 1);
        Output.WhenAdded(connector => connector.Operation = this);
        Output.CollectionChanged += (_, _) =>
        {
            AddOutputCommand.NotifyCanExecuteChanged();
            RemoveOutputCommand.NotifyCanExecuteChanged();
        };
        AddOutput();
    }

    public new NodifyObservableCollection<ConnectorViewModel> Output { get; } = new();
    public NodifyObservableCollection<ConnectorViewModel> OutputParameters => Output;
    public IRelayCommand AddOutputCommand { get; }
    public IRelayCommand RemoveOutputCommand { get; }

    private void AddOutput() => Output.Add(new ConnectorViewModel
    {
        Title = $"In {Output.Count}",
        Operation = this
    });
}
