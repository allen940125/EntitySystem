using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameFramework.Actors
{
    /// <summary>
    /// 玩家輸入抽象底座（純資料黑板 + 相機相對方向計算 + GAS 技能事件轉發）。
    /// 狀態機與相機只依賴此底座，各專案可自由選擇：
    /// 1. 繼承此類別搭配專案自己的 Generate C# Class（集中寫 Code 管理）
    /// 2. 直接掛載 ConfigurableInputReceiver（在 Inspector 拖拉 InputActionReference）
    /// 3. 直接掛載 PlayerInputReceiver（預設標準 TPS GameInputActions）
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class PlayerInputBase : MonoBehaviour, IAbilityInputSource
    {
        [Header("相機參考 (若留空會自動抓取 MainCamera)")]
        public Transform cameraTransform;

        // ==========================================
        // IAbilityInputSource 事件 (供 PlayerAbilityInputRouter 訂閱)
        // ==========================================
        public event Action<AbilityInputSlot> OnAbilityPressed;
        public event Action<AbilityInputSlot> OnAbilityReleased;

        // ==========================================
        // 公開屬性 (純資料黑板，供狀態機與相機讀取)
        // ==========================================
        public Vector2 RawMoveInput { get; protected set; }
        public Vector3 WorldMoveDirection { get; protected set; }

        public bool SprintHeld { get; protected set; }
        public bool CrouchHeld { get; protected set; }
        public bool CrouchToggled { get; protected set; }
        public bool JumpHeld { get; protected set; }

        // 單幀觸發標記 (LateUpdate 自動歸零)
        public bool JumpTriggered { get; protected set; }
        public bool AttackTriggered { get; protected set; }
        public bool DashTriggered { get; protected set; }
        public bool MenuToggleTriggered { get; protected set; }

        // 相機與游標相關狀態
        public bool CameraAdjustHeld { get; protected set; }
        public bool CursorUnlockHeld { get; protected set; }
        public float ZoomInput { get; protected set; }

        protected virtual void Awake()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        protected virtual void Update()
        {
            CalculateCameraRelativeDirection();
        }

        protected virtual void LateUpdate()
        {
            JumpTriggered = false;
            AttackTriggered = false;
            DashTriggered = false;
            MenuToggleTriggered = false;
        }

        protected virtual void OnDisable()
        {
            ResetAllInputStates();
        }

        protected void CalculateCameraRelativeDirection()
        {
            if (RawMoveInput.sqrMagnitude < 0.01f)
            {
                WorldMoveDirection = Vector3.zero;
                return;
            }

            if (cameraTransform == null)
            {
                if (Camera.main != null)
                {
                    cameraTransform = Camera.main.transform;
                }
                else
                {
                    WorldMoveDirection = new Vector3(RawMoveInput.x, 0f, RawMoveInput.y).normalized;
                    return;
                }
            }

            Vector3 camForward = cameraTransform.forward;
            camForward.y = 0f;
            camForward.Normalize();

            Vector3 camRight = cameraTransform.right;
            camRight.y = 0f;
            camRight.Normalize();

            WorldMoveDirection = (camForward * RawMoveInput.y + camRight * RawMoveInput.x).normalized;
        }

        // ==========================================
        // 供子類別呼叫的寫入輔助方法 (支援 C# Class Callback 或任意輸入來源)
        // ==========================================

        protected void SetMove(Vector2 moveInput)
        {
            RawMoveInput = moveInput;
        }

        protected void SetSprint(bool isHeld)
        {
            SprintHeld = isHeld;
            if (SprintHeld) CrouchToggled = false;
        }

        protected void HandleSprintContext(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed) SetSprint(true);
            else if (context.phase == InputActionPhase.Canceled) SetSprint(false);
        }

        protected void SetCrouch(bool isHeld)
        {
            if (isHeld && !CrouchHeld)
            {
                CrouchToggled = !CrouchToggled;
            }
            CrouchHeld = isHeld;
        }

        protected void HandleCrouchContext(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed) SetCrouch(true);
            else if (context.phase == InputActionPhase.Canceled) SetCrouch(false);
        }

        protected void PressAbility(AbilityInputSlot slot)
        {
            switch (slot)
            {
                case AbilityInputSlot.Jump:
                    JumpHeld = true;
                    JumpTriggered = true;
                    break;
                case AbilityInputSlot.Dash:
                    DashTriggered = true;
                    break;
                case AbilityInputSlot.PrimaryAction:
                    AttackTriggered = true;
                    break;
            }

            OnAbilityPressed?.Invoke(slot);
        }

        protected void ReleaseAbility(AbilityInputSlot slot)
        {
            if (slot == AbilityInputSlot.Jump)
            {
                JumpHeld = false;
            }

            OnAbilityReleased?.Invoke(slot);
        }

        protected void HandleAbilityContext(InputAction.CallbackContext context, AbilityInputSlot slot)
        {
            if (context.phase == InputActionPhase.Performed)
            {
                PressAbility(slot);
            }
            else if (context.phase == InputActionPhase.Canceled)
            {
                ReleaseAbility(slot);
            }
        }

        protected void SetCameraAdjust(bool isHeld) => CameraAdjustHeld = isHeld;

        protected void HandleCameraAdjustContext(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed) CameraAdjustHeld = true;
            else if (context.phase == InputActionPhase.Canceled) CameraAdjustHeld = false;
        }

        protected void SetCursorUnlock(bool isHeld) => CursorUnlockHeld = isHeld;

        protected void HandleCursorUnlockContext(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed) CursorUnlockHeld = true;
            else if (context.phase == InputActionPhase.Canceled) CursorUnlockHeld = false;
        }

        protected void TriggerMenuToggle() => MenuToggleTriggered = true;

        protected void HandleMenuToggleContext(InputAction.CallbackContext context)
        {
            if (context.phase == InputActionPhase.Performed) MenuToggleTriggered = true;
        }

        protected void SetZoom(float zoomValue) => ZoomInput = zoomValue;

        // ==========================================
        // 供狀態機在跨越環境時，重置輸入意圖
        // ==========================================
        public void ResetCrouchToggle()
        {
            CrouchToggled = false;
        }

        public void ResetAllInputStates()
        {
            RawMoveInput = Vector2.zero;
            WorldMoveDirection = Vector3.zero;
            SprintHeld = false;
            CrouchHeld = false;
            JumpHeld = false;
            JumpTriggered = false;
            AttackTriggered = false;
            DashTriggered = false;
            MenuToggleTriggered = false;
            CameraAdjustHeld = false;
            CursorUnlockHeld = false;
            ZoomInput = 0f;
        }
    }
}
