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
        public float faceRightAngle = 90f;
        public float faceLeftAngle = -90f;
        private float _turnSmoothVelocity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            ColliderUtility = GetComponent<ResizableCapsuleCollider>();
            if (ColliderUtility != null) ColliderUtility.Initialize();

            // 關閉內建重力，全權交由 Profile 的 GravityMultiplier 接管
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        }

        private void FixedUpdate()
        {
            if (_jumpCooldown > 0f) _jumpCooldown -= Time.fixedDeltaTime;

            _wasGroundedLastFixedUpdate = IsGrounded;
            IsGrounded = false;

            // 只有在需要地板判定的環境 (橫向捲軸) 才打射線，切換成飛行時零效能浪費
            if (_activeProfile.EnableHover)
            {
                DetectGround();
            }

            // 統一重力結算：GravityMultiplier 為 0 時自然進入無重力狀態
            if (!IsGrounded && _activeProfile.GravityMultiplier > 0.001f)
            {
                _rb.AddForce(Physics.gravity * _activeProfile.GravityMultiplier, ForceMode.Acceleration);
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

            // 轉向只看 X 軸
            if (faceDirection && Mathf.Abs(moveIntent.x) > 0.01f)
            {
                float targetAngle = moveIntent.x > 0 ? faceRightAngle : faceLeftAngle;
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnSmoothVelocity, _activeProfile.TurnSmoothTime);
                _rb.MoveRotation(Quaternion.Euler(0f, angle, 0f));
            }

            if (_activeProfile.ControlVerticalAxis)
            {
                // ★ 模式 A：Top-Down / 自由飛行 (接管 XY 雙軸)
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
                // ★ 模式 B：標準橫向捲軸 (只接管 X 軸，Y 軸保留給重力與跳躍)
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