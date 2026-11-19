using System;
using UnityEngine;

namespace GameFramework.Actors
{
    [Serializable]
    public class PlayerAirborneData
    {
        [Header("基礎物理環境 (一般滯空)")]
        public MotorMovementProfile MotorProfile; // ★ 包含空中的微弱加速度、減速度、標準重力

        [field: SerializeField] public PlayerJumpData JumpData { get; private set; }
        [field: SerializeField] public PlayerFallData FallData { get; private set; }
        
        [field: SerializeField] public PlayerGlideData GlideData { get; private set; } 
    }

    [Serializable]
    public class PlayerGlideData
    {
        [Header("滑翔物理環境")]
        public MotorMovementProfile MotorProfile; // ★ 滑翔專屬的物理環境 (GravityMultiplier 調很低，速度調快)

        [Tooltip("滑翔時的最大下落速度 (通常由 GAS 在執行時強制限速)")]
        [Range(0f, 10f)] public float GlideFallSpeedLimit = 2f;
    }
}