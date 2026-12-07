using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Nodify.StateMachine.WinUI;

public sealed partial class StateMachineWorkspace : UserControl
{
    public StateMachineViewModel Model { get; } = new();
    public StateMachineInspector Inspector { get; }
    public StateMachineEditor GraphEditor => Editor;
    public static BlackboardKeyType[] KeyTypes { get; } = Enum.GetValues<BlackboardKeyType>();
    public IRelayCommand AddStateCommand { get; }

    public StateMachineWorkspace()
    {
        Inspector = new StateMachineInspector(Model);
        AddStateCommand = new RelayCommand(() =>
        {
            var origin = Editor.ViewportLocation;
            Model.AddStateCommand.Execute(new Point(origin.X + 32, origin.Y + 32));
            Model.SelectedStates.Clear();
            Model.SelectedStates.Add(Model.States[Model.States.Count - 1]);
        }, () => Model.CanEdit);
        InitializeComponent();
        Model.SelectedStates.CollectionChanged += (_, _) =>
            Model.SelectedState = Model.SelectedStates.Count == 1 ? Model.SelectedStates[0] : null;
        Model.AddStateCommand.CanExecuteChanged += (_, _) => AddStateCommand.NotifyCanExecuteChanged();
        Unloaded += (_, _) => Model.Runner.Stop();
    }

    public static double EdgeWidth(bool active) => active ? 6d : 3d;
    public static bool UseLiteral(bool isKey) => !isKey;
    public static Size EdgeOffset(Size size) => new(size.Width / 2 + 4, size.Height / 2 + 4);
    public static string RunLabel(MachineState state) => state == MachineState.Stopped ? "Run" : "Stop";
    public static string PauseLabel(MachineState state) => state == MachineState.Paused ? "Resume" : "Pause";
    public static string StateLabel(MachineState state) => state.ToString();
    public static string VisitsLabel(int count) => $"{count} states visited";
}
