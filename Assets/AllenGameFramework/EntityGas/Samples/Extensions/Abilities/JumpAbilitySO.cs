using UnityEngine;
using GameFramework.Actors;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "JumpAbility", menuName = "Abilities/Jump")]
public class JumpAbilitySO : AbilitySO
{
    [Header("跳躍參數")]
    [Tooltip("最大起跳力道 (大跳)")]
    public Vector3 jumpForce = new Vector3(0f, 10f, 0f);

    [Tooltip("提早放開按鍵時，上升速度的保留比例 (0.5 代表瞬間砍半變成小跳)")]
    [Range(0.1f, 1f)]
    public float jumpCutMultiplier = 0.45f;

    private Dictionary<AbilityRunner, float> _startTimes = new Dictionary<AbilityRunner, float>();
    private Dictionary<AbilityRunner, float> _startHeights = new Dictionary<AbilityRunner, float>();

    private void Reset()
    {
        duration = 0.5f; 
        cooldownTime = 0.1f;
        requiredStates = EntityStateFlags.Grounded;
        blockStates = EntityStateFlags.Dead | EntityStateFlags.Stunned | EntityStateFlags.Rooted;
    }

    public override void Activate(AbilityRunner runner)
    {
        _startTimes[runner] = Time.time;
        _startHeights[runner] = runner.transform.position.y;

        runner.Core.RuntimeData.AddState(EntityStateFlags.Jumping);
        
        // ★ 依賴介面
        if (runner.TryGetComponent(out IEntityMotor motor))
        {
            // 1. 取得當前速度，將水平速度保留，Y軸直接替換為起跳力道
            Vector3 targetVel = motor.CurrentVelocity;
            targetVel.y = jumpForce.y;
            
            // 2. 瞬間覆寫剛體速度 (取代原本的 motor.Jump)
            motor.OverwriteVelocity(targetVel);
            
            // 3. 通知馬達暫時脫離地面吸附 (懸浮避震器暫停 0.2 秒)
            motor.ForceUnground(0.2f);
        }
    }

    public override void OnAbilityTick(AbilityRunner runner)
    {
        if (_startTimes.TryGetValue(runner, out float startTime))
        {
            if (Time.time - startTime > 0.05f) 
            {
                // ★ 拔除對 runner.RB 的具體依賴，改為透過介面詢問速度
                if (runner.TryGetComponent(out IEntityMotor motor))
                {
                    if (motor.CurrentVelocity.y <= 0f)
                    {
                        runner.StopAbility(this);
                    }
                }
            }
        }
    }

    public override void EndAbility(AbilityRunner runner)
    {
        float elapsedTime = 0f;
        float jumpedHeight = 0f;

        if (_startTimes.TryGetValue(runner, out float startTime))
        {
            elapsedTime = Time.time - startTime;
            _startTimes.Remove(runner);
        }

        if (_startHeights.TryGetValue(runner, out float startY))
        {
            jumpedHeight = runner.transform.position.y - startY;
            _startHeights.Remove(runner);
        }

        runner.Core.RuntimeData.RemoveState(EntityStateFlags.Jumping);
        
        if (runner.TryGetComponent(out IEntityMotor motor))
        {
            float beforeY = motor.CurrentVelocity.y;
            
            if (beforeY > 0f)
            {
                // ★ 完美替代原本的 SetVerticalVelocity，全自動相容所有維度的 Motor
                Vector3 newVel = motor.CurrentVelocity;
                newVel.y = beforeY * jumpCutMultiplier; // 修復遺漏的乘號
                motor.OverwriteVelocity(newVel);
                
                Debug.Log($"<color=green>[Jump Debug] 小跳觸發！</color>\n" +
                          $"按鍵持續: <b>{elapsedTime:F3} 秒</b> | 觸發小跳時的瞬間高度: <b>{jumpedHeight:F3} 公尺</b>\n" +
                          $"Y軸速度: {beforeY:F2} -> {motor.CurrentVelocity.y:F2}");
            }
            else
            {
                Debug.Log($"<color=orange>[Jump Debug] 技能自然結束 (未觸發小跳)。</color>\n" +
                          $"技能存活: <b>{elapsedTime:F3} 秒</b> | 抵達最高點的高度: <b>{jumpedHeight:F3} 公尺</b>\n" +
                          $"結束時 Y軸速度: {beforeY:F2}");
            }
        }
    }
}