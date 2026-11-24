using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ProjectileDamageCaster : DamageCasterBase
{
    public enum OrientationMode
    {
        Align3D_Forward, // 3D 空間：Z 軸朝向飛行方向
        Align2D_Up,      // 2D 平面 (XY)：Y 軸朝向飛行方向（-90 度）
        Fixed            // 固定不隨飛行方向旋轉（如水管、方塊）
    }

    [Header("★ 飛行朝向模式")]
    [SerializeField] protected OrientationMode orientationMode = OrientationMode.Align3D_Forward;

    protected ProjectileDataSO _projectileData;
    protected Vector3 _currentDirection;
    protected float _currentSpeed;
    protected Rigidbody _rb;
    protected bool _isInitialized = false;
    protected readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

    public override void Initialize(
        EntityCore caster,
        AttackDataSO overrideData = null,
        float externalMultiplier = 1f,
        bool externalIgnoreInvincibility = false,
        int fallbackDamage = 10)
    {
        base.Initialize(caster, overrideData, externalMultiplier, externalIgnoreInvincibility, fallbackDamage);
        _projectileData = attackData as ProjectileDataSO;

        _rb = GetComponent<Rigidbody>();
        _rb.isKinematic = true;
        _rb.useGravity = false;
        _rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    public virtual void SetTrajectory(Vector3 direction, float speed, bool autoDestroy = true)
    {
        _currentSpeed = speed;

        if (orientationMode == OrientationMode.Align2D_Up)
        {
            direction.z = 0f;
        }

        _currentDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;

        if (autoDestroy && _projectileData != null && _projectileData.lifeTime > 0f)
        {
            Destroy(gameObject, _projectileData.lifeTime);
        }

        UpdateRotation();
        _isInitialized = true;
    }

    protected virtual void FixedUpdate()
    {
        if (!_isInitialized) return;
        MoveAndCollide();
    }

    protected virtual void MoveAndCollide()
    {
        if (_projectileData == null || attackData == null) return;

        float remainingDistance = _currentSpeed * Time.fixedDeltaTime;
        if (remainingDistance <= 0.0001f) return;

        Vector3 currentPos = transform.position;
        Quaternion castRotation = transform.rotation;

        // 1. 牆壁掃描（套用縮放 + 對齊物件當下旋轉）
        CollisionShapeConfig wallShape = GetEffectiveShape(_projectileData.bounceShape);
        int bounceHitCount = ShapeCastUtility.PerformCast(
            currentPos, _currentDirection, remainingDistance,
            _hitBuffer, wallShape, _projectileData.bounceLayer, enableDebug, castRotation);

        float travelDistance = remainingDistance;
        bool hasWallHit = false;
        RaycastHit nearestWallHit = default;

        // 零 GC 尋找最近牆面（修正 NonAlloc 未排序問題）
        for (int i = 0; i < bounceHitCount; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            if (hit.collider == null || hit.distance < 0.0001f) continue;

            if (hit.distance < travelDistance)
            {
                travelDistance = hit.distance;
                nearestWallHit = hit;
                hasWallHit = true;
            }
        }

        // 2. 傷害目標掃描
        CollisionShapeConfig dmgShape = GetEffectiveShape(attackData.damageShape);
        int damageHitCount = ShapeCastUtility.PerformCast(
            currentPos, _currentDirection, remainingDistance,
            _hitBuffer, dmgShape, attackData.damageLayer, enableDebug, castRotation);

        for (int i = 0; i < damageHitCount; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            if (hit.collider == null) continue;

            if (hit.distance <= travelDistance + 0.01f)
            {
                if (enableDebug) Debug.Log($"<color=orange>[Projectile]</color> 命中目標: {hit.collider.name}");
                TryApplyDamage(hit.collider);
            }
        }

        // 3. 位移與撞牆結算
        transform.position = currentPos + _currentDirection * travelDistance;

        if (hasWallHit)
        {
            OnWallHit(nearestWallHit);
        }
    }

    protected virtual void OnWallHit(RaycastHit wallHit)
    {
        if (enableDebug) Debug.Log($"<color=red>[Projectile]</color> 撞到牆面 {wallHit.collider.name}，銷毀。");
        Destroy(gameObject);
    }

    protected virtual void UpdateRotation()
    {
        if (_currentDirection == Vector3.zero) return;

        switch (orientationMode)
        {
            case OrientationMode.Align3D_Forward:
                transform.rotation = Quaternion.LookRotation(_currentDirection);
                break;

            case OrientationMode.Align2D_Up:
                float angle = Mathf.Atan2(_currentDirection.y, _currentDirection.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
                break;

            case OrientationMode.Fixed:
                break;
        }
    }

#if UNITY_EDITOR
    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        if (attackData is ProjectileDataSO projData)
        {
            GetEffectiveShape(projData.bounceShape).DrawGizmo(transform.position, transform.rotation, Color.yellow);
        }
    }
#endif
}