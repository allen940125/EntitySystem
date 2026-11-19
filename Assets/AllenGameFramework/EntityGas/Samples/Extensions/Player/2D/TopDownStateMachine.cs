using UnityEngine;
using UnityHFSM;

namespace GameFramework.Actors.TopDown2D
{
    [RequireComponent(typeof(EntityCore))]
    [RequireComponent(typeof(AbilityRunner))]
    [RequireComponent(typeof(PlayerInputReceiver))]
    public class TopDownStateMachine : MonoBehaviour
    {
        [Header("設定檔")]
        public TopDownMovementSO movementData;

        [Header("主動技能配置 (GAS)")]
        public AbilitySO dashAbility;
        public AbilitySO attackAbility;

        public EntityCore Core { get; private set; }
        public IEntityMotor Motor { get; private set; }
        public AbilityRunner Runner { get; private set; }
        public PlayerInputReceiver Input { get; private set; }
        public EntityAnimationController AnimController { get; private set; }
        public PlayerContext Context { get; private set; }

        private StateMachine _fsm;

        private void Awake()
        {
            InitializeComponents();
            InitializeStateMachine();
        }

        private void Start()
        {
            _fsm?.Init();
        }

        private void Update()
        {
            // ★ 關鍵：直接取 2D 原始輸入映射到 XY 平面，避免吃進 3D 相機的 XZ 轉換
            // (請將 Input.RawMoveInput 替換成你 PlayerInputReceiver 實際公開的 Vector2 屬性名稱)
            Vector2 rawInput = Input.RawMoveInput; 
            Context.MoveDirection = new Vector3(rawInput.x, rawInput.y, 0f);

            if (Input.DashTriggered && dashAbility != null)
            {
                Runner.TryCastAbility(dashAbility);
            }

            if (Input.AttackTriggered && attackAbility != null)
            {
                Runner.TryCastAbility(attackAbility);
            }

            _fsm.OnLogic();
        }

        private void FixedUpdate()
        {
            if (_fsm?.ActiveState is TopDownStateBase currentState)
            {
                currentState.PhysicsUpdate();
            }
        }

        private void InitializeComponents()
        {
            Core = GetComponent<EntityCore>();
            Motor = GetComponent<IEntityMotor>();
            if (Motor == null)
            {
                Debug.LogError($"[{gameObject.name}] TopDownStateMachine 找不到實作 IEntityMotor 的組件！");
            }

            Runner = GetComponent<AbilityRunner>();
            Input = GetComponent<PlayerInputReceiver>();
            AnimController = GetComponent<EntityAnimationController>();
            Context = new PlayerContext();
        }

        private void InitializeStateMachine()
        {
            _fsm = new StateMachine();

            _fsm.AddState("Locomotion", new TopDownLocomotionState(this));
            
            // 未來如果有「死亡狀態」或「硬直專屬狀態」，直接在此擴充 AddState 與 AddTransition 即可
            _fsm.SetStartState("Locomotion");
        }
    }
}