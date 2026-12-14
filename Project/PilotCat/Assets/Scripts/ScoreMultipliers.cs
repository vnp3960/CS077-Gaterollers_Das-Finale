using UnityEngine;
using TMPro;
using PilotCat.Core;

// Anti-camping scoring:
//  - Zone multiplier: each kill counts x1, x2 or x3 depending on whether the plane is in the back,
//    middle or front zone of where it can fly. Zone Shift moves the zone edges left, so the x3 zone
//    is bigger and starts further from where the Watch Dogs appear. Off during the boss fight.
//  - Difficulty multiplier on the final score: Easy x1, Normal x1.5, Hard x2 (numbers in Core/Difficulty.cs).
// Score = Cat Nip x kill points (x2 for the Market) x difficulty.
// Put it on ScoreKeeper, then drag in the player and the HUD text that shows the multiplier.
public class ScoreMultipliers : MonoBehaviour
{
    [Header("Zone multiplier")]
    public PlayerMover player;
    public TMP_Text multiplierText;                       // HUD text next to Kills, e.g. "x2"
    [Tooltip("Moves both zone edges left by this many units: x3 gets bigger, x1 smaller, x2 stays the same width. 0 = even thirds.")]
    public float zoneShift = 1f;
    public Color x1Color = Color.white;
    public Color x2Color = new Color(1f, 0.84f, 0.29f);   // yellow
    public Color x3Color = new Color(1f, 0.45f, 0.25f);   // orange-red

    static int earnedPoints;    // kill points from kills counted here
    static int countedKills;    // kills counted here
    int shownZone = -1;

    // The zone the plane is in right now (1, 2 or 3)
    public static int CurrentZone { get; private set; } = 1;

    // Kill points for the score. Kills not counted here (like ones loaded from a save) count as x1.
    public static int KillPoints => earnedPoints + Mathf.Max(0, ScoreKeeper.kills - countedKills);

    // This run's difficulty multiplier
    public static float DifficultyMultiplier => DifficultyRules.ScoreMultiplier(DifficultyApplier.Current);

    // e.g. "NORMAL x1.5"
    public static string DifficultyText =>
        DifficultyRules.Label(DifficultyApplier.Current) + " x" + DifficultyRules.MultiplierNumber(DifficultyMultiplier);

    // The final score for this run
    public static int FinalScore()
    {
        int baseScore = MissionMachine.FinalScore(ScoreKeeper.mission.State, ScoreKeeper.catNip, KillPoints);
        return ScoreRules.ApplyMultiplier(baseScore, DifficultyMultiplier);
    }

    // Bullet calls this when it shoots down a Watch Dog (in place of kills++)
    public static void RegisterKill()
    {
        ScoreKeeper.kills++;
        countedKills++;
        earnedPoints += CurrentZone;
    }

    void Awake()
    {
        earnedPoints = 0;
        countedKills = 0;
        CurrentZone = 1;
    }

    void Update()
    {
        MissionState state = ScoreKeeper.mission != null ? ScoreKeeper.mission.State : MissionState.Flying;
        bool off = state == MissionState.BossFight || (ScoreKeeper.mission != null && ScoreKeeper.mission.IsOver);

        CurrentZone = (player == null || off)
            ? 1
            : ScoreRules.ZoneMultiplier(player.transform.position.x, player.minX, player.maxX, zoneShift);

        if (multiplierText == null) return;

        // Hidden during the boss fight and after the game ends
        if (multiplierText.gameObject.activeSelf == off) multiplierText.gameObject.SetActive(!off);

        if (!off && CurrentZone != shownZone)
        {
            shownZone = CurrentZone;
            multiplierText.text = "x" + CurrentZone;
            multiplierText.color = CurrentZone == 3 ? x3Color : (CurrentZone == 2 ? x2Color : x1Color);
        }
    }
}