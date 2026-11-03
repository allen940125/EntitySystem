using UnityEngine;

public abstract class AbilitySO : ScriptableObject
{
    [Header("技能基本設定")]
    public string abilityName = "New Ability";
    public float cooldownTime = 1.0f;
    public float staminaCost = 0f;

    [Header("標籤條件設定 (GAS 核心)")]
    [Tooltip("必須同時擁有這些標籤才能施放 (例如：跳躍需要 Grounded)")]
    public EntityStateFlags requiredStates = EntityStateFlags.Normal;

    [Tooltip("只要擁有其中任一標籤就禁止施放 (例如：Dead, Stunned)")]
    public EntityStateFlags blockStates = EntityStateFlags.Dead | EntityStateFlags.Stunned;

    public virtual bool CanActivate(AbilityRunner runner)
    {
        var runtime = runner.Core.RuntimeData;

        // 1. 檢查阻擋標籤 (用 HasAnyState!)
        if (runtime.HasAnyState(blockStates)) return false;

        // 2. 檢查必要標籤 (用 HasAllStates!)
        if (requiredStates != EntityStateFlags.Normal && !runtime.HasAllStates(requiredStates)) 
            return false;

        // 3. 檢查體力
        if (staminaCost > 0f && runtime.TryGetTrait(out StaminaTrait stamina))
        {
            if (stamina.currentStamina < staminaCost) return false;
        }

        return true;
    }

    public abstract void Activate(AbilityRunner runner);
}