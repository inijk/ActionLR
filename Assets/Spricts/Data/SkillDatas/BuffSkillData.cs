using UnityEngine;

[CreateAssetMenu(fileName = "Skill_Buff_", menuName = "Combat/Skills/Buff Skill")]
public class BuffSkillData : SkillData
{
    public override void Execute(Transform parentTransform, Vector2 aimDirection, EntityStats userStats)
    {
        if (userStats == null || statusEffects == null) return;

        if (userStats.TryGetComponent<StatusEffectManager>(out var effectManager))
        {
            foreach (var entry in statusEffects)
            {
                if (entry != null)
                {
                    effectManager.TryApplyEffect(entry);
                }
            }
        }
    }
}