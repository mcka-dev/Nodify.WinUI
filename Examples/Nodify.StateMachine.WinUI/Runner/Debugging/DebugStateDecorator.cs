using System;
using System.Threading.Tasks;
using System.Threading;

namespace Nodify.StateMachine
{
    public class DebugStateDecorator : State
    {
        private readonly State _state;
        private readonly CancellationToken _stopToken;

        public DebugStateDecorator(State state, CancellationToken stopToken = default) : base(state.Id, state.Transitions)
        {
            _state = state;
            _stopToken = stopToken;
        }

        public override async Task Activate(Blackboard blackboard)
        {
            int? delay = blackboard.GetValue<int>(DebugBlackboardDecorator.StateDelayKey);

            await Task.Delay(Math.Max(10, delay ?? 10), _stopToken);
            _stopToken.ThrowIfCancellationRequested();

            await _state.Activate(blackboard);
        }
    }
}
