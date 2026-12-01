using UnityEngine;
using UnityEngine.InputSystem;

namespace GameFramework.Actors
{
    /// <summary>
    /// 預設標準 TPS 輸入接收器（使用 UPM 內建的 GameInputActions C# Class）。
    /// 若其他專案有不同按鍵配置（如無跑步、Shift 衝刺），請在該專案自訂繼承 <see cref="PlayerInputBase"/> 的子類別，
    /// 或改掛 <see cref="ConfigurableInputReceiver"/>。
    /// </summary>
    public class PlayerInputReceiver : PlayerInputBase, GameInputActions.IPlayerActions
    {
        private GameInputActions _inputActions;

        protected override void Awake()
        {
            base.Awake();
            _inputActions = new GameInputActions();
            _inputActions.Player.SetCallbacks(this);
        }

        private void OnEnable() => _inputActions.Enable();

        protected override void OnDisable()
        {
            _inputActions.Disable();
            base.OnDisable();
        }

        private void OnDestroy()
        {
            _inputActions?.Dispose();
        }

        // ==========================================
        // 實作 GameInputActions.IPlayerActions
        // ==========================================
        public void OnAxes(InputAction.CallbackContext context) => SetMove(context.ReadValue<Vector2>());
        public void OnRun(InputAction.CallbackContext context) => HandleSprintContext(context);
        public void OnCrouch(InputAction.CallbackContext context) => HandleCrouchContext(context);

        public void OnJump(InputAction.CallbackContext context) => HandleAbilityContext(context, AbilityInputSlot.Jump);
        public void OnDash(InputAction.CallbackContext context) => HandleAbilityContext(context, AbilityInputSlot.Dash);
        public void OnRoll(InputAction.CallbackContext context) => HandleAbilityContext(context, AbilityInputSlot.Roll);
        public void OnAttack(InputAction.CallbackContext context) => HandleAbilityContext(context, AbilityInputSlot.PrimaryAction);
        public void OnChargedAttack(InputAction.CallbackContext context) => HandleAbilityContext(context, AbilityInputSlot.SecondaryAction);

        public void OnAdjust(InputAction.CallbackContext context) => HandleCameraAdjustContext(context);
        public void OnCursorToggle(InputAction.CallbackContext context) => HandleCursorUnlockContext(context);
        public void OnEscape(InputAction.CallbackContext context) => HandleMenuToggleContext(context);
        public void OnZoom(InputAction.CallbackContext context) => SetZoom(context.ReadValue<float>());

        public void OnLook(InputAction.CallbackContext context) { }
        public void OnLockEnemyToggle(InputAction.CallbackContext context) { }
    }
}