using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerAirborneState : PlayerStateBase
    {
        public PlayerAirborneState(PlayerStateMachine sm) : base(sm) { }

        public override void OnLogic()
        {
            base.OnLogic();
            // 空中可以施放特定的空中技能 (例如二段跳、空中衝刺)
            // if (Input.DashPressed) Runner.TryCastAbility(StateMachine.airDashAbility);
        }

        public override void PhysicsUpdate()
        {
            Vector3 moveDir = StateMachine.GetCameraRelativeMoveDirection();
            
            // 空中移動速度：讀取黑板真實速度，再乘上企劃設定的空中削弱倍率
            float currentSpeed = Core.RuntimeData.MoveSpeed.Value;
            float airSpeedMultiplier = StateMachine.movementData.AirborneData.JumpData.SpeedModifier;

            // 呼叫馬達
            Motor.Move(moveDir, currentSpeed * airSpeedMultiplier, true);
        }
    }
}