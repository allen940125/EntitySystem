using System;

[Flags]
public enum EntityStateFlags
{
    None = 0,
    Normal = 1 << 0,
    
    // --- 物理與運動狀態 (Locomotion) ---
    Moving = 1 << 1,      // 正在移動 (可供動畫機讀取)
    Sprinting = 1 << 2,   // 正在奔跑
    Airborne = 1 << 3,    // 在空中
    
    // --- 動作狀態 (Action) ---
    Dashing = 1 << 4,     // 墊步/衝刺
    Sliding = 1 << 5,     // 滑鏟
    Rolling = 1 << 6,     // 翻滾
    Attacking = 1 << 7,   // 正在攻擊
    Blocking = 1 << 8,    // 正在格擋
    
    // --- 權限與異常狀態 (Status/Debuff) ---
    Invincible = 1 << 9,  // 無敵
    Stunned = 1 << 10,    // 暈眩 (完全不能動)
    Rooted = 1 << 11,     // 定身 (不能走，但可能可以攻擊)
    Silenced = 1 << 12,   // 沉默 (不能放技能)
    Dead = 1 << 13        // 死亡
}