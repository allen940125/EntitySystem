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

        // ==========================================
        // ★ 擴充的水體偵測 (Water Check)
        // ==========================================
        [Header("水體偵測 (Water Check)")]
        
        [Tooltip("水體圖層")]
        public LayerMask waterMask;
        
        [Tooltip("檢測球半徑")]
        public float waterDistance = 0.3f;

        [Tooltip("胸部/腰部位置：只要碰到水，就算作 IsInWater (觸發游泳狀態)")]
        public Transform waterCheckPoint;
        
        [Tooltip("頭頂位置：只有當這點也進入水中，才算作 IsUnderwater (切換潛游動畫)")]
        public Transform headCheckPoint;

        [Header("旋轉設定 (Rotation)")]
        public float defaultTurnSmoothTime = 0.1f;
        private float _turnSmoothVelocity;
        public float CurrentGroundAngle { get; private set; }
        
        [Header("狀態開關")]
        public bool EnableHover = true; // ★ 新增：允許大腦控制是否開啟懸浮吸附

        [Header("Root Motion 控制")]
        public bool EnableRootMotion = false; // 給狀態機或技能隨時開關
        
        [Header("除錯顯示 (Debug Gizmos)")]
        public bool showDebugRay = true;

        // 對外公開的物理真理
        public bool IsGrounded { get; private set; }
        public bool IsInWater { get; private set; }
        public bool IsUnderwater { get; private set; }
        public Vector3 CurrentVelocity => _rb.linearVelocity;

        public float FallVelocityAtLand { get; private set; } // ★ 新增：純粹記錄落地瞬間的原始下墜速度
        private bool _wasGroundedLastFixedUpdate;            // 記錄前一幀物理狀態
        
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
            _wasGroundedLastFixedUpdate = IsGrounded;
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

        private bool _isOnSteepSlope;   // ★ 新增：是否處於陡坡狀態（持久化，帶遲滯）

        private void FloatAndCheckGround()
        {
            if (_jumpCooldown > 0f)
            {
                _jumpCooldown -= Time.fixedDeltaTime;
                return;
            }

            if (ColliderUtility == null || ColliderUtility.CapsuleColliderData == null || ColliderUtility.CapsuleColliderData.Collider == null) 
                return;

            Vector3 capsuleCenterInWorldSpace = GetCapsuleWorldCenter();
            SlopeData slopeData = ColliderUtility.SlopeData;

            if (Physics.Raycast(capsuleCenterInWorldSpace, Vector3.down, out RaycastHit hit, slopeData.FloatRayDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                float groundAngle = Vector3.Angle(hit.normal, Vector3.up);
                CurrentGroundAngle = groundAngle;

                float targetCenterHeight = GetTargetCenterHeight();

                // ==========================================
                // ★ 修復 1：先判定接地，與坡度完全解耦
                // ==========================================
                float maxGroundedDistance = targetCenterHeight + 0.3f;
                if (hit.distance <= maxGroundedDistance)
                {
                    if (!_wasGroundedLastFixedUpdate && !IsGrounded)
                    {
                        FallVelocityAtLand = _rb.linearVelocity.y;
                    }
                    IsGrounded = true;
                }

                // ==========================================
                // ★ 修復 3：坡度判定加遲滯，避免邊界抖動
                // ==========================================
                bool wasSteep = _isOnSteepSlope;
                if (groundAngle > slopeData.MaxSlopeAngle + 2f)
                    _isOnSteepSlope = true;
                else if (groundAngle < slopeData.MaxSlopeAngle - 2f)
                    _isOnSteepSlope = false;

                // ==========================================
                // ★ 修復 2：陡坡切換回完整膠囊（防止視覺下陷）
                // ==========================================
                // 只在「狀態改變」且「不在上升期」時切換，避免跳躍中被卡住
                if (wasSteep != _isOnSteepSlope && _rb.linearVelocity.y <= 0.1f)
                {
                    ColliderUtility.Resize(1f, enableHoverCut: !_isOnSteepSlope);
                    // 膠囊尺寸變了，重新計算一次目標中心高度
                    targetCenterHeight = GetTargetCenterHeight();
                }

                // ==========================================
                // ★ 陡坡：不施加吸附，讓物理引擎 + 摩擦力處理滑落
                // ==========================================
                if (_isOnSteepSlope) return;

                // ==========================================
                // 正常坡度：保留原本吸附邏輯
                // ==========================================
                if (IsGrounded && EnableHover)
                {
                    float distanceToFloatingPoint = targetCenterHeight - hit.distance;
                    if (Mathf.Abs(distanceToFloatingPoint) < 0.001f) return;

                    if (distanceToFloatingPoint < 0f && _rb.linearVelocity.y > 0.05f)
                        return;

                    float safeReachForce = Mathf.Clamp(slopeData.StepReachForce, 0f, 1f / Time.fixedDeltaTime);
                    float amountToLift = (distanceToFloatingPoint * safeReachForce) - _rb.linearVelocity.y;

                    // ==========================================
                    // ★ 馴服懸浮引擎：不對稱力道限制
                    // ==========================================
                    if (amountToLift > 0f)
                    {
                        // 向上推 (防止吃土)：嚴格限制最大速度！
                        // 2.0f 已經足夠應付階梯，再大就會把人彈飛成「跳躍」
                        amountToLift = Mathf.Clamp(amountToLift, 0f, 2.0f); 
                    }
                    else
                    {
                        // 向下拉 (防止浮空)：可以給大一點的力量 (-20f)，確保角色死死吸在斜坡上
                        amountToLift = Mathf.Clamp(amountToLift, -20f, 0f);
                    }

                    _rb.AddForce(new Vector3(0f, amountToLift, 0f), ForceMode.VelocityChange);
                }
            }
            else
            {
                CurrentGroundAngle = 0f;

                // ★ 沒打到地面：如果之前在陡坡，恢復削底膠囊
                if (_isOnSteepSlope && _rb.linearVelocity.y <= 0.1f)
                {
                    _isOnSteepSlope = false;
                    ColliderUtility.Resize(1f, enableHoverCut: true);
                }
            }
        }

        private void CheckWater()
        {
            // 1. 判斷是否在水中 (胸部浸水即算)
            if (waterCheckPoint != null)
            {
                IsInWater = Physics.CheckSphere(waterCheckPoint.position, waterDistance, waterMask, QueryTriggerInteraction.Collide);
            }

            // 2. ★ 判斷是否完全潛入水下 (頭頂也浸水)
            if (headCheckPoint != null)
            {
                // 只有當胸部在水中，且頭頂也在水中時，才算完全潛水
                IsUnderwater = IsInWater && Physics.CheckSphere(headCheckPoint.position, waterDistance, waterMask, QueryTriggerInteraction.Collide);
            }
            else
            {
                // 防呆：如果企劃忘記拉頭頂點，預設不潛水
                IsUnderwater = false; 
            }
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
        // 供狀態機操作的設定介面
        // ==========================================
        public void SetGravity(bool useGravity)
        {
            if (_rb != null)
            {
                _rb.useGravity = useGravity;
            }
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
        
        // ★ 新增：接收來自子物件的動畫位移，並推動剛體
        public void ApplyRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
        {
            if (_rb == null) return;

            // 使用 MovePosition 而不是直接改 transform，才能正確觸發物理碰撞！
            _rb.MovePosition(_rb.position + deltaPosition);
            
            // 如果你的遊戲允許動畫自帶轉向，也可以加上這行
            _rb.MoveRotation(_rb.rotation * deltaRotation);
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
            
            // ★ 新增：畫出水體檢測球，方便企劃調整位置
            if (waterCheckPoint != null)
            {
                Gizmos.color = IsInWater ? Color.blue : Color.cyan;
                Gizmos.DrawWireSphere(waterCheckPoint.position, waterDistance);
            }

            if (headCheckPoint != null)
            {
                Gizmos.color = IsUnderwater ? new Color(0, 0, 0.8f) : Color.cyan; // 深藍色代表完全沒入水中
                Gizmos.DrawWireSphere(headCheckPoint.position, waterDistance);
            }
        }
    }
}