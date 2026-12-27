using System;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of the original 4-Stat Upgrade System:
    /// - AgilityUpgrade.asset   (Lv 0..25, precalc 0..35)
    /// - EnduranceUpgrade.asset (Lv 0..25, precalc 0..35)
    /// - PowerUpgrade.asset     (Lv 0..25, precalc 0..40)
    /// - TechniqueUpgrade.asset (Lv 0..25, precalc 0..35)
    /// </summary>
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

        // 1. AgilityUpgrade.asset
        // agility_speed: (3.0/31.0)*x  (Lv0 = 0.00, Lv25 = +2.42 m/s)
        public float AgilitySpeed => (3.0f / 31.0f) * agilityLevel;

        // agility_throw_duration: -(0.3/31)*x  (Lv0 = 0.00, Lv25 = -0.24s)
        public float AgilityThrowDuration => -(0.3f / 31.0f) * agilityLevel;

        // 2. EnduranceUpgrade.asset
        // endurance_min_regen: 5 + 11.6 * pow(x/34, 3)  (Lv0 = 5.0, Lv25 = 9.6)
        public float EnduranceMinRegen => 5f + 11.6f * Mathf.Pow(enduranceLevel / 34f, 3f);

        // endurance_max_regen: 20 + 34 * pow(x/34, 3)  (Lv0 = 20.0, Lv25 = 33.5)
        public float EnduranceMaxRegen => 20f + 34f * Mathf.Pow(enduranceLevel / 34f, 3f);

        // endurance_consumption: 0.2 + 0.6 * (x/34) -> higher level reduces energy drain
        public float EnduranceConsumptionRaw => 0.2f + 0.6f * (enduranceLevel / 34f);

        // Normalized consumption multiplier (Lv0 = 1.00x drain, Lv25 = 0.65x drain)
        public float EnergyCostMultiplier => Mathf.Clamp(1.0f - (enduranceLevel / 34f) * 0.48f, 0.45f, 1.0f);

        // 3. PowerUpgrade.asset
        // smash_speed: 0.3/28.5*x - 0.02  (Lv0 = -0.02, Lv2 = 0.00, Lv25 = +0.24)
        public float SmashSpeed => (0.3f / 28.5f) * powerLevel - 0.02f;

        // lob_speed: 0.05/28.5*x  (Lv0 = 0.00, Lv25 = +0.04)
        public float LobSpeed => (0.05f / 28.5f) * powerLevel;

        // lob_far_distance: clamp(0.7 + 0.3/28.5*x, 0, 1)  (Lv0 = 0.70, Lv25 = 0.96)
        public float LobFarDistance => Mathf.Clamp01(0.7f + (0.3f / 28.5f) * powerLevel);

        // lob_near_distance: clamp(0.8 + 0.2/28.5*x, 0, 1)  (Lv0 = 0.80, Lv25 = 0.98)
        public float LobNearDistance => Mathf.Clamp01(0.8f + (0.2f / 28.5f) * powerLevel);

        // 4. TechniqueUpgrade.asset
        // dropshot_speed: (0.1/25)*x  (Lv0 = 0.00, Lv25 = +0.10)
        public float DropShotSpeed => (0.1f / 25.0f) * techniqueLevel;

        // dropshot_far_efficiency: clamp(0.8 + (0.2/35)*x, 0, 1)
        public float DropShotFarEfficiency => Mathf.Clamp01(0.8f + (0.2f / 35.0f) * techniqueLevel);

        // dropshot_near_efficiency: clamp(0.8 + (0.2/34)*x, 0, 1)
        public float DropShotNearEfficiency => Mathf.Clamp01(0.8f + (0.2f / 34.0f) * techniqueLevel);

        // diags_efficiency: clamp(0.2 + (0.8/34)*x, 0, 1)  (Lv0 = 0.20, Lv25 = 0.79)
        public float DiagsEfficiency => Mathf.Clamp01(0.2f + (0.8f / 34.0f) * techniqueLevel);

        // serve_short_efficiency: clamp((1.0/25)*x, 0, 1)
        public float ServeShortEfficiency => Mathf.Clamp01((1.0f / 25.0f) * techniqueLevel);

        // throw_efficiency: clamp(0.7 + (0.3/34)*x, 0, 1)
        public float ThrowEfficiency => Mathf.Clamp01(0.7f + (0.3f / 34.0f) * techniqueLevel);

        // precision_efficiency: clamp(1 - 0.5/36*0.05*x*x, 0, 1)  (Lv0 = 1.00 scatter, Lv25 = 0.57 scatter)
        public float PrecisionEfficiency => Mathf.Clamp01(1.0f - (0.5f / 36.0f) * 0.05f * techniqueLevel * techniqueLevel);

        public PlayerStatsProfile WithLevelDeltas(float agilityDelta, float enduranceDelta, float powerDelta, float techniqueDelta)
        {
            return new PlayerStatsProfile
            {
                agilityLevel = Mathf.Clamp(Mathf.RoundToInt(agilityLevel + agilityDelta), 0, 45),
                enduranceLevel = Mathf.Clamp(Mathf.RoundToInt(enduranceLevel + enduranceDelta), 0, 45),
                powerLevel = Mathf.Clamp(Mathf.RoundToInt(powerLevel + powerDelta), 0, 45),
                techniqueLevel = Mathf.Clamp(Mathf.RoundToInt(techniqueLevel + techniqueDelta), 0, 45)
            };
        }

        public int AverageLevel => Mathf.RoundToInt((agilityLevel + enduranceLevel + powerLevel + techniqueLevel) * 0.25f);
    }
}
