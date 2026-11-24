using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class DamageCasterBase : MonoBehaviour
{
    [Header("★ 攻擊資料與縮放設定")]
    [SerializeField] protected AttackDataSO attackData;
    [Tooltip("勾選後，碰撞框會乘上 Transform.lossyScale")]
    [SerializeField] protected bool useTransformScale = false;
    [SerializeField] protected bool enableDebug = false;

    // ★ 解耦關鍵：外部追蹤者（如 BossStateMachine）自行訂閱銷毀事件，父類不依賴 Boss
    public event Action<GameObject> OnDespawn;

    protected EntityCore _casterCore;
    protected readonly Dictionary<Collider, float> _hitMemory = new Dictionary<Collider, float>();

    // 快照數值
    private float _snapshotAttackPower;
    private float _snapshotCritRate;
    private float _snapshotCritMultiplier;
    private bool _finalIgnoreInvincibility;

    public virtual void Initialize(
        EntityCore caster,
        AttackDataSO overrideData = null,
        float externalMultiplier = 1f,
        bool externalIgnoreInvincibility = false,
        int fallbackDamage = 10)
    {
        _casterCore = caster;
        if (overrideData != null) attackData = overrideData;
        _hitMemory.Clear();

        float dataMult = attackData != null ? attackData.damageMultiplier : 1f;
        float totalMult = dataMult * externalMultiplier;
        _finalIgnoreInvincibility = (attackData != null && attackData.ignoreInvincibility) || externalIgnoreInvincibility;

        if (_casterCore != null && _casterCore.RuntimeData != null)
        {
            _snapshotAttackPower = _casterCore.RuntimeData.AttackPower.Value * totalMult;
            _snapshotCritRate = _casterCore.RuntimeData.CritRate.Value;
            _snapshotCritMultiplier = _casterCore.RuntimeData.CritMultiplier.Value;
        }
        else
        {
            _snapshotAttackPower = fallbackDamage * totalMult;
            _snapshotCritRate = 0f;
            _snapshotCritMultiplier = 1.5f;
        }
    }

    protected virtual void OnDestroy()
    {
        OnDespawn?.Invoke(this.gameObject);
    }

    public virtual void ClearHitMemory() => _hitMemory.Clear();

    protected CollisionShapeConfig GetEffectiveShape(CollisionShapeConfig rawShape)
    {
        return useTransformScale ? rawShape.GetScaled(transform.lossyScale) : rawShape;
    }

    public virtual bool TryGetDamageShape(out CollisionShapeConfig shape)
    {
        if (attackData == null) { shape = default; return false; }
        shape = GetEffectiveShape(attackData.damageShape);
        return true;
    }

    protected void TryApplyDamage(Collider targetCollider)
    {
        if (attackData == null || targetCollider == null) return;

        // 1. 單次命中 / Tick 冷卻過濾
        if (_hitMemory.TryGetValue(targetCollider, out float lastHitTime))
        {
            if (!attackData.useDamageTick || Time.time < lastHitTime + attackData.damageTickInterval)
                return;
        }

        // 2. 排除施法者自己與無效目標
        if (_casterCore != null && targetCollider.transform.IsChildOf(_casterCore.transform)) return;
        var damageable = targetCollider.GetComponentInParent<IDamageable>();
        if (damageable == null) return;

        // 3. 爆擊與傷害結算
        bool isCrit = UnityEngine.Random.value < _snapshotCritRate;
        int finalDamage = Mathf.RoundToInt(_snapshotAttackPower * (isCrit ? _snapshotCritMultiplier : 1f));

        damageable.TakeDamage(new DamagePayload
        {
            Damage = finalDamage,
            IsCrit = isCrit,
            Source = _casterCore != null ? _casterCore.gameObject : this.gameObject,
            CasterCore = _casterCore,
            IgnoreInvincibility = _finalIgnoreInvincibility
        });

        _hitMemory[targetCollider] = Time.time;
    }

#if UNITY_EDITOR
    protected virtual void OnDrawGizmos()
    {
        if (attackData != null)
        {
            GetEffectiveShape(attackData.damageShape).DrawGizmo(transform.position, transform.rotation, Color.red);
        }
    }
#endif
}