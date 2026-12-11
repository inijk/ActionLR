using System.Collections.Generic;
using UnityEngine;

public abstract class SkillData : ScriptableObject
{
    [Header("― スキル共通情報 ―")]
    public string skillName;
    [TextArea(2, 5)] public string description;
    public Sprite icon;
    public float wpCost = 3f;

    [Header("― 戦闘・ブレイク・状態変化パラメータ ―")]
    public float damageMultiplier = 1.0f; // 威力倍率（ステータスATKに対する乗数）
    public float breakValue = 10f;        // 敵に与える基本ブレイク蓄積値
    public List<SkillEffectEntry> statusEffects = new List<SkillEffectEntry>(); // アタッチするバフ・デバフ

    private void OnValidate()
    {
        if (!string.IsNullOrEmpty(name))
        {
            skillName = name;
        }
    }

    public abstract void Execute(Transform parentTransform, Vector2 aimDirection, EntityStats userStats);

    /// <summary>
    /// applyToSelf == true に設定されたバフ・デバフを発動者自身に適用する
    /// </summary>
    protected void ApplySelfEffects(EntityStats userStats)
    {
        if (userStats == null || statusEffects == null) return;

        if (userStats.TryGetComponent<StatusEffectManager>(out var effectManager))
        {
            foreach (var entry in statusEffects)
            {
                if (entry != null && entry.applyToSelf)
                {
                    effectManager.TryApplyEffect(entry);
                }
            }
        }
    }
}