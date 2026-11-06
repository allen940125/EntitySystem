using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerGroundedState : PlayerStateBase
    {
        public PlayerGroundedState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            // ★ 進入地面狀態時，掛上 Grounded 標籤 (讓 JumpAbilitySO 知道現在可以跳了)
            Core.RuntimeData.AddState(EntityStateFlags.Grounded);
        }

        public override void OnExit()
        {
            base.OnExit();
            // ★ 離開地面時拔除標籤
            Core.RuntimeData.RemoveState(EntityStateFlags.Grounded);
            Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
        }

        public override void OnLogic()
        {
            base.OnLogic();

            // 只負責更新移動表現 Tag (給動畫機用)
            bool isTryingToMove = Context.MoveDirection.sqrMagnitude > 0.01f;
            bool canMove = !Core.RuntimeData.HasAnyState(EntityStateFlags.Stunned | EntityStateFlags.Rooted | EntityStateFlags.Dead);

            if (isTryingToMove && canMove)
                Core.RuntimeData.AddState(EntityStateFlags.Moving);
            else
                Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
        }

        public override void PhysicsUpdate()
        {
            if (Core.RuntimeData.HasAnyState(EntityStateFlags.Dashing | EntityStateFlags.KnockedBack)) return;

            Vector3 moveDir = StateMachine.GetCameraRelativeMoveDirection();
            float currentSpeed = Core.RuntimeData.MoveSpeed.Value; // 可能是 5(走路)，也可能被 Ability 改成了 10(衝刺)
    
            var groundData = StateMachine.movementData.GroundedData;

            Motor.Move(
                moveDir, 
                currentSpeed, 
                groundData.Acceleration, 
                groundData.Deceleration, 
                true, 
                1.0f
            );
        }
    }
}