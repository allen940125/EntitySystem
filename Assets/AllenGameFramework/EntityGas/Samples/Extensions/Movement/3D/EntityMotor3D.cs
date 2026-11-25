using UnityEngine;

namespace GameFramework.Actors
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(EntityCore))]
    [RequireComponent(typeof(ResizableCapsuleCollider))]
    public class EntityMotor3D : MonoBehaviour, IEntityMotor
    {
        private Rigidbody _rb;
        private EntityCore _core;
        public ResizableCapsuleCollider ColliderUtility { get; private set; }
        
        // ★ 當前的物理環境配置
        [SerializeField] private MotorMovementProfile _activeProfile = new MotorMovementProfile();

        [Header("環境圖層")]
        public LayerMask groundMask;

        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public bool IsOnSteepSlope { get; private set; }

        [Header("陡坡滑動")]
        public float steepSlideAcceleration = 15f;
        
        [Header("水體偵測 (Water Check)")]
        public LayerMask waterMask;
        public float waterDistance = 0.3f;
        public Transform waterCheckPoint;
        public Transform headCheckPoint;

        [Header("旋轉設定 (Rotation)")]
        public bool completeTurnOnRelease = true;
        public float defaultTurnSmoothTime = 0.1f;
        private float _targetFacingAngle;
        private float _turnSmoothVelocity;
        private bool _hasTurnInputThisStep;
        public float CurrentGroundAngle { get; private set; }
        
        [Header("狀態開關")]
        public bool EnableHover = true;
        public bool EnableRootMotion { get; set; } = false;
        
        [Header("除錯顯示 (Debug Gizmos)")]
        public bool showDebugRay = true;

        public bool IsGrounded { get; private set; }
        public bool IsInWater { get; private set; }
        public bool IsUnderwater { get; private set; }
        public Vector3 CurrentVelocity => _rb.linearVelocity;
        public float FallVelocityAtLand { get; private set; }
        
        private bool _wasGroundedLastFixedUpdate;
        private float _jumpCooldown;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _core = GetComponent<EntityCore>();
            ColliderUtility = GetComponent<ResizableCapsuleCollider>();
            ColliderUtility.Initialize();
            
            _targetFacingAngle = transform.eulerAngles.y;
        }

        private void FixedUpdate()
        {
            _wasGroundedLastFixedUpdate = IsGrounded;
            IsGrounded = false;
            
            // 完美還原：只有在 EnableHover 開啟時，才進行地形偵測與懸浮推力
            if (EnableHover)
            {
                FloatAndCheckGround();
            }
            
            CheckWater();
            
            if (_rb.useGravity && !IsGrounded)
            {
                _rb.AddForce(Physics.gravity * (_activeProfile.GravityMultiplier - 1f), ForceMode.Acceleration);
            }
            
            UpdateFacingRotation();
            _hasTurnInputThisStep = false;
        }

        private Vector3 GetCapsuleWorldCenter()
        {
            var col = ColliderUtility.CapsuleColliderData.Collider;
            return col.transform.TransformPoint(col.center);
        }

        private float GetTargetCenterHeight()
        {
            var col = ColliderUtility.CapsuleColliderData.Collider;
            return col.center.y * transform.localScale.y;
        }

        private void FloatAndCheckGround()
        {
            if (_jumpCooldown > 0f)
            {
                _jumpCooldown -= Time.fixedDeltaTime;
                return;
            }

            if (ColliderUtility?.CapsuleColliderData?.Collider == null) return;

            SlopeData slope = ColliderUtility.SlopeData;
            Vector3 origin = GetCapsuleWorldCenter();
            float targetH = GetTargetCenterHeight();

            IsOnSteepSlope = false;
            GroundNormal = Vector3.up;
            CurrentGroundAngle = 0f;

            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                    slope.FloatRayDistance, groundMask, QueryTriggerInteraction.Ignore))
                return;

            if (hit.distance > targetH + 0.3f) return;

            GroundNormal = hit.normal;
            CurrentGroundAngle = Vector3.Angle(hit.normal, Vector3.up);
            bool walkable = CurrentGroundAngle <= slope.MaxSlopeAngle;

            Vector3 v = _rb.linearVelocity;

            float slopeVy = 0f;
            if (hit.normal.y > 0.3f)
                slopeVy = -(hit.normal.x * v.x + hit.normal.z * v.z) / hit.normal.y;

            // ★ 補回遺失的減號 (-)
            float error = targetH - hit.distance;
            
            bool rising = v.y > 0.05f && error < 0f;
            if (!rising)
            {
                float reach = Mathf.Clamp(slope.StepReachForce, 0f, 1f / Time.fixedDeltaTime);
                
                // ★ 補回遺失的乘號 (*)
                float desiredVy = slopeVy + (error * reach);
                
                // ★ 補回遺失的減號 (-)
                float delta = desiredVy - v.y;
                
                delta = delta > 0f ? Mathf.Min(delta, 2f) : Mathf.Max(delta, -20f);
                _rb.AddForce(0f, delta, 0f, ForceMode.VelocityChange);
            }

            if (walkable)
            {
                if (!_wasGroundedLastFixedUpdate) FallVelocityAtLand = v.y;
                IsGrounded = true;
            }
            else
            {
                IsOnSteepSlope = true;
                Vector3 slideDir = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
                
                // ★ 補回遺失的乘號 (*)
                _rb.AddForce(slideDir * steepSlideAcceleration, ForceMode.Acceleration);
            }
        }

        private void CheckWater()
        {
            if (waterCheckPoint != null)
            {
                IsInWater = Physics.CheckSphere(waterCheckPoint.position, waterDistance, waterMask, QueryTriggerInteraction.Collide);
            }

            if (headCheckPoint != null)
            {
                IsUnderwater = IsInWater && Physics.CheckSphere(headCheckPoint.position, waterDistance, waterMask, QueryTriggerInteraction.Collide);
            }
            else
            {
                IsUnderwater = false; 
            }
        }

        private Vector3 GetUphillDir()
        {
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, GroundNormal);
            up.y = 0f;
            return up.sqrMagnitude > 0.0001f ? up.normalized : Vector3.zero;
        }

        private Vector3 RemoveUphill(Vector3 horizontal)
        {
            Vector3 uphill = GetUphillDir();
            float into = Vector3.Dot(horizontal, uphill);
            return into > 0f ? horizontal - (uphill * into) : horizontal;
        }
        
        public void SetMovementProfile(MotorMovementProfile profile)
        {
            if (profile != null)
            {
                _activeProfile = profile;
                EnableHover = _activeProfile.EnableHover;
            }
        }

        private void UpdateFacingRotation()
        {
            if (!completeTurnOnRelease && !_hasTurnInputThisStep)
            {
                _turnSmoothVelocity = 0f;
                return;
            }

            float currentY = _rb.rotation.eulerAngles.y;

            // 對齊後直接鎖定並歸零角速度，避免微幅抖動
            if (Mathf.Abs(Mathf.DeltaAngle(currentY, _targetFacingAngle)) < 0.05f)
            {
                _rb.MoveRotation(Quaternion.Euler(0f, _targetFacingAngle, 0f));
                _turnSmoothVelocity = 0f;
                return;
            }

            float nextAngle = _activeProfile.TurnSmoothTime > 0.0001f
                ? Mathf.SmoothDampAngle(currentY, _targetFacingAngle, ref _turnSmoothVelocity, _activeProfile.TurnSmoothTime, Mathf.Infinity, Time.fixedDeltaTime)
                : _targetFacingAngle;

            _rb.MoveRotation(Quaternion.Euler(0f, nextAngle, 0f));
        }
        
        // ==========================================
        // ★ 徹底修復的 Move 核心
        // ==========================================
        public void Move(Vector3 moveIntent, float targetSpeed, bool faceDirection = true)
        {
            if (_core.RuntimeData.HasAnyState(EntityStateFlags.Rooted | EntityStateFlags.Stunned | EntityStateFlags.Dead))
            {
                StopImmediately();
                return;
            }

            // ★ 馬達的最終極速 = 狀態機給的目標速度 * 當前環境(Profile)的最高速度限制倍率
            // 例如：狀態機算出來是 7.5 (衝刺中)，但目前在水裡 Profile.SpeedMultiplier 是 0.4，最終極速就是 3.0
            float finalMaxSpeed = targetSpeed * _activeProfile.SpeedMultiplier;
    
            float finalAccel = _activeProfile.Acceleration;
            float finalDecel = _activeProfile.Deceleration;
            
            // 把這段舊的刪掉：
            // float finalTurnSmooth = _activeProfile.TurnSmoothTime;
            // if (faceDirection && moveIntent.magnitude >= 0.1f)
            // {
            //     float targetAngle = Mathf.Atan2(moveIntent.x, moveIntent.z) * Mathf.Rad2Deg;
            //     float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnSmoothVelocity, finalTurnSmooth);
            //     _rb.MoveRotation(Quaternion.Euler(0f, angle, 0f));
            // }

            // 改成這樣：
            if (faceDirection && moveIntent.sqrMagnitude >= 0.01f)
            {
                _targetFacingAngle = Mathf.Atan2(moveIntent.x, moveIntent.z) * Mathf.Rad2Deg;
                _hasTurnInputThisStep = true;
            }

            Vector3 currentHorizontalVel = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z);

            // 修復：所有的 moveDirection 替換為 moveIntent
            if (moveIntent.magnitude >= 0.1f)
            {
                // 修復：目標速度 = 意圖方向 * 結算後的最高速度
                Vector3 targetVelocity = moveIntent * finalMaxSpeed;

                if (ColliderUtility != null && ColliderUtility.CapsuleColliderData?.Collider != null)
                {
                    float radius = ColliderUtility.CapsuleColliderData.Collider.radius;
                    Vector3 center = GetCapsuleWorldCenter();
                    
                    Vector3 bottomPos = center - new Vector3(0, GetTargetCenterHeight() - radius - 0.1f, 0);

                    // 修復：將 moveDirection.normalized 替換為 moveIntent.normalized
                    if (Physics.SphereCast(bottomPos, radius * 0.9f, moveIntent.normalized, out RaycastHit wallHit, 0.3f, groundMask, QueryTriggerInteraction.Ignore))
                    {
                        float wallAngle = Vector3.Angle(wallHit.normal, Vector3.up);
                        
                        if (wallAngle > ColliderUtility.SlopeData.MaxSlopeAngle)
                        {
                            targetVelocity = Vector3.ProjectOnPlane(targetVelocity, wallHit.normal);
                            targetVelocity.y = 0f;
                        }
                    }
                }

                // 修復：acceleration 替換為 finalAccel
                currentHorizontalVel = Vector3.Lerp(currentHorizontalVel, targetVelocity, Time.fixedDeltaTime * finalAccel);
            }
            else
            {
                // 修復：deceleration 替換為 finalDecel
                currentHorizontalVel = Vector3.Lerp(currentHorizontalVel, Vector3.zero, Time.fixedDeltaTime * finalDecel);
            }

            _rb.linearVelocity = new Vector3(currentHorizontalVel.x, _rb.linearVelocity.y, currentHorizontalVel.z);
        }

        public void StopImmediately()
        {
            Vector3 hVel = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z);
            hVel = Vector3.Lerp(hVel, Vector3.zero, Time.fixedDeltaTime * 15f);
            _rb.linearVelocity = new Vector3(hVel.x, _rb.linearVelocity.y, hVel.z);
        }
        
        public void ForceUnground(float duration = 0.2f)
        {
            _jumpCooldown = duration; // 暫停 Hover Spring
            IsGrounded = false;       // 狀態切為空中
        }
        
        // public void Jump(Vector3 jumpForce)
        // {
        //     if (!IsGrounded && !IsInWater) return; 
        //     if (_core.RuntimeData.HasAnyState(EntityStateFlags.Rooted)) return; 
        //
        //     _jumpCooldown = 0.2f;
        //     IsGrounded = false;
        //
        //     Vector3 currentVel = _rb.linearVelocity;
        //     currentVel.y = 0f; 
        //     _rb.linearVelocity = currentVel;
        //
        //     _rb.AddForce(jumpForce, ForceMode.VelocityChange);
        // }
        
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
        
        public void SetGravity(bool useGravity)
        {
            if (_rb != null)
            {
                _rb.useGravity = useGravity;
            }
        }
        
        public void ApplyImpulse(Vector3 forceVector)
        {
            _rb.AddForce(forceVector, ForceMode.VelocityChange);
        }
        
        public void OverwriteVelocity(Vector3 newVelocity)
        {
            _rb.linearVelocity = newVelocity;
        }
        
        public void ApplyRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
        {
            if (_rb == null) return;
            _rb.MovePosition(_rb.position + deltaPosition);
            _rb.MoveRotation(_rb.rotation * deltaRotation);
        }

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

            Gizmos.color = Color.grey;
            Gizmos.DrawLine(rayOrigin, rayOrigin + (Vector3.down * rayLength));

            Vector3 idealFootPosition = rayOrigin + (Vector3.down * targetHeight);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(rayOrigin, idealFootPosition);
            Gizmos.DrawWireSphere(idealFootPosition, 0.08f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(rayOrigin, 0.05f);

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayLength, groundMask, QueryTriggerInteraction.Ignore))
            {
                float groundAngle = Vector3.Angle(hit.normal, Vector3.up);
                Gizmos.color = (groundAngle <= ColliderUtility.SlopeData.MaxSlopeAngle) ? Color.green : Color.red;
                Gizmos.DrawSphere(hit.point, 0.08f);
            }
            
            if (waterCheckPoint != null)
            {
                Gizmos.color = IsInWater ? Color.blue : Color.cyan;
                Gizmos.DrawWireSphere(waterCheckPoint.position, waterDistance);
            }

            if (headCheckPoint != null)
            {
                Gizmos.color = IsUnderwater ? new Color(0, 0, 0.8f) : Color.cyan;
                Gizmos.DrawWireSphere(headCheckPoint.position, waterDistance);
            }
        }
    }
}