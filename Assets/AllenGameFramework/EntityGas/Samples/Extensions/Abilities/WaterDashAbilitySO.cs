using UnityEngine;

namespace GameFramework.Actors
{
    [CreateAssetMenu(fileName = "WaterDashAbility", menuName = "Abilities/Water Dash")]
    public class WaterDashAbilitySO : AbilitySO
    {
        [Header("水中衝刺設定")]
        public float dashSpeed = 15f; // 名稱改為 Speed 更符合 OverwriteVelocity 的物理意義

        private void Reset()
        {
            duration = 0.3f;
            requiredStates = EntityStateFlags.Swimming; 
            blockStates = EntityStateFlags.Dead | EntityStateFlags.Stunned | EntityStateFlags.Rooted;
        }
        
        public override void Activate(AbilityRunner runner)
        {
            // 給角色加上「衝刺中」的 Tag，狀態機與 Move 邏輯會因此罷工
            runner.Core.RuntimeData.AddState(EntityStateFlags.Dashing);

            if (runner.TryGetComponent(out IEntityMotor motor))
            {
                // 1. 取得角色正前方的純淨方向向量
                Vector3 dashDirection = runner.transform.forward; 
                
                // 2. 計算絕對衝刺速度向量
                Vector3 targetVelocity = dashDirection * dashSpeed;

                // 3. 暴力覆寫速度：一舉抹除任何下墜、後退的慣性，確保 100% 筆直前衝
                motor.OverwriteVelocity(targetVelocity);
            }
        }

        public override void EndAbility(AbilityRunner runner)
        {
            runner.Core.RuntimeData.RemoveState(EntityStateFlags.Dashing);
            
            // 可選：衝刺結束時，若希望角色不會因為慣性繼續高速滑行，可以在此把速度降下來
            // if (runner.TryGetComponent(out IEntityMotor motor))
            // {
            //     Vector3 current = motor.CurrentVelocity;
            //     motor.OverwriteVelocity(current * 0.3f);
            // }
        }
    }
}