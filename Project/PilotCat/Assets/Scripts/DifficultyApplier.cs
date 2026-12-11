using System;
using UnityEngine;
using TMPro;
using PilotCat.Core;

// Reads the difficulty picked in Settings and tunes the Watch Dogs, the boss fight and the gun's
// overheat to match. Put it on any object in MainScene (e.g. ScoreKeeper), then drag in
// HazardSpawner, BossFight and the plane (for its Gun Heat).
// Every number can be changed in the Inspector. 1 = no change, so Normal leaves the game as it is.
public class DifficultyApplier : MonoBehaviour
{
    [Serializable]
    public class Tuning
    {
        [Tooltip("1.5 = 50% more Watch Dogs, 0.5 = half as many")]
        public float watchDogSpawnRate = 1f;
        [Tooltip("1.2 = Watch Dogs fly 20% faster")]
        public float watchDogSpeed = 1f;
        [Tooltip("1.4 = BossDogg has 40% more health")]
        public float bossHealth = 1f;
        [Tooltip("Hearts you get in the boss fight")]
        public int playerHearts = 3;
        [Tooltip("1.2 = BossDogg's bullets fly 20% faster")]
        public float bossBulletSpeed = 1f;
        [Tooltip("Bullets added to each burst (use a negative number for fewer)")]
        public int extraBulletsPerBurst = 0;
        [Tooltip("1.3 = BossDogg fires bursts 30% more often")]
        public float bossFireRate = 1f;
        [Tooltip("1.4 = BossDogg dodges 40% more often")]
        public float bossDodging = 1f;
        [Tooltip("1.25 = the gun cools 25% faster, 0.8 = 20% slower")]
        public float gunCooling = 1f;
        [Tooltip("Seconds the gun is locked after overheating")]
        public float overheatLockTime = 1.5f;
    }

    [Header("What to tune")]
    public Spawner watchDogSpawner;     // drag HazardSpawner here (not the Cat Nip or fish spawner)
    public BossFight bossFight;         // drag BossFight here
    public GunHeat gunHeat;             // drag the plane (PilotCat_Aircraft) here
    public TMP_Text difficultyLabel;    // optional: a HUD text that shows EASY / NORMAL / HARD

    [Header("Settings for each difficulty")]
    public Tuning easy = new Tuning
    {
        watchDogSpawnRate = 0.7f,
        watchDogSpeed = 0.8f,
        bossHealth = 0.7f,
        playerHearts = 5,
        bossBulletSpeed = 0.8f,
        extraBulletsPerBurst = -1,
        bossFireRate = 0.75f,
        bossDodging = 0.6f,
        gunCooling = 1.25f,
        overheatLockTime = 1.0f
    };
    public Tuning normal = new Tuning();
    public Tuning hard = new Tuning
    {
        watchDogSpawnRate = 1.4f,
        watchDogSpeed = 1.2f,
        bossHealth = 1.4f,
        playerHearts = 2,
        bossBulletSpeed = 1.2f,
        extraBulletsPerBurst = 1,
        bossFireRate = 1.3f,
        bossDodging = 1.4f,
        gunCooling = 0.8f,
        overheatLockTime = 2.0f
    };

    [Header("Testing (Editor only)")]
    public bool useTestDifficulty = false;          // tick to try a difficulty without going through the menu
    public Difficulty testDifficulty = Difficulty.Hard;

    public static Difficulty Current { get; private set; } = DifficultyRules.Default;

    // Awake runs before the spawners and the boss fight start, so everything starts with the right numbers
    void Awake()
    {
        Difficulty difficulty = GameSettings.CurrentDifficulty;
        if (useTestDifficulty && Application.isEditor) difficulty = testDifficulty;
        Current = difficulty;

        Tuning t = difficulty == Difficulty.Easy ? easy : (difficulty == Difficulty.Hard ? hard : normal);

        if (watchDogSpawner != null)
        {
            watchDogSpawner.interval = DifficultyRules.ScaleInterval(watchDogSpawner.interval, t.watchDogSpawnRate);
            watchDogSpawner.hazardStartInterval = DifficultyRules.ScaleInterval(watchDogSpawner.hazardStartInterval, t.watchDogSpawnRate);
            watchDogSpawner.hazardFastestInterval = DifficultyRules.ScaleInterval(watchDogSpawner.hazardFastestInterval, t.watchDogSpawnRate);
            watchDogSpawner.speedMultiplier = t.watchDogSpeed;
        }

        if (bossFight != null)
        {
            bossFight.bossHealth = DifficultyRules.ScaleHealth(bossFight.bossHealth, t.bossHealth);
            bossFight.playerHearts = Mathf.Max(1, t.playerHearts);
            bossFight.bossBulletSpeed *= t.bossBulletSpeed;
            bossFight.burstMin = Mathf.Max(1, bossFight.burstMin + t.extraBulletsPerBurst);
            bossFight.burstMax = Mathf.Max(bossFight.burstMin, bossFight.burstMax + t.extraBulletsPerBurst);
            bossFight.burstCooldownMin = DifficultyRules.ScaleInterval(bossFight.burstCooldownMin, t.bossFireRate);
            bossFight.burstCooldownMax = DifficultyRules.ScaleInterval(bossFight.burstCooldownMax, t.bossFireRate);
            bossFight.dodgeChance = Mathf.Clamp01(bossFight.dodgeChance * t.bossDodging);
        }

        if (gunHeat != null)
        {
            gunHeat.coolingMultiplier = Mathf.Max(0f, t.gunCooling);
            gunHeat.overheatLockTime = Mathf.Max(0f, t.overheatLockTime);
        }

        if (difficultyLabel != null) difficultyLabel.text = DifficultyRules.Label(difficulty);
        Debug.Log("Pilot Cat difficulty: " + DifficultyRules.Label(difficulty));
    }
}