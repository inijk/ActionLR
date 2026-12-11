using UnityEngine;

[CreateAssetMenu(fileName = "Skill_Projectile_", menuName = "Combat/Skills/Projectile Skill")]
public class ProjectileSkillData : SkillData
{
    [Header("― 弾丸スキル固有パラメータ ―")]
    public GameObject bulletPrefab;
    public float bulletSpeed = 10f;
    public float rangeLifetime = 3f;

    [Header("― 貫通設定 ―")]
    public bool isPierce = false;
    public int maxPierceCount = 3;

    public override void Execute(Transform parentTransform, Vector2 aimDirection, EntityStats userStats)
    {
        ApplySelfEffects(userStats);

        if (bulletPrefab == null || parentTransform == null) return;

        GameObject bulletObj = Instantiate(
            bulletPrefab,
            parentTransform.position,
            parentTransform.rotation
        );

        Vector2 flyDirection = parentTransform.up;

        if (bulletObj.TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.linearVelocity = flyDirection * bulletSpeed;
        }

        if (bulletObj.TryGetComponent<ProjectileBullet>(out var bullet))
        {
            bullet.Setup(userStats, damageMultiplier, rangeLifetime, isPierce, maxPierceCount, breakValue, statusEffects);
        }
    }
}