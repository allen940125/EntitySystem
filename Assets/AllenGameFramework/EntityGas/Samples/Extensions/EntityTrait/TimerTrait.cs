using System;
using UnityEngine;

// 特徵 C：計時器模組 (附帶 UI 訂閱事件)
[Serializable]
public class TimerTrait : EntityTrait
{
    public float currentTimer;
    [NonSerialized] public float maxTimer;
    [NonSerialized] private bool _isTimerFinished = false;

    public float TimerRatio => maxTimer > 0 ? Mathf.Clamp01(currentTimer / maxTimer) : 0f;
    public event Action<float> OnTimerRatioChanged;

    public override EntityTrait Clone()
    {
        var copy = (TimerTrait)base.Clone();
        copy.OnTimerRatioChanged = null;
        return copy;
    }

    public override void Initialize(EntityRuntime owner)
    {
        currentTimer = 0;
        maxTimer = 0;
        _isTimerFinished = false;
    }

    public void StartTimer(float duration)
    {
        maxTimer = duration;
        currentTimer = duration;
        _isTimerFinished = false;
        OnTimerRatioChanged?.Invoke(TimerRatio);
    }

    public void ReduceTimer(float seconds)
    {
        if (_isTimerFinished) return;
        currentTimer = Mathf.Max(0f, currentTimer - seconds);
        OnTimerRatioChanged?.Invoke(TimerRatio);
        if (currentTimer <= 0f) _isTimerFinished = true;
    }

    public bool TickTimer(float deltaTime)
    {
        if (_isTimerFinished)
        {
            _isTimerFinished = false;
            return true;
        }
        if (currentTimer <= 0f) return false;

        currentTimer -= deltaTime;
        OnTimerRatioChanged?.Invoke(TimerRatio);

        if (currentTimer <= 0f)
        {
            currentTimer = 0f;
            _isTimerFinished = true;
            return true;
        }
        return false;
    }
}