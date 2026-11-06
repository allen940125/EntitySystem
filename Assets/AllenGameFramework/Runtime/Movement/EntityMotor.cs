using UnityEngine;

namespace GameFramework.Actors
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(EntityCore))]
    [RequireComponent(typeof(ResizableCapsuleCollider))]
    public class EntityMotor : MonoBehaviour
    {
        private Rigidbody _rb;
        private EntityCore _core;
        public ResizableCapsuleCollider ColliderUtility { get; private set; }

        [Header("環境圖層 (★請務必勾選地板 Layer，且不要包含角色自身 Layer)")]
        public LayerMask groundMask;

        [Header("水體偵測 (Water Check)")]
        public Transform waterCheckPoint;
        public float waterDistance = 0.3f;
        public LayerMask waterMask;

        [Header("旋轉設定 (Rotation)")]
        public float defaultTurnSmoothTime = 0.1f;
        private float _turnSmoothVelocity;
        
        [Header("狀態開關")]
        public bool EnableHover = true; // ★ 新增：允許大腦控制是否開啟懸浮吸附

        [Header("除錯顯示 (Debug Gizmos)")]
        public bool showDebugRay = true;

        // 對外公開的物理真理
        public bool IsGrounded { get; private set; }
        public bool IsInWater { get; private set; }
        public Vector3 CurrentVelocity => _rb.linearVelocity;

        private float _jumpCooldown;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _core = GetComponent<EntityCore>();
            ColliderUtility = GetComponent<ResizableCapsuleCollider>();
            ColliderUtility.Initialize();
        }

        private void FixedUpdate()
        {
            IsGrounded = false;
            
            // ★ 修改：只有在開啟懸浮時，才執行地形偵測與吸附
            if (EnableHover)
            {
                FloatAndCheckGround();
            }
            
            CheckWater();
        }

        // ★ 取得精準的膠囊中心世界座標 (不依賴容易延遲的 bounds.center)
        private Vector3 GetCapsuleWorldCenter()
        {
            var col = ColliderUtility.CapsuleColliderData.Collider;
            return col.transform.TransformPoint(col.center);
        }

        // ★ 計算從「削減後的膠囊中心」到「理想腳底板(0,0,0)」的正確高度
        private float GetTargetCenterHeight()
        {
            var col = ColliderUtility.CapsuleColliderData.Collider;
            // 直接讀取當前膠囊設定的 Center.y (例如 1.125m)，乘上縮放倍率
            return col.center.y * transform.localScale.y;
        }

        // ★ 修正後的《原神》核心浮空與地面檢測邏輯
        private void FloatAndCheckGround()
        {
            if (_jumpCooldown > 0f)
            {
                _jumpCooldown -= Time.fixedDeltaTime;
                return;
            }

            if (ColliderUtility == null || ColliderUtility.CapsuleColliderData == null || ColliderUtility.CapsuleColliderData.Collider == null) 
                return;

            // 1. 取得膠囊體中心點的世界座標
            Vector3 capsuleCenterInWorldSpace = GetCapsuleWorldCenter();
            SlopeData slopeData = ColliderUtility.SlopeData;

            // 2. 從中心點往下發射射線
            if (Physics.Raycast(capsuleCenterInWorldSpace, Vector3.down, out RaycastHit hit, slopeData.FloatRayDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                // 檢查坡度是否超過限制
                float groundAngle = Vector3.Angle(hit.normal, Vector3.up);
                if (groundAngle > slopeData.MaxSlopeAngle) return;

                IsGrounded = true;

                // 3. ★ 重大修復：目標高度應該是「削底後的膠囊中心」距離地面的高度 (即 col.center.y)
                // 原版寫 DefaultColliderData.CenterY (0.9) 會導致角色往下沉半截！因為削底後中心點已經拉高到 1.125 了！
                float targetCenterHeight = GetTargetCenterHeight();
                
                // 4. 算出當前高度與理想高度的落差
                float distanceToFloatingPoint = targetCenterHeight - hit.distance;

                if (Mathf.Abs(distanceToFloatingPoint) < 0.001f) return;

                // 5. ★ 設限防呆：StepReachForce 最高不能超過 (1 / fixedDeltaTime = 50)，否則會超調震盪
                float safeReachForce = Mathf.Clamp(slopeData.StepReachForce, 0f, 1f / Time.fixedDeltaTime);

                // 6. 計算需要補償的垂直速度並施加
                float amountToLift = (distanceToFloatingPoint * safeReachForce) - _rb.linearVelocity.y;
                
                // ★ 設限防呆：限制單幀最大垂直補償速度，避免踩到高落差台階時瞬間像火箭一樣飛上天
                amountToLift = Mathf.Clamp(amountToLift, -20f, 20f);

                _rb.AddForce(new Vector3(0f, amountToLift, 0f), ForceMode.VelocityChange);
            }
        }

        private void CheckWater()
        {
            if (waterCheckPoint == null) return;
            IsInWater = Physics.CheckSphere(waterCheckPoint.position, waterDistance, waterMask, QueryTriggerInteraction.Collide);
        }

        // ==========================================
        // 核心對外接口
        // ==========================================
        public void Move(Vector3 moveDirection, float targetSpeed, float acceleration, float deceleration, bool faceDirection = true, float turnMultiplier = 1.0f)
        {
            if (_core.RuntimeData.HasAnyState(EntityStateFlags.Rooted | EntityStateFlags.Stunned | EntityStateFlags.Dead))
            {
                Vector3 hVel = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z);
                hVel = Vector3.Lerp(hVel, Vector3.zero, Time.fixedDeltaTime * 15f);
                _rb.linearVelocity = new Vector3(hVel.x, _rb.linearVelocity.y, hVel.z);
                return;
            }

            if (faceDirection && moveDirection.magnitude >= 0.1f && turnMultiplier > 0.01f)
            {
                float targetAngle = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
                float smoothTime = defaultTurnSmoothTime / turnMultiplier;
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnSmoothVelocity, smoothTime);
                _rb.MoveRotation(Quaternion.Euler(0f, angle, 0f));
            }

            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z);

            if (moveDirection.magnitude >= 0.1f)
            {
                Vector3 targetVelocity = moveDirection * targetSpeed;
                currentHorizontalVel = Vector3.Lerp(currentHorizontalVel, targetVelocity, Time.fixedDeltaTime * acceleration);
            }
            else
            {
                currentHorizontalVel = Vector3.Lerp(currentHorizontalVel, Vector3.zero, Time.fixedDeltaTime * deceleration);
            }

            _rb.linearVelocity = new Vector3(currentHorizontalVel.x, _rb.linearVelocity.y, currentHorizontalVel.z);
        }

        public void Jump(Vector3 jumpForce)
        {
            if (!IsGrounded && !IsInWater) return; 
            if (_core.RuntimeData.HasAnyState(EntityStateFlags.Rooted)) return; 

            _jumpCooldown = 0.2f;
            IsGrounded = false;

            Vector3 currentVel = _rb.linearVelocity;
            currentVel.y = 0f; 
            _rb.linearVelocity = currentVel;

            _rb.AddForce(jumpForce, ForceMode.VelocityChange);
        }
        
        public void SetVerticalVelocity(float yVelocity)
        {
            _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, yVelocity, _rb.linearVelocity.z);
        }
        
        public void AddVerticalForce(float force, ForceMode mode = ForceMode.Acceleration)
        {
            _rb.AddForce(new Vector3(0, force, 0), mode);
        }

        public void SetCrouchState(bool isCrouching)
        {
            ColliderUtility.Resize(isCrouching ? 0.5f : 1f);
        }
        
        // ==========================================
        // 供 GAS (Ability) 呼叫的瞬發動作接口
        // ==========================================
        public void ApplyImpulse(Vector3 forceVector, ForceMode mode = ForceMode.VelocityChange)
        {
            _rb.AddForce(forceVector, mode);
        }
        
        // ★ 新增：無視一切，直接覆蓋絕對速度 (給 Dash 專用)
        public void OverwriteVelocity(Vector3 newVelocity)
        {
            _rb.linearVelocity = newVelocity;
        }

        // ==========================================
        // ★ 射線視覺化 (Scene 視窗直接看，不用開 Play)
        // ==========================================
        private void OnDrawGizmos()
        {
            if (!showDebugRay) return;

            if (ColliderUtility == null) ColliderUtility = GetComponent<ResizableCapsuleCollider>();
            if (ColliderUtility == null) return;

            ColliderUtility.Initialize();
            var col = ColliderUtility.CapsuleColliderData?.Collider;
            if (col == null) return;

            Vector3 rayOrigin = GetCapsuleWorldCenter();
            float rayLength = ColliderUtility.SlopeData.FloatRayDistance;
            float targetHeight = GetTargetCenterHeight();

            // 1. 畫出「最大偵測射線」 (灰色底線：代表 FloatRayDistance 最遠能探測到哪裡)
            Gizmos.color = Color.grey;
            Gizmos.DrawLine(rayOrigin, rayOrigin + Vector3.down * rayLength);

            // 2. 畫出「理想懸浮高度線」 (黃色線 + 黃色小圓盤：這顆球的位置就是角色腳底板 (0,0,0) 應該踩在地板上的位置！)
            Vector3 idealFootPosition = rayOrigin + Vector3.down * targetHeight;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(rayOrigin, idealFootPosition);
            Gizmos.DrawWireSphere(idealFootPosition, 0.08f);

            // 3. 畫出射線起點 (青色小點：削減後的膠囊正中心)
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(rayOrigin, 0.05f);

            // 4. 如果射線實際有打到地板 (绿色點：代表實際打到的地面點)
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayLength, groundMask, QueryTriggerInteraction.Ignore))
            {
                float groundAngle = Vector3.Angle(hit.normal, Vector3.up);
                Gizmos.color = (groundAngle <= ColliderUtility.SlopeData.MaxSlopeAngle) ? Color.green : Color.red;
                Gizmos.DrawSphere(hit.point, 0.08f);
            }
        }
    }
}