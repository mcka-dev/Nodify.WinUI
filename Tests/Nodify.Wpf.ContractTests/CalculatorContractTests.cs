using Nodify.Calculator;
using Nodify.UndoRedo;
using Xunit;

namespace Nodify.Wpf.ContractTests;

[Collection<WpfApplicationCollection>]
public sealed class CalculatorContractTests(WpfApplicationFixture application)
{
    [Fact]
    public Task DisconnectCachesOperandAndUndoReconnectsToCurrentSource() => application.Run(VerifyDisconnect);

    private static void VerifyDisconnect()
    {
        var editor = new CalculatorViewModel();
        var left = AddSource(editor, 2);
        var right = AddSource(editor, 3);
        var info = Assert.Single(editor.OperationsMenu.AvailableOperations, i => i.Title == nameof(OperationsContainer.Add));
        editor.OperationsMenu.CreateOperationCommand.Execute(info);
        var add = Assert.IsType<ExpandoOperationViewModel>(editor.Operations.Last());
        var output = Assert.IsType<ConnectorViewModel>(add.Output);
        Connect(editor, left, add.Input[0]);
        Connect(editor, right, add.Input[1]);
        Assert.Equal(5d, output.Value);
        Assert.Equal(2, editor.Connections.Count);

        var operand = add.Input[1];
        var connection = Assert.Single(editor.Connections, c => c.Input == operand);
        int index = editor.Connections.IndexOf(connection);
        var history = new ActionsHistory();
        // The WPF Calculator does not record commands. Supply the inverse operation
        // explicitly to exercise Shared history against the original graph and observers.
        history.ExecuteAction(new DelegateAction(
            () => editor.DisconnectConnectorCommand.Execute(operand),
            () => editor.Connections.Insert(index, connection),
            "Disconnect operand"));
        Assert.Single(editor.Connections);
        Assert.False(operand.IsConnected);
        Assert.False(right.IsConnected);
        Assert.DoesNotContain(operand, right.ValueObservers);
        Assert.True(left.IsConnected);
        Assert.Equal(3d, operand.Value);
        Assert.Equal(5d, output.Value);
        right.Value = 7;
        Assert.Equal(5d, output.Value);

        history.Undo();
        Assert.Same(connection, editor.Connections[index]);
        Assert.True(operand.IsConnected);
        Assert.True(right.IsConnected);
        Assert.Same(operand, Assert.Single(right.ValueObservers));
        Assert.Equal(7d, operand.Value);
        Assert.Equal(9d, output.Value);
        history.Redo();
        Assert.Single(editor.Connections);
        Assert.False(operand.IsConnected);
        right.Value = 12;
        Assert.Equal(9d, output.Value);
    }

    [Fact]
    public void NestedHistoryBatchUndoesInReverseAndRedoesInOriginalOrder()
    {
        var history = new ActionsHistory();
        var trace = new List<string>();
        DelegateAction Action(string id) => new(() => trace.Add("+" + id), () => trace.Add("-" + id), id);
        using (history.Batch("Edit graph"))
        {
            history.ExecuteAction(Action("A"));
            using (history.Batch("Nested edit"))
                history.ExecuteAction(Action("B"));
            Assert.False(history.CanUndo);
            Assert.Throws<InvalidOperationException>(history.Undo);
            Assert.Throws<InvalidOperationException>(history.Redo);
        }

        Assert.Equal("Edit graph", history.Current?.Label);
        Assert.True(history.CanUndo);
        Assert.False(history.CanRedo);
        history.Undo();
        Assert.False(history.CanUndo);
        Assert.True(history.CanRedo);
        history.Redo();
        Assert.Equal(["+A", "+B", "-B", "-A", "+A", "+B"], trace);
        history.Undo();
        history.ExecuteAction(Action("C"));
        Assert.False(history.CanRedo);
        Assert.Equal("C", history.Current?.Label);
    }

    private static ConnectorViewModel AddSource(CalculatorViewModel editor, double value)
    {
        var port = new ConnectorViewModel { Value = value };
        editor.Operations.Add(new OperationViewModel { Output = port });
        return port;
    }

    private static void Connect(CalculatorViewModel editor, ConnectorViewModel source, ConnectorViewModel target)
    {
        Assert.True(editor.StartConnectionCommand.CanExecute(source));
        editor.PendingConnection.Source = source;
        editor.StartConnectionCommand.Execute(source);
        editor.PendingConnection.Target = target;
        Assert.True(editor.CreateConnectionCommand.CanExecute(target));
        editor.CreateConnectionCommand.Execute(target);
        Assert.False(editor.PendingConnection.IsVisible);
    }
}
