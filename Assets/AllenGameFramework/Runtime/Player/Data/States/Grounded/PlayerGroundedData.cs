using System;
using UnityEngine;

namespace GameFramework.Actors
{
    [Serializable]
    public class PlayerGroundedData
    {
        [Header("基礎速度與加速度")]
        [Tooltip("底層基礎走路速度")]
        [Range(0f, 25f)] public float BaseMoveSpeed = 5f;
        
        [Tooltip("從 0 加速到目標速度的快慢 (數值越大加速越快)")]
        [Range(0.1f, 50f)] public float Acceleration = 10f;
        
        [Tooltip("放開方向鍵時，煞車的快慢 (急停手感)")]
        [Range(0.1f, 50f)] public float Deceleration = 15f;

        [Header("斜坡設定 (Slope)")]
        [Tooltip("射線偵測下坡的距離 (避免下坡飛天)")]
        [Range(0f, 5f)] public float GroundToFallRayDistance = 1f;
        
        [Tooltip("根據斜坡角度影響速度的曲線 (上坡減速，下坡加速)")]
        public AnimationCurve SlopeSpeedAngles;

        [Header("轉向設定")]
        public PlayerRotationData RotationData;
    }
}