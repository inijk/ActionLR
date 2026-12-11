using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// バフ・デバフの大まかな性質分類（複数選択可）
/// 新しいバフ・デバフが増えてもここを編集する必要はない
/// </summary>
[Flags]
public enum EffectType
{
    None            = 0,
    DoT             = 1 << 0, // 継続ダメージ・継続回復（毒、炎上、リジェネ等）
    StatChange      = 1 << 1, // 基礎ステータス変化（弱力、攻撃強化、脆弱等）
    StatusCondition = 1 << 2, // 特殊状態の付与（気絶、氷結、麻痺、浸水、バテ等）
    Special         = 1 << 3  // その他特殊効果
}

/// <summary>
/// バフ・デバフの陣営/性質区分（耐性計算や解除スキル用）
/// </summary>
public enum EffectCategory
{
    StatusEffect, // 状態異常
    Buff,         // 強化
    Debuff        // 弱化
}

/// <summary>
/// システム側の挙動を直接制限する特殊効果フラグ（複数選択可）
/// </summary>
[Flags]
public enum SpecialEffectFlags
{
    None            = 0,
    DisableMovement = 1 << 0, // 移動不可（気絶、氷結など）
    DisableAction   = 1 << 1, // スキル・攻撃行動不可（気絶、麻痺など）
    LockStamina     = 1 << 2  // ST消費行動不可（バテなど）
}

public enum TargetStatType
{
    ATK,
    DEF,
    MND,
    VIT,
    SPD
}

[Serializable]
public struct StatModifierEntry
{
    public TargetStatType statType;
    [Tooltip("Lvごとの変動値（配列要素0=Lv1, 4=Lv5。例: 弱力なら -20）")]
    public float[] valuePerLevel;
}

[CreateAssetMenu(fileName = "NewStatusEffect", menuName = "Stats/Status Effect Data")]
public class StatusEffectData : ScriptableObject
{
    [Header("― 基本情報 ―")]
    public string effectName;
    public EffectType effectType = EffectType.StatChange;
    public EffectCategory category = EffectCategory.Debuff;
    public Sprite icon;

    [Header("― レベル設定 ―")]
    public int maxLevel = 5; // Lv.I ~ V (1 ~ 5)

    [Header("― ① 変動する基礎ステータス（複数設定可） ―")]
    public List<StatModifierEntry> statModifiers = new List<StatModifierEntry>();

    [Header("― ② DoT：毎秒HP変動量（負でダメージ、正で回復） ―")]
    public float[] dotPerSecondPerLevel = new float[5] { 0f, 0f, 0f, 0f, 0f };

    [Header("― ③ 特殊効果フラグ ―")]
    public SpecialEffectFlags specialEffects = SpecialEffectFlags.None;

    private void OnValidate()
    {
        if (!string.IsNullOrEmpty(name) && string.IsNullOrEmpty(effectName))
        {
            effectName = name;
        }
    }
}

/// <summary>
/// コマンドスキル（SkillData）にアタッチするための付与設定
/// </summary>
[Serializable]
public class SkillEffectEntry
{
    public StatusEffectData effectData;
    [Range(1, 5)] public int level = 1;
    [Min(0.1f)] public float duration = 10f;
    [Range(0f, 100f)] public float applyChance = 100f;
    [Tooltip("trueなら発動者自身に付与、falseならヒット対象に付与")]
    public bool applyToSelf = false;
}