using System;
using UnityEngine;

// 静的ステータス（MaxHP, MaxST, 回復率など）
[Serializable]
public class Stat
{
    [SerializeField] private float baseValue;
    private float addModifier;
    private float multModifier = 1f;

    public float Value => (baseValue + addModifier) * multModifier;

    public Stat(float defaultValue)
    {
        baseValue = defaultValue;
    }

    public void AddModifier(float amount) => addModifier += amount;
    public void RemoveModifier(float amount) => addModifier -= amount;
}

// 動的リソース（現在HP, 現在STなど）
// 動的リソース（現在HP, 現在STなど）
[Serializable]
public class ResourceGauge
{
    public float CurrentValue { get; private set; }
    public Stat MaxStat { get; private set; }

    // 消費ロックフラグ（バテ状態などで true にすると Consume がすべて false になる）
    public bool IsLocked { get; set; } = false;

    public event Action<float, float> OnValueChanged;
    public event Action OnDepleted; // 値が 0 以下になった瞬間に発火するイベント

    public ResourceGauge(Stat maxStat)
    {
        MaxStat = maxStat;
        CurrentValue = MaxStat.Value;
    }

    public void Initialize()
    {
        CurrentValue = MaxStat.Value;
        IsLocked = false;
        OnValueChanged?.Invoke(CurrentValue, MaxStat.Value);
    }

    /// <summary>
    /// リソース消費処理（ST・WP用）
    /// ロック中や残量不足時は false を返す。残量不足でも端数分は消費し 0 にして枯渇イベントを発火する。
    /// </summary>
    public bool Consume(float amount)
    {
        if (IsLocked) return false;
        if (amount <= 0f) return true;

        // 残量不足の場合：端数をすべて 0 にして枯渇を通知し、行動自体は失敗(false)とする
        if (CurrentValue < amount)
        {
            if (CurrentValue > 0f)
            {
                CurrentValue = 0f;
                OnValueChanged?.Invoke(CurrentValue, MaxStat.Value);
                OnDepleted?.Invoke();
            }
            return false;
        }

        CurrentValue = Mathf.Max(0f, CurrentValue - amount);
        OnValueChanged?.Invoke(CurrentValue, MaxStat.Value);

        if (CurrentValue <= 0f)
        {
            OnDepleted?.Invoke();
        }

        return true;
    }

    // 回復処理
    public void Recover(float amount)
    {
        CurrentValue = Mathf.Min(MaxStat.Value, CurrentValue + amount);
        OnValueChanged?.Invoke(CurrentValue, MaxStat.Value);
    }

    // 【追記】超過ダメージを許容してHPを 0 まで削るダメージ専用メソッド
    public void Damage(float amount)
    {
        if (amount <= 0) return;

        // 現HPより大きいダメージでも 0 でクランプして適用する
        CurrentValue = Mathf.Max(0, CurrentValue - amount);
        OnValueChanged?.Invoke(CurrentValue, MaxStat.Value);
    }
}