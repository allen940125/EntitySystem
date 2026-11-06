using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerAirborneState : PlayerStateBase
    {
        public PlayerAirborneState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            // ★ 進入空中狀態時，貼上空中標籤
            Core.RuntimeData.AddState(EntityStateFlags.Airborne);
        }

        public override void OnExit()
        {
            base.OnExit();
            // ★ 離開空中狀態時，撕下空中標籤與滑翔標籤
            Core.RuntimeData.RemoveState(EntityStateFlags.Airborne);
            Core.RuntimeData.RemoveState(EntityStateFlags.Gliding);
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            bool isGliding = Core.RuntimeData.HasAnyState(EntityStateFlags.Gliding);
            Vector3 moveDir = StateMachine.GetCameraRelativeMoveDirection();
            float currentSpeed = Core.RuntimeData.MoveSpeed.Value;
            float currentY = Motor.CurrentVelocity.y;

            var airborneData = StateMachine.movementData.AirborneData;

            // ==========================================
            // 1. 滑翔模式 (Gliding)
            // ==========================================
            if (isGliding)
            {
                var glideData = airborneData.GlideData;
                
                // 水平移動
                float glideSpeed = currentSpeed * glideData.SpeedModifier;
                Motor.Move(moveDir, glideSpeed, glideData.Acceleration, glideData.Deceleration, true, 1.0f);

                // 垂直限制：鎖死下落速度
                if (currentY < -glideData.GlideFallSpeedLimit)
                {
                    Motor.SetVerticalVelocity(-glideData.GlideFallSpeedLimit);
                }
            }
            // ==========================================
            // 2. 正常下落模式 (Normal Fall)
            // ==========================================
            else
            {
                var fallData = airborneData.FallData;
                
                if (fallData.canMovementInTheAir)
                {
                    float airSpeed = currentSpeed * fallData.SpeedModifier;
                    Motor.Move(moveDir, airSpeed, airborneData.Acceleration, airborneData.Deceleration, true, 1.0f);
                }

                if (currentY < 0f && currentY < -fallData.FallSpeedLimit)
                {
                    Motor.SetVerticalVelocity(-fallData.FallSpeedLimit);
                }
            }
        }
    }
}