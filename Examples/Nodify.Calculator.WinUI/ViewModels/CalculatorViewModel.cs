using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using Nodify.UndoRedo;
using Windows.Foundation;

namespace Nodify.Calculator;

public class CalculatorViewModel : ObservableObject
{
    private readonly HashSet<OperationViewModel> _trackedOperations = new();
    private NodifyObservableCollection<OperationViewModel> _operations = new();
    private NodifyObservableCollection<OperationViewModel> _selectedOperations = new();
    private OperationsMenuViewModel _operationsMenu;
    private double _zoom = 1;
    private Point _location;

    public CalculatorViewModel()
    {
        _operationsMenu = new OperationsMenuViewModel(this);
        _operationsMenu.Closed += CancelConnection;
        StartConnectionCommand = new RelayCommand<ConnectorViewModel>(source =>
        {
            OperationsMenu.Close();
            PendingConnection.Source = source!;
            PendingConnection.Target = null;
            PendingConnection.IsVisible = true;
        }, source => source != null && !(source.IsConnected && source.IsInput));
        CreateConnectionCommand = new RelayCommand<ConnectorViewModel>(
            target =>
            {
                if (PendingConnection.Source is { } source)
                    CreateConnection(source, target ?? PendingConnection.Target);
            });
        CompleteConnectionCommand = new RelayCommand<(object? SourceConnector, object? TargetConnector)>(
            completed =>
            {
                if (completed.SourceConnector is ConnectorViewModel source)
                    CreateConnection(source, completed.TargetConnector as ConnectorViewModel);
                else
                    CancelConnection();
            });
        DisconnectConnectorCommand = new RelayCommand<ConnectorViewModel>(
            connector => DisconnectConnector(connector!),
            connector => connector?.IsConnected == true);
        RemoveConnectionCommand = new RelayCommand<ConnectionViewModel>(
            connection => RemoveConnection(connection!), connection => connection != null);
        DeleteSelectionCommand = new RelayCommand(DeleteSelection, () => SelectedOperations.Count != 0);
        GroupSelectionCommand = new RelayCommand(GroupSelectedOperations, () => SelectedOperations.Count != 0);
        UndoCommand = new RelayCommand(History.Undo, () => History.CanUndo);
        RedoCommand = new RelayCommand(History.Redo, () => History.CanRedo);

        History.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ActionsHistory.CanUndo))
                UndoCommand.NotifyCanExecuteChanged();
            if (args.PropertyName == nameof(ActionsHistory.CanRedo))
                RedoCommand.NotifyCanExecuteChanged();
        };
        Operations.CollectionChanged += OnOperationsChanged;
        SelectedOperations.CollectionChanged += OnSelectionChanged;
        Connections.WhenAdded(AttachConnection).WhenRemoved(DetachConnection);
    }

    public NodifyObservableCollection<OperationViewModel> Operations
    {
        get => _operations;
        set
        {
            if (ReferenceEquals(_operations, value))
                return;

            _operations.CollectionChanged -= OnOperationsChanged;
            SetProperty(ref _operations, value);
            _operations.CollectionChanged += OnOperationsChanged;
            RefreshOperations();
            History.Clear();
        }
    }

    public NodifyObservableCollection<OperationViewModel> SelectedOperations
    {
        get => _selectedOperations;
        set
        {
            if (ReferenceEquals(_selectedOperations, value))
                return;

            _selectedOperations.CollectionChanged -= OnSelectionChanged;
            SetProperty(ref _selectedOperations, value);
            _selectedOperations.CollectionChanged += OnSelectionChanged;
            NotifySelectionCommands();
        }
    }

    public NodifyObservableCollection<ConnectionViewModel> Connections { get; } = new();
    public PendingConnectionViewModel PendingConnection { get; set; } = new();
    public ActionsHistory History { get; } = new();

    public OperationsMenuViewModel OperationsMenu
    {
        get => _operationsMenu;
        set
        {
            if (ReferenceEquals(_operationsMenu, value))
                return;

            _operationsMenu.Closed -= CancelConnection;
            SetProperty(ref _operationsMenu, value);
            _operationsMenu.Closed += CancelConnection;
        }
    }

    public double Zoom
    {
        get => _zoom;
        set => SetProperty(ref _zoom, value);
    }

    public Point Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }

    public IRelayCommand<ConnectorViewModel> StartConnectionCommand { get; }
    public IRelayCommand<ConnectorViewModel> CreateConnectionCommand { get; }
    public IRelayCommand<(object? SourceConnector, object? TargetConnector)> CompleteConnectionCommand { get; }
    public IRelayCommand<ConnectorViewModel> DisconnectConnectorCommand { get; }
    public IRelayCommand<ConnectionViewModel> RemoveConnectionCommand { get; }
    public IRelayCommand DeleteSelectionCommand { get; }
    public IRelayCommand GroupSelectionCommand { get; }
    public IRelayCommand UndoCommand { get; }
    public IRelayCommand RedoCommand { get; }

    public void AddOperation(OperationViewModel operation)
    {
        int index = Operations.Count;
        Operations.Add(operation);
        History.Record(() => Operations.Insert(index, operation), () => Operations.Remove(operation), "Add operation");
    }

    public bool Connect(ConnectorViewModel source, ConnectorViewModel target)
    {
        if (!CanCreateConnection(source, target))
            return false;

        var input = source.IsInput ? source : target;
        var output = source.IsInput ? target : source;
        using var edit = History.Batch("Connect");
        DisconnectConnector(input);

        var connection = new ConnectionViewModel { Input = input, Output = output };
        int index = Connections.Count;
        Connections.Add(connection);
        History.Record(() => Connections.Insert(index, connection),
            () => Connections.Remove(connection), "Connect");
        return true;
    }

    public bool RemoveConnection(ConnectionViewModel connection)
    {
        int index = Connections.IndexOf(connection);
        if (index < 0)
            return false;

        Connections.RemoveAt(index);
        History.Record(() => Connections.Remove(connection),
            () => Connections.Insert(index, connection), "Remove connection");
        return true;
    }

    public void CancelConnection()
    {
        PendingConnection.IsVisible = false;
        PendingConnection.Target = null;
        PendingConnection.Source = null;
    }

    internal bool CanCreateConnection(ConnectorViewModel source, ConnectorViewModel? target)
        => target == null || (source != target && source.Operation != target.Operation && source.IsInput != target.IsInput);

    internal void CreateConnection(ConnectorViewModel source, ConnectorViewModel? target)
    {
        if (target == null)
        {
            OperationsMenu.OpenAt(PendingConnection.TargetLocation);
            PendingConnection.Source = source;
            PendingConnection.Target = null;
            PendingConnection.IsVisible = true;
            return;
        }

        PendingConnection.Source = source;
        PendingConnection.Target = target;
        Connect(source, target);
        PendingConnection.IsVisible = false;
    }

    private void DisconnectConnector(ConnectorViewModel connector)
    {
        using var edit = History.Batch("Disconnect connector");
        for (int index = Connections.Count - 1; index >= 0; index--)
        {
            var connection = Connections[index];
            if (connection.Input == connector || connection.Output == connector)
                RemoveConnection(connection);
        }
    }

    private void AttachConnection(ConnectionViewModel connection)
    {
        connection.Input.IsConnected = true;
        connection.Output.IsConnected = true;
        connection.Output.ValueObservers.Add(connection.Input);
        connection.Input.Value = connection.Output.Value;
    }

    private void DetachConnection(ConnectionViewModel connection)
    {
        connection.Output.ValueObservers.Remove(connection.Input);
        connection.Input.IsConnected = Connections.Any(existing => existing.Input == connection.Input);
        connection.Output.IsConnected = Connections.Any(existing => existing.Output == connection.Output);
    }

    private void DeleteSelection()
    {
        using var edit = History.Batch("Delete operations");
        foreach (var operation in SelectedOperations.ToArray())
        {
            int index = Operations.IndexOf(operation);
            if (index < 0)
                continue;

            for (int connectionIndex = Connections.Count - 1; connectionIndex >= 0; connectionIndex--)
            {
                var connection = Connections[connectionIndex];
                if (connection.Input.Operation == operation || connection.Output.Operation == operation)
                    RemoveConnection(connection);
            }

            Operations.RemoveAt(index);
            History.Record(() => Operations.Remove(operation),
                () => Operations.Insert(index, operation), "Delete operation");
        }
    }

    private void GroupSelectedOperations()
    {
        if (SelectedOperations.Count == 0)
            return;

        var bounds = SelectedOperations.GetBoundingBox(50);
        AddOperation(new OperationGroupViewModel
        {
            Title = "Operations",
            Location = new Point(bounds.X, bounds.Y),
            GroupSize = new Size(bounds.Width, bounds.Height)
        });
    }

    private void OnOperationsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Move:
                return;
            case NotifyCollectionChangedAction.Reset:
                RefreshOperations();
                return;
        }

        if (args.OldItems != null)
        {
            foreach (OperationViewModel operation in args.OldItems)
            {
                if (!Operations.Contains(operation))
                    UntrackOperation(operation);
            }
        }
        if (args.NewItems != null)
        {
            foreach (OperationViewModel operation in args.NewItems)
                TrackOperation(operation);
        }
    }

    private void RefreshOperations()
    {
        foreach (var operation in _trackedOperations.Where(operation => !Operations.Contains(operation)).ToArray())
            UntrackOperation(operation);
        foreach (var operation in Operations)
            TrackOperation(operation);
    }

    private void TrackOperation(OperationViewModel operation)
    {
        if (!_trackedOperations.Add(operation))
            return;

        operation.Input.CollectionChanged += OnPortsChanged;
        operation.PropertyChanged += OnOperationPropertyChanged;
        if (operation is CalculatorInputOperationViewModel calculatorInput)
            calculatorInput.Output.CollectionChanged += OnPortsChanged;
    }

    private void UntrackOperation(OperationViewModel operation)
    {
        if (!_trackedOperations.Remove(operation))
            return;

        operation.Input.CollectionChanged -= OnPortsChanged;
        operation.PropertyChanged -= OnOperationPropertyChanged;
        if (operation is CalculatorInputOperationViewModel calculatorInput)
            calculatorInput.Output.CollectionChanged -= OnPortsChanged;

        for (int index = Connections.Count - 1; index >= 0; index--)
        {
            var connection = Connections[index];
            if (connection.Input.Operation == operation || connection.Output.Operation == operation)
                Connections.RemoveAt(index);
        }
    }

    private void OnPortsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Move)
            return;

        var ports = (NodifyObservableCollection<ConnectorViewModel>)sender!;
        for (int index = Connections.Count - 1; index >= 0; index--)
        {
            var connection = Connections[index];
            var inputPorts = connection.Input.Operation?.Input;
            var outputPorts = (connection.Output.Operation as CalculatorInputOperationViewModel)?.Output;
            if ((ports == inputPorts && !ports.Contains(connection.Input)) ||
                (ports == outputPorts && !ports.Contains(connection.Output)))
                Connections.RemoveAt(index);
        }
    }

    private void OnOperationPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(OperationViewModel.Output) || sender is not OperationViewModel operation ||
            operation is CalculatorInputOperationViewModel)
            return;

        for (int index = Connections.Count - 1; index >= 0; index--)
        {
            var connection = Connections[index];
            if (connection.Output.Operation == operation && connection.Output != operation.Output)
                Connections.RemoveAt(index);
        }
    }

    private void OnSelectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => NotifySelectionCommands();

    private void NotifySelectionCommands()
    {
        DeleteSelectionCommand.NotifyCanExecuteChanged();
        GroupSelectionCommand.NotifyCanExecuteChanged();
    }
}
