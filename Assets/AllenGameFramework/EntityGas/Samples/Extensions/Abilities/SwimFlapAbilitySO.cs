using UnityEngine;

namespace GameFramework.Actors
{
    [CreateAssetMenu(fileName = "SwimFlapAbility", menuName = "Abilities/Swim Flap")]
    public class SwimFlapAbilitySO : AbilitySO
    {
        [Header("踩水設定")]
        public float flapVelocity = 4f;
        
        private void Reset()
        {
            // 瞬發技能，不需要 duration
            duration = 0f;
            requiredStates = EntityStateFlags.Swimming; // 必須在水裡
            blockStates = EntityStateFlags.Dead | EntityStateFlags.Stunned | EntityStateFlags.Rooted;
        }

        public override void Activate(AbilityRunner runner)
        {
            // ★ 安全地獲取介面
            if (runner.TryGetComponent(out IEntityMotor motor))
            {
                // ★ 完美取代原本的 SetVerticalVelocity
                // 1. 讀取當前速度 (保留水平游動的慣性)
                Vector3 currentVel = motor.CurrentVelocity;
                
                // 2. 覆寫 Y 軸速度為踩水向上的力道
                currentVel.y = flapVelocity;
                
                // 3. 將組裝好的向量覆寫回馬達
                motor.OverwriteVelocity(currentVel);
                
                // (可選) 呼叫動畫控制器播放踩水動畫
                // if (runner.TryGetComponent(out EntityAnimationController anim))
                // {
                //     anim.CrossFade("SwimFlap", 0.1f);
                // }
            }
        }
    }
}