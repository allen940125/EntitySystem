using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerSwimmingState : PlayerStateBase
    {
        private bool _wasUnderwaterLastFrame; 

        public PlayerSwimmingState(Action3DStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            Core.RuntimeData.AddState(EntityStateFlags.Swimming);
            
            var swimData = StateMachine.movementData.SwimmingData;
            
            StateMachine.Motor.SetMovementProfile(swimData.MotorProfile);
            
            if (StateMachine.Motor is EntityMotor3D motor3D)
            {
                motor3D.ColliderUtility.Resize(1f, false);
            }
            
            Vector3 entryVel = StateMachine.Motor.CurrentVelocity;
            entryVel.y = 0f;
            StateMachine.Motor.OverwriteVelocity(entryVel); 

            _wasUnderwaterLastFrame = StateMachine.Motor.IsUnderwater; 
            
            if (_wasUnderwaterLastFrame)
                StateMachine.AnimController.CrossFade(swimData.UnderwaterSwimAnim, 0.2f);
            else
                StateMachine.AnimController.CrossFade(swimData.SurfaceSwimAnim, 0.2f);
        }

        public override void OnExit()
        {
            base.OnExit();
            Core.RuntimeData.RemoveState(EntityStateFlags.Swimming);
            Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
            Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
            
            StateMachine.Input.ResetCrouchToggle();
            
            // ★ 刪除原本呼叫 Core.RuntimeData.SetActionSpeedMultiplier(1f) 的冗餘代碼
            
            if (StateMachine.Motor is EntityMotor3D motor3D)
            {
                motor3D.ColliderUtility.Resize(1f, true);
            }
        }

        public override void OnLogic()
        {
            base.OnLogic();

            var swimData = StateMachine.movementData.SwimmingData;
            bool isUnderwaterNow = StateMachine.Motor.IsUnderwater;

            if (isUnderwaterNow != _wasUnderwaterLastFrame)
            {
                if (isUnderwaterNow)
                    StateMachine.AnimController.CrossFade(swimData.UnderwaterSwimAnim, 0.2f);
                else
                    StateMachine.AnimController.CrossFade(swimData.SurfaceSwimAnim, 0.2f);
                
                _wasUnderwaterLastFrame = isUnderwaterNow;
            }

            if (!IsTryingToMove || !CanMove)
            {
                Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
                Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
                // ★ 刪除倍率歸零代碼
                return;
            }

            Core.RuntimeData.AddState(EntityStateFlags.Moving);

            if (StateMachine.Input.SprintHeld)
            {
                Core.RuntimeData.AddState(EntityStateFlags.Sprinting);
                // ★ 刪除倍率寫入代碼
            }
            else
            {
                Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
                // ★ 刪除倍率寫入代碼
            }
        }

        public override void PhysicsUpdate()
        {
            if (Core.RuntimeData.HasAnyState(EntityStateFlags.Dashing | EntityStateFlags.KnockedBack)) return;

            var swimData = StateMachine.movementData.SwimmingData;

            // ==========================================
            // ★ 核心結算：在狀態機內部算出當前的操作目標速度
            // ==========================================
            float baseRpgSpeed = Core.RuntimeData.MoveSpeed.Value;
            
            // 決定操作倍率：有衝刺就用衝刺倍率，沒有就是標準的 1.0f
            float actionMultiplier = Core.RuntimeData.HasAnyState(EntityStateFlags.Sprinting) ? swimData.SprintSpeedModifier : 1f;
            
            // 算出給馬達的目標速度
            float targetSpeed = baseRpgSpeed * actionMultiplier;

            // 1. 水平移動處理 (傳入目標速度)
            StateMachine.Motor.Move(Context.MoveDirection, targetSpeed, true);

            // ==========================================
            // 2. 垂直移動處理 (Space上浮, Ctrl下潛, 懸停)
            // ==========================================
            bool isTryingToAscend = CanMove && StateMachine.Input.JumpHeld;
            bool isTryingToSink = CanMove && StateMachine.Input.CrouchHeld; 

            float currentY = StateMachine.Motor.CurrentVelocity.y;
            float targetVerticalSpeed = 0f;
            
            // 垂直移動由狀態機手動推算，所以必須在這裡把 Profile 裡的水阻力(SpeedMultiplier)乘上去，模擬出最終極速
            float currentMaxSpeed = targetSpeed * swimData.MotorProfile.SpeedMultiplier;

            if (isTryingToAscend)
            {
                // ★ 修補遺失的乘號 (*)：上浮給予一點速度折減手感比較好
                targetVerticalSpeed = currentMaxSpeed * 0.8f; 
                
                if (!StateMachine.Motor.IsUnderwater) targetVerticalSpeed = 0f;
            }
            else if (isTryingToSink)
            {
                // ★ 修補遺失的乘號 (*) 與負號 (-)
                targetVerticalSpeed = -currentMaxSpeed * 0.8f; 
            }
            else
            {
                if (StateMachine.Motor.IsUnderwater)
                    targetVerticalSpeed = swimData.BuoyancyForce; 
                else
                {
                    targetVerticalSpeed = 0f; 
                    if (!StateMachine.Motor.IsInWater) targetVerticalSpeed = -1f; 
                }
            }

            float newY = Mathf.Lerp(currentY, targetVerticalSpeed, Time.fixedDeltaTime * swimData.MotorProfile.Acceleration);
            if (newY < -swimData.MaxSinkSpeed) newY = -swimData.MaxSinkSpeed;

            Vector3 finalVel = StateMachine.Motor.CurrentVelocity;
            finalVel.y = newY;
            StateMachine.Motor.OverwriteVelocity(finalVel);
        }
    }
}