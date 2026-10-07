using UnityEngine;

namespace GameFramework.Actors
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(EntityCore))]
    public class EntityMotor : MonoBehaviour
    {
        private Rigidbody _rb;
        private EntityCore _core;

        [Header("地板偵測 (Ground Check)")]
        public Transform groundCheckPoint;
        public float groundDistance = 0.2f;
        public LayerMask groundMask;

        [Header("旋轉設定 (Rotation)")]
        public float defaultTurnSmoothTime = 0.1f;
        private float _turnSmoothVelocity;

        // 給大腦讀取的屬性
        public bool IsGrounded { get; private set; }
        public Vector3 CurrentVelocity => _rb.linearVelocity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _core = GetComponent<EntityCore>();
        }

        private void FixedUpdate()
        {
            CheckGrounded();
        }

        private void CheckGrounded()
        {
            if (groundCheckPoint == null) return;

            // 物理射線檢查
            IsGrounded = Physics.CheckSphere(groundCheckPoint.position, groundDistance, groundMask);

            // 同步 Tag 到黑板 (讓動畫和技能知道)
            if (IsGrounded)
            {
                _core.RuntimeData.RemoveState(EntityStateFlags.Airborne);
            }
            else
            {
                _core.RuntimeData.AddState(EntityStateFlags.Airborne);
            }
        }

        // ==========================================
        // 核心對外接口：大腦呼叫這個來移動
        // ==========================================
        /// <summary>
        /// 推動實體移動與旋轉 (請在 FixedUpdate 呼叫)
        /// </summary>
        /// <param name="moveDirection">已經算好相機的 3D 世界方向 (Normalized)</param>
        /// <param name="speed">當前的移動速度</param>
        /// <param name="faceDirection">是否要將角色轉向移動方向</param>
        /// <param name="turnMultiplier">轉向速度倍率 (1=正常, 0.5=慢轉, 0=不轉)</param>
        public void Move(Vector3 moveDirection, float speed, bool faceDirection = true, float turnMultiplier = 1.0f)
        {
            // 1. 攔截：如果被定身或暈眩，強制停止
            if (_core.RuntimeData.HasState(EntityStateFlags.Rooted | EntityStateFlags.Stunned))
            {
                _rb.linearVelocity = new Vector3(0, _rb.linearVelocity.y, 0); // 煞車，保留重力
                return;
            }

            // 2. 處理旋轉 (把你舊的 SmoothDampAngle 搬來這)
            if (faceDirection && moveDirection.magnitude >= 0.1f && turnMultiplier > 0.01f)
            {
                float targetAngle = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
                float smoothTime = defaultTurnSmoothTime / turnMultiplier; // 倍率越小，時間越長(轉越慢)
                
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnSmoothVelocity, smoothTime);
                _rb.MoveRotation(Quaternion.Euler(0f, angle, 0f));
            }

            // 3. 處理位移 (直接設定速度，或是用你舊的 AddForce)
            // 為了乾淨與穩定，通常建議在 Motor 層級直接設定 XZ 軸速度，保留 Y 軸重力
            if (moveDirection.magnitude >= 0.1f)
            {
                Vector3 targetVelocity = moveDirection * speed;
                targetVelocity.y = _rb.linearVelocity.y; // 保持目前的重力掉落速度
                _rb.linearVelocity = targetVelocity;
            }
            else
            {
                // 煞車
                _rb.linearVelocity = new Vector3(0, _rb.linearVelocity.y, 0);
            }
        }

        // ==========================================
        // 跳躍接口
        // ==========================================
        // 參數改為 Vector3
        public void Jump(Vector3 jumpForce)
        {
            if (!IsGrounded) return; 
            if (_core.RuntimeData.HasState(EntityStateFlags.Rooted)) return; 

            // 先把 Y 軸速度歸零 (避免重複起跳時重力疊加錯誤)
            Vector3 currentVel = _rb.linearVelocity;
            currentVel.y = 0f; 
            _rb.linearVelocity = currentVel;

            // 施加企劃設定的 Vector3 力道 (VelocityChange 模式無視質量)
            _rb.AddForce(jumpForce, ForceMode.VelocityChange);
        }
        
        private void OnDrawGizmos()
        {
            if (groundCheckPoint == null) return;

            // 繪製一個紅色的線框球體，位置和大小與 CheckSphere 的參數一致
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundDistance);
        }
    }
}