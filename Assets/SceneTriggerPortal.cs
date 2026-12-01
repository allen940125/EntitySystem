using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(Collider))]
public class SceneTriggerPortal : MonoBehaviour
{
#if UNITY_EDITOR
    [Tooltip("在編輯器中直接拖曳選擇要切換的場景檔案")]
    [SerializeField] private SceneAsset targetSceneAsset;
#endif

    [Tooltip("實際執行切換時使用的場景名稱（拖曳 SceneAsset 時會自動同步）")]
    [SerializeField] private string targetSceneName;

    [Tooltip("只有帶有此 Tag 的物件觸發才會切換（留空則任何物件皆可）")]
    [SerializeField] private string triggerTag = "Player";

    [Tooltip("防止短時間內重複觸發")]
    [SerializeField] private float cooldown = 0.5f;

    private bool isLoading = false;
    private float lastTriggerTime = -999f;

#if UNITY_EDITOR
    private void OnValidate()
    {
        // 在 Inspector 拖曳或修改 SceneAsset 時，自動更新 targetSceneName
        if (targetSceneAsset != null)
        {
            targetSceneName = targetSceneAsset.name;
        }
    }
#endif

    private void Reset()
    {
        // 新增元件時自動將 Collider 設為 Is Trigger
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isLoading) return;
        if (Time.time - lastTriggerTime < cooldown) return;

        if (!string.IsNullOrEmpty(triggerTag) && !other.CompareTag(triggerTag))
        {
            return;
        }

        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogWarning($"[{name}] 尚未設定目標場景！", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
        {
            Debug.LogError($"[{name}] 無法載入場景 \"{targetSceneName}\"！請確認已加入 Build Settings 且名稱正確。", this);
            return;
        }

        lastTriggerTime = Time.time;
        isLoading = true;
        SceneManager.LoadScene(targetSceneName);
    }
}