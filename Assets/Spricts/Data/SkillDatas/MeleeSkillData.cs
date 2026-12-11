using UnityEngine;

[CreateAssetMenu(fileName = "Skill_Melee_", menuName = "Combat/Skills/Melee Skill")]
public class MeleeSkillData : SkillData
{
    [Header("― 近接攻撃固有パラメータ ―")]
    public GameObject meleeHitboxPrefab;

    public override void Execute(Transform parentTransform, Vector2 aimDirection, EntityStats userStats)
    {
        ApplySelfEffects(userStats);

        if (meleeHitboxPrefab == null || parentTransform == null) return;

        GameObject hitboxObj = Instantiate(
            meleeHitboxPrefab,
            parentTransform.position,
            parentTransform.rotation,
            parentTransform
        );

        if (hitboxObj.TryGetComponent<MeleeHitbox>(out var hitbox))
        {
            hitbox.Setup(userStats, damageMultiplier, breakValue, statusEffects);
        }
    }
}