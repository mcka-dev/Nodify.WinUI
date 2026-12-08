using System.Collections.Generic;
using System.Globalization;
using Windows.Foundation;

namespace Nodify.Calculator;

public class ConnectorViewModel : ObservableObject
{
    private string? _title;
    public string? Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    private double _value;
    public double Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value))
            {
                OnPropertyChanged(nameof(ValueText));
                ValueObservers.ForEach(observer => observer.Value = value);
            }
        }
    }

    public string ValueText => Value.ToString(CultureInfo.CurrentCulture);

    private bool _isConnected;
    public bool IsConnected
    {
        get => _isConnected;
        set => SetProperty(ref _isConnected, value);
    }

    private bool _isInput;
    public bool IsInput
    {
        get => _isInput;
        set => SetProperty(ref _isInput, value);
    }

    private Point _anchor;
    public Point Anchor
    {
        get => _anchor;
        set => SetProperty(ref _anchor, value);
    }

    private OperationViewModel _operation = default!;
    public OperationViewModel Operation
    {
        get => _operation;
        set => SetProperty(ref _operation, value);
    }

    public List<ConnectorViewModel> ValueObservers { get; } = new List<ConnectorViewModel>();
}
