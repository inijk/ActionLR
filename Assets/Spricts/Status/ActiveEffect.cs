using UnityEngine;

[System.Serializable]
public class ActiveEffect
{
    public StatusEffectData data;
    public int currentLevel; // 1 ~ 5 (Lv.I ~ V)
    public float duration;   // 残り時間

    public ActiveEffect(StatusEffectData data, int level, float duration)
    {
        this.data = data;
        this.currentLevel = Mathf.Clamp(level, 1, data.maxLevel);
        this.duration = duration;
    }

    // Lvに応じた毎秒DoT値を取得
    public float GetDotValue()
    {
        if (data == null || data.dotPerSecondPerLevel == null || data.dotPerSecondPerLevel.Length == 0)
            return 0f;

        int index = Mathf.Clamp(currentLevel - 1, 0, data.dotPerSecondPerLevel.Length - 1);
        return data.dotPerSecondPerLevel[index];
    }

    // Lvに応じた特定ステータスの変動量を取得
    public float GetStatModValue(StatModifierEntry entry)
    {
        if (entry.valuePerLevel == null || entry.valuePerLevel.Length == 0)
            return 0f;

        int index = Mathf.Clamp(currentLevel - 1, 0, entry.valuePerLevel.Length - 1);
        return entry.valuePerLevel[index];
    }
}