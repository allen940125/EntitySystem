using UnityHFSM;

namespace GameFramework.Actors.TopDown2D
{
    public abstract class TopDownStateBase : StateBase
    {
        protected TopDownStateMachine StateMachine { get; }
        protected EntityCore Core => StateMachine.Core;
        protected IEntityMotor Motor => StateMachine.Motor;
        protected PlayerContext Context => StateMachine.Context;

        protected bool CanMove => !Core.RuntimeData.HasAnyState(
            EntityStateFlags.Stunned | EntityStateFlags.Rooted | EntityStateFlags.Dead);

        protected bool IsTryingToMove => Context.MoveDirection.sqrMagnitude > 0.01f;

        protected TopDownStateBase(TopDownStateMachine sm, bool needsExitTime = false) : base(needsExitTime)
        {
            StateMachine = sm;
        }

        public virtual void PhysicsUpdate() { }
    }
}