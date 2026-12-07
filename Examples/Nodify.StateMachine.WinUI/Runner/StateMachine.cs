using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nodify.StateMachine
{
    public enum MachineState
    {
        Stopped,
        Running,
        Paused,
    }

    public delegate void StateTransitionEventHandler(Guid from, Guid to);
    public delegate void StateChangedEventHandler(MachineState newStatus);

    public class StateMachine
    {
        private readonly Dictionary<Guid, State> _states;

        public State Root { get; }
        public MachineState? State { get; private set; }
        public Blackboard Blackboard { get; } = new Blackboard();

        private TaskCompletionSource<bool>? _resume;
        private bool _executing;

        public event StateChangedEventHandler? StateChanged;
        public event StateTransitionEventHandler? StateTransition;

        public StateMachine(Guid root, IEnumerable<State> states, Blackboard? blackboard = default)
        {
            _states = states.ToDictionary(x => x.Id, x => x);

            if (!_states.ContainsKey(root))
            {
                throw new ArgumentException(nameof(root));
            }

            Root = _states[root];

            if (blackboard != null)
            {
                Blackboard = blackboard;
            }
        }

        public async Task Start()
        {
            if (_executing)
                return;

            _executing = true;
            try
            {
                ChangeState(MachineState.Running);
                if (State == MachineState.Stopped)
                    return;
                // Skip root state
                State previous = Root;
                State? current = await GetNext(Root);

                while (State != MachineState.Stopped && current != null)
                {
                    while (State == MachineState.Paused)
                        await _resume!.Task;
                    if (State != MachineState.Running)
                        break;

                    StateTransition?.Invoke(previous.Id, current.Id);
                    previous = current;
                    if (State == MachineState.Stopped)
                        break;
                    await current.Activate(Blackboard);
                    if (State != MachineState.Stopped)
                        current = await GetNext(current);
                }
            }
            finally
            {
                _executing = false;
                Stop();
            }
        }

        private async Task<State?> GetNext(State current)
        {
            var transitions = current.Transitions;
            for (int i = 0; i < transitions.Count && State != MachineState.Stopped; i++)
            {
                var transition = transitions[i];
                if (_states.TryGetValue(transition.To, out var result) && await transition.CanActivate(Blackboard))
                {
                    return result;
                }
            }

            return default;
        }

        public void Stop()
        {
            if (State == MachineState.Running || State == MachineState.Paused)
                LeavePause(MachineState.Stopped);
        }

        public void Pause()
        {
            if (State != MachineState.Running)
                return;
            _resume = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            ChangeState(MachineState.Paused);
        }

        public void Unpause()
        {
            if (State == MachineState.Paused)
                LeavePause(MachineState.Running);
        }

        private void LeavePause(MachineState state)
        {
            var resume = _resume;
            _resume = null;
            try
            {
                ChangeState(state);
            }
            finally
            {
                resume?.TrySetResult(true);
            }
        }

        private void ChangeState(MachineState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
