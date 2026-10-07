using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ProjectileDamageCaster : DamageCasterBase
{
    private ProjectileDataSO _projectileData;
    private Vector3 _currentDirection;
    private float _currentSpeed;
    private Rigidbody _rb;
    private bool _isInitialized = false;
    private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

    public override void Initialize(EntityCore caster, AttackDataSO attackData, int fallbackDamage = 10)
    {
        base.Initialize(caster, attackData, fallbackDamage);
        _projectileData = attackData as ProjectileDataSO;

        _rb = GetComponent<Rigidbody>();
        _rb.isKinematic = true;
        _rb.useGravity = false;
        
        // ★ 修正：解除 Z 軸鎖定，讓子彈可以在真正的 3D 空間飛行
        _rb.constraints = RigidbodyConstraints.FreezeRotation; 
    }

    public void SetTrajectory(Vector3 direction, float speed)
    {
        _currentSpeed = speed;
        // ★ 修正：完全保留 3D 方向
        _currentDirection = direction.normalized;
        
        Destroy(gameObject, _projectileData.lifeTime);
        UpdateRotation();
        _isInitialized = true; 
    }

    private void FixedUpdate()
    {
        if (!_isInitialized) return;
        MoveAndCollide();
    }

    private void MoveAndCollide()
    {
        if (_projectileData == null) return;

        float remainingDistance = _currentSpeed * Time.fixedDeltaTime;
        Vector3 currentPos = transform.position;

        // 1. 找物理牆面
        int bounceHitCount = ShapeCastUtility.PerformCast(
            currentPos, _currentDirection, remainingDistance,
            _hitBuffer, _projectileData.bounceShape, _projectileData.bounceLayer, true); // 開啟 debug 射線
            
        float travelDistance = remainingDistance;
        bool hasWallHit = false;

        if (bounceHitCount > 0)
        {
            hasWallHit = true;
            travelDistance = _hitBuffer[0].distance;
            Debug.Log($"<color=yellow>[Projectile]</color> 撞到牆面: {_hitBuffer[0].collider.name}");
        }

        // 2. 找傷害目標
        int damageHitCount = ShapeCastUtility.PerformCast(
            currentPos, _currentDirection, remainingDistance,
            _hitBuffer, _attackData.damageShape, _attackData.damageLayer, true); // 開啟 debug 射線

        for (int i = 0; i < damageHitCount; i++)
        {
            if (_hitBuffer[i].collider == null) continue;

            if (_hitBuffer[i].distance <= travelDistance + 0.01f)
            {
                Debug.Log($"<color=orange>[Projectile]</color> 命中目標: {_hitBuffer[i].collider.name}，準備結算傷害！");
                TryApplyDamage(_hitBuffer[i].collider);
            }
        }

        // 3. 移動結算 (允許 Z 軸位移)
        transform.position = currentPos + _currentDirection * travelDistance;
        
        if (hasWallHit)
        {
            Debug.Log("<color=red>[Projectile]</color> 撞牆銷毀。");
            Destroy(gameObject);
        }
    }

    private void UpdateRotation()
    {
        // ★ 修正：讓子彈的模型朝向正確的 3D 飛行方向
        if (_currentDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(_currentDirection);
        }
    }
}