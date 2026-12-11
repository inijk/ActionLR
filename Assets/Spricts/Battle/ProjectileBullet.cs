using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ProjectileBullet : MonoBehaviour
{
    [Header("― 地形レイヤー設定 ―")]
    [SerializeField] private LayerMask obstacleLayer;

    private EntityStats attackerStats;
    private float damageMultiplier = 1.0f;
    private float breakValue = 0f;
    private List<SkillEffectEntry> onHitEffects;

    private bool isPierce = false;
    private int remainingPierceCount = 0;

    private HashSet<Collider2D> hitTargets = new HashSet<Collider2D>();

    public void Setup(EntityStats stats, float multiplier, float lifetime, bool pierce, int maxPierce, float breakVal = 0f, List<SkillEffectEntry> effects = null)
    {
        attackerStats = stats;
        damageMultiplier = multiplier;
        isPierce = pierce;
        remainingPierceCount = maxPierce;
        breakValue = breakVal;
        onHitEffects = effects;

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hitTargets.Contains(other)) return;

        if (((1 << other.gameObject.layer) & obstacleLayer) != 0 || other.CompareTag("Wall"))
        {
            Destroy(gameObject);
            return;
        }

        if (other.TryGetComponent<EntityStats>(out var targetStats))
        {
            hitTargets.Add(other);

            float attackerAtk = attackerStats != null ? attackerStats.Attack.Value : 10f;
            float totalAtk = attackerAtk * damageMultiplier;
            float targetDef = targetStats.Defense.Value;
            float baseDamage = Mathf.Max(1f, totalAtk - targetDef);

            float breakDamageMult = 1.0f;
            if (other.TryGetComponent<BreakController>(out var breakController))
            {
                breakDamageMult = breakController.GetDamageMultiplier();
            }

            float finalDamage = baseDamage * breakDamageMult;
            targetStats.HP.Consume(finalDamage);
            Debug.Log($"[弾ヒット] {other.name} に {finalDamage:F1} ダメージ！");

            if (DamagePopupManager.Instance != null)
            {
                bool isPlayer = other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null;
                DamagePopupManager.Instance.ShowDamage(finalDamage, other.transform.position, breakDamageMult, isPlayer);
            }

            if (breakController != null && breakValue > 0f)
            {
                breakController.AddBreakValue(breakValue);
            }

            // 状態異常・デバフの付与（確率＆MND耐性は StatusEffectManager 側で自動計算）
            if (onHitEffects != null && other.TryGetComponent<StatusEffectManager>(out var targetEffectManager))
            {
                foreach (var entry in onHitEffects)
                {
                    if (entry != null && !entry.applyToSelf)
                    {
                        targetEffectManager.TryApplyEffect(entry);
                    }
                }
            }

            if (isPierce)
            {
                remainingPierceCount--;
                if (remainingPierceCount <= 0) Destroy(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}