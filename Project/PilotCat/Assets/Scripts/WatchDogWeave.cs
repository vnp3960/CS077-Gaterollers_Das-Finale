using UnityEngine;
using PilotCat.Core;

// Makes Watch Dogs weave up and down, so you can't farm them from one spot.
// Put it on the Hazard prefab, next to Scroll Left. Each dog picks how it flies when it spawns:
//   Straight (like before), Bob (smooth wave) or Zigzag (sharp diagonals, only after enough Cat Nip).
// More dogs weave as your Cat Nip goes up. Difficulty Applier makes it fewer and smaller on Easy,
// more and bigger on Hard. It only moves the dog up and down; Scroll Left still flies it forward
// at its normal speed.
public class WatchDogWeave : MonoBehaviour
{
    [Header("Who weaves")]
    [Range(0f, 1f)] public float startChance = 0.5f;   // share of dogs that weave at 0 Cat Nip
    [Range(0f, 1f)] public float maxChance = 0.75f;    // share of dogs that weave at Full Chance At Cat Nip
    public int fullChanceAtCatNip = 50;
    public int zigzagFromCatNip = 20;                  // zigzag dogs only show up after this much Cat Nip
    [Range(0f, 1f)] public float zigzagShare = 0.4f;   // once they're unlocked, this share of weavers zigzag

    [Header("Bob (smooth wave)")]
    public float bobSizeMin = 0.8f;      // how far up and down it goes, in world units
    public float bobSizeMax = 2f;
    public float bobSpeedMin = 0.3f;     // waves per second
    public float bobSpeedMax = 0.6f;

    [Header("Zigzag (sharp diagonals)")]
    public float zigzagSizeMin = 1f;
    public float zigzagSizeMax = 2.2f;
    public float zigzagSpeedMin = 0.35f;
    public float zigzagSpeedMax = 0.7f;

    [Header("Stay on screen")]
    public float minY = -4.5f;
    public float maxY = 4.5f;

    [Header("Look")]
    [Tooltip("Tilts the dog as it climbs and dives. Use a negative number if it tilts the wrong way, or 0 for no tilt.")]
    public float maxTilt = 20f;

    [Header("Testing")]
    public bool forceStyle = false;                    // tick to make every dog fly the same way
    public WeaveStyle forcedStyle = WeaveStyle.Zigzag;

    [Header("This dog (shows while playing)")]
    public WeaveStyle style;

    // Set by Difficulty Applier (1 = normal)
    public static float difficultyChance = 1f;
    public static float difficultySize = 1f;

    ScrollLeft mover;
    Quaternion baseRotation;
    float size, wavesPerSecond, phase, centerY, age, lastOffset, tilt;

    void Start()
    {
        mover = GetComponent<ScrollLeft>();
        baseRotation = transform.rotation;

        // Pick how this dog flies
        int catNip = ScoreKeeper.catNip;
        if (forceStyle)
        {
            style = forcedStyle;
        }
        else
        {
            float chance = WeaveRules.WeaveChance(catNip, startChance, maxChance, fullChanceAtCatNip, difficultyChance);
            style = WeaveRules.PickStyle(Random.value, Random.value, chance, catNip, zigzagFromCatNip, zigzagShare);
        }

        if (style == WeaveStyle.Straight)
        {
            enabled = false;   // flies straight like before
            return;
        }

        // Its own wave size, speed and timing
        bool zig = style == WeaveStyle.Zigzag;
        size = Random.Range(zig ? zigzagSizeMin : bobSizeMin, zig ? zigzagSizeMax : bobSizeMax) * Mathf.Max(0f, difficultySize);
        wavesPerSecond = Random.Range(zig ? zigzagSpeedMin : bobSpeedMin, zig ? zigzagSpeedMax : bobSpeedMax);
        phase = Random.value;

        // Keep the whole wave on screen
        size = WeaveRules.FitSize(size, minY, maxY);
        centerY = WeaveRules.FitCenter(transform.position.y, size, minY, maxY);

        lastOffset = WeaveRules.Offset(style, 0f, size, wavesPerSecond, phase);
        Place(lastOffset);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // paused

        age += dt;
        float offset = WeaveRules.Offset(style, age, size, wavesPerSecond, phase);
        float climb = (offset - lastOffset) / dt;
        lastOffset = offset;
        Place(offset);

        // Nose up when climbing, nose down when diving
        if (maxTilt != 0f)
        {
            float forward = mover != null ? Mathf.Max(0.1f, mover.speed) : 6f;
            float limit = Mathf.Abs(maxTilt);
            float angle = Mathf.Clamp(Mathf.Atan2(climb, forward) * Mathf.Rad2Deg, -limit, limit);
            float target = -Mathf.Sign(maxTilt) * angle;
            tilt = Mathf.Lerp(tilt, target, 1f - Mathf.Exp(-10f * dt));
            transform.rotation = Quaternion.AngleAxis(tilt, Vector3.forward) * baseRotation;
        }
    }

    void Place(float offset)
    {
        Vector3 p = transform.position;
        p.y = centerY + offset;
        transform.position = p;
    }

    // Shows the Stay On Screen lines in the Scene view when the prefab is selected
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(-14f, minY, 0f), new Vector3(14f, minY, 0f));
        Gizmos.DrawLine(new Vector3(-14f, maxY, 0f), new Vector3(14f, maxY, 0f));
    }
}