using System;
using UnityEngine;

namespace GameFramework.Actors
{
    [Serializable]
    public class PlayerSwimmingData
    {
        [Header("水中移動參數")]
        [Tooltip("水中的加速度 (起步快慢)")]
        [Range(0f, 20f)] public float Acceleration = 3f;
        
        [Tooltip("水中的煞車力 (水阻，通常設很高)")]
        [Range(0f, 50f)] public float Deceleration = 20f;
        
        [field: Tooltip("水中的阻力倍率 (乘上 BaseMoveSpeed)")]
        [field: SerializeField] [field: Range(0f, 1f)] public float SpeedModifier { get; private set; } = 0.5f;
        
        [field: Tooltip("水中的下沉速度限制")]
        [field: SerializeField] [field: Range(0f, 5f)] public float MaxSinkSpeed { get; private set; } = 2f;
        
        [field: Tooltip("玩家在水中不按鍵時的預設浮力 (正值向上，負值向下)")]
        [field: SerializeField] public float BuoyancyForce { get; private set; } = 1f;
    }
}