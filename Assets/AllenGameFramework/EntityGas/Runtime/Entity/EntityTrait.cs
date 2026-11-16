using System;
using UnityEngine;

// ==========================================
// 1. 基底特徵抽象類別 (所有 Gameplay Trait 的共同父類)
// ==========================================
[Serializable]
public abstract class EntityTrait
{
    // 基底預設提供淺拷貝能力
    public virtual EntityTrait Clone()
    {
        return (EntityTrait)this.MemberwiseClone();
    }

    // 讓子類別決定要不要覆寫初始化邏輯
    public virtual void Initialize(EntityRuntime owner) { }
}

// ==========================================
// 2. 生命週期驅動介面
// 實作此介面的 Trait 會在 EntityCore.Update 時被每幀自動調用 Tick
// ==========================================
public interface ITickableTrait
{
    void Tick(float deltaTime);
}

// ==========================================
// 3. 通用實體錨點 (核心架構骨架)
// 負責將純資料導向的大腦與 GameObject 上的 IDamageable / IHealable 串接
// ==========================================
[Serializable]
public class RuntimeAnchorTrait : EntityTrait
{
    [NonSerialized] private IHealable activeHealable;
    [NonSerialized] private IDamageable activeDamageable;

    // 快取掛載該實體的 GameObject，供外部系統(如動作行為)讀取座標或 Transform
    [NonSerialized] private GameObject _entityGameObject;
    public GameObject EntityGameObject => _entityGameObject;

    public override EntityTrait Clone()
    {
        return new RuntimeAnchorTrait();
    }

    public override void Initialize(EntityRuntime owner)
    {
        activeHealable = null;
        activeDamageable = null;
        _entityGameObject = null;
    }

    public void RegisterEntity(GameObject entityObj)
    {
        _entityGameObject = entityObj;
        activeHealable = entityObj.GetComponent<IHealable>();
        activeDamageable = entityObj.GetComponent<IDamageable>();
    }

    public void TryHeal(HealPayload payload)
    {
        if (activeHealable != null) activeHealable.ReceiveHeal(payload);
        else Debug.LogWarning("[RuntimeAnchor] 嘗試治療，但實體錨點為空或目標未實作 IHealable！");
    }

    public void TryDamage(DamagePayload payload)
    {
        if (activeDamageable != null) activeDamageable.TakeDamage(payload);
        else Debug.LogWarning("[RuntimeAnchor] 嘗試傷害，但實體錨點為空或目標未實作 IDamageable！");
    }
}