using UnityEngine;

[RequireComponent(typeof(EntityCore))]
public class AbilityRunner : MonoBehaviour
{
    [Header("核心依賴 (必填)")]
    public EntityCore Core;

    [Header("表現層與物理層快取 (可選)")]
    public Animator Anim;
    public Rigidbody RB;
    // 未來還可以加入 AudioSource, ParticleSystem 等等

    private void Awake()
    {
        // 自動抓取自己身上的核心
        if (Core == null) Core = GetComponent<EntityCore>();
        
        // 自動抓取物理與動畫 (如果沒掛在同一層，就手動在 Inspector 拖曳)
        if (Anim == null) Anim = GetComponentInChildren<Animator>();
        if (RB == null) RB = GetComponent<Rigidbody>();
    }

    // ★ 開放給 PlayerController 呼叫的施法入口
    public void TryCastAbility(AbilitySO ability)
    {
        if (ability == null) return;

        // 把「自己 (Runner)」傳給技能去判斷與執行
        if (ability.CanActivate(this))
        {
            ability.Activate(this);
        }
        else
        {
            Debug.Log($"<color=grey>無法施放 {ability.abilityName} (資源不足或狀態不符)</color>");
        }
    }
}