using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using Windows.Foundation;

namespace Nodify.Calculator;

public class OperationsMenuViewModel : ObservableObject
{
    private readonly CalculatorViewModel _calculator;
    private bool _isVisible;
    private Point _location;

    public OperationsMenuViewModel(CalculatorViewModel calculator)
    {
        _calculator = calculator;
        var operations = new List<OperationInfoViewModel>
        {
            new() { Type = OperationType.Graph, Title = "Operation Graph" },
            new() { Type = OperationType.Calculator, Title = "Calculator" },
            new() { Type = OperationType.Expression, Title = "Custom" }
        };
        operations.AddRange(OperationFactory.GetOperationsInfo(typeof(OperationsContainer)));
        AvailableOperations = new NodifyObservableCollection<OperationInfoViewModel>(operations);
        CreateOperationCommand = new RelayCommand<OperationInfoViewModel>(
            operationInfo => CreateOperation(operationInfo!), operationInfo => operationInfo != null);
    }

    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (SetProperty(ref _isVisible, value) && !value)
                Closed?.Invoke();
        }
    }

    public Point Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }

    public NodifyObservableCollection<OperationInfoViewModel> AvailableOperations { get; }
    public IRelayCommand<OperationInfoViewModel> CreateOperationCommand { get; }
    public event Action? Closed;

    public void OpenAt(Point targetLocation)
    {
        Close();
        Location = targetLocation;
        IsVisible = true;
    }

    public void Close() => IsVisible = false;

    private void CreateOperation(OperationInfoViewModel operationInfo)
    {
        using var edit = _calculator.History.Batch("Create operation");
        var operation = OperationFactory.GetOperation(operationInfo);
        operation.Location = Location;
        _calculator.AddOperation(operation);

        var pending = _calculator.PendingConnection;
        if (pending.IsVisible && pending.Source is { } source)
        {
            var connector = source.IsInput ? operation.Output : operation.Input.FirstOrDefault();
            if (connector != null)
                _calculator.Connect(source, connector);
        }

        Close();
    }
}
