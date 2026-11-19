using UnityEngine;

namespace GameFramework.Actors
{
    [CreateAssetMenu(fileName = "DashAbility", menuName = "Abilities/Dash")]
    public class DashAbilitySO : AbilitySO
    {
        [Header("衝刺設定")]
        public float dashForce = 20f;
        
        [Header("動畫設定")]
        public string dashAnimationTrigger = "OnDash";

        private void Reset()
        {
            // Runner 會在 0.3 秒後自動呼叫 EndAbility 幫忙拔掉標籤
            duration = 0.3f; 
            requiredStates = EntityStateFlags.Grounded; 
            blockStates = EntityStateFlags.Dead | EntityStateFlags.Stunned | EntityStateFlags.Rooted;
        }
        
        public override void Activate(AbilityRunner runner)
        {
            var runtime = runner.Core.RuntimeData;

            // 1. 掛上狀態標籤 (無敵與衝刺)
            runtime.AddState(EntityStateFlags.Dashing);
            runtime.AddState(EntityStateFlags.Invincible);

            // 2. 呼叫動畫
            if (runner.Anim != null)
            {
                runner.Anim.SetTrigger(dashAnimationTrigger);
            }

            if (runner.TryGetComponent(out IEntityMotor motor))
            {
                // 1. 取得角色正前方的純淨方向向量
                Vector3 dashDirection = runner.transform.forward; 
                
                // 2. 計算絕對衝刺速度向量
                Vector3 targetVelocity = dashDirection * dashForce;

                // 3. 暴力覆寫速度：一舉抹除任何下墜、後退的慣性，確保 100% 筆直前衝
                motor.OverwriteVelocity(targetVelocity);
            }
        }

        public override void EndAbility(AbilityRunner runner)
        {
            // ★ 時間到，統一在這裡拔除標籤
            runner.Core.RuntimeData.RemoveState(EntityStateFlags.Dashing);
            runner.Core.RuntimeData.RemoveState(EntityStateFlags.Invincible);
        }
    }
}