using System.Collections.Generic;
using UnityEngine;

// The one place rules read unit stats. Buffs and debuffs will modify values here later.
public static class UnitStats
{
    static LevelData CurrentLevel => GridManager.Instance != null ? GridManager.Instance.level : null;

    static float multiplyHP()
    {
        LevelData level = CurrentLevel;

        if (level == null || level.weatherEffectType == WeatherType.None) return 1f;

        return level.HPMultiplier;
    }
    static float multiplyAttack()
    {
        LevelData level = CurrentLevel;

        if (level == null || level.weatherEffectType == WeatherType.None) return 1f;

        return level.attackMultiplier;
    }
    static float multiplyMovementRange()
    {
        LevelData level = CurrentLevel;

        if (level == null || level.weatherEffectType == WeatherType.None) return 1f;

        return level.movementRangeMultiplier;
    }
    static float multiplyAttackRange()
    {
        LevelData level = CurrentLevel;

        if (level == null || level.weatherEffectType == WeatherType.None) return 1f;

        return level.attackRangeMultiplier;
    }

    public static int Attack(Unit u) => Mathf.Max(0, Mathf.RoundToInt(u.data.attack * multiplyAttack()));
    public static int MoveRange(Unit u) => Mathf.Max(0, Mathf.RoundToInt(u.data.moveRange * multiplyMovementRange()));
    public static int AttackRange(Unit u) => Mathf.Max(0, Mathf.RoundToInt(u.data.attackRange * multiplyAttackRange()));
    public static int MaxHP(Unit u) => Mathf.Max(1, Mathf.RoundToInt(u.data.maxHP * multiplyHP()));
    public static SkillData Skill(Unit u) => u.data.skill;

    public static List<Vector2Int> AttackOffsets(Unit u) =>
        u.data.attackPattern != null
            ? u.data.attackPattern.GetOffsets()
            : RangePattern.Diamond(AttackRange(u));
}
