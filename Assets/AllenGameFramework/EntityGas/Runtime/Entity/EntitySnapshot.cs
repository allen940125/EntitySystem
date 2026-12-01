using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 純資料快照 (Memento)：用於「跨場景狀態轉移」與「外部存檔系統對接」。
/// 不包含任何 GameObject、ScriptableObject 或事件引用，可安全存放於記憶體或透過任意序列化器 (JsonUtility / Newtonsoft / EasySave) 轉存。
/// </summary>
[Serializable]
public class EntitySnapshot
{
    [Header("藍圖識別 (供外部存檔系統索引對應的 EntityBlueprintSO)")]
    public string blueprintId;

    [Header("核心即時狀態")]
    public float currentHealth;

    [Header("核心基礎屬性 (保留升級 / 道具永久成長，不含暫時性 Buff Modifier)")]
    public bool hasBaseAttributes;
    public float baseMaxHealth;
    public float baseAttackPower;
    public float baseDefense;
    public float baseCritRate;
    public float baseCritMultiplier;
    public float baseMoveSpeed;
    public float baseDamageInvincibilityDuration;

    [Header("擴充特徵狀態清單 (僅收錄實作 IPersistableTrait 的特徵)")]
    public List<TraitSnapshotEntry> traits = new List<TraitSnapshotEntry>();

    /// <summary>
    /// 依特徵唯一鍵值查詢快照內的序列化資料。
    /// </summary>
    public bool TryGetTraitState(string key, out string stateJson)
    {
        if (!string.IsNullOrEmpty(key) && traits != null)
        {
            for (int i = 0; i < traits.Count; i++)
            {
                if (traits[i].key == key)
                {
                    stateJson = traits[i].stateJson;
                    return true;
                }
            }
        }

        stateJson = null;
        return false;
    }

    /// <summary>
    /// 便利方法：使用 Unity 內建零依賴 JsonUtility 轉為 JSON 字串。
    /// (外部存檔系統亦可直接序列化整個 EntitySnapshot 物件)
    /// </summary>
    public string ToJson(bool prettyPrint = false)
    {
        return JsonUtility.ToJson(this, prettyPrint);
    }

    /// <summary>
    /// 便利方法：從 JSON 字串還原為 EntitySnapshot 資料包。
    /// </summary>
    public static EntitySnapshot FromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        return JsonUtility.FromJson<EntitySnapshot>(json);
    }
}

/// <summary>
/// 單一 EntityTrait 的鍵值快照項目 (使用 Struct + List 確保相容所有序列化框架與 Inspector 檢視)。
/// </summary>
[Serializable]
public struct TraitSnapshotEntry
{
    public string key;
    public string stateJson;
}

/// <summary>
/// 選配持久化介面：任何希望參與「跨場景保留」或「存讀檔」的 EntityTrait 實作此介面即可自動納管。
/// 純執行期特徵 (如 RuntimeAnchorTrait) 無須實作，系統將自動略過。
/// </summary>
public interface IPersistableTrait
{
    /// <summary>
    /// 該特徵的固定識別鍵值 (建議使用固定字串如 "Stamina"，避免重構改類名後舊存檔失效)。
    /// </summary>
    string TraitKey { get; }

    /// <summary>
    /// 將需要保留的即時數值打包為字串 (例如透過 JsonUtility.ToJson 轉出內部小結構)。
    /// </summary>
    string CaptureStateJson();

    /// <summary>
    /// 接收快照字串並還原內部數值 (還原後可在此觸發相關 UI 更新事件)。
    /// </summary>
    void RestoreStateJson(string stateJson);
}
