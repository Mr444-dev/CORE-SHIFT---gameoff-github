using UnityEngine;

namespace CoreShift
{
    [CreateAssetMenu(menuName = "CORE SHIFT/Balance", fileName = "CoreShiftBalance")]
    public sealed class CoreShiftBalance : ScriptableObject
    {
        public const float HeavySpreadAngleDegrees = 12f;

        [Header("Arena")]
        [Min(1f)] public float roundSeconds = 90f;
        [Min(1f)] public float arenaWidth = 30f;
        [Min(1f)] public float arenaHeight = 16f;
        [Min(1f)] public float cameraHeight = 18f;

        [Header("Possession and energy")]
        [Min(0f)] public float maxEnergy = 100f;
        [Min(0f)] public float controlledDrainPerSecond = 6.25f;
        [Min(0f)] public float cursorRadius = 1.25f;
        [Min(0f)] public float possessionCooldown = 1.5f;
        [Min(0f)] public float possessionProtection = 0.18f;
        [Min(0f)] public float hitProtection = 0.2f;

        [Header("Frame abilities")]
        [Min(0.1f)] public float frameAbilityCooldown = 4.5f;
        [Min(0.1f)] public float lightDashDuration = 0.18f;
        [Min(0f)] public float lightDashSpeed = 17f;
        [Min(0.1f)] public float heavyBraceDuration = 0.85f;
        [Range(0.1f, 1f)] public float heavyBraceDamageMultiplier = 0.45f;
        [Range(0.1f, 1f)] public float heavyPassiveDamageMultiplier = 0.8f;

        [Header("Arena events and escalation")]
        [Min(0f)] public float firstArenaEventMinTime = 16f;
        [Min(0f)] public float firstArenaEventMaxTime = 22f;
        [Min(1f)] public float arenaEventIntervalMin = 18f;
        [Min(1f)] public float arenaEventIntervalMax = 24f;
        [Min(0f)] public float arenaEventWarning = 1.35f;
        [Min(0f)] public float arenaSurgeDamage = 28f;
        [Min(0f)] public float arenaSurgeRadius = 2.35f;
        [Min(0f)] public float energyRelayAmount = 24f;
        [Min(0f)] public float energyRelayLifetime = 9f;
        [Min(0f)] public float arenaEventSafeDistance = 4.5f;
        [Min(0f)] public float weaponCacheLifetime = 9f;
        [Range(0f, 1f)] public float weaponCacheEventChance = 0.25f;
        [Min(1f)] public float weaponOverdriveDuration = 8f;
        [Range(1f, 2f)] public float weaponOverdriveDamageMultiplier = 1.3f;
        [Min(0f)] public float heavyBlastRadius = 1.55f;
        [Range(0f, 1f)] public float heavyBlastDamageMultiplier = 0.4f;
        [Range(1f, 2f)] public float weaponOverdriveSplashMultiplier = 1.35f;
        [Range(0.1f, 1f)] public float phaseTwoAttackPeriodMultiplier = 0.9f;
        [Range(0.1f, 1f)] public float phaseThreeAttackPeriodMultiplier = 0.78f;

        [Header("Spawning")]
        [Min(0)] public int initialEnemies = 3;
        [Min(1)] public int maxEnemyCount = 10;
        [Min(1)] public int actorPoolPerType = 11;
        [Min(1)] public int projectilePoolSize = 192;
        [Min(0f)] public float minPlayerSpawnDistance = 4f;
        [Min(0f)] public float minActorSpawnDistance = 1.2f;
        [Min(0f)] public float spawnTelegraph = 0.75f;

        [Header("Robot tuning (untested starting values)")]
        public RobotTuning light = new RobotTuning
        {
            moveSpeed = 6f,
            collisionRadius = 0.32f,
            fireInterval = 0.24f,
            projectileDamage = 25f,
            projectileSpeed = 14f,
            projectileLifetime = 3f,
            aiPreferredRange = 6.5f,
            aiOrbitSpeedFraction = 0.55f,
            aiAttackPeriod = 1.2f,
            aiTelegraph = 0.55f
        };

        public RobotTuning heavy = new RobotTuning
        {
            moveSpeed = 3.8f,
            collisionRadius = 0.48f,
            fireInterval = 0.75f,
            projectileDamage = 18f,
            projectileSpeed = 12f,
            projectileLifetime = 3f,
            aiPreferredRange = 5f,
            aiOrbitSpeedFraction = 0f,
            aiAttackPeriod = 1.8f,
            aiTelegraph = 0.72f
        };

        [System.Serializable]
        public struct RobotTuning
        {
            [Min(0f)] public float moveSpeed;
            [Min(0.01f)] public float collisionRadius;
            [Min(0.01f)] public float fireInterval;
            [Min(0f)] public float projectileDamage;
            [Min(0f)] public float projectileSpeed;
            [Min(0f)] public float projectileLifetime;
            [Min(0f)] public float aiPreferredRange;
            [Range(0f, 1f)] public float aiOrbitSpeedFraction;
            [Min(0f)] public float aiAttackPeriod;
            [Min(0f)] public float aiTelegraph;
        }

        public RobotTuning GetTuning(RobotBodyType bodyType)
        {
            return bodyType == RobotBodyType.Heavy ? heavy : light;
        }
    }
}
