using UnityEngine;

public abstract class AbilitySO : ScriptableObject
{
    [Header("技能基本設定")]
    public string abilityName = "New Ability";
    public float cooldownTime = 1.0f;
    
    [Header("消耗設定 (可選)")]
    public float staminaCost = 0f;

    [Header("狀態攔截 (擁有這些 Tag 就不准放招)")]
    public EntityStateFlags blockStates = EntityStateFlags.Dead | EntityStateFlags.Stunned;

    // ★ 核心方法：檢查是否滿足施放條件 (讓 Runner 呼叫)
    public virtual bool CanActivate(AbilityRunner runner)
    {
        var runtime = runner.Core.RuntimeData; // 透過 runner 拿回大腦

        if (runtime.HasState(blockStates)) return false;

        if (staminaCost > 0f && runtime.TryGetTrait(out StaminaTrait stamina))
        {
            if (stamina.currentStamina < staminaCost) return false;
        }

        return true;
    }

    // ★ 核心方法：真正執行技能邏輯 (子類別必須實作)
    public abstract void Activate(AbilityRunner runner);
}