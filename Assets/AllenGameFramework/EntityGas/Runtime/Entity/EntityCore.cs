using UnityEngine;

public class EntityCore : MonoBehaviour
{
    [Header("資料來源 (唯讀藍圖)")]
    [SerializeField] private EntityBlueprintSO _blueprint;
    public EntityBlueprintSO Blueprint => _blueprint;

    [SerializeField] private EntityRuntime _runtimeData; 
    public EntityRuntime RuntimeData => _runtimeData;

    // ★ 快取所有依賴此大腦的組件
    private IEntityRuntimeDependent[] _dependents;

    private void Awake()
    {
        EnsureInitialized();
    }

    /// <summary>
    /// 確保依賴組件與 EntityRuntime 已完成初始化 (具冪等性，不受跨腳本 Awake 執行順序影響)。
    /// 若外部已在 Awake 前透過 InjectRuntimeData 注入有效大腦，不會重複覆蓋。
    /// </summary>
    public void EnsureInitialized()
    {
        _dependents ??= GetComponentsInChildren<IEntityRuntimeDependent>(true);

        if (_runtimeData != null && _runtimeData.IsInitialized)
        {
            return;
        }

        if (_blueprint == null)
        {
            Debug.LogError($"[EntityCore] {name} 沒有指定 Blueprint！", this);
            return;
        }

        _runtimeData = new EntityRuntime();
        _runtimeData.Initialize(_blueprint);
        BroadcastDataChange();
    }
    
    private void Update()
    {
        if (_runtimeData != null && _runtimeData.IsInitialized)
        {
            float dt = Time.deltaTime; // 快取 deltaTime，避免重複呼叫底層 C++ API

            // 1. 驅動短暫狀態 (無敵幀、暈眩等)
            _runtimeData.TickTemporaryStates(dt);

            // 2. 驅動 Buff 系統 (週期性扣血、屬性增益倒數)
            _runtimeData.TickBuffs(dt);

            // 3. 驅動 特徵系統 (Stamina 體力回復等)
            foreach (var trait in _runtimeData.GetAllTraits()) 
            {
                if (trait is ITickableTrait tickable)
                {
                    tickable.Tick(dt);
                }
            }
        }
    }

    /// <summary>
    /// 注入既有的活體 EntityRuntime (適用於同場景變身 / 換殼，保留執行期 Buff 與倒數)。
    /// </summary>
    public void InjectRuntimeData(EntityRuntime existingData)
    {
        if (existingData == null) return;
        
        _dependents ??= GetComponentsInChildren<IEntityRuntimeDependent>(true);
        _runtimeData = existingData;
        BroadcastDataChange(); // 替換完成，發送廣播
    }

    /// <summary>
    /// 擷取當前實體的純資料快照 (適用於切換場景前保存狀態、或交由外部存檔系統序列化)。
    /// </summary>
    public EntitySnapshot CaptureSnapshot(bool includeBaseAttributes = true)
    {
        EnsureInitialized();
        if (_runtimeData == null || !_runtimeData.IsInitialized) return null;
        return _runtimeData.CaptureSnapshot(includeBaseAttributes);
    }

    /// <summary>
    /// 將快照數值還原至當前實體 (自動確保藍圖已完成打底，不受 Awake / Start 呼叫時機影響)。
    /// </summary>
    public void RestoreSnapshot(EntitySnapshot snapshot, bool restoreBaseAttributes = true)
    {
        if (snapshot == null) return;

        EnsureInitialized();
        if (_runtimeData == null || !_runtimeData.IsInitialized) return;

        _runtimeData.RestoreSnapshot(snapshot, restoreBaseAttributes);
    }

    // 統一的推播中心
    private void BroadcastDataChange()
    {
        if (_dependents == null) return;
        foreach (var dep in _dependents)
        {
            dep.OnRuntimeDataChanged(_runtimeData);
        }
    }
}