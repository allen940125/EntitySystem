using UnityEngine;
using UnityHFSM;

namespace GameFramework.Actors.TopDown2D
{
    [RequireComponent(typeof(EntityCore))]
    [RequireComponent(typeof(PlayerInputReceiver))]
    public class TopDownStateMachine : MonoBehaviour
    {
        [Header("設定檔")]
        public TopDownMovementSO movementData;

        [Header("視覺表現")]
        [Tooltip("用於 2D 衝刺 360 度翻滾旋轉的子物件 (Visual_Pivot)")]
        public Transform visualPivot;

        public EntityCore Core { get; private set; }
        public IEntityMotor Motor { get; private set; }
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
            // 直接取 2D 原始輸入映射到 XY 平面
            Vector2 rawInput = Input.RawMoveInput;
            Context.MoveDirection = new Vector3(rawInput.x, rawInput.y, 0f);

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
                Debug.LogError($"[{gameObject.name}] TopDownStateMachine 找不到實作 IEntityMotor 的組件！", this);
            }

            Input = GetComponent<PlayerInputReceiver>();
            AnimController = GetComponent<EntityAnimationController>();
            Context = new PlayerContext();
        }

        private void InitializeStateMachine()
        {
            _fsm = new StateMachine();

            _fsm.AddState("Locomotion", new TopDownLocomotionState(this));
            _fsm.SetStartState("Locomotion");
        }
    }
}