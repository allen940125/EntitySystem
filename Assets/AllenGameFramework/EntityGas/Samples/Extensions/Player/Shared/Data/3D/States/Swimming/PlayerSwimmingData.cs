using System;
using UnityEngine;

namespace GameFramework.Actors
{
    [Serializable]
    public class PlayerSwimmingData
    {
        [Header("基礎物理環境")]
        public MotorMovementProfile MotorProfile; // ★ 水中的加速度、減速度、基礎水阻力(GravityMultiplier)

        // ==========================================
        // Gameplay 操作倍率
        // ==========================================
        [Header("水中移動倍率 基於最終速度疊加上去的")]
        [Range(0f, 2f)] public float SprintSpeedModifier = 1.5f;

        // ==========================================
        // 水中特有物理設定 (由 State 結算)
        // ==========================================
        [Header("水中專屬機制")]
        [Tooltip("水中最大下沉速度")]
        [Range(0f, 5f)] public float MaxSinkSpeed = 2f;

        [Tooltip("浮力，正值向上")]
        public float BuoyancyForce = 1f;
        
        // ==========================================
        // 動畫名稱設定 (完全保留)
        // ==========================================
        [Header("動畫設定")]
        public string SurfaceSwimAnim = "Swim_Surface";
        public string UnderwaterSwimAnim = "Swim_Underwater";
    }
}