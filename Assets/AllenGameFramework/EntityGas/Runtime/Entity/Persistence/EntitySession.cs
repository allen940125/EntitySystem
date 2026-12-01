using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 跨場景與持久化儲存後端介面 (Strategy / Provider Pattern)。
/// UPM 預設提供內建記憶體實作 (InMemoryEntitySnapshotStore) 達到開箱即用；
/// 當其他專案有自己的 GameManager 或 SaveManager 時，可實作此介面並透過 EntitySession.SetStore() 無痛接管。
/// </summary>
public interface IEntitySnapshotStore
{
    void Save(string entityKey, EntitySnapshot snapshot);
    bool TryGet(string entityKey, out EntitySnapshot snapshot);
    bool Remove(string entityKey);
    void ClearAll();
}

/// <summary>
/// 單筆實體鍵值紀錄 (供整包 Session 匯出給外部存檔系統序列化使用)。
/// </summary>
[Serializable]
public struct EntitySnapshotRecord
{
    public string entityKey;
    public EntitySnapshot snapshot;
}

/// <summary>
/// 整包跨場景快取的純資料結構 (外部 SaveManager 可一行轉 JSON 存檔，無須實作介面也能對接)。
/// </summary>
[Serializable]
public class EntitySessionData
{
    public List<EntitySnapshotRecord> records = new List<EntitySnapshotRecord>();

    public string ToJson(bool prettyPrint = false) => JsonUtility.ToJson(this, prettyPrint);

    public static EntitySessionData FromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        return JsonUtility.FromJson<EntitySessionData>(json);
    }
}

/// <summary>
/// UPM 內建預設的純記憶體快照倉庫 (不依賴場景物件、不需 DontDestroyOnLoad)。
/// </summary>
public class InMemoryEntitySnapshotStore : IEntitySnapshotStore
{
    private readonly Dictionary<string, EntitySnapshot> _snapshots = new Dictionary<string, EntitySnapshot>();

    public void Save(string entityKey, EntitySnapshot snapshot)
    {
        if (string.IsNullOrEmpty(entityKey) || snapshot == null) return;
        _snapshots[entityKey] = snapshot;
    }

    public bool TryGet(string entityKey, out EntitySnapshot snapshot)
    {
        if (string.IsNullOrEmpty(entityKey))
        {
            snapshot = null;
            return false;
        }
        return _snapshots.TryGetValue(entityKey, out snapshot);
    }

    public bool Remove(string entityKey)
    {
        if (string.IsNullOrEmpty(entityKey)) return false;
        return _snapshots.Remove(entityKey);
    }

    public void ClearAll()
    {
        _snapshots.Clear();
    }

    public EntitySessionData ExportData()
    {
        var data = new EntitySessionData();
        foreach (var kvp in _snapshots)
        {
            data.records.Add(new EntitySnapshotRecord
            {
                entityKey = kvp.Key,
                snapshot = kvp.Value
            });
        }
        return data;
    }

    public void ImportData(EntitySessionData data, bool clearExisting = true)
    {
        if (clearExisting) _snapshots.Clear();
        if (data == null || data.records == null) return;

        for (int i = 0; i < data.records.Count; i++)
        {
            var record = data.records[i];
            if (!string.IsNullOrEmpty(record.entityKey) && record.snapshot != null)
            {
                _snapshots[record.entityKey] = record.snapshot;
            }
        }
    }
}

/// <summary>
/// 實體跨場景狀態中轉中心 (開箱即用，同時支援外部 SaveManager / GameManager 替換或匯出入)。
/// </summary>
public static class EntitySession
{
    private static InMemoryEntitySnapshotStore _defaultStore = new InMemoryEntitySnapshotStore();
    private static IEntitySnapshotStore _currentStore = _defaultStore;

    // 追蹤當前場上活躍的持久化代理組件，支援一鍵擷取全隊與 Additive 載入交接
    private static readonly Dictionary<string, EntityPersistenceAgent> _activeAgents = new Dictionary<string, EntityPersistenceAgent>();
    private static bool _isApplicationQuitting;

    public static bool IsApplicationQuitting => _isApplicationQuitting;

    /// <summary>
    /// 當前生效的快照倉庫 (預設為內建記憶體倉庫)。
    /// </summary>
    public static IEntitySnapshotStore CurrentStore => _currentStore;

    /// <summary>
    /// 支援關閉 Domain Reload (Enter Play Mode Options) 的專案，確保每次進 Play Mode 狀態乾淨重置。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _defaultStore = new InMemoryEntitySnapshotStore();
        _currentStore = _defaultStore;
        _activeAgents.Clear();
        _isApplicationQuitting = false;

        Application.quitting -= OnApplicationQuitting;
        Application.quitting += OnApplicationQuitting;
    }

    private static void OnApplicationQuitting()
    {
        _isApplicationQuitting = true;
    }

    // ==========================================
    // 外部專案接管 API (給自訂 GameManager / SaveManager 使用)
    // ==========================================

    /// <summary>
    /// 將底層儲存後端替換為外部專案自己的 SaveManager 或 GameManager。
    /// 替換後，場上所有 EntityPersistenceAgent 的跨場景讀寫都會自動導向自訂倉庫。
    /// </summary>
    public static void SetStore(IEntitySnapshotStore customStore, bool migrateDefaultData = true)
    {
        if (customStore == null)
        {
            Debug.LogWarning("[EntitySession] 傳入的 customStore 為空，維持原倉庫設定。");
            return;
        }

        if (migrateDefaultData && ReferenceEquals(_currentStore, _defaultStore))
        {
            var existing = _defaultStore.ExportData();
            for (int i = 0; i < existing.records.Count; i++)
            {
                customStore.Save(existing.records[i].entityKey, existing.records[i].snapshot);
            }
        }

        _currentStore = customStore;
    }

    /// <summary>
    /// 恢復使用 UPM 內建的預設記憶體倉庫。
    /// </summary>
    public static void ResetToDefaultStore()
    {
        _currentStore = _defaultStore;
    }

    // ==========================================
    // 基礎存取 API
    // ==========================================

    public static void Save(string entityKey, EntitySnapshot snapshot) => _currentStore.Save(entityKey, snapshot);

    public static bool TryGet(string entityKey, out EntitySnapshot snapshot) => _currentStore.TryGet(entityKey, out snapshot);

    public static bool Remove(string entityKey) => _currentStore.Remove(entityKey);

    /// <summary>
    /// 清空所有跨場景快取紀錄 (例如：退回主選單、重新開始新局時呼叫)。
    /// </summary>
    public static void ClearAll() => _currentStore.ClearAll();

    // ==========================================
    // 場上活躍角色管理與整包匯出入 (供傳送門 / 存檔點一鍵呼叫)
    // ==========================================

    /// <summary>
    /// 將目前場景中所有掛有 EntityPersistenceAgent 的活躍角色狀態一鍵寫入倉庫。
    /// (適合在傳送門切場景前，或玩家觸碰營火存檔點時呼叫)
    /// </summary>
    public static void CaptureAllActive(bool includeBaseAttributes = true)
    {
        foreach (var kvp in _activeAgents)
        {
            if (kvp.Value != null)
            {
                kvp.Value.SaveToSession(includeBaseAttributes);
            }
        }
    }

    /// <summary>
    /// 匯出內建倉庫的所有角色快照資料包 (供外部 SaveManager 不實作介面時，也能一行轉 JSON 寫入硬碟)。
    /// </summary>
    public static EntitySessionData ExportSessionData(bool captureActiveFirst = true)
    {
        if (captureActiveFirst)
        {
            CaptureAllActive();
        }

        if (_currentStore is InMemoryEntitySnapshotStore memoryStore)
        {
            return memoryStore.ExportData();
        }

        Debug.LogWarning("[EntitySession] 目前已替換為自訂 IEntitySnapshotStore，請直接由您的自訂倉庫處理匯出。");
        return new EntitySessionData();
    }

    /// <summary>
    /// 將外部存檔讀出的資料包匯入內建倉庫 (匯入後載入場景，角色即會自動套用存檔狀態)。
    /// </summary>
    public static void ImportSessionData(EntitySessionData data, bool clearExisting = true)
    {
        if (_currentStore is InMemoryEntitySnapshotStore memoryStore)
        {
            memoryStore.ImportData(data, clearExisting);
            return;
        }

        if (clearExisting) _currentStore.ClearAll();
        if (data?.records == null) return;

        for (int i = 0; i < data.records.Count; i++)
        {
            _currentStore.Save(data.records[i].entityKey, data.records[i].snapshot);
        }
    }

    // 供 EntityPersistenceAgent 內部註冊生命週期與支援 Additive 換場交接
    internal static bool TryGetActiveAgent(string entityKey, out EntityPersistenceAgent agent)
    {
        if (string.IsNullOrEmpty(entityKey))
        {
            agent = null;
            return false;
        }
        return _activeAgents.TryGetValue(entityKey, out agent) && agent != null;
    }

    internal static void RegisterAgent(string entityKey, EntityPersistenceAgent agent)
    {
        if (string.IsNullOrEmpty(entityKey) || agent == null) return;
        _activeAgents[entityKey] = agent;
    }

    internal static void UnregisterAgent(string entityKey, EntityPersistenceAgent agent)
    {
        if (string.IsNullOrEmpty(entityKey)) return;
        if (_activeAgents.TryGetValue(entityKey, out var current) && current == agent)
        {
            _activeAgents.Remove(entityKey);
        }
    }
}
