using UnityEngine;

public class ShapeCastHitbox : DamageCasterBase
{
    private readonly RaycastHit[] _hitResults = new RaycastHit[16];

    /// <summary>
    /// 執行單次指定方向與距離的掃描判定
    /// </summary>
    /// <param name="direction">掃描推進方向</param>
    /// <param name="distance">掃描距離</param>
    /// <param name="clearMemoryBeforeCast">是否清空上次命中記憶（常駐型 Hitbox 預設為 true，避免第二次攻擊打不到同目標）</param>
    /// <param name="useTransformRotation">true：碰撞框對齊物件自身旋轉（與 Gizmo 一致）；false：依 direction 自動旋轉</param>
    public void PerformCast(
        Vector3 direction,
        float distance,
        bool clearMemoryBeforeCast = true,
        bool useTransformRotation = true)
    {
        if (attackData == null)
        {
            Debug.LogError($"[{name}] ShapeCastHitbox 尚未初始化 AttackDataSO！");
            return;
        }

        if (clearMemoryBeforeCast)
        {
            ClearHitMemory();
        }

        CollisionShapeConfig shape = GetEffectiveShape(attackData.damageShape);
        Quaternion? overrideRot = useTransformRotation ? transform.rotation : (Quaternion?)null;

        int hitCount = ShapeCastUtility.PerformCast(
            transform.position,
            direction,
            distance,
            _hitResults,
            shape,
            attackData.damageLayer,
            enableDebug,
            overrideRot
        );

        for (int i = 0; i < hitCount; i++)
        {
            if (_hitResults[i].collider != null)
            {
                TryApplyDamage(_hitResults[i].collider);
            }
        }
    }
}