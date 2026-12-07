using System.Threading.Tasks;

namespace Nodify.StateMachine
{
    using System.Threading;

    public class DebugTransitionDecorator : Transition
    {
        private readonly Transition _transition;
        private readonly CancellationToken _stopToken;

        public DebugTransitionDecorator(Transition transition, CancellationToken stopToken = default) : base(transition.From, transition.To)
        {
            _transition = transition;
            _stopToken = stopToken;
        }

        public override async Task<bool> CanActivate(Blackboard blackboard)
        {
            int? delay = blackboard.GetValue<int>(DebugBlackboardDecorator.TransitionDelayKey);

            if (delay > 0)
            {
                await Task.Delay(delay.Value, _stopToken);
            }

            _stopToken.ThrowIfCancellationRequested();
            return await _transition.CanActivate(blackboard);
        }
    }
}
