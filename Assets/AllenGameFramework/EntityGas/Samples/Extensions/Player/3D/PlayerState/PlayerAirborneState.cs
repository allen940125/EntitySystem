using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerAirborneState : PlayerStateBase
    {
        private bool _hasPlayedAirborneAnim;
        private bool _wasGliding;
        
        public PlayerAirborneState(Action3DStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            Core.RuntimeData.AddState(EntityStateFlags.Airborne);
            _hasPlayedAirborneAnim = false;
            _wasGliding = false;

            // ★ 剛進入空中時，將基礎「空中物理配置」注入給 Motor
            StateMachine.Motor.SetMovementProfile(StateMachine.movementData.AirborneData.MotorProfile);

            bool isJumping = Core.RuntimeData.HasAnyState(EntityStateFlags.Jumping);
            if (isJumping)
            {
                StateMachine.AnimController.CrossFade("Airborne", 0.05f); 
                _hasPlayedAirborneAnim = true;
            }
        }

        public override void OnExit()
        {
            base.OnExit();
            
            Context.LastFallSpeed = StateMachine.Motor.FallVelocityAtLand; 
            
            Core.RuntimeData.RemoveState(EntityStateFlags.Airborne);
            Core.RuntimeData.RemoveState(EntityStateFlags.Gliding);
        }

        public override void OnLogic()
        {
            base.OnLogic();

            bool isGliding = Core.RuntimeData.HasAnyState(EntityStateFlags.Gliding);
            
            if (isGliding != _wasGliding)
            {
                _wasGliding = isGliding;
                StateMachine.AnimController.CrossFade(isGliding ? "Glide" : "Airborne", 0.15f);
                _hasPlayedAirborneAnim = true;
                
                // ==========================================
                // ★ 動態切換 Profile：開始滑翔就換成 GlideProfile，結束就換回 AirborneProfile
                // ==========================================
                var airborneData = StateMachine.movementData.AirborneData;
                StateMachine.Motor.SetMovementProfile(isGliding ? airborneData.GlideData.MotorProfile : airborneData.MotorProfile);
            }

            // 延遲下墜判定
            if (!_hasPlayedAirborneAnim && StateMachine.Motor.CurrentVelocity.y < -3f)
            {
                StateMachine.AnimController.CrossFade("Airborne", 0.2f);
                _hasPlayedAirborneAnim = true;
            }
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            if (!CanMove) 
            {
                StateMachine.Motor.Move(Vector3.zero, 0f, true);
                return;
            }

            bool isGliding = Core.RuntimeData.HasAnyState(EntityStateFlags.Gliding);
            Vector3 moveDir = Context.MoveDirection;
            float currentY = StateMachine.Motor.CurrentVelocity.y;

            var airborneData = StateMachine.movementData.AirborneData;
            
            // ==========================================
            // ★ 結算目標速度：向大腦拿取基礎 RPG 速度
            // （空中通常沒有額外的操作倍率，除非你有設計空中衝刺）
            // ==========================================
            float targetSpeed = Core.RuntimeData.MoveSpeed.Value; 

            if (isGliding)
            {
                var glideData = airborneData.GlideData;
                
                // 傳入結算好的 targetSpeed，Motor 內部會再乘上 GlideProfile 裡的 SpeedMultiplier (通常設定較快)
                StateMachine.Motor.Move(moveDir, targetSpeed, true);

                // 垂直限速處理
                if (currentY < -glideData.GlideFallSpeedLimit)
                {
                    Vector3 vel = StateMachine.Motor.CurrentVelocity;
                    vel.y = -glideData.GlideFallSpeedLimit; // ★ 修補負號 (-)
                    StateMachine.Motor.OverwriteVelocity(vel);
                }
            }
            else
            {
                var fallData = airborneData.FallData;
                
                if (fallData.canMovementInTheAir)
                {
                    // 傳入結算好的 targetSpeed，Motor 內部會再乘上 AirborneProfile 裡的 SpeedMultiplier
                    StateMachine.Motor.Move(moveDir, targetSpeed, true);
                }
                else
                {
                    StateMachine.Motor.Move(Vector3.zero, 0f, true);
                }

                // 垂直限速處理
                if (currentY < 0f && currentY < -fallData.FallSpeedLimit)
                {
                    Vector3 vel = StateMachine.Motor.CurrentVelocity;
                    vel.y = -fallData.FallSpeedLimit; // ★ 修補負號 (-)
                    StateMachine.Motor.OverwriteVelocity(vel);
                }
            }
        }
    }
}