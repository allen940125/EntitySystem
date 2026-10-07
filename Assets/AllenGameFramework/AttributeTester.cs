using System;
using UnityEngine;
using Sirenix.OdinInspector;

public class AttributeTester : MonoBehaviour
{
    [Header("目標依賴")]
    public EntityCore targetCore;
    public AbilityRunner targetRunner; // ★ 加入 Runner

    [Header("測試 Buff 設定")]
    public float buffValue = 0.5f;
    public ModifierType buffType = ModifierType.MultiplyBase;

    private void Awake()
    {
        targetCore = GetComponent<EntityCore>();
        targetRunner = GetComponent<AbilityRunner>();
    }

    [ContextMenu("★ 給予測試 Buff (Test Buff)")]
    public void ApplyTestBuff()
    {
        if (targetCore == null) return;
        
        var mod = new AttributeModifier(buffValue, buffType, this, "Debug Tool Buff");
        targetCore.RuntimeData.AttackPower.AddModifier(mod);
        
        Debug.Log($"上 Buff 啦！當前攻擊力變成：{targetCore.RuntimeData.AttackPower.Value}");
    }

    [ContextMenu("★ 移除我的測試 Buff (Remove Buff)")]
    public void RemoveTestBuff()
    {
        if (targetCore == null) return;
        
        targetCore.RuntimeData.AttackPower.RemoveAllModifiersFromSource(this);
        Debug.Log($"Buff 移除了！攻擊力恢復為：{targetCore.RuntimeData.AttackPower.Value}");
    }
    
    [Header("技能施放測試")]
    public AbilitySO testAbility; // ★ 放入你要測試的技能 (例如 Dash)
    
    // ★ 新增：測試技能按鈕
    [Button("發動測試技能", ButtonSizes.Large), GUIColor(0, 1, 0)]
    public void CastTestAbility()
    {
        if (targetRunner == null || testAbility == null) return;
        targetRunner.TryCastAbility(testAbility);
    }
}