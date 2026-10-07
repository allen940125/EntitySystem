using UnityHFSM;

namespace GameFramework.Actors
{
    public class PlayerStateBase : State
    {
        protected PlayerStateMachine StateMachine;
        protected EntityCore Core => StateMachine.Core;
        protected EntityMotor Motor => StateMachine.Motor;
        protected AbilityRunner Runner => StateMachine.Runner;
        protected PlayerInputReceiver Input => StateMachine.Input;
        protected PlayerContext Context => StateMachine.Context;

        public PlayerStateBase(PlayerStateMachine stateMachine)
        {
            StateMachine = stateMachine;
        }
        
        // ==========================================
        // ★ 你自己定義的物理更新接口，乾淨俐落！
        // ==========================================
        public virtual void PhysicsUpdate() 
        { 
            // 預設什麼都不做，讓子類別覆寫
        }
    }
}