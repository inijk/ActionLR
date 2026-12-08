using System;
using UnityEngine;

public class EntityStats : MonoBehaviour
{
    [System.Serializable]
    public struct BaseStatLevels
    {
        [Min(0)] public int ATK; // 攻撃値
        [Min(0)] public int DEF; // 防御値
        [Min(0)] public int MND; // 状態異常耐性値
        [Min(0)] public int VIT; // 体力値
        [Min(0)] public int SPD; // 速度値
    }

    [System.Serializable]
    public struct MaxStatLevels
    {
        [Min(1)] public int maxATK;
        [Min(1)] public int maxDEF;
        [Min(1)] public int maxMND;
        [Min(1)] public int maxVIT;
        [Min(1)] public int maxSPD;

        public static MaxStatLevels Default => new MaxStatLevels
        {
            maxATK = 9,
            maxDEF = 9,
            maxMND = 9,
            maxVIT = 9,
            maxSPD = 9
        };
    }

    [Header("― ステータスごとのレベル上限設定 ―")]
    [SerializeField] private MaxStatLevels maxLevels = MaxStatLevels.Default;
    public MaxStatLevels MaxLevels => maxLevels;

    [Header("― 基本ステータスレベル (0 ~ 各上限) ―")]
    [SerializeField] private BaseStatLevels baseLevels;
    public BaseStatLevels BaseLevels => baseLevels;

    [Header("― 基礎固定値設定 (DEX廃止に伴うST基本値) ―")]
    [SerializeField] private float baseMaxST = 100f;
    [SerializeField] private float baseSTRecoveryRate = 15f;

    [Header("― バテ（ST枯渇）デバフ設定 ―")]
    [SerializeField] private StatusEffectData exhaustedEffectData; // バテ状態のアセットデータ
    [SerializeField] private float exhaustedDuration = 4f;         // バテ継続時間（秒）
    
    // 戦闘・行動計算用ステータス (Stat.cs を再利用)
    public Stat Attack { get; private set; }
    public Stat Defense { get; private set; }
    public Stat Mind { get; private set; }        // 状態異常耐性値
    public Stat Speed { get; private set; }       // 速度値 (0:移動不可, 0~1:速度倍率, 1~:ST効率改善)
    public Stat MaxHP { get; private set; }
    public Stat MaxST { get; private set; }
    public Stat maxWp;
    public Stat STRecoveryRate { get; private set; }

    // 死亡時に通知されるイベント
    public event Action OnDeath;
    private bool isDead = false;
    public bool IsDead => isDead;

    // 画面表示・動的リソース (ResourceGauge を再利用)
    public ResourceGauge HP { get; private set; }
    public ResourceGauge ST { get; private set; }
    public ResourceGauge FP { get; private set; } // 疲労度 (0 ～ 100想定)

    private void OnValidate()
    {
        // インスペクター上で各レベルが個別の上限を超えないようにクランプ
        baseLevels.ATK = Mathf.Clamp(baseLevels.ATK, 0, maxLevels.maxATK);
        baseLevels.DEF = Mathf.Clamp(baseLevels.DEF, 0, maxLevels.maxDEF);
        baseLevels.MND = Mathf.Clamp(baseLevels.MND, 0, maxLevels.maxMND);
        baseLevels.VIT = Mathf.Clamp(baseLevels.VIT, 0, maxLevels.maxVIT);
        baseLevels.SPD = Mathf.Clamp(baseLevels.SPD, 0, maxLevels.maxSPD);
    }

    private void Awake()
    {
        InitializeStats();
    }

    public void InitializeStats()
    {
        // レベル上限の保証
        baseLevels.ATK = Mathf.Clamp(baseLevels.ATK, 0, maxLevels.maxATK);
        baseLevels.DEF = Mathf.Clamp(baseLevels.DEF, 0, maxLevels.maxDEF);
        baseLevels.MND = Mathf.Clamp(baseLevels.MND, 0, maxLevels.maxMND);
        baseLevels.VIT = Mathf.Clamp(baseLevels.VIT, 0, maxLevels.maxVIT);
        baseLevels.SPD = Mathf.Clamp(baseLevels.SPD, 0, maxLevels.maxSPD);

        // 1. 内部スケーリング計算
        float calculatedMaxHP = 50f + (baseLevels.VIT * 20f);
        float calculatedMaxWP = 100f;

        // SPDスケーリング例: Lv0=0.5(鈍足), Lv1=1.0(標準), Lv2以降=+0.15ずつ上昇
        float calculatedSpeed = (baseLevels.SPD == 0) ? 0.5f : 1.0f + ((baseLevels.SPD - 1) * 0.15f);

        // 2. Statインスタンスの生成
        MaxHP = new Stat(calculatedMaxHP);
        MaxST = new Stat(baseMaxST);
        STRecoveryRate = new Stat(baseSTRecoveryRate);
        maxWp = new Stat(calculatedMaxWP);

        Attack = new Stat(baseLevels.ATK * 10f);
        Defense = new Stat(baseLevels.DEF * 5f);
        Mind = new Stat(baseLevels.MND * 5f); // 状態異常耐性値
        Speed = new Stat(calculatedSpeed);

        // 3. Dynamic Resourcesの初期化
        HP = new ResourceGauge(MaxHP);
        ST = new ResourceGauge(MaxST);
        FP = new ResourceGauge(new Stat(100f));

        HP.Initialize();
        ST.Initialize();
        FP.Initialize();

        // STが0になった瞬間に自動でバテ状態を付与する
        ST.OnDepleted += HandleStaminaDepleted;
    }

    private void HandleStaminaDepleted()
    {
        if (exhaustedEffectData != null && TryGetComponent<StatusEffectManager>(out var effectManager))
        {
            effectManager.ApplyEffect(exhaustedEffectData, 1, exhaustedDuration);
            Debug.Log($"{gameObject.name} のSTが尽きてバテ状態になりました！");
        }
    }
    private void Update()
    {
        if (ST.CurrentValue < MaxST.Value)
        {
            ST.Recover(STRecoveryRate.Value * Time.deltaTime);
        }
        CheckDeath();
    }

    /// <summary>
    /// 現在のSPD値から「移動速度倍率」を取得する
    /// 0なら移動不可(0)、0<SPD<1ならその倍率、1以上なら等倍(1.0)
    /// </summary>
    public float GetMoveSpeedMultiplier()
    {
        float spd = Mathf.Max(0f, Speed.Value);
        if (spd <= 0f) return 0f;
        if (spd < 1f) return spd;
        return 1f;
    }

    /// <summary>
    /// 現在のSPD値から「ST消費倍率（減少効率）」を取得する
    /// SPD >= 1 の場合、値が大きいほど消費STが少なくなる（例: SPD 1.3 -> 約0.77倍）
    /// </summary>
    public float GetStaminaCostMultiplier()
    {
        float spd = Speed.Value;
        if (spd <= 1f) return 1f;
        return 1f / spd;
    }

    /// <summary>
    /// 外部（施設での強化など）から特定ステータスのレベルを1上げるヘルパー
    /// </summary>
    public bool TryLevelUpStat(string statName)
    {
        switch (statName)
        {
            case "ATK":
                if (baseLevels.ATK >= maxLevels.maxATK) return false;
                baseLevels.ATK++;
                break;
            case "DEF":
                if (baseLevels.DEF >= maxLevels.maxDEF) return false;
                baseLevels.DEF++;
                break;
            case "MND":
                if (baseLevels.MND >= maxLevels.maxMND) return false;
                baseLevels.MND++;
                break;
            case "VIT":
                if (baseLevels.VIT >= maxLevels.maxVIT) return false;
                baseLevels.VIT++;
                break;
            case "SPD":
                if (baseLevels.SPD >= maxLevels.maxSPD) return false;
                baseLevels.SPD++;
                break;
            default:
                return false;
        }

        // 現在HP・ST割合を維持したまま再計算したい場合はここで調整可能
        InitializeStats();
        return true;
    }

    public void CheckDeath()
    {
        if (isDead) return;

        if (HP != null && HP.CurrentValue <= 0f)
        {
            isDead = true;
            OnDeath?.Invoke();
        }
    }
}