using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerSwimmingState : PlayerStateBase
    {
        public PlayerSwimmingState(PlayerStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            Core.RuntimeData.AddState(EntityStateFlags.Swimming);
            
            // 1. 關閉懸浮吸附 (不被水底地板吸住)
            Motor.EnableHover = false; 
            
            // 2. ★ 讓膠囊長出雙腿 (高度倍率 1.0f，不削掉小腿 false)
            Motor.ColliderUtility.Resize(1f, false);
            
            Motor.SetVerticalVelocity(Motor.CurrentVelocity.y * 0.2f);
        }

        public override void OnExit()
        {
            base.OnExit();
            Core.RuntimeData.RemoveState(EntityStateFlags.Swimming);
            
            // 1. 打開懸浮吸附
            Motor.EnableHover = true;
            
            // 2. ★ 恢復削掉小腿的懸浮膠囊 (高度倍率 1.0f，削掉小腿 true)
            Motor.ColliderUtility.Resize(1f, true);
        }

        public override void PhysicsUpdate()
        {
            // 如果正在水中衝刺，交給 Ability 控制，狀態機不要插手干預速度
            if (Core.RuntimeData.HasAnyState(EntityStateFlags.Dashing | EntityStateFlags.KnockedBack)) return;

            // 1. 處理水平移動 (XZ 軸共用 Motor.Move)
            Vector3 moveDir = StateMachine.GetCameraRelativeMoveDirection();
            var swimData = StateMachine.movementData.SwimmingData;

            float currentSpeed = Core.RuntimeData.MoveSpeed.Value;
            float waterSpeed = currentSpeed * swimData.SpeedModifier;
                
            Motor.Move(
                moveDir, 
                waterSpeed, 
                swimData.Acceleration, 
                swimData.Deceleration, 
                true, 
                1.0f // 可以調低這個值讓水中轉向變遲鈍
            );
            
            // 2. 處理垂直浮降 (對抗重力)
            float currentY = Motor.CurrentVelocity.y;
            
            // 持續給予浮力
            Motor.AddVerticalForce(swimData.BuoyancyForce, ForceMode.Acceleration);

            // 限制最大下沉速度 (避免無底洞深淵掉落過快)
            if (currentY < 0f && currentY < -swimData.MaxSinkSpeed)
            {
                Motor.SetVerticalVelocity(-swimData.MaxSinkSpeed);
            }
            
            // 限制最大上浮速度 (避免浮力太大像火箭衝出水面)
            if (currentY > 0f && currentY > swimData.MaxSinkSpeed * 1.5f)
            {
                Motor.SetVerticalVelocity(swimData.MaxSinkSpeed * 1.5f);
            }
        }
    }
}