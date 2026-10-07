using System;

[Flags]
public enum EntityStateFlags
{
    None = 0,
    Normal = 1 << 0,
    Dashing = 1 << 1,     
    Invincible = 1 << 2,  // 通用的無敵標籤！
    Stunned = 1 << 3,     
    Dead = 1 << 4,        
    Airborne = 1 << 5,    
    Climbing = 1 << 6     
}