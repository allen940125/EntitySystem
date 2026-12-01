using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 開箱即用的角色跨場景狀態保留組件。
/// 掛在需要跨場景記住血量/數值的角色 Prefab 上 (如主角、夥伴)，無須自建管理器即可運作；
/// 未來若外部專案透過 EntitySession.SetStore() 注入自訂 SaveManager / GameManager，此組件亦完全無須拆卸或修改。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(EntityCore))]
public class EntityPersistenceAgent : MonoBehaviour
{
    [Header("身分識別")]
    [Tooltip("此角色在跨場景與存檔倉庫中的唯一識別鍵 (例如：Player_1、Companion_A)")]
    [SerializeField] private string _entityKey = "Player";
    public string EntityKey
    {
        get => _entityKey;
        set => _entityKey = value;
    }

    [Header("自動還原設定 (進入新場景時)")]
    [Tooltip("勾選後，角色在 Awake 時若發現倉庫中有對應 EntityKey 的快照，會自動套用血量與數值")]
    [SerializeField] private bool _autoRestoreOnAwake = true;

    [Tooltip("還原時是否連同基礎屬性 (BaseValue) 一起覆蓋；取消勾選則只還原當前血量與擴充 Trait，基礎屬性維持藍圖最新設定")]
    [SerializeField] private bool _restoreBaseAttributes = true;

    [Header("自動保存設定 (離開舊場景時)")]
    [Tooltip("開箱即用模式：勾選後，切換場景銷毀此角色時會自動將最新狀態寫入 EntitySession，連傳送門程式碼都不必寫。\n" +
             "若正式專案希望只在『踩過關傳送門 / 營火存檔點』才記錄，可取消勾選並改由外部呼叫 EntitySession.CaptureAllActive()。")]
    [SerializeField] private bool _autoCaptureOnDestroy = true;
    public bool AutoCaptureOnDestroy => _autoCaptureOnDestroy;

    [Tooltip("防暴斃保護：當角色死亡 (HP <= 0) 時略過自動保存，避免死亡重載關卡時一出生又繼承 0 滴血")]
    [ShowIf(nameof(_autoCaptureOnDestroy))]
    [SerializeField] private bool _skipAutoCaptureWhenDead = true;

    [SerializeField, HideInInspector] private EntityCore _core;
    private bool _handedOffToNewInstance;

    private void Reset()
    {
        _core = GetComponent<EntityCore>();
    }

    private void Awake()
    {
        if (_core == null) _core = GetComponent<EntityCore>();

        if (string.IsNullOrEmpty(_entityKey))
        {
            Debug.LogWarning($"[EntityPersistenceAgent] {name} 的 EntityKey 為空，無法執行跨場景狀態同步！", this);
            return;
        }

        // ★ 支援 LoadSceneMode.Additive (先載入新場景、後卸載舊場景)：
        // 若舊場景同一個 EntityKey 的角色還沒銷毀，先向舊角色交接最新快照，再標記舊角色不重複覆寫
        if (EntitySession.TryGetActiveAgent(_entityKey, out var previousAgent) && previousAgent != this)
        {
            previousAgent.PerformAdditiveHandoff();
        }

        EntitySession.RegisterAgent(_entityKey, this);

        if (_autoRestoreOnAwake)
        {
            RestoreFromSession();
        }
    }

    private void OnDestroy()
    {
        EntitySession.UnregisterAgent(_entityKey, this);

        // 停止 Play Mode 或關閉遊戲時不觸發自動保存
        if (!Application.isPlaying || EntitySession.IsApplicationQuitting) return;

        if (_autoCaptureOnDestroy && !_handedOffToNewInstance)
        {
            if (ShouldSkipDeadAutoCapture()) return;
            SaveToSession(includeBaseAttributes: true);
        }
    }

    private void PerformAdditiveHandoff()
    {
        if (_autoCaptureOnDestroy && !ShouldSkipDeadAutoCapture())
        {
            SaveToSession(includeBaseAttributes: true);
        }
        _handedOffToNewInstance = true;
    }

    private bool ShouldSkipDeadAutoCapture()
    {
        if (!_skipAutoCaptureWhenDead) return false;
        if (_core == null || _core.RuntimeData == null || !_core.RuntimeData.IsInitialized) return false;
        return _core.RuntimeData.CurrentHealth <= 0f;
    }

    // ==========================================
    // 公開操作 API (可供傳送門 UnityEvent、存檔點或外部腳本呼叫)
    // ==========================================

    /// <summary>
    /// 立即將此角色當前的血量、基礎屬性與可持久化 Trait 存入 EntitySession。
    /// </summary>
    [Button("手動存入快取倉庫 (Save To Session)", ButtonSizes.Medium), GUIColor(0.3f, 0.9f, 0.6f)]
    public void SaveToSession(bool includeBaseAttributes = true)
    {
        if (string.IsNullOrEmpty(_entityKey)) return;
        if (_core == null) _core = GetComponent<EntityCore>();
        if (_core == null) return;

        EntitySnapshot snapshot = _core.CaptureSnapshot(includeBaseAttributes);
        if (snapshot != null)
        {
            EntitySession.Save(_entityKey, snapshot);
        }
    }

    /// <summary>
    /// 從 EntitySession 讀取此 EntityKey 的快照並套用回角色身上。
    /// </summary>
    /// <returns>若有找到紀錄並成功套用則回傳 true</returns>
    [Button("從快取倉庫還原 (Restore From Session)", ButtonSizes.Medium), GUIColor(0.4f, 0.8f, 1f)]
    public bool RestoreFromSession()
    {
        if (string.IsNullOrEmpty(_entityKey)) return false;
        if (_core == null) _core = GetComponent<EntityCore>();
        if (_core == null) return false;

        if (EntitySession.TryGet(_entityKey, out EntitySnapshot snapshot) && snapshot != null)
        {
            _core.RestoreSnapshot(snapshot, _restoreBaseAttributes);
            return true;
        }

        return false;
    }

    /// <summary>
    /// 清除倉庫中此角色的快取紀錄 (下次載入場景將恢復藍圖初始滿血狀態)。
    /// </summary>
    [Button("清除此角色快取紀錄 (Clear Record)", ButtonSizes.Small), GUIColor(1f, 0.5f, 0.5f)]
    public void ClearSessionRecord()
    {
        if (string.IsNullOrEmpty(_entityKey)) return;
        EntitySession.Remove(_entityKey);
    }
}
