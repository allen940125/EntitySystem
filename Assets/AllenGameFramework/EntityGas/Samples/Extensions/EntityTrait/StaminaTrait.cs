using System;
using UnityEngine;

// 特徵 A：體力數值容器 (動作邏輯已交給 DashAbilitySO 與 Motor)
[Serializable]
public class StaminaTrait : EntityTrait, ITickableTrait, IPersistableTrait
{
    [Header("體力基本數值")]
    public float maxStamina = 100f;
    public float regenPerSec = 10f; // 大腦每秒自動回復速度

    [SerializeField] public float currentStamina;

    public float StaminaRatio => maxStamina > 0 ? Mathf.Clamp01(currentStamina / maxStamina) : 0f;
    public event Action<float> OnStaminaRatioChanged;

    public override EntityTrait Clone()
    {
        var copy = (StaminaTrait)base.Clone();
        copy.currentStamina = 0;
        copy.OnStaminaRatioChanged = null;
        return copy;
    }

    public override void Initialize(EntityRuntime owner)
    {
        currentStamina = maxStamina;
    }

    public bool ConsumeStamina(float amount)
    {
        if (currentStamina < amount) return false;
        currentStamina -= amount;
        OnStaminaRatioChanged?.Invoke(StaminaRatio);
        return true;
    }

    // 實作 ITickableTrait：由大腦 EntityCore 自動驅動每幀回體
    public void Tick(float deltaTime)
    {
        if (currentStamina < maxStamina && regenPerSec > 0f)
        {
            currentStamina = Mathf.Min(maxStamina, currentStamina + (regenPerSec * deltaTime));
            OnStaminaRatioChanged?.Invoke(StaminaRatio);
        }
    }

    public void RegenStamina(float amountPerSec, float deltaTime)
    {
        currentStamina = Mathf.Min(maxStamina, currentStamina + (amountPerSec * deltaTime));
        OnStaminaRatioChanged?.Invoke(StaminaRatio);
    }

    // ==========================================
    // 實作 IPersistableTrait：自動支援跨場景保留與外部存檔
    // ==========================================
    [Serializable]
    private struct SaveData
    {
        public float maxStamina;
        public float currentStamina;
    }

    public string TraitKey => "Stamina";

    public string CaptureStateJson()
    {
        return JsonUtility.ToJson(new SaveData
        {
            maxStamina = this.maxStamina,
            currentStamina = this.currentStamina
        });
    }

    public void RestoreStateJson(string stateJson)
    {
        if (string.IsNullOrEmpty(stateJson)) return;
        var data = JsonUtility.FromJson<SaveData>(stateJson);
        this.maxStamina = data.maxStamina;
        this.currentStamina = Mathf.Clamp(data.currentStamina, 0f, this.maxStamina);
        OnStaminaRatioChanged?.Invoke(StaminaRatio);
    }
}