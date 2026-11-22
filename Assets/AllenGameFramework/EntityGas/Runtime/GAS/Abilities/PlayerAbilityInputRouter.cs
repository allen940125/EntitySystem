// PlayerAbilityInputRouter.cs
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.Actors
{
    [RequireComponent(typeof(AbilityRunner))]
    public class PlayerAbilityInputRouter : MonoBehaviour
    {
        [Header("按鍵槽位與技能綁定表")]
        [Tooltip("同一個槽位可綁定多個技能，系統會依列表順序嘗試施放，直到第一個通過 GAS 狀態檢查的技能成功為止")]
        public List<AbilityInputBinding> bindings = new();

        private AbilityRunner _runner;
        private IAbilityInputSource _inputSource;

        private void Awake()
        {
            _runner = GetComponent<AbilityRunner>();
            _inputSource = GetComponent<IAbilityInputSource>();

            if (_inputSource == null)
            {
                Debug.LogError($"[{gameObject.name}] PlayerAbilityInputRouter 找不到實作 IAbilityInputSource 的組件！", this);
            }
        }

        private void OnEnable()
        {
            if (_inputSource == null) return;
            _inputSource.OnAbilityPressed += HandleAbilityPressed;
            _inputSource.OnAbilityReleased += HandleAbilityReleased;
        }

        private void OnDisable()
        {
            if (_inputSource == null) return;
            _inputSource.OnAbilityPressed -= HandleAbilityPressed;
            _inputSource.OnAbilityReleased -= HandleAbilityReleased;
        }

        private void HandleAbilityPressed(AbilityInputSlot slot)
        {
            foreach (var binding in bindings)
            {
                if (binding.inputSlot == slot && binding.ability != null)
                {
                    // 第一個合法技能施放成功就中斷，避免同按鍵觸發多個技能
                    if (_runner.TryCastAbility(binding.ability))
                    {
                        break;
                    }
                }
            }
        }

        private void HandleAbilityReleased(AbilityInputSlot slot)
        {
            foreach (var binding in bindings)
            {
                if (binding.stopOnRelease && binding.inputSlot == slot && binding.ability != null)
                {
                    // 注意：確認你的 AbilityRunner 有公開 StopAbility(AbilitySO) 方法
                    _runner.StopAbility(binding.ability);
                }
            }
        }
    }
}