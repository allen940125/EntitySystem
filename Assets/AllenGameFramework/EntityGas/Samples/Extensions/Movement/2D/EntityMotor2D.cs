using UnityEngine;

namespace GameFramework.Actors.SideScroller
{
    [RequireComponent(typeof(Rigidbody))]
    public class EntityMotor2D : MonoBehaviour, IEntityMotor
    {
        private Rigidbody _rb;
        public ResizableCapsuleCollider ColliderUtility { get; private set; }

        [SerializeField] private MotorMovementProfile _activeProfile = new MotorMovementProfile();

        public bool IsGrounded { get; private set; }
        public bool IsInWater { get; private set; }
        public bool IsUnderwater { get; private set; }
        public Vector3 CurrentVelocity => _rb.linearVelocity;
        public float FallVelocityAtLand { get; private set; }
        public bool EnableRootMotion { get; set; }

        [Header("地板偵測")]
        public LayerMask groundMask;
        private bool _wasGroundedLastFixedUpdate;
        private float _jumpCooldown;

        [Header("轉向設定")]
        [Tooltip("只旋轉此視覺子物件，避免帶動根物件的 Z 軸碰撞體橫掃場景；若留空才退回旋轉 Rigidbody")]
        public Transform visualRoot;
        [Tooltip("勾選後，按一下方向鍵即視為完整轉向指令，放開按鍵仍會轉到定位；取消則按住時才轉")]
        public bool completeTurnOnRelease = true;
        public float faceRightAngle = 90f;
        public float faceLeftAngle = -90f;

        private float _targetFacingAngle;
        private float _turnSmoothVelocity;
        private bool _hasTurnInputThisStep;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            ColliderUtility = GetComponent<ResizableCapsuleCollider>();
            if (ColliderUtility != null) ColliderUtility.Initialize();

            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

            // 初始化目標角度，避免開場自動亂轉
            _targetFacingAngle = visualRoot != null ? visualRoot.localEulerAngles.y : faceRightAngle;
        }

        private void FixedUpdate()
        {
            if (_jumpCooldown > 0f) _jumpCooldown -= Time.fixedDeltaTime;

            _wasGroundedLastFixedUpdate = IsGrounded;
            IsGrounded = false;

            if (_activeProfile.EnableHover)
            {
                DetectGround();
            }

            if (!IsGrounded && _activeProfile.GravityMultiplier > 0.001f)
            {
                _rb.AddForce(Physics.gravity * _activeProfile.GravityMultiplier, ForceMode.Acceleration);
            }

            UpdateFacingRotation();
            _hasTurnInputThisStep = false;
        }
        private void UpdateFacingRotation()
        {
            if (!completeTurnOnRelease && !_hasTurnInputThisStep)
            {
                _turnSmoothVelocity = 0f; // ★ 補在這裡：中斷轉向時歸零殘留角速度
                return;
            }

            float currentY = visualRoot != null ? visualRoot.localEulerAngles.y : _rb.rotation.eulerAngles.y;

            // 已經對齊目標角度就直接鎖定，避免微幅抖動
            if (Mathf.Abs(Mathf.DeltaAngle(currentY, _targetFacingAngle)) < 0.05f)
            {
                ApplyFacingAngle(_targetFacingAngle);
                _turnSmoothVelocity = 0f;
                return;
            }

            float nextAngle = _activeProfile.TurnSmoothTime > 0.0001f
                ? Mathf.SmoothDampAngle(currentY, _targetFacingAngle, ref _turnSmoothVelocity, _activeProfile.TurnSmoothTime, Mathf.Infinity, Time.fixedDeltaTime)
                : _targetFacingAngle;

            ApplyFacingAngle(nextAngle);
        }

        private void ApplyFacingAngle(float yAngle)
        {
            Quaternion targetRot = Quaternion.Euler(0f, yAngle, 0f);

            if (visualRoot != null)
            {
                // 只轉視覺層，物理碰撞體永遠鎖定在 (0, 0, 0)
                visualRoot.localRotation = targetRot;
            }
            else
            {
                _rb.MoveRotation(targetRot);
            }
        }

        private void DetectGround()
        {
            if (_jumpCooldown > 0f) return;
            if (ColliderUtility?.CapsuleColliderData?.Collider == null) return;

            var col = ColliderUtility.CapsuleColliderData.Collider;
            Vector3 origin = col.transform.TransformPoint(col.center);
            float targetH = col.center.y * transform.localScale.y;
            float rayDistance = ColliderUtility.SlopeData.FloatRayDistance;

            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayDistance, groundMask))
            {
                if (hit.distance <= targetH + 0.15f)
                {
                    if (!_wasGroundedLastFixedUpdate) FallVelocityAtLand = _rb.linearVelocity.y;
                    IsGrounded = true;
                }
            }
        }

        public void SetMovementProfile(MotorMovementProfile profile)
        {
            if (profile != null) _activeProfile = profile;
        }

        public void Move(Vector3 moveIntent, float targetSpeed, bool faceDirection = true)
        {
            float finalMaxSpeed = targetSpeed * _activeProfile.SpeedMultiplier;
            float finalAccel = _activeProfile.Acceleration;
            float finalDecel = _activeProfile.Deceleration;

            // 只更新目標角度與旗標，實際旋轉交由 FixedUpdate 統一結算
            if (faceDirection && Mathf.Abs(moveIntent.x) > 0.01f)
            {
                _targetFacingAngle = moveIntent.x > 0f ? faceRightAngle : faceLeftAngle;
                _hasTurnInputThisStep = true;
            }

            if (_activeProfile.ControlVerticalAxis)
            {
                Vector2 intent2D = Vector2.ClampMagnitude(new Vector2(moveIntent.x, moveIntent.y), 1f);
                Vector2 currentVel2D = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y);

                if (intent2D.sqrMagnitude > 0.0001f)
                {
                    currentVel2D = Vector2.Lerp(currentVel2D, intent2D * finalMaxSpeed, Time.fixedDeltaTime * finalAccel);
                }
                else
                {
                    currentVel2D = Vector2.Lerp(currentVel2D, Vector2.zero, Time.fixedDeltaTime * finalDecel);
                }

                _rb.linearVelocity = new Vector3(currentVel2D.x, currentVel2D.y, 0f);
            }
            else
            {
                float currentX = _rb.linearVelocity.x;

                if (Mathf.Abs(moveIntent.x) > 0.01f)
                {
                    float targetVelX = Mathf.Sign(moveIntent.x) * finalMaxSpeed;
                    currentX = Mathf.Lerp(currentX, targetVelX, Time.fixedDeltaTime * finalAccel);
                }
                else
                {
                    currentX = Mathf.Lerp(currentX, 0f, Time.fixedDeltaTime * finalDecel);
                }

                _rb.linearVelocity = new Vector3(currentX, _rb.linearVelocity.y, 0f);
            }
        }

        public void StopImmediately()
        {
            if (_activeProfile.ControlVerticalAxis)
                _rb.linearVelocity = Vector3.zero;
            else
                _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
        }

        public void ApplyImpulse(Vector3 forceVector)
        {
            _rb.AddForce(new Vector3(forceVector.x, forceVector.y, 0f), ForceMode.VelocityChange);
        }

        public void ApplyRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
        {
            _rb.MovePosition(_rb.position + new Vector3(deltaPosition.x, deltaPosition.y, 0f));

            if (visualRoot != null)
                visualRoot.localRotation *= deltaRotation;
            else
                _rb.MoveRotation(_rb.rotation * deltaRotation);
        }

        public void ForceUnground(float duration = 0.2f)
        {
            _jumpCooldown = duration;
            IsGrounded = false;
        }

        public void OverwriteVelocity(Vector3 newVelocity)
        {
            _rb.linearVelocity = new Vector3(newVelocity.x, newVelocity.y, 0f);
        }
    }
}