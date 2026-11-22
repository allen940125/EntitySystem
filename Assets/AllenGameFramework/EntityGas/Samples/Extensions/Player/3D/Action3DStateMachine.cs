using UnityEngine;
using UnityHFSM;

namespace GameFramework.Actors
{
    [RequireComponent(typeof(EntityCore))]
    // ★ 刪除 [RequireComponent(typeof(EntityMotor))]
    [RequireComponent(typeof(AbilityRunner))]
    [RequireComponent(typeof(PlayerInputReceiver))]
    public class Action3DStateMachine : MonoBehaviour
    {
        [Header("設定檔")]
        public Action3DMovementSO movementData; 
        //
        // [Header("★ 主動技能配置 (GAS)")]
        // public AbilitySO jumpAbility;
        // public AbilitySO dashAbility;
        // public AbilitySO attackAbility;
        //
        // [Header("★ 空中專屬技能 (GAS)")] 
        // public AbilitySO glideAbility;
        //
        // [Header("★ 水中專屬技能 (GAS)")]
        // public AbilitySO swimFlapAbility;
        // public AbilitySO waterDashAbility;
        
        // ==========================================
        // 核心器官 (公開給 State 讀取)
        // ==========================================
        public EntityCore Core { get; private set; }
        
        // ★ 修改：依賴介面，而非 EntityMotor3D
        public IEntityMotor Motor { get; private set; }
        
        public AbilityRunner Runner { get; private set; }
        public PlayerInputReceiver Input { get; private set; }
        public PlayerContext Context { get; private set; }

        public EntityAnimationController AnimController { get; private set; }
        
        private StateMachine _fsm;

        private void Awake()
        {
            InitializeComponents();
            InitializeStateMachine();
        }
        
        private void Start() 
        {
            if (_fsm != null) _fsm.Init(); 
        }

        private void Update()
        {
            Context.MoveDirection = Input.WorldMoveDirection;
            
            // if (Input.JumpTriggered) 
            // {
            //     if (Motor.IsInWater)
            //         Runner.TryCastAbility(swimFlapAbility);
            //     else if (!Motor.IsGrounded)
            //         Runner.TryCastAbility(glideAbility);
            //     else
            //         Runner.TryCastAbility(jumpAbility);
            // }
            //
            // if (!Input.JumpHeld)
            // {
            //     Runner.StopAbility(jumpAbility);
            // }
            //
            // if (Input.DashTriggered) 
            // {
            //     if (Motor.IsInWater)
            //         Runner.TryCastAbility(waterDashAbility);
            //     else
            //         Runner.TryCastAbility(dashAbility);
            // }
            //
            // if (Input.AttackTriggered) 
            // {
            //     Runner.TryCastAbility(attackAbility);
            // }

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
            
            // ★ 修改：使用 GetComponent<IEntityMotor>() 動態抓取介面
            Motor = GetComponent<IEntityMotor>();
            if (Motor == null)
            {
                Debug.LogError($"[{gameObject.name}] PlayerStateMachine 找不到實作 IEntityMotor 的組件！");
            }

            Runner = GetComponent<AbilityRunner>();
            Input = GetComponent<PlayerInputReceiver>();
            AnimController = GetComponent<EntityAnimationController>();
            Context = new PlayerContext();
        }

        private void InitializeStateMachine()
        {
            _fsm = new StateMachine();

            _fsm.AddState("Grounded", new PlayerGroundedState(this));
            _fsm.AddState("Airborne", new PlayerAirborneState(this));
            _fsm.AddState("Swimming", new PlayerSwimmingState(this));

            // ★ 因為 IEntityMotor 已經有了 IsGrounded 與 IsInWater，這裡的 Lambda 判斷式完全不用改
            _fsm.AddTransition("Grounded", "Airborne", t => !Motor.IsGrounded && !Motor.IsInWater);
            _fsm.AddTransition("Airborne", "Grounded", t => Motor.IsGrounded && !Motor.IsInWater);
            
            _fsm.AddTransitionFromAny(new Transition("", "Swimming", t => Motor.IsInWater));
            _fsm.AddTransition("Swimming", "Grounded", t => !Motor.IsInWater && Motor.IsGrounded);
            _fsm.AddTransition("Swimming", "Airborne", t => !Motor.IsInWater && !Motor.IsGrounded);

            _fsm.SetStartState("Grounded");
        }
    }
}