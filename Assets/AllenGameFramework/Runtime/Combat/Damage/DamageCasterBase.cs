using UnityEngine;

public abstract class DamageCasterBase : MonoBehaviour
{
    protected EntityCore _casterCore;
    
    // ★ 如果你是從 Inspector 拖曳 SO 進去預覽，需要把 _attackData 改為可見，或用 SerializeField
    [SerializeField] protected AttackDataSO _attackData; 

#if UNITY_EDITOR
    // ★ 只要這顆物件在場景裡，它就會負責幫 SO 畫出形狀
    protected virtual void OnDrawGizmos()
    {
        if (_attackData == null) return;

        // 使用載體的 Transform (位置與旋轉) 作為基準，畫出 SO 裡設定的形狀
        _attackData.damageShape.DrawGizmo(transform.position, transform.rotation, Color.red);
        
        // 如果是子彈，順便把反彈判定也畫出來 (轉型檢查)
        if (_attackData is ProjectileDataSO projData)
        {
            projData.bounceShape.DrawGizmo(transform.position, transform.rotation, Color.yellow);
        }
    }
#endif
    
    protected int _fallbackBaseDamage = 10; 
    
    
    // ★ 初始化時直接把 SO 塞進來
    public virtual void Initialize(EntityCore caster, AttackDataSO attackData, int fallbackDamage = 10)
    {
        _casterCore = caster;
        _attackData = attackData;
        _fallbackBaseDamage = fallbackDamage;
    }

    protected void TryApplyDamage(Collider targetCollider)
    {
        if (_attackData == null) return; 

        var damageable = targetCollider.GetComponentInParent<IDamageable>();
        if (damageable == null)
        {
            // ★ Debug：打到了物體，但對方沒有 IDamageable
            Debug.LogWarning($"<color=grey>[DamageCaster]</color> 目標 {targetCollider.name} 沒有實作 IDamageable，無法造成傷害！");
            return;
        }

        if (_casterCore != null && targetCollider.gameObject == _casterCore.gameObject)
        {
            // ★ Debug：打到自己了
            Debug.LogWarning($"<color=grey>[DamageCaster]</color> 打中施法者自己 ({targetCollider.name})，取消傷害。");
            return;
        }

        int finalDamage = (_casterCore != null && _casterCore.RuntimeData != null) 
            ? Mathf.RoundToInt(_casterCore.RuntimeData.AttackPower.Value * _attackData.damageMultiplier) 
            : Mathf.RoundToInt(_fallbackBaseDamage * _attackData.damageMultiplier);

        DamagePayload payload = new DamagePayload
        {
            Damage = finalDamage,
            IsCrit = false,
            Source = _casterCore != null ? _casterCore.gameObject : this.gameObject,
            CasterCore = _casterCore,
            IgnoreInvincibility = _attackData.ignoreInvincibility
        };

        Debug.Log($"<color=green>[DamageCaster]</color> 成功將 {finalDamage} 點傷害發送給 {targetCollider.name}！");
        damageable.TakeDamage(payload);
    }
}