using System.Collections.Generic;
using UnityEngine;
using PilotCat.Core;

// Makes Watch Dogs weave up and down, so you can't farm them from one spot,
// and keeps nearby dogs spaced apart top-to-bottom so there's room to fly and shoot.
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

    [Header("Spacing (keeps dogs apart top-to-bottom)")]
    public bool keepApart = true;
    [Tooltip("Open space you want between two nearby Watch Dogs, top to bottom. The plane is about 0.8 tall.")]
    public float minGap = 1.5f;
    [Tooltip("Dogs closer than this left-to-right count as nearby")]
    public float nearbyDistance = 8f;
    [Tooltip("How much of a weaving dog's wave counts as taken space: 1 = all of it, 0 = just its center line")]
    [Range(0f, 1f)] public float waveCounts = 0.5f;
    [Tooltip("If a weaving dog doesn't fit, it flies straight instead (straight dogs take less room)")]
    public bool flyStraightIfNoRoom = true;
    [Tooltip("If it still doesn't fit, it doesn't spawn at all (a few fewer dogs)")]
    public bool skipIfNoRoom = true;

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

    // Every Watch Dog in the scene, so a new one can see where the others are
    static readonly List<WatchDogWeave> all = new List<WatchDogWeave>();

    ScrollLeft mover;
    Quaternion baseRotation;
    float size, wavesPerSecond, phase, centerY, age, lastOffset, tilt, halfHeight;
    bool placed;

    // Clears the list when Play starts (needed because domain reload is off)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetList()
    {
        all.Clear();
    }

    void Awake()
    {
        all.Add(this);
    }

    void OnDestroy()
    {
        all.Remove(this);
    }

    // How far up and down from its center line this dog can reach
    float Reach => halfHeight + size * waveCounts;

    void Start()
    {
        mover = GetComponent<ScrollLeft>();
        baseRotation = transform.rotation;

        // Half the dog's height, from its Box Collider
        BoxCollider box = GetComponent<BoxCollider>();
        halfHeight = box != null ? box.size.y * Mathf.Abs(transform.lossyScale.y) * 0.5f : 0.95f;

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

        // Its own wave size, speed and timing
        if (style != WeaveStyle.Straight)
        {
            bool zig = style == WeaveStyle.Zigzag;
            size = Random.Range(zig ? zigzagSizeMin : bobSizeMin, zig ? zigzagSizeMax : bobSizeMax) * Mathf.Max(0f, difficultySize);
            wavesPerSecond = Random.Range(zig ? zigzagSpeedMin : bobSpeedMin, zig ? zigzagSpeedMax : bobSpeedMax);
            phase = Random.value;
            size = WeaveRules.FitSize(size, minY, maxY);   // keep the whole wave on screen
        }

        // Find a spot with room around it
        if (!FindRoom())
        {
            if (style != WeaveStyle.Straight && flyStraightIfNoRoom)
            {
                style = WeaveStyle.Straight;
                size = 0f;
                if (!FindRoom() && skipIfNoRoom) { RemoveSelf(); return; }
            }
            else if (skipIfNoRoom)
            {
                RemoveSelf();
                return;
            }
        }
        placed = true;

        if (style == WeaveStyle.Straight)
        {
            Place(0f);
            enabled = false;   // flies straight like before
            return;
        }

        lastOffset = WeaveRules.Offset(style, 0f, size, wavesPerSecond, phase);
        Place(lastOffset);
    }

    // Picks this dog's center line. False = no spot leaves Min Gap to the nearby dogs.
    bool FindRoom()
    {
        float low = minY + size, high = maxY - size;
        if (!keepApart)
        {
            centerY = WeaveRules.FitCenter(transform.position.y, size, minY, maxY);
            return true;
        }

        // Where the nearby dogs are, and how much room each one takes
        List<float> centers = new List<float>();
        List<float> reaches = new List<float>();
        float x = transform.position.x;
        foreach (WatchDogWeave other in all)
        {
            if (other == null || other == this || !other.placed) continue;
            if (Mathf.Abs(other.transform.position.x - x) > nearbyDistance) continue;
            centers.Add(other.centerY);
            reaches.Add(other.Reach);
        }

        float[] tries = new float[12];
        for (int i = 0; i < tries.Length; i++) tries[i] = Random.value;

        return SpacingRules.PickCenter(transform.position.y, low, high, Reach, centers, reaches, minGap, tries, out centerY);
    }

    // No room: this dog never shows up
    void RemoveSelf()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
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