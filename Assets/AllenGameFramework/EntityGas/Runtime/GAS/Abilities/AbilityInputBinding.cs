// AbilityInputSlot.cs
using System;
using UnityEngine;

namespace GameFramework.Actors
{
    public enum AbilityInputSlot
    {
        // --- 基礎動作 (直接對標你現有的 PlayerInputReceiver) ---
        Jump,            // 對應 OnJump：陸地跳躍、空中滑翔、水中上浮
        PrimaryAction,   // 對應 OnAttack：普攻、射擊、2D 攻擊
        SecondaryAction, // 對應 OnChargedAttack：重擊、蓄力、開鏡瞄準 (ADS)
        Dash,            // 對應 OnDash：3D 衝刺、水中衝刺、2D 360度衝刺
        Roll,            // 對應 OnRoll：翻滾、閃避 (若未來與 Dash 同鍵位可刪除)

        // --- 預留擴充槽位 (應對後續技能、道具或互動) ---
        Interact,        // 互動、拾取、換彈
        Skill1,          // 主動技能 1 (例如 Q)
        Skill2,          // 主動技能 2 (例如 E)
        Ultimate         // 大招 / 特殊技 (例如 R)
    }

    public interface IAbilityInputSource
    {
        event Action<AbilityInputSlot> OnAbilityPressed;
        event Action<AbilityInputSlot> OnAbilityReleased;
    }

    [Serializable]
    public struct AbilityInputBinding
    {
        public AbilityInputSlot inputSlot;
        public AbilitySO ability;
        [Tooltip("放開按鍵時是否自動結束技能（例如蓄力、滑翔）")]
        public bool stopOnRelease;
    }
}