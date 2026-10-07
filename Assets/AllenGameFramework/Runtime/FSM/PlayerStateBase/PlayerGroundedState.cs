using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerGroundedState : PlayerStateBase
    {
        public PlayerGroundedState(PlayerStateMachine sm) : base(sm) { }

        public override void OnLogic()
        {
            base.OnLogic();

            // 1. 處理跳躍
            if (Context.WantsToJump && Motor.IsGrounded)
            {
                Vector3 jumpForce = StateMachine.movementData.AirborneData.JumpData.JumpStartForce;
                Motor.Jump(jumpForce);
            }

            // 2. 處理攻擊 (交給技能系統)
            // if (Context.HasAttackBuffer()) Runner.TryCastAbility(StateMachine.attackAbility);

            // 3. 更新 Tag (我正在走路嗎？)
            if (Context.MoveDirection.sqrMagnitude > 0.01f)
                Core.RuntimeData.AddState(EntityStateFlags.Moving);
            else
                Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
        }

        // ★ 直接覆寫
        public override void PhysicsUpdate()
        {
            Vector3 moveDir = StateMachine.GetCameraRelativeMoveDirection();
            // 取得被冰魔法緩速後的真實速度 (可能原本是 5，現在變 2.5)
            float currentBaseSpeed = Core.RuntimeData.MoveSpeed.Value; 

            // 取得企劃設定的走路/奔跑倍率 (從 PlayerSO 來)
            // float stateMultiplier = 1.0f; 
            // if (Context.IsSprinting) stateMultiplier = StateMachine.movementData.GroundedData.RunData.SpeedModifier;

            // 最終速度丟給馬達
            Motor.Move(moveDir, currentBaseSpeed, true);
        }
    }
}