using UnityEngine;

namespace GameFramework.Actors
{
    [System.Serializable]
    public class MotorMovementProfile
    {
        [Header("對 RPG 屬性的修飾 (Modifiers)")]
        [Tooltip("在這個環境中，角色能發揮多少比例的最高速度？(平地=1.0, 水中=0.4)")]
        public float SpeedMultiplier = 1f;
        
        [Tooltip("這個環境的重力倍率 (平地=1.0, 水中=0.1)")]
        public float GravityMultiplier = 1f;

        // =====================================
        // 下面這些是「物理手感」，不歸 GAS 管，直接由這個 Profile 定義！
        // =====================================
        [Header("本環境的專屬手感 (Handling)")]
        
        [Tooltip("在這個環境中的起步加速度 (不吃角色屬性，冰地就設很低)")]
        public float Acceleration = 15f;
        
        [Tooltip("在這個環境中的煞車減速度 (不吃角色屬性，冰地就設為0.5)")]
        public float Deceleration = 15f;

        [Tooltip("轉向平滑時間 (水中/空中可以設長一點，轉身比較慢)")]
        public float TurnSmoothTime = 0.1f;

        [Header("環境機制開關")]
        public bool EnableHover = true; 
        public bool EnableSteepSlide = true;
        
        // ★ 新增：決定 Move() 是否接管 Y 軸輸入
        [Tooltip("false = 只控 X 軸 (橫向捲軸)；true = 同時控 XY 軸 (飛行 / Top-Down)")]
        public bool ControlVerticalAxis = false;
    }
}