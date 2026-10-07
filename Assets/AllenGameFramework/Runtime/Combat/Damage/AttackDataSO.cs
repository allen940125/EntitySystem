using UnityEngine;

// ★ 拿掉 CreateAssetMenu，因為我們不應該建立一個「純粹的抽象攻擊」
public abstract class AttackDataSO : ScriptableObject
{
    [Header("★ 核心傷害設定 (AttackDataSO 基底)")]
    [Tooltip("基礎傷害倍率 (最終傷害 = Entity攻擊力 * damageMultiplier)")]
    public float damageMultiplier = 1.0f;
    
    [Tooltip("勾選後，此傷害發送時將帶有無視無敵的標記")]
    public bool ignoreInvincibility = false;
    
    [Header("★ 目標與形狀判定")]
    public LayerMask damageLayer;
    public CollisionShapeConfig damageShape; 

    [Header("★ 視覺與回饋")]
    public GameObject hitEffectPrefab;
    public bool enableCameraShake = false;
    public float shakeIntensity = 0.15f;
    public float shakeDuration = 0.1f;
}