using UnityEngine;
using UnityEngine.InputSystem;

// 這就是你的「黑板 (Blackboard)」的一部分
public class PlayerInputReceiver : MonoBehaviour, GameInputActions.IPlayerActions
{
    private GameInputActions _inputActions;

    // ★ 開放給 HFSM 讀取的公開屬性 (純資料，無事件)
    public Vector2 MoveInput { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool AttackPressed { get; private set; }
    public bool DashPressed { get; private set; }

    private void Awake()
    {
        _inputActions = new GameInputActions();
        _inputActions.Player.SetCallbacks(this); // 綁定自己
    }

    private void OnEnable() => _inputActions.Enable();
    private void OnDisable() => _inputActions.Disable();

    // ==========================================
    // 實作 IPlayerActions (翻譯硬體訊號)
    // ==========================================
    public void OnAxes(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }

    public void OnRun(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnRoll(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Performed) JumpPressed = true;
        else if (context.phase == InputActionPhase.Canceled) JumpPressed = false;
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Performed) AttackPressed = true;
        else if (context.phase == InputActionPhase.Canceled) AttackPressed = false;
    }

    public void OnChargedAttack(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnZoom(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnLockEnemyToggle(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnCursorToggle(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnWalkToggle(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnEscape(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnAdjust(InputAction.CallbackContext context)
    {
        throw new System.NotImplementedException();
    }

    public void OnDash(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Performed) DashPressed = true;
        else if (context.phase == InputActionPhase.Canceled) DashPressed = false;
    }

    // ... 其他沒用到的暫時留空或拋出 NotImplementedException
}