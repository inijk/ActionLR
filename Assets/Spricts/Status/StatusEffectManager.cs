using System;
using System.Collections.Generic;
using UnityEngine;

public class StatusEffectManager : MonoBehaviour
{
    private EntityStats stats;
    private List<ActiveEffect> activeEffects = new List<ActiveEffect>();

    public IReadOnlyList<ActiveEffect> ActiveEffects => activeEffects;
    public event Action OnEffectsUpdated;

    private void Awake()
    {
        stats = GetComponent<EntityStats>();
    }

    /// <summary>
    /// スキルにアタッチされたエントリから確率・MND耐性を計算して付与を試みる
    /// </summary>
    public bool TryApplyEffect(SkillEffectEntry entry)
    {
        if (entry == null || entry.effectData == null) return false;

        float chance = entry.applyChance;
        if (entry.effectData.category != EffectCategory.Buff && stats != null && stats.Mind != null)
        {
            float resistFactor = 100f / (100f + Mathf.Max(0f, stats.Mind.Value));
            chance *= resistFactor;
        }

        if (UnityEngine.Random.Range(0f, 100f) > chance)
        {
            return false;
        }

        ApplyEffect(entry.effectData, entry.level, entry.duration);
        return true;
    }

    /// <summary>
    /// 効果を直接付与またはレベル・時間更新（重複判定はアセット単位で行う）
    /// </summary>
    public void ApplyEffect(StatusEffectData data, int level, float duration)
    {
        if (data == null) return;

        // MND（状態異常耐性値）による効果時間短縮（バフ以外）
        float finalDuration = duration;
        if (data.category == EffectCategory.StatusEffect && stats != null && stats.Mind != null)
        {
            float resistFactor = 100f / (100f + Mathf.Max(0f, stats.Mind.Value));
            finalDuration *= resistFactor;
        }

        // 同じアセット（例: 同じ「毒」アセット）が既に付与されているか判定
        ActiveEffect existing = activeEffects.Find(e => e.data == data);

        if (existing != null)
        {
            OnEffectRemove(existing);
            existing.currentLevel = Mathf.Min(existing.data.maxLevel, Mathf.Max(existing.currentLevel, level));
            existing.duration = Mathf.Max(existing.duration, finalDuration);
            OnEffectApply(existing);
        }
        else
        {
            ActiveEffect newEffect = new ActiveEffect(data, level, finalDuration);
            activeEffects.Add(newEffect);
            OnEffectApply(newEffect);
        }

        OnEffectsUpdated?.Invoke();
    }

    private void Update()
    {
        if (activeEffects.Count == 0) return;

        bool changed = false;
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            var effect = activeEffects[i];
            effect.duration -= Time.deltaTime;

            ProcessContinuousEffect(effect);

            if (effect.duration <= 0f)
            {
                OnEffectRemove(effect);
                activeEffects.RemoveAt(i);
                changed = true;
            }
        }

        if (changed) OnEffectsUpdated?.Invoke();
    }

    private void OnEffectApply(ActiveEffect effect)
    {
        if (stats == null || effect.data == null) return;

        // 1. 基礎ステータスの変動を適用
        if (effect.data.statModifiers != null)
        {
            foreach (var mod in effect.data.statModifiers)
            {
                Stat targetStat = GetStatByType(mod.statType);
                if (targetStat != null) targetStat.AddModifier(effect.GetStatModValue(mod));
            }
        }

        // 2. 特殊効果フラグの適用
        if (effect.data.specialEffects.HasFlag(SpecialEffectFlags.LockStamina) && stats.ST != null)
        {
            stats.ST.IsLocked = true;
        }
        if (effect.data.specialEffects.HasFlag(SpecialEffectFlags.DisableMovement) && stats.Speed != null)
        {
            stats.Speed.AddModifier(-999f);
        }
    }

    private void ProcessContinuousEffect(ActiveEffect effect)
    {
        if (stats == null || stats.HP == null) return;

        // DoT（毎秒HP変動：負ならダメージ、正なら回復）
        float dot = effect.GetDotValue();
        if (dot < 0f)
        {
            stats.HP.Consume(Mathf.Abs(dot) * Time.deltaTime);
        }
        else if (dot > 0f)
        {
            stats.HP.Recover(dot * Time.deltaTime);
        }
    }

    private void OnEffectRemove(ActiveEffect effect)
    {
        if (stats == null || effect.data == null) return;

        // 1. 基礎ステータスの変動を解除
        if (effect.data.statModifiers != null)
        {
            foreach (var mod in effect.data.statModifiers)
            {
                Stat targetStat = GetStatByType(mod.statType);
                if (targetStat != null) targetStat.RemoveModifier(effect.GetStatModValue(mod));
            }
        }

        // 2. 特殊効果フラグの解除
        if (effect.data.specialEffects.HasFlag(SpecialEffectFlags.LockStamina) && stats.ST != null)
        {
            bool stillLocked = activeEffects.Exists(e =>
                e != effect && e.data != null && e.data.specialEffects.HasFlag(SpecialEffectFlags.LockStamina));
            if (!stillLocked) stats.ST.IsLocked = false;
        }
        if (effect.data.specialEffects.HasFlag(SpecialEffectFlags.DisableMovement) && stats.Speed != null)
        {
            stats.Speed.RemoveModifier(-999f);
        }
    }

    private Stat GetStatByType(TargetStatType type)
    {
        switch (type)
        {
            case TargetStatType.ATK: return stats.Attack;
            case TargetStatType.DEF: return stats.Defense;
            case TargetStatType.MND: return stats.Mind;
            case TargetStatType.VIT: return stats.MaxHP;
            case TargetStatType.SPD: return stats.Speed;
            default: return null;
        }
    }

    // --- 外部からの照会・解除用ヘルパー ---

    /// <summary>大分類（例: DoTが付与中か）で確認</summary>
    public bool HasEffectType(EffectType type)
    {
        return activeEffects.Exists(e => e.data != null && (e.data.effectType & type) != 0);
    }

    /// <summary>特殊効果フラグ（例: 行動不能か、STロック中か）で確認</summary>
    public bool HasSpecialEffect(SpecialEffectFlags flag)
    {
        return activeEffects.Exists(e => e.data != null && e.data.specialEffects.HasFlag(flag));
    }

    /// <summary>特定のアセット（例: 特定の「浸水」アセット）が付与中か確認</summary>
    public bool HasEffectData(StatusEffectData targetData)
    {
        return targetData != null && activeEffects.Exists(e => e.data == targetData);
    }

    /// <summary>特定の分類（例: 全DoT解除、全デバフ解除）を一括解除</summary>
    public void RemoveEffectsByType(EffectType type)
    {
        bool changed = false;
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            if (activeEffects[i].data != null && (activeEffects[i].data.effectType & type) != 0)
            {
                OnEffectRemove(activeEffects[i]);
                activeEffects.RemoveAt(i);
                changed = true;
            }
        }
        if (changed) OnEffectsUpdated?.Invoke();
    }
}