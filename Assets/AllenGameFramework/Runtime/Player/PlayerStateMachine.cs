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
        
        [Header("★ 主動技能配置 (GAS)")]
        public AbilitySO jumpAbility;
        public AbilitySO dashAbility;
        public AbilitySO attackAbility;

        [Header("★ 空中專屬技能 (GAS)")] 
        public AbilitySO glideAbility;
        
        [Header("★ 水中專屬技能 (GAS)")]
        public AbilitySO swimFlapAbility;    // 水中按空白鍵向上游 (踩水)
        public AbilitySO waterDashAbility;   // 水中按 Shift 衝刺
        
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

        private StateMachine _fsm;

        private void Awake()
        {
            InitializeComponents();
            InitializeStateMachine();
        }

        private void Update()
        {
            Context.MoveDirection = Input.MoveInput;
            
            // ★ 輸入分流：根據 Motor 判定當前環境，施放對應的技能
            // 瞬發技能 (跳躍、切換滑翔) 用 Triggered
            if (Input.JumpTriggered) 
            {
                if (Motor.IsInWater)
                    Runner.TryCastAbility(swimFlapAbility);
                else if (!Motor.IsGrounded)
                    Runner.TryCastAbility(glideAbility);
                else
                    Runner.TryCastAbility(jumpAbility);
            }

            // 衝刺用 Triggered
            if (Input.DashTriggered) 
            {
                if (Motor.IsInWater)
                    Runner.TryCastAbility(waterDashAbility);
                else
                    Runner.TryCastAbility(dashAbility);
            }

            // 攻擊用 Triggered
            if (Input.AttackTriggered) 
            {
                Runner.TryCastAbility(attackAbility);
            }

            _fsm.OnLogic(); 
        }

        private void FixedUpdate()
        {
            if (_fsm == null) return;

            if (_fsm.ActiveState is PlayerStateBase currentState)
            {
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

            // 1. 註冊狀態
            _fsm.AddState("Grounded", new PlayerGroundedState(this));
            _fsm.AddState("Airborne", new PlayerAirborneState(this));
            _fsm.AddState("Swimming", new PlayerSwimmingState(this));

            // 2. 設定轉換條件 (加入 !Motor.IsInWater 避免邏輯衝突)
            _fsm.AddTransition("Grounded", "Airborne", t => !Motor.IsGrounded && !Motor.IsInWater);
            _fsm.AddTransition("Airborne", "Grounded", t => Motor.IsGrounded && !Motor.IsInWater);
            
            // 3. 水中切換邏輯
            _fsm.AddTransitionFromAny(new Transition("", "Swimming", t => Motor.IsInWater));
            _fsm.AddTransition("Swimming", "Grounded", t => !Motor.IsInWater && Motor.IsGrounded);
            _fsm.AddTransition("Swimming", "Airborne", t => !Motor.IsInWater && !Motor.IsGrounded);

            _fsm.SetStartState("Grounded");
            _fsm.Init();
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