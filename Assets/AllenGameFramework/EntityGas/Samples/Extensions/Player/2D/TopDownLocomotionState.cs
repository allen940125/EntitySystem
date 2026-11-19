using UnityEngine;

namespace GameFramework.Actors.TopDown2D
{
    public class TopDownLocomotionState : TopDownStateBase
    {
        private bool _wasMoving;

        public TopDownLocomotionState(TopDownStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            _wasMoving = false;

            if (StateMachine.movementData != null)
            {
                Motor.SetMovementProfile(StateMachine.movementData.TopDownProfile);
                StateMachine.AnimController?.CrossFade(StateMachine.movementData.IdleAnim, 0.1f);
            }
        }

        public override void OnExit()
        {
            base.OnExit();
            Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
            Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
        }

        public override void OnLogic()
        {
            base.OnLogic();

            bool isMovingNow = IsTryingToMove && CanMove;

            if (!isMovingNow)
            {
                Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
                Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
            }
            else
            {
                Core.RuntimeData.AddState(EntityStateFlags.Moving);

                if (StateMachine.Input.SprintHeld)
                    Core.RuntimeData.AddState(EntityStateFlags.Sprinting);
                else
                    Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
            }

            // 狀態變化時才切換動畫，避免每幀重置 CrossFade
            if (isMovingNow != _wasMoving && StateMachine.movementData != null)
            {
                _wasMoving = isMovingNow;
                string targetAnim = isMovingNow ? StateMachine.movementData.MoveAnim : StateMachine.movementData.IdleAnim;
                StateMachine.AnimController?.CrossFade(targetAnim, 0.1f);
            }
        }

        public override void PhysicsUpdate()
        {
            // 定身/死亡/暈眩：立刻煞車
            if (!CanMove)
            {
                Motor.StopImmediately();
                return;
            }

            // 衝刺或擊退期間：交出速度控制權給 GAS 技能
            if (Core.RuntimeData.HasAnyState(EntityStateFlags.Dashing | EntityStateFlags.KnockedBack))
            {
                return;
            }

            float baseRpgSpeed = Core.RuntimeData.MoveSpeed.Value;
            float actionMultiplier = Core.RuntimeData.HasAnyState(EntityStateFlags.Sprinting)
                ? StateMachine.movementData.SprintMultiplier
                : 1f;

            float targetSpeed = baseRpgSpeed * actionMultiplier;

            Motor.Move(Context.MoveDirection, targetSpeed, true);
        }
    }
}