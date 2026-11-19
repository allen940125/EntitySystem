using UnityEngine;

namespace GameFramework.Actors
{
    public class PlayerGroundedState : PlayerStateBase
    {
        private enum GroundPhase { None, Landing, Stopping }

        private GroundPhase _phase;
        private string _phaseAnim;        
        private float _lastSpeedForStop;
        private bool _wasRootedLastFrame;

        public PlayerGroundedState(Action3DStateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            base.OnEnter();
            Core.RuntimeData.AddState(EntityStateFlags.Grounded);

            // ★ Profile 驅動：注入陸地物理法則
            StateMachine.Motor.SetMovementProfile(StateMachine.movementData.GroundedData.MotorProfile);

            _wasRootedLastFrame = false;
            _phase              = GroundPhase.None;
            _phaseAnim          = null;

            var groundData = StateMachine.movementData.GroundedData;
            float fallSpeed = Context.LastFallSpeed;

            Vector3 hVel = new Vector3(StateMachine.Motor.CurrentVelocity.x, 0f, StateMachine.Motor.CurrentVelocity.z);
            float currentHorizontalSpeed = hVel.magnitude;
            bool isTryingToMove = Context.MoveDirection.sqrMagnitude > 0.01f;

            _lastSpeedForStop = currentHorizontalSpeed;

            bool isHeavyFall = fallSpeed < groundData.HeavyLandSpeedThreshold;
            bool isMediumFall = fallSpeed < groundData.MediumLandSpeedThreshold;
            bool isLightFall = fallSpeed < groundData.LightLandSpeedThreshold;

            if (isHeavyFall)
            {
                bool wantsToRoll = isTryingToMove || currentHorizontalSpeed > groundData.MediumStopSpeedThreshold;
                float angleDiff = isTryingToMove && currentHorizontalSpeed > 1f ? Vector3.Angle(hVel, Context.MoveDirection) : 0f;
                bool isReversing = angleDiff > 135f;

                if (wantsToRoll && !isReversing)
                {
                    Core.RuntimeData.AddTemporaryState(EntityStateFlags.Rooted, groundData.HeavyRollLockDuration);
                    StateMachine.Motor.EnableRootMotion = true;
                    
                    Vector3 rollDir = isTryingToMove ? Context.MoveDirection : hVel.normalized;
                    if (rollDir.sqrMagnitude > 0.01f)
                    {
                        // (如果有提供旋轉介面可以呼叫，不然就先針對 3D 馬達的 Transform 改向)
                        if (StateMachine.Motor is EntityMotor3D m3d) m3d.transform.forward = rollDir; 
                    }

                    StartPhase(GroundPhase.Landing, groundData.HeavyRollAnim, 0.1f);
                }
                else
                {
                    Core.RuntimeData.AddTemporaryState(EntityStateFlags.Rooted, groundData.HeavyLandLockDuration);
                    StartPhase(GroundPhase.Landing, groundData.HeavyLandAnim, 0.1f);
                }
            }
            else if (isMediumFall)
            {
                Core.RuntimeData.AddTemporaryState(EntityStateFlags.Rooted, 0.12f);
                StartPhase(GroundPhase.Landing, groundData.MediumLandAnim, 0.1f);
            }
            else if (!isTryingToMove && currentHorizontalSpeed > groundData.MediumStopSpeedThreshold)
            {
                if (currentHorizontalSpeed > groundData.HeavyStopSpeedThreshold)
                {
                    Core.RuntimeData.AddTemporaryState(EntityStateFlags.Rooted, groundData.HeavyStopLockDuration);
                    StateMachine.Motor.EnableRootMotion = true;
                    StartPhase(GroundPhase.Stopping, groundData.HeavyStopAnim, 0.1f);
                }
                else
                {
                    StartPhase(GroundPhase.Stopping, groundData.MediumStopAnim, 0.1f);
                }
                _lastSpeedForStop = 0f; 
            }
            else if (isTryingToMove && currentHorizontalSpeed > 0.5f)
            {
                StartPhase(GroundPhase.None, groundData.LocomotionAnim, 0.15f);
            }
            else if (isLightFall)
            {
                Core.RuntimeData.AddTemporaryState(EntityStateFlags.Rooted, 0.06f);
                StartPhase(GroundPhase.Landing, groundData.LightLandAnim, 0.1f);
            }
            else
            {
                StartPhase(GroundPhase.None, groundData.LocomotionAnim, 0.1f);
            }
        }

        public override void OnExit()
        {
            base.OnExit();
            Core.RuntimeData.RemoveState(EntityStateFlags.Grounded);
            Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
            Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
            Core.RuntimeData.RemoveState(EntityStateFlags.Walking);

            _phase     = GroundPhase.None;
            _phaseAnim = null;
            StateMachine.Motor.EnableRootMotion = false;
        }

        private void StartPhase(GroundPhase phase, string animName, float fade)
        {
            _phase     = phase;
            _phaseAnim = animName;
            StateMachine.AnimController.CrossFade(animName, fade);
        }

        public override void OnLogic()
        {
            var groundData  = StateMachine.movementData.GroundedData;
            bool isRootedNow = Core.RuntimeData.HasAnyState(EntityStateFlags.Rooted);
            bool isTryingToMove = Context.MoveDirection.sqrMagnitude > 0.01f;
            bool canMove = !Core.RuntimeData.HasAnyState(EntityStateFlags.Stunned | EntityStateFlags.Rooted | EntityStateFlags.Dead);

            if (_wasRootedLastFrame && !isRootedNow)
            {
                StateMachine.Motor.EnableRootMotion = false;
            }
            _wasRootedLastFrame = isRootedNow;

            if (_phase != GroundPhase.None && canMove)
            {
                if (isTryingToMove)
                    StartPhase(GroundPhase.None, groundData.LocomotionAnim, 0.15f);
                else if (StateMachine.AnimController.IsNonLoopingAnimationFinished(_phaseAnim))
                    StartPhase(GroundPhase.None, groundData.LocomotionAnim, 0.2f);
            }

            Vector3 hVel = new Vector3(StateMachine.Motor.CurrentVelocity.x, 0f, StateMachine.Motor.CurrentVelocity.z);
            float currentSpeed = hVel.magnitude;

            bool isStopping  = !isTryingToMove;
            float angleDiff  = isTryingToMove ? Vector3.Angle(hVel, Context.MoveDirection) : 0f;
            bool isReversing = isTryingToMove && angleDiff > 135f;

            if (canMove && _phase == GroundPhase.None && (isStopping || isReversing) && _lastSpeedForStop > groundData.MediumStopSpeedThreshold)
            {
                float stopRefSpeed = _lastSpeedForStop;
                _lastSpeedForStop  = 0f;           
                Context.LastHorizontalSpeed = stopRefSpeed;

                Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
                Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
                Core.RuntimeData.RemoveState(EntityStateFlags.Walking);

                if (stopRefSpeed > groundData.HeavyStopSpeedThreshold)
                {
                    Core.RuntimeData.AddTemporaryState(EntityStateFlags.Rooted, groundData.HeavyStopLockDuration);
                    StateMachine.Motor.EnableRootMotion = true;
                    StartPhase(GroundPhase.Stopping, groundData.HeavyStopAnim, 0.1f);
                }
                else
                {
                    StartPhase(GroundPhase.Stopping, groundData.MediumStopAnim, 0.1f);
                }
                return;
            }

            if (isTryingToMove && canMove)
            {
                _lastSpeedForStop = currentSpeed;
            }

            if (!isTryingToMove || !canMove)
            {
                Core.RuntimeData.RemoveState(EntityStateFlags.Moving);
                Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
                Core.RuntimeData.RemoveState(EntityStateFlags.Walking);
                return;
            }

            Core.RuntimeData.AddState(EntityStateFlags.Moving);

            if (StateMachine.Input.SprintHeld)
            {
                Core.RuntimeData.AddState(EntityStateFlags.Sprinting);
                Core.RuntimeData.RemoveState(EntityStateFlags.Walking);
            }
            else if (StateMachine.Input.CrouchToggled)
            {
                Core.RuntimeData.AddState(EntityStateFlags.Walking);
                Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
            }
            else
            {
                Core.RuntimeData.RemoveState(EntityStateFlags.Sprinting);
                Core.RuntimeData.RemoveState(EntityStateFlags.Walking);
            }
        }

        public override void PhysicsUpdate()
        {
            var groundData = StateMachine.movementData.GroundedData;

            // 定身狀態時，直接命令馬達煞車
            if (Core.RuntimeData.HasAnyState(EntityStateFlags.Rooted))
            {
                StateMachine.Motor.StopImmediately();
                return;
            }

            if (Core.RuntimeData.HasAnyState(EntityStateFlags.Dashing | EntityStateFlags.KnockedBack)) return;

            // ==========================================
            // ★ 核心結算：狀態機作為「翻譯官」，算出目標速度
            // ==========================================
    
            // 1. 取得最純淨的 RPG 基礎速度 (大腦算好的：包含基礎5.0 + 所有戰鬥Buff/Debuff)
            float baseRpgSpeed = Core.RuntimeData.MoveSpeed.Value;

            // 2. 結算玩家的「操作倍率」(跑/走)
            float actionMultiplier = 1f;
            if (Core.RuntimeData.HasAnyState(EntityStateFlags.Sprinting))
            {
                actionMultiplier = groundData.SprintSpeedMultiplier;
            }
            else if (Core.RuntimeData.HasAnyState(EntityStateFlags.Walking))
            {
                actionMultiplier = groundData.WalkSpeedMultiplier;
            }

            // 3. 結算微觀的「環境倍率」(斜坡減速)
            // 由於你的介面沒有直接開放角度，我們轉型拿一下 (這是允許的，因為 GroundedState 本來就高度依賴 3D 地形資訊)
            float slopeAngle = StateMachine.Motor is EntityMotor3D m3d ? m3d.CurrentGroundAngle : 0f;
            float slopeMultiplier = groundData.SlopeSpeedAngles.Evaluate(slopeAngle);

            // 4. 算出最終要餵給馬達的「目標速度」
            float targetSpeed = baseRpgSpeed * actionMultiplier * slopeMultiplier;

            // 5. 丟給馬達執行 (馬達內部會再乘上 Profile 裡面的大環境倍率)
            // 注意：記得確保你的 IEntityMotor 介面裡的 Move 方法已經加上了 targetSpeed 參數！
            StateMachine.Motor.Move(Context.MoveDirection, targetSpeed, true);
        }
    }
}