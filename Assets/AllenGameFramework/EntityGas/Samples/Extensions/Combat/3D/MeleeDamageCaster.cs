using UnityEngine;

public class MeleeDamageCaster : DamageCasterBase
{
    [Header("★ 揮砍狀態 (可由 Animator 或狀態機動態控制)")]
    [Tooltip("開啟後，每一幀都會依武器軌跡或當前位置進行傷害判定")]
    [SerializeField] private bool _isCasting = false;

    private Vector3 _lastPosition;
    private readonly RaycastHit[] _castBuffer = new RaycastHit[16];
    private readonly Collider[] _overlapBuffer = new Collider[16];

    private void Start()
    {
        _lastPosition = transform.position;
    }

    public void BeginCast()
    {
        _isCasting = true;
        _lastPosition = transform.position;
        ClearHitMemory();

        if (enableDebug) Debug.Log("<color=magenta>[Melee]</color> 開始揮砍，命中記憶已重置。");
    }

    public void EndCast()
    {
        _isCasting = false;
        if (enableDebug) Debug.Log("<color=magenta>[Melee]</color> 結束揮砍。");
    }

    private void FixedUpdate()
    {
        if (!_isCasting || attackData == null)
        {
            _lastPosition = transform.position;
            return;
        }

        Vector3 currentPos = transform.position;
        Vector3 movementDelta = currentPos - _lastPosition;
        float distance = movementDelta.magnitude;

        CollisionShapeConfig shape = GetEffectiveShape(attackData.damageShape);

        if (distance > 0.001f)
        {
            // 武器有移動：沿軌跡掃描，但碰撞框嚴格對齊武器當下的 transform.rotation
            Vector3 direction = movementDelta / distance;

            int hitCount = ShapeCastUtility.PerformCast(
                _lastPosition,
                direction,
                distance,
                _castBuffer,
                shape,
                attackData.damageLayer,
                enableDebug,
                transform.rotation
            );

            for (int i = 0; i < hitCount; i++)
            {
                if (_castBuffer[i].collider != null)
                {
                    TryApplyDamage(_castBuffer[i].collider);
                }
            }
        }
        else
        {
            // 武器停留原地（例如電鋸或突刺定格）：改用 Overlap 補判定，消除靜止死區
            int hitCount = ShapeOverlapUtility.PerformOverlap(
                currentPos,
                transform.rotation,
                _overlapBuffer,
                shape,
                attackData.damageLayer,
                enableDebug
            );

            for (int i = 0; i < hitCount; i++)
            {
                if (_overlapBuffer[i] != null)
                {
                    TryApplyDamage(_overlapBuffer[i]);
                }
            }
        }

        _lastPosition = currentPos;
    }
}