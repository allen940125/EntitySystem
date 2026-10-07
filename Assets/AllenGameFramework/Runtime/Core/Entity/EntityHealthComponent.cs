using System;
using UnityEngine;
using UnityEngine.Events;

public class EntityHealthComponent : MonoBehaviour, IEntityRuntimeDependent, IDamageable, IHealable
{
    private EntityRuntime _entityData;
    
    [Header("受擊設定")]
    [Tooltip("受到非穿透傷害後，給予自身的無敵時間(秒)")]
    [SerializeField] private float invincibilityDuration = 0.5f;

    [Header("視覺廣播")]
    public UnityEvent onTakeDamageVisuals;
    
    public event Action OnDeath;
    public event Action<float> OnDamageTaken;

    // ★ 全局受擊廣播：給 Buff、天賦、動畫狀態機 (Motion) 監聽用
    public event Action<DamagePayload> OnTakeDamagePayload;
    
    public void OnRuntimeDataChanged(EntityRuntime newData)
    {
        _entityData = newData;
        if (_entityData != null && _entityData.TryGetTrait(out RuntimeAnchorTrait anchor))
        {
            anchor.RegisterEntity(this.gameObject);
        }
    }

    public void TakeDamage(DamagePayload payload)
    {
        if (_entityData == null || _entityData.CurrentHealth <= 0) return;
        
        // 1. Tag 攔截層 (無敵判定)
        if (!payload.IgnoreInvincibility && _entityData.HasState(EntityStateFlags.Invincible))
        {
            // 可以在此處呼叫彈刀音效的 Event
            return; 
        }

        // 2. 數值結算層 (動態讀取 TotalDefense)
        float finalDamage = Mathf.Max(1, payload.Damage - _entityData.Defense.Value);
        
        // 3. 執行扣血
        _entityData.ModifyHealth(-finalDamage);
        
        // 4. 廣播表現層 (粒子特效、UI 扣血條)
        onTakeDamageVisuals?.Invoke();
        OnDamageTaken?.Invoke(finalDamage);

        if (_entityData.CurrentHealth <= 0)
        {
            OnDeath?.Invoke();
        }
        else
        {
            // ★ 5. 掛載無敵幀 Tag (呼叫我們寫在 EntityRuntime 的系統)
            // 只有在非無視無敵的攻擊，且時間大於 0 時才給予無敵
            if (!payload.IgnoreInvincibility && invincibilityDuration > 0f)
            {
                _entityData.AddTemporaryState(EntityStateFlags.Invincible, invincibilityDuration);
            }

            // ★ 6. 廣播受擊封包，讓外部系統 (Motion, Buff) 作出反應
            OnTakeDamagePayload?.Invoke(payload);
        }
    }

    public void ReceiveHeal(HealPayload payload)
    {
        if (_entityData == null || _entityData.CurrentHealth <= 0) return;
        _entityData.ModifyHealth(payload.HealAmount);
    }
}