using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameFramework.Actors
{
    /// <summary>
    /// Inspector 拖拉版輸入接收器（免寫程式）。
    /// 不需要使用的動作（例如無跑步專案的 Sprint）直接留空即可。
    /// </summary>
    public class ConfigurableInputReceiver : PlayerInputBase
    {
        [Serializable]
        public struct AbilityActionMapping
        {
            public AbilityInputSlot slot;
            public InputActionReference actionRef;
        }

        [Header("生命周期設定")]
        [Tooltip("是否在 OnEnable / OnDisable 時自動啟用與停用下方綁定的 InputAction")]
        public bool autoEnableActions = true;

        [Header("移動與姿態 (不需要的功能留空即可)")]
        public InputActionReference moveAction;
        public InputActionReference sprintAction;
        public InputActionReference crouchAction;

        [Header("相機與系統 (不需要的功能留空即可)")]
        public InputActionReference cameraAdjustAction;
        public InputActionReference cursorUnlockAction;
        public InputActionReference menuToggleAction;
        public InputActionReference zoomAction;

        [Header("GAS 技能按鍵對應表")]
        public List<AbilityActionMapping> abilityActions = new();

        private readonly List<(InputAction action, Action<InputAction.CallbackContext> callback)> _abilitySubscriptions = new();

        private void OnEnable()
        {
            BindAction(moveAction, OnMoveCallback, subscribeCanceled: true);
            BindAction(sprintAction, HandleSprintContext, subscribeCanceled: true);
            BindAction(crouchAction, HandleCrouchContext, subscribeCanceled: true);
            BindAction(cameraAdjustAction, HandleCameraAdjustContext, subscribeCanceled: true);
            BindAction(cursorUnlockAction, HandleCursorUnlockContext, subscribeCanceled: true);
            BindAction(menuToggleAction, HandleMenuToggleContext, subscribeCanceled: false);
            BindAction(zoomAction, OnZoomCallback, subscribeCanceled: true);

            _abilitySubscriptions.Clear();
            foreach (var mapping in abilityActions)
            {
                if (mapping.actionRef == null || mapping.actionRef.action == null) continue;

                InputAction action = mapping.actionRef.action;
                AbilityInputSlot targetSlot = mapping.slot;

                void Callback(InputAction.CallbackContext ctx) => HandleAbilityContext(ctx, targetSlot);

                action.performed += Callback;
                action.canceled += Callback;
                if (autoEnableActions && !action.enabled) action.Enable();

                _abilitySubscriptions.Add((action, Callback));
            }
        }

        protected override void OnDisable()
        {
            UnbindAction(moveAction, OnMoveCallback, subscribeCanceled: true);
            UnbindAction(sprintAction, HandleSprintContext, subscribeCanceled: true);
            UnbindAction(crouchAction, HandleCrouchContext, subscribeCanceled: true);
            UnbindAction(cameraAdjustAction, HandleCameraAdjustContext, subscribeCanceled: true);
            UnbindAction(cursorUnlockAction, HandleCursorUnlockContext, subscribeCanceled: true);
            UnbindAction(menuToggleAction, HandleMenuToggleContext, subscribeCanceled: false);
            UnbindAction(zoomAction, OnZoomCallback, subscribeCanceled: true);

            foreach (var (action, callback) in _abilitySubscriptions)
            {
                if (action == null) continue;
                action.performed -= callback;
                action.canceled -= callback;
                if (autoEnableActions && action.enabled) action.Disable();
            }
            _abilitySubscriptions.Clear();

            base.OnDisable();
        }

        private void OnMoveCallback(InputAction.CallbackContext context) => SetMove(context.ReadValue<Vector2>());
        private void OnZoomCallback(InputAction.CallbackContext context) => SetZoom(context.ReadValue<float>());

        private void BindAction(InputActionReference actionRef, Action<InputAction.CallbackContext> callback, bool subscribeCanceled)
        {
            if (actionRef == null || actionRef.action == null) return;

            InputAction action = actionRef.action;
            action.performed += callback;
            if (subscribeCanceled) action.canceled += callback;
            if (autoEnableActions && !action.enabled) action.Enable();
        }

        private void UnbindAction(InputActionReference actionRef, Action<InputAction.CallbackContext> callback, bool subscribeCanceled)
        {
            if (actionRef == null || actionRef.action == null) return;

            InputAction action = actionRef.action;
            action.performed -= callback;
            if (subscribeCanceled) action.canceled -= callback;
            if (autoEnableActions && action.enabled) action.Disable();
        }
    }
}
