namespace Badminton.Battle
{
    // Embedded APK stats_config.statUpgradesCSV. Each column corresponds to Lv.0 .. Lv.39.
    internal static class StatLevels
    {
        // agility_speed
        internal static readonly float[] AgilitySpeed = { 0f, 0.1f, 0.19f, 0.29f, 0.39f, 0.48f, 0.58f, 0.68f, 0.77f, 0.87f, 0.97f, 1.06f, 1.16f, 1.26f, 1.35f, 1.45f, 1.55f, 1.65f, 1.74f, 1.84f, 1.94f, 2.03f, 2.13f, 2.23f, 2.32f, 2.42f, 2.52f, 2.61f, 2.71f, 2.81f, 2.9f, 3f, 3.1f, 3.19f, 3.29f, 3.29f, 3.29f, 3.29f, 3.29f, 3.29f };
        // agility_throw_duration
        internal static readonly float[] AgilityThrowDuration = { 0f, -0.01f, -0.02f, -0.03f, -0.04f, -0.05f, -0.06f, -0.07f, -0.08f, -0.09f, -0.1f, -0.11f, -0.12f, -0.13f, -0.14f, -0.15f, -0.15f, -0.16f, -0.17f, -0.18f, -0.19f, -0.2f, -0.21f, -0.22f, -0.23f, -0.24f, -0.25f, -0.26f, -0.27f, -0.28f, -0.29f, -0.3f, -0.31f, -0.32f, -0.33f, -0.33f, -0.33f, -0.33f, -0.33f, -0.33f };
        // endurance_consumption
        internal static readonly float[] EnduranceConsumptionRaw = { 0.2f, 0.22f, 0.24f, 0.25f, 0.27f, 0.29f, 0.31f, 0.32f, 0.34f, 0.36f, 0.38f, 0.39f, 0.41f, 0.43f, 0.45f, 0.46f, 0.48f, 0.5f, 0.52f, 0.54f, 0.55f, 0.57f, 0.59f, 0.61f, 0.62f, 0.64f, 0.66f, 0.68f, 0.69f, 0.71f, 0.73f, 0.75f, 0.76f, 0.78f, 0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.8f };
        // endurance_max_regen
        internal static readonly float[] EnduranceMaxRegen = { 20f, 20f, 20f, 20f, 20.1f, 20.1f, 20.2f, 20.3f, 20.4f, 20.6f, 20.9f, 21.2f, 21.5f, 21.9f, 22.4f, 22.9f, 23.5f, 24.2f, 25f, 25.9f, 26.9f, 28f, 29.2f, 30.5f, 32f, 33.5f, 35.2f, 37f, 39f, 41.1f, 43.4f, 45.8f, 48.3f, 51.1f, 54f, 54f, 54f, 54f, 54f, 54f };
        // endurance_min_regen
        internal static readonly float[] EnduranceMinRegen = { 5f, 5f, 5f, 5f, 5f, 5f, 5.1f, 5.1f, 5.2f, 5.2f, 5.3f, 5.4f, 5.5f, 5.6f, 5.8f, 6f, 6.2f, 6.4f, 6.7f, 7f, 7.4f, 7.7f, 8.1f, 8.6f, 9.1f, 9.6f, 10.2f, 10.8f, 11.5f, 12.2f, 13f, 13.8f, 14.7f, 15.6f, 16.6f, 16.6f, 16.6f, 16.6f, 16.6f, 16.6f };
        // lob_far_distance
        internal static readonly float[] LobFarDistance = { 0.7f, 0.71f, 0.72f, 0.73f, 0.74f, 0.75f, 0.76f, 0.77f, 0.78f, 0.79f, 0.81f, 0.82f, 0.83f, 0.84f, 0.85f, 0.86f, 0.87f, 0.88f, 0.89f, 0.9f, 0.91f, 0.92f, 0.93f, 0.94f, 0.95f, 0.96f, 0.97f, 0.98f, 0.99f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        // lob_near_distance
        internal static readonly float[] LobNearDistance = { 0.8f, 0.81f, 0.81f, 0.82f, 0.83f, 0.84f, 0.84f, 0.85f, 0.86f, 0.86f, 0.87f, 0.88f, 0.88f, 0.89f, 0.9f, 0.91f, 0.91f, 0.92f, 0.93f, 0.93f, 0.94f, 0.95f, 0.95f, 0.96f, 0.97f, 0.98f, 0.98f, 0.99f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        // lob_speed
        internal static readonly float[] LobSpeed = { 0f, 0f, 0f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.01f, 0.02f, 0.02f, 0.02f, 0.02f, 0.02f, 0.02f, 0.03f, 0.03f, 0.03f, 0.03f, 0.03f, 0.04f, 0.04f, 0.04f, 0.04f, 0.04f, 0.04f, 0.05f, 0.05f, 0.05f, 0.05f, 0.05f, 0.05f, 0.06f, 0.06f, 0.06f, 0.06f, 0.06f, 0.06f, 0.07f, 0.07f };
        // smash_speed
        internal static readonly float[] SmashSpeed = { -0.02f, -0.01f, 0f, 0.01f, 0.02f, 0.03f, 0.04f, 0.05f, 0.06f, 0.07f, 0.09f, 0.1f, 0.11f, 0.12f, 0.13f, 0.14f, 0.15f, 0.16f, 0.17f, 0.18f, 0.19f, 0.2f, 0.21f, 0.22f, 0.23f, 0.24f, 0.25f, 0.26f, 0.27f, 0.29f, 0.3f, 0.31f, 0.32f, 0.33f, 0.34f, 0.35f, 0.36f, 0.37f, 0.38f, 0.39f };
        // diags_efficiency
        internal static readonly float[] DiagsEfficiency = { 0.2f, 0.22f, 0.25f, 0.27f, 0.29f, 0.32f, 0.34f, 0.36f, 0.39f, 0.41f, 0.44f, 0.46f, 0.48f, 0.51f, 0.53f, 0.55f, 0.58f, 0.6f, 0.62f, 0.65f, 0.67f, 0.69f, 0.72f, 0.74f, 0.76f, 0.79f, 0.81f, 0.84f, 0.86f, 0.88f, 0.91f, 0.93f, 0.95f, 0.98f, 1f, 1f, 1f, 1f, 1f, 1f };
        // dropshot_far_efficiency
        internal static readonly float[] DropShotFarEfficiency = { 0.8f, 0.81f, 0.81f, 0.82f, 0.82f, 0.83f, 0.83f, 0.84f, 0.85f, 0.85f, 0.86f, 0.86f, 0.87f, 0.87f, 0.88f, 0.89f, 0.89f, 0.9f, 0.9f, 0.91f, 0.91f, 0.92f, 0.93f, 0.93f, 0.94f, 0.94f, 0.95f, 0.95f, 0.96f, 0.97f, 0.97f, 0.98f, 0.98f, 0.99f, 0.99f, 0.99f, 0.99f, 0.99f, 0.99f, 0.99f };
        // dropshot_near_efficiency
        internal static readonly float[] DropShotNearEfficiency = { 0.8f, 0.81f, 0.81f, 0.82f, 0.82f, 0.83f, 0.84f, 0.84f, 0.85f, 0.85f, 0.86f, 0.86f, 0.87f, 0.88f, 0.88f, 0.89f, 0.89f, 0.9f, 0.91f, 0.91f, 0.92f, 0.92f, 0.93f, 0.94f, 0.94f, 0.95f, 0.95f, 0.96f, 0.96f, 0.97f, 0.98f, 0.98f, 0.99f, 0.99f, 1f, 1f, 1f, 1f, 1f, 1f };
        // dropshot_speed
        internal static readonly float[] DropShotSpeed = { 0f, 0f, 0.01f, 0.01f, 0.02f, 0.02f, 0.02f, 0.03f, 0.03f, 0.04f, 0.04f, 0.04f, 0.05f, 0.05f, 0.06f, 0.06f, 0.06f, 0.07f, 0.07f, 0.08f, 0.08f, 0.08f, 0.09f, 0.09f, 0.1f, 0.1f, 0.1f, 0.11f, 0.11f, 0.12f, 0.12f, 0.12f, 0.13f, 0.13f, 0.14f, 0.14f, 0.14f, 0.14f, 0.14f, 0.14f };
        // precision_efficiency
        internal static readonly float[] PrecisionEfficiency = { 1f, 1f, 1f, 0.99f, 0.99f, 0.98f, 0.98f, 0.97f, 0.96f, 0.94f, 0.93f, 0.92f, 0.9f, 0.88f, 0.86f, 0.84f, 0.82f, 0.8f, 0.77f, 0.75f, 0.72f, 0.69f, 0.66f, 0.63f, 0.6f, 0.57f, 0.53f, 0.49f, 0.46f, 0.42f, 0.38f, 0.33f, 0.29f, 0.24f, 0.2f, 0.2f, 0.2f, 0.2f, 0.2f, 0.2f };
        // serve_short_efficiency
        internal static readonly float[] ServeShortEfficiency = { 0f, 0.04f, 0.08f, 0.12f, 0.16f, 0.2f, 0.24f, 0.28f, 0.32f, 0.36f, 0.4f, 0.44f, 0.48f, 0.52f, 0.56f, 0.6f, 0.64f, 0.68f, 0.72f, 0.76f, 0.8f, 0.84f, 0.88f, 0.92f, 0.96f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        // throw_efficiency
        internal static readonly float[] ThrowEfficiency = { 0.7f, 0.71f, 0.72f, 0.73f, 0.74f, 0.74f, 0.75f, 0.76f, 0.77f, 0.78f, 0.79f, 0.8f, 0.81f, 0.81f, 0.82f, 0.83f, 0.84f, 0.85f, 0.86f, 0.87f, 0.88f, 0.89f, 0.89f, 0.9f, 0.91f, 0.92f, 0.93f, 0.94f, 0.95f, 0.96f, 0.96f, 0.97f, 0.98f, 0.99f, 1f, 1f, 1f, 1f, 1f, 1f };
        // min_perfect_range
        internal static readonly float[] MinPerfectRange = { 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f, 1.35f };
        // max_perfect_range
        internal static readonly float[] MaxPerfectRange = { 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f, 1.5f };
        // min_good_range
        internal static readonly float[] MinGoodRange = { 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f };
        // max_good_range
        internal static readonly float[] MaxGoodRange = { 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f, 1.25f };
    }
}
