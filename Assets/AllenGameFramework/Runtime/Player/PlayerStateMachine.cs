using UnityEngine;
using UnityHFSM; // 引入你的 HFSM 插件

namespace GameFramework.Actors
{
    [RequireComponent(typeof(EntityCore))]
    [RequireComponent(typeof(EntityMotor))]
    [RequireComponent(typeof(AbilityRunner))]
    [RequireComponent(typeof(PlayerInputReceiver))]
    public class PlayerStateMachine : MonoBehaviour
    {
        [Header("設定檔")]
        public PlayerSO movementData; 
        
        [Header("外部組件")]
        public Transform mainCamera;

        // ==========================================
        // 核心器官 (公開給 State 讀取)
        // ==========================================
        public EntityCore Core { get; private set; }
        public EntityMotor Motor { get; private set; }
        public AbilityRunner Runner { get; private set; }
        public PlayerInputReceiver Input { get; private set; }
        public PlayerContext Context { get; private set; }

        // ==========================================
        // 狀態機 (HFSM) 本體
        // ==========================================
        private StateMachine _fsm;

        private void Awake()
        {
            InitializeComponents();
            InitializeStateMachine();
        }

        private void Update()
        {
            UpdateContext();
            _fsm.OnLogic(); // 推進 HFSM Update
        }

        private void FixedUpdate()
        {
            // 1. 確保 HFSM 已經初始化
            if (_fsm == null) return;

            // 2. 取得當前狀態，並安全轉型為我們的 PlayerStateBase
            if (_fsm.ActiveState is PlayerStateBase currentState)
            {
                // 3. 呼叫我們自己寫的物理更新！(極致效能，沒有查字典的開銷)
                currentState.PhysicsUpdate();
            }
        }

        private void InitializeComponents()
        {
            Core = GetComponent<EntityCore>();
            Motor = GetComponent<EntityMotor>();
            Runner = GetComponent<AbilityRunner>();
            Input = GetComponent<PlayerInputReceiver>();
            
            if (mainCamera == null && Camera.main != null) mainCamera = Camera.main.transform;

            Context = new PlayerContext();
        }

        private void InitializeStateMachine()
        {
            _fsm = new StateMachine();

            // 1. 註冊子狀態 (把它們實例化並塞進去)
            _fsm.AddState("Grounded", new PlayerGroundedState(this));
            _fsm.AddState("Airborne", new PlayerAirborneState(this));

            // 2. 設定狀態切換條件
            _fsm.AddTransition("Grounded", "Airborne", transition => !Motor.IsGrounded);
            _fsm.AddTransition("Airborne", "Grounded", transition => Motor.IsGrounded);

            // 3. 啟動
            _fsm.SetStartState("Grounded");
            _fsm.Init();
        }

        private void UpdateContext()
        {
            Context.MoveDirection = Input.MoveInput;
            Context.WantsToJump = Input.JumpPressed;
            
            if (Input.AttackPressed) Context.SignalAttack();
        }

        public Vector3 GetCameraRelativeMoveDirection()
        {
            if (Context.MoveDirection == Vector2.zero) return Vector3.zero;

            Vector3 moveDir = new Vector3(Context.MoveDirection.x, 0f, Context.MoveDirection.y).normalized;
            float targetAngle = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg + mainCamera.eulerAngles.y;
            return Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
        }
    }
}