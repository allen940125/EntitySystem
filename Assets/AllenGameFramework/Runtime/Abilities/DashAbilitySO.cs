using UnityEngine;

[CreateAssetMenu(fileName = "DashAbility", menuName = "Abilities/Dash")]
public class DashAbilitySO : AbilitySO
{
    public float dashForce = 20f;
    public float dashDuration = 0.2f;
    public float invincibleDuration = 0.3f;
    
    [Header("動畫設定")]
    public string dashAnimationTrigger = "OnDash";

    public override void Activate(AbilityRunner runner)
    {
        var runtime = runner.Core.RuntimeData;

        // 1. 扣資源
        if (staminaCost > 0f && runtime.TryGetTrait(out StaminaTrait stamina))
        {
            stamina.ConsumeStamina(staminaCost);
        }

        // 2. 掛狀態
        runtime.AddTemporaryState(EntityStateFlags.Dashing, dashDuration);
        if (invincibleDuration > 0f)
        {
            runtime.AddTemporaryState(EntityStateFlags.Invincible, invincibleDuration);
        }

        // 3. 呼叫動畫 (防呆：確保 Runner 有綁定 Animator)
        if (runner.Anim != null)
        {
            runner.Anim.SetTrigger(dashAnimationTrigger);
        }

        // 4. 物理推動 (防呆：確保 Runner 有綁定 Rigidbody)
        if (runner.RB != null)
        {
            runner.RB.linearVelocity = Vector3.zero; 
            runner.RB.AddForce(runner.transform.forward * dashForce, ForceMode.VelocityChange);
        }
    }
}