using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewEntityData", menuName = "Game/Runtime Data/Entity Blueprint")]
public class EntityBlueprintSO : ScriptableObject
{
    [Header("戰鬥生成設定")]
    [Tooltip("進入戰鬥場景時，要生成的實際 Boss Prefab")]
    public GameObject battlePrefab;
    
    [Header("★ 絕對核心數據 (所有生物共用)")]
    public int maxHealth = 100;
    public int attackPower = 20;
    public int defense = 3;
    [Range(0f, 1f)] public float critRate = 0.2f;
    public float critMultiplier = 1.5f;

    [Header("★ 基礎移動數據")]
    public float baseMoveSpeed = 5f;
    
    [Header("★ 動態特徵插槽 (由企劃自由組合)")]
    [SerializeReference]
    public List<EntityTrait> traits = new List<EntityTrait>();
}

[Serializable]
public class EntityRuntime
{
    [Header("資料來源 (唯讀藍圖)")]
    public EntityBlueprintSO Blueprint;

    // ==========================================
    // ★ 全面升級：動態屬性容器
    // ==========================================
    public EntityAttribute MaxHealth;
    public EntityAttribute AttackPower;
    public EntityAttribute Defense;
    public EntityAttribute CritRate;
    public EntityAttribute CritMultiplier;

    public EntityAttribute MoveSpeed;
    
    [Header("動態狀態 (執行期可見)")]
    [SerializeField] private float _currentHealth; // 建議血量改為 float，以應付乘算後的浮點數
    public float CurrentHealth => _currentHealth;

    [SerializeReference] private List<EntityTrait> _runtimeTraits = new List<EntityTrait>();
    public event Action<float> OnHealthRatioChanged;

    // ==========================================
    // 標籤系統 (完全保留你原本的代碼)
    // ==========================================
    public EntityStateFlags CurrentState = EntityStateFlags.Normal;
    
    private class TemporaryState
    {
        public EntityStateFlags Tag;
        public float RemainingTime;
    }
    
    [NonSerialized] 
    private List<TemporaryState> _tempStates = new List<TemporaryState>();
    
    public bool HasState(EntityStateFlags state) => (CurrentState & state) == state;
    public void AddState(EntityStateFlags state) => CurrentState |= state;
    public void RemoveState(EntityStateFlags state) => CurrentState &= ~state;

    public void AddTemporaryState(EntityStateFlags tag, float duration)
    {
        AddState(tag);
        _tempStates.Add(new TemporaryState { Tag = tag, RemainingTime = duration });
    }
    
    public void TickTemporaryStates(float deltaTime)
    {
        if (_tempStates.Count == 0) return;
        for (int i = _tempStates.Count - 1; i >= 0; i--)
        {
            _tempStates[i].RemainingTime -= deltaTime;
            if (_tempStates[i].RemainingTime <= 0f)
            {
                RemoveState(_tempStates[i].Tag);
                _tempStates.RemoveAt(i);
            }
        }
    }

    // ==========================================
    // 初始化與結算
    // ==========================================
    public void Initialize(EntityBlueprintSO blueprint)
    {
        Blueprint = blueprint;
        
        // ★ 將 Blueprint 的死數值，灌入 Attribute 容器變成「基礎值」
        MaxHealth = new EntityAttribute(blueprint.maxHealth);
        AttackPower = new EntityAttribute(blueprint.attackPower);
        Defense = new EntityAttribute(blueprint.defense);
        CritRate = new EntityAttribute(blueprint.critRate);
        CritMultiplier = new EntityAttribute(blueprint.critMultiplier);
        
        MoveSpeed = new EntityAttribute(blueprint.baseMoveSpeed);
        
        _currentHealth = MaxHealth.Value; // 讀取 MaxHealth.Value 來獲得真正的上限

        _runtimeTraits.Clear();
        foreach (var trait in blueprint.traits)
        {
            var instancedTrait = trait.Clone();
            instancedTrait.Initialize(this); 
            _runtimeTraits.Add(instancedTrait);
        }
    }

    // ★ 呼叫時，使用 MaxHealth.Value 進行夾擊
    public void ModifyHealth(float delta)
    {
        _currentHealth = Mathf.Clamp(_currentHealth + delta, 0, MaxHealth.Value);
        float ratio = MaxHealth.Value > 0 ? _currentHealth / MaxHealth.Value : 0f;
        OnHealthRatioChanged?.Invoke(ratio);
    }
    
    // ==========================================
    // 特徵查詢介面 (向 _runtimeTraits 查，而不是向藍圖查)
    // ==========================================
    public IEnumerable<EntityTrait> GetAllTraits() => _runtimeTraits;
    public T GetTrait<T>() where T : EntityTrait
    {
        foreach (var trait in _runtimeTraits)
        {
            if (trait is T match) return match;
        }
        return null;
    }

    public bool TryGetTrait<T>(out T trait) where T : EntityTrait
    {
        trait = GetTrait<T>();
        return trait != null;
    }
}