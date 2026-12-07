using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Nodify.StateMachine
{
    public class StateMachineRunnerViewModel : ObservableObject
    {
        private StateMachine? _stateMachine;
        private StateViewModel? _activeState;
        private TransitionViewModel? _activeTransition;
        private CancellationTokenSource? _stopSource;

        protected StateMachineViewModel StateMachineViewModel { get; }

        private MachineState _state;
        public MachineState State
        {
            get => _state;
            protected set => SetProperty(ref _state, value);
        }

        private int _nodesVisited;
        public int NodesVisited
        {
            get => _nodesVisited;
            protected set => SetProperty(ref _nodesVisited, value);
        }

        private string? _errorMessage;
        public string? ErrorMessage
        {
            get => _errorMessage;
            private set => SetProperty(ref _errorMessage, value);
        }

        public StateMachineRunnerViewModel(StateMachineViewModel stateMachineViewModel)
        {
            StateMachineViewModel = stateMachineViewModel;
        }

        private void OnBlackboardKeyValueChanged(BlackboardKey key, object? newValue)
        {
            if (_stateMachine != null && _stateMachine.State != MachineState.Stopped)
            {
                var existing = StateMachineViewModel.Blackboard.Keys.FirstOrDefault(k => k.Name == key.Name && k.Type == key.Type);
                if (existing != null)
                {
                    existing.Value = newValue;
                }
            }
        }

        #region State Machine Actions

        public async void Start()
        {
            if (_stateMachine != null || StateMachineViewModel.States.Count == 0)
                return;

            ErrorMessage = null;
            using var stop = new CancellationTokenSource();
            StateMachine? machine = null;
            try
            {
                var board = CreateBlackboard(StateMachineViewModel.Blackboard);
                var original = new Blackboard();
                board.CopyTo(original);
                var debugger = new DebugBlackboardDecorator(board);
                var states = StateMachineViewModel.States;
                machine = new StateMachine(states[0].Id, CreateStates(states, stop.Token), debugger);
                machine.StateTransition += (from, to) =>
                {
                    if (ReferenceEquals(_stateMachine, machine))
                        HandleStateTransition(from, to);
                };
                debugger.ValueChanged += (key, value) =>
                {
                    if (ReferenceEquals(_stateMachine, machine))
                        OnBlackboardKeyValueChanged(key, value);
                };
                machine.StateChanged += newState =>
                {
                    if (!ReferenceEquals(_stateMachine, machine))
                        return;
                    if (newState == MachineState.Stopped)
                    {
                        SetActiveStateAndTransition(false);
                        _activeState = null;
                        _activeTransition = null;
                        ResetBlackboardToOriginal(original);
                        _stateMachine = null;
                        _stopSource = null;
                    }
                    State = newState;
                };

                _stateMachine = machine;
                _stopSource = stop;
                NodesVisited = 0;
                await machine.Start();
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
            }
            catch (Exception error)
            {
                if (!stop.IsCancellationRequested)
                    ErrorMessage = error.GetBaseException().Message;
            }
        }

        public void Stop()
        {
            var machine = _stateMachine;
            _stopSource?.Cancel();
            machine?.Stop();
        }

        private void HandleStateTransition(Guid from, Guid to)
        {
            SetActiveStateAndTransition(false);

            _activeTransition = StateMachineViewModel.Transitions.FirstOrDefault(t => t.Source.Id == from && t.Target.Id == to);
            _activeState = StateMachineViewModel.States.FirstOrDefault(st => st.Id == to);

            SetActiveStateAndTransition(true);
            NodesVisited++;
        }

        private void SetActiveStateAndTransition(bool value)
        {
            if (_activeState != null)
            {
                _activeState.IsActive = value;
            }

            if (_activeTransition != null)
            {
                _activeTransition.IsActive = value;
            }
        }

        private void ResetBlackboardToOriginal(Blackboard original)
        {
            var keys = StateMachineViewModel.Blackboard.Keys;
            for (int i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                if (original.HasKey(key.Name))
                    key.Value = original.GetObject(key.Name);
            }
        }

        public void TogglePause()
        {
            if (State == MachineState.Paused)
            {
                _stateMachine?.Unpause();
            }
            else if (State != MachineState.Stopped)
            {
                _stateMachine?.Pause();
            }
        }

        #endregion

        #region Initialize State Machine

        private IEnumerable<State> CreateStates(IEnumerable<StateViewModel> states, CancellationToken stopToken)
            => states.Select(s => new DebugStateDecorator(new State(s.Id, CreateTransitions(s, stopToken), CreateAction(s.Action)), stopToken));

        private IEnumerable<Transition> CreateTransitions(StateViewModel state, CancellationToken stopToken)
        {
            var transitions = StateMachineViewModel.Transitions.Where(t => t.Source == state).ToList();
            var result = new List<Transition>(transitions.Count);

            for (int i = 0; i < transitions.Count; i++)
            {
                var transition = transitions[i];
                var tr = new Transition(transition.Source.Id, transition.Target.Id, CreateCondition(transition.Condition));
                result.Add(new DebugTransitionDecorator(tr, stopToken));
            }

            return result;
        }

        private IBlackboardCondition? CreateCondition(BlackboardItemViewModel? condition)
        {
            if (condition?.Type != null && typeof(IBlackboardCondition).IsAssignableFrom(condition.Type))
            {
                // TODO: DI Container
                var result = (IBlackboardCondition?)Activator.CreateInstance(condition.Type);

                InitializeKeys(condition.Input, result, condition.Type);

                return result;
            }

            return default;
        }

        private IBlackboardAction? CreateAction(BlackboardItemViewModel? action)
        {
            if (action?.Type != null && typeof(IBlackboardAction).IsAssignableFrom(action.Type))
            {
                // TODO: DI Container
                var result = (IBlackboardAction?)Activator.CreateInstance(action.Type);

                InitializeKeys(action.Input, result, action.Type);
                InitializeKeys(action.Output, result, action.Type);

                return result;
            }

            return default;
        }

        private void InitializeKeys(NodifyObservableCollection<BlackboardKeyViewModel> keys, object? instance, Type type)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                var vm = keys[i];
                var key = CreateActionValue(vm);

                // TODO: Property cache
                if (vm.PropertyName != null)
                {
                    var prop = type.GetProperty(vm.PropertyName);

                    if (prop?.CanWrite ?? false)
                    {
                        prop.SetValue(instance, prop.PropertyType == typeof(BlackboardKey) ? (object)key.Key : key);
                    }
                }
            }
        }

        private Blackboard CreateBlackboard(BlackboardViewModel blackboard)
        {
            Blackboard result = new Blackboard();
            for (int i = 0; i < blackboard.Keys.Count; i++)
            {
                var key = blackboard.Keys[i];
                if (!string.IsNullOrWhiteSpace(key.Name))
                {
                    result.Set(new BlackboardKey(key.Name, key.Type), key.Value);
                }
            }

            return result;
        }

        private BlackboardProperty CreateActionValue(BlackboardKeyViewModel key)
        {
            if (key.Value is BlackboardKeyViewModel bkv)
            {
                return new BlackboardProperty(new BlackboardKey(bkv.Name, bkv.Type));
            }

            return new BlackboardProperty(key.Value);
        }

        #endregion
    }
}
