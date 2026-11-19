using UnityEngine;

namespace GameFramework.Actors
{
    public interface IEntityMotor
    {
        Vector3 CurrentVelocity { get; }
        bool IsGrounded { get; }
        bool IsInWater { get; }
        bool IsUnderwater { get; }
        float FallVelocityAtLand { get; }
        bool EnableRootMotion { get; set; }
        
        void SetMovementProfile(MotorMovementProfile profile);
        void Move(Vector3 moveIntent, float targetSpeed, bool faceDirection = true);
        
        // 用於：跳躍、衝刺 (主動行為)
        void OverwriteVelocity(Vector3 newVelocity);
        
        // 用於：擊退、爆炸、彈簧床 (外部被動受力)
        void ApplyImpulse(Vector3 forceVector);
        
        void StopImmediately();
        void ApplyRootMotion(Vector3 deltaPosition, Quaternion deltaRotation);
        void ForceUnground(float duration = 0.2f);
    }
}