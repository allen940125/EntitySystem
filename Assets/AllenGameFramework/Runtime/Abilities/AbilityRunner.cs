using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EntityCore))]
public class AbilityRunner : MonoBehaviour
{
    [Header("核心依賴 (必填)")]
    public EntityCore Core;
    public Animator Anim;
    public Rigidbody RB;

    // 記錄這個角色每個技能的「下一次可用時間」(冷卻)
    private Dictionary<AbilitySO, float> _nextAvailableTimes = new Dictionary<AbilitySO, float>();
    
    // ★ 新增：記錄「正在執行中」的技能，以及它的「結束時間」
    private Dictionary<AbilitySO, float> _activeAbilities = new Dictionary<AbilitySO, float>();
    
    // 用來暫存要結束的技能 (避免在 foreach 迴圈裡直接修改 Dictionary 導致報錯)
    private List<AbilitySO> _abilitiesToEnd = new List<AbilitySO>();

    private void Awake()
    {
        if (Core == null) Core = GetComponent<EntityCore>();
        if (Anim == null) Anim = GetComponentInChildren<Animator>();
        if (RB == null) RB = GetComponent<Rigidbody>();
    }

    // ★ 新增：在 Update 巡邏，幫有 Duration 的技能倒數計時
    private void Update()
    {
        if (_activeAbilities.Count == 0) return;

        _abilitiesToEnd.Clear();

        foreach (var kvp in _activeAbilities)
        {
            if (Time.time >= kvp.Value)
            {
                _abilitiesToEnd.Add(kvp.Key);
            }
        }

        // 時間到的技能，統一呼叫結束
        foreach (var ability in _abilitiesToEnd)
        {
            StopAbility(ability);
        }
    }

    public void TryCastAbility(AbilitySO ability)
    {
        if (ability == null) return;

        // 1. 攔截：如果技能已經在執行中，就不重複施放 (防止連按 BUG)
        if (_activeAbilities.ContainsKey(ability)) return;

        // 2. 攔截：檢查冷卻時間
        if (IsOnCooldown(ability)) return;

        // 3. 攔截：交給 SO 檢查 Tag 與體力條件
        if (ability.CanActivate(this))
        {
            // 4. 正式施放
            ability.Activate(this);

            // 5. 記錄冷卻時間
            if (ability.cooldownTime > 0f)
            {
                _nextAvailableTimes[ability] = Time.time + ability.cooldownTime;
            }

            // ★ 6. 如果這個技能有持續時間，加入「執行中名單」，讓 Update 幫忙倒數
            if (ability.duration > 0f)
            {
                _activeAbilities[ability] = Time.time + ability.duration;
            }
        }
        else
        {
            // Debug.Log($"<color=grey>[Ability] 無法施放 {ability.abilityName} (資源不足或 Tag 被擋)</color>");
        }
    }

    // ★ 新增：強制結束某個技能 (可以由 Update 時間到自動呼叫，也可以由動畫事件手動呼叫)
    public void StopAbility(AbilitySO ability)
    {
        if (ability == null) return;

        // 確保它真的在執行中
        if (_activeAbilities.ContainsKey(ability))
        {
            ability.EndAbility(this);            // 呼叫 SO 裡面的清理邏輯 (如拔掉 Tag)
            _activeAbilities.Remove(ability);    // 從執行中名單剔除
        }
    }

    public bool IsOnCooldown(AbilitySO ability)
    {
        if (_nextAvailableTimes.TryGetValue(ability, out float nextTime))
        {
            return Time.time < nextTime;
        }
        return false;
    }

    public float GetRemainingCooldown(AbilitySO ability)
    {
        if (_nextAvailableTimes.TryGetValue(ability, out float nextTime))
        {
            float remaining = nextTime - Time.time;
            return remaining > 0f ? remaining : 0f;
        }
        return 0f;
    }
}