using System;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>Base levels are saved as integers. Active equipment can add fractional levels.</summary>
    [Serializable]
    public struct PlayerStatsProfile
    {
        public const int MaxUpgradableLevel = 25;

        [Range(0, 35)] public int agilityLevel;
        [Range(0, 35)] public int enduranceLevel;
        [Range(0, 40)] public int powerLevel;
        [Range(0, 35)] public int techniqueLevel;

        public static PlayerStatsProfile DefaultZero => new PlayerStatsProfile(0, 0, 0, 0);

        public PlayerStatsProfile(int agility, int endurance, int power, int technique)
        {
            fraction = Vector4.zero;
            agilityLevel = Mathf.Clamp(agility, 0, 35);
            enduranceLevel = Mathf.Clamp(endurance, 0, 35);
            powerLevel = Mathf.Clamp(power, 0, 40);
            techniqueLevel = Mathf.Clamp(technique, 0, 35);
        }

        public static PlayerStatsProfile CreateUniform(int level)
        {
            int lv = Mathf.Clamp(level, 0, MaxUpgradableLevel);
            return new PlayerStatsProfile(lv, lv, lv, lv);
        }

        [NonSerialized] Vector4 fraction;

        static float Lookup(float[] row, float level)
        {
            float x = Mathf.Clamp(level, 0, row.Length - 1);
            int i = (int)x;
            return i == row.Length - 1 ? row[i] : Mathf.Lerp(row[i], row[i + 1], x - i);
        }

        public float AgilitySpeed => Lookup(StatLevels.AgilitySpeed, agilityLevel + fraction.x);
        public float AgilityThrowDuration => Lookup(StatLevels.AgilityThrowDuration, agilityLevel + fraction.x);
        public float EnduranceConsumptionRaw => Lookup(StatLevels.EnduranceConsumptionRaw, enduranceLevel + fraction.y);
        public float EnduranceMaxRegen => Lookup(StatLevels.EnduranceMaxRegen, enduranceLevel + fraction.y);
        public float EnduranceMinRegen => Lookup(StatLevels.EnduranceMinRegen, enduranceLevel + fraction.y);
        public float LobFarDistance => Lookup(StatLevels.LobFarDistance, powerLevel + fraction.z);
        public float LobNearDistance => Lookup(StatLevels.LobNearDistance, powerLevel + fraction.z);
        public float LobSpeed => Lookup(StatLevels.LobSpeed, powerLevel + fraction.z);
        public float SmashSpeed => Lookup(StatLevels.SmashSpeed, powerLevel + fraction.z);
        public float DiagsEfficiency => Lookup(StatLevels.DiagsEfficiency, techniqueLevel + fraction.w);
        public float DropShotFarEfficiency => Lookup(StatLevels.DropShotFarEfficiency, techniqueLevel + fraction.w);
        public float DropShotNearEfficiency => Lookup(StatLevels.DropShotNearEfficiency, techniqueLevel + fraction.w);
        public float DropShotSpeed => Lookup(StatLevels.DropShotSpeed, techniqueLevel + fraction.w);
        public float PrecisionEfficiency => Lookup(StatLevels.PrecisionEfficiency, techniqueLevel + fraction.w);
        public float ServeShortEfficiency => Lookup(StatLevels.ServeShortEfficiency, techniqueLevel + fraction.w);
        public float ThrowEfficiency => Lookup(StatLevels.ThrowEfficiency, techniqueLevel + fraction.w);
        public float MinPerfectRange => Lookup(StatLevels.MinPerfectRange, techniqueLevel + fraction.w);
        public float MaxPerfectRange => Lookup(StatLevels.MaxPerfectRange, techniqueLevel + fraction.w);
        public float MinGoodRange => Lookup(StatLevels.MinGoodRange, techniqueLevel + fraction.w);
        public float MaxGoodRange => Lookup(StatLevels.MaxGoodRange, techniqueLevel + fraction.w);

        public float EnergyCostMultiplier => Mathf.Clamp01(1f - EnduranceConsumptionRaw);

        public PlayerStatsProfile WithLevelDeltas(float agilityDelta, float enduranceDelta, float powerDelta, float techniqueDelta)
        {
            var next = new Vector4(
                Mathf.Clamp(agilityLevel + fraction.x + agilityDelta, 0, 34),
                Mathf.Clamp(enduranceLevel + fraction.y + enduranceDelta, 0, 34),
                Mathf.Clamp(powerLevel + fraction.z + powerDelta, 0, 39),
                Mathf.Clamp(techniqueLevel + fraction.w + techniqueDelta, 0, 34));
            var result = new PlayerStatsProfile(Mathf.RoundToInt(next.x), Mathf.RoundToInt(next.y),
                Mathf.RoundToInt(next.z), Mathf.RoundToInt(next.w));
            result.fraction = next - new Vector4(result.agilityLevel, result.enduranceLevel, result.powerLevel, result.techniqueLevel);
            return result;
        }

        public int AverageLevel => Mathf.RoundToInt((agilityLevel + enduranceLevel + powerLevel + techniqueLevel) * 0.25f);
    }
}
