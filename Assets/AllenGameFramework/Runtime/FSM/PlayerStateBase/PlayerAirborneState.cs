using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerAirborneState : PlayerStateBase
    {
        public PlayerAirborneState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            Core.RuntimeData.AddState(EntityStateFlags.Airborne);

            // ★ 1. 進入空中時，強制切換到空中的 Blend Tree
            // (這個 BlendTree 內部應該要吃 EntityAnimationController 傳進去的 VerticalSpeed，自動混合跳起與下墜)
            StateMachine.AnimController.CrossFade("Airborne", 0.15f);
        }

        public override void OnExit()
        {
            base.OnExit();
            
            // ★ 離開空中前，把最後一刻的下墜速度存進大腦 (給 GroundedState 判斷輕中重落地)
            //Context.LastFallSpeed = Motor.CurrentVelocity.y;
            Context.LastFallSpeed = Motor.FallVelocityAtLand;
            
            Debug.Log($"[AirExit] LastFallSpeed={Context.LastFallSpeed:F2} " +
                      $"grounded={Motor.IsGrounded} pos.y={Motor.transform.position.y:F2}");
            
            // 撕下標籤
            Core.RuntimeData.RemoveState(EntityStateFlags.Airborne);
            Core.RuntimeData.RemoveState(EntityStateFlags.Gliding);
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            // ==========================================
            // ★ 2. 泛用防護：如果在半空中被石化 (Stunned) 或死亡，直接沒收空中位移權限！
            // ==========================================
            if (!CanMove) 
            {
                // 保留重力下墜，但水平輸入歸零
                Motor.Move(Vector3.zero, 0f, 0f, 0f, true, 1.0f);
                return;
            }

            bool isGliding = Core.RuntimeData.HasAnyState(EntityStateFlags.Gliding);
            Vector3 moveDir = Context.MoveDirection;
            float currentSpeed = Core.RuntimeData.MoveSpeed.Value;
            float currentY = Motor.CurrentVelocity.y;

            var airborneData = StateMachine.movementData.AirborneData;

            // ==========================================
            // 滑翔模式 (Gliding)
            // ==========================================
            if (isGliding)
            {
                var glideData = airborneData.GlideData;
                
                float glideSpeed = currentSpeed * glideData.SpeedModifier;
                Motor.Move(moveDir, glideSpeed, glideData.Acceleration, glideData.Deceleration, true, 1.0f);

                // 垂直限制：鎖死下落速度 (像薩爾達的滑翔傘)
                if (currentY < -glideData.GlideFallSpeedLimit)
                {
                    Motor.SetVerticalVelocity(-glideData.GlideFallSpeedLimit);
                }
            }
            // ==========================================
            // 正常下落模式 (Normal Fall)
            // ==========================================
            else
            {
                var fallData = airborneData.FallData;
                
                // 是否允許玩家在空中微調方向 (Air Control)
                if (fallData.canMovementInTheAir)
                {
                    float airSpeed = currentSpeed * fallData.SpeedModifier;
                    Motor.Move(moveDir, airSpeed, airborneData.Acceleration, airborneData.Deceleration, true, 1.0f);
                }
                else
                {
                    // 不允許空中控制的話，讓玩家照著起跳的慣性飛
                    Motor.Move(Vector3.zero, 0f, 0f, 0f, true, 1.0f);
                }

                // 終端速度限制 (Terminal Velocity)
                if (currentY < 0f && currentY < -fallData.FallSpeedLimit)
                {
                    Motor.SetVerticalVelocity(-fallData.FallSpeedLimit);
                }
            }
            
            Debug.Log($"[Air] t={Time.time:F2} y={Motor.CurrentVelocity.y:F2} " +
                      $"pos.y={Motor.transform.position.y:F2} grounded={Motor.IsGrounded}");
        }
    }
}