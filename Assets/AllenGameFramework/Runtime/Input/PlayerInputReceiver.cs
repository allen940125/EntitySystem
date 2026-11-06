using UnityEngine;
using UnityEngine.InputSystem;

// 這就是你的「黑板 (Blackboard)」的一部分
public class PlayerInputReceiver : MonoBehaviour, GameInputActions.IPlayerActions
{
    private GameInputActions _inputActions;

    // ★ 開放給 HFSM 與 Ability 讀取的公開屬性 (純資料，無事件)
    public Vector2 MoveInput { get; private set; }
    
    // 將按鍵分為「按住 (Held)」與「瞬間觸發 (Triggered)」
    public bool JumpHeld { get; private set; }
    public bool JumpTriggered { get; private set; }
    
    public bool AttackTriggered { get; private set; }
    public bool DashTriggered { get; private set; }

    private void Awake()
    {
        _inputActions = new GameInputActions();
        _inputActions.Player.SetCallbacks(this); // 綁定自己
    }

    private void OnEnable() => _inputActions.Enable();
    private void OnDisable() => _inputActions.Disable();

    // ==========================================
    // ★ 核心修復：在每一幀的最後，把所有 Trigger 歸零！
    // 確保 Triggered 變數只會存活 1 幀，完美模擬 Input.GetKeyDown
    // ==========================================
    private void LateUpdate()
    {
        JumpTriggered = false;
        AttackTriggered = false;
        DashTriggered = false;
    }

    // ==========================================
    // 實作 IPlayerActions (翻譯硬體訊號)
    // ==========================================
    public void OnAxes(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Performed)
        {
            JumpHeld = true;       // 記錄手指壓著
            JumpTriggered = true;  // 記錄瞬間觸發
        }
        else if (context.phase == InputActionPhase.Canceled)
        {
            JumpHeld = false;      // 手指鬆開
        }
    }

    public void OnDash(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Performed) DashTriggered = true;
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Performed) AttackTriggered = true;
    }

    // ==========================================
    // ★ 其他沒用到的方法保留「空殼」即可，千萬別 throw Exception！
    // 否則玩家誤觸按鍵會導致遊戲直接閃退報錯。
    // ==========================================
    public void OnRun(InputAction.CallbackContext context) { }
    public void OnRoll(InputAction.CallbackContext context) { }
    public void OnChargedAttack(InputAction.CallbackContext context) { }
    public void OnLook(InputAction.CallbackContext context) { }
    public void OnZoom(InputAction.CallbackContext context) { }
    public void OnLockEnemyToggle(InputAction.CallbackContext context) { }
    public void OnCursorToggle(InputAction.CallbackContext context) { }
    public void OnWalkToggle(InputAction.CallbackContext context) { }
    public void OnEscape(InputAction.CallbackContext context) { }
    public void OnAdjust(InputAction.CallbackContext context) { }
}