using UnityEngine;
using UnityEngine.UI;
using PilotCat.Core;

// Overheat meter for Duke's gun.
// Every shot adds heat; about 12 shots in a row fill the bar and lock the gun for a moment
// (the bar flashes, a sizzle plays, and an optional steam puff pops off the plane).
// The bar is a small world-space canvas that follows the plane and stays level when it tilts.
// Put this on the plane (PilotCat_Aircraft). PlayerMover asks GunHeat.TryFire() before each shot.
// Difficulty Applier sets the cooling speed and lock time for Easy / Normal / Hard.
public class GunHeat : MonoBehaviour
{
    [Header("Heat")]
    public int shotsToOverheat = 12;
    public float coolDelay = 0.25f;        // seconds after the last shot before cooling starts
    public float coolPerSecond = 0.9f;     // how much of the bar cools per second (1 = a full bar in 1 s)
    public float overheatLockTime = 1.5f;  // seconds the gun is locked (Difficulty Applier sets this)
    [Range(0f, 1f)] public float unlockBelow = 0.4f;   // the bar level the gun unlocks at
    [HideInInspector] public float coolingMultiplier = 1f;   // set by Difficulty Applier

    [Header("Bar (HeatBarCanvas, follows the plane)")]
    public Transform bar;                  // the world-space canvas
    public Vector3 barOffset = new Vector3(0f, -1.1f, -0.5f);   // under the plane, a little toward the camera
    public Image fill;                     // Image Type: Filled, Horizontal, origin Left
    public CanvasGroup barGroup;           // fades the bar out when the gun is cool
    public float fadeSpeed = 6f;
    public Color flashColor = new Color(1f, 1f, 1f, 0.35f);   // the fill flashes to this while overheated

    [Header("Overheat effects")]
    public AudioSource audioSource;        // any AudioSource on the plane (e.g. the pickup one)
    public AudioClip sizzleSound;
    [Range(0f, 1f)] public float sizzleVolume = 0.7f;
    public AudioClip dryFireSound;         // click when you try to shoot while overheated
    [Range(0f, 1f)] public float dryFireVolume = 0.5f;
    public ParticleSystem steamPuff;       // optional

    static GunHeat instance;
    readonly Overheat gun = new Overheat();
    float lastDryFire = -1f;

    public float Heat => gun.Heat;
    public bool IsOverheated => gun.Locked;

    // PlayerMover calls this when Space is pressed. True = shoot, false = the gun is overheated.
    // With no GunHeat in the scene, the gun always fires.
    public static bool TryFire()
    {
        return instance == null || !instance.isActiveAndEnabled || instance.Fire();
    }

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Start()
    {
        if (barGroup != null) barGroup.alpha = 0f;
        if (fill != null) fill.fillAmount = 0f;
    }

    bool Fire()
    {
        SyncSettings();

        bool overheatedNow;
        if (!gun.TryFire(out overheatedNow))
        {
            // Overheated: a dry click instead of a shot (not on every single press)
            if (dryFireSound != null && Time.time - lastDryFire > 0.15f)
            {
                Play(dryFireSound, dryFireVolume);
                lastDryFire = Time.time;
            }
            return false;
        }

        if (overheatedNow)
        {
            Play(sizzleSound, sizzleVolume);
            if (steamPuff != null) steamPuff.Play();
        }
        return true;
    }

    void Update()
    {
        SyncSettings();
        gun.Tick(Time.deltaTime);   // stops while the game is paused or frozen

        if (fill != null)
        {
            fill.fillAmount = gun.Heat;
            // Flash while overheated, normal colors otherwise
            bool flashOn = gun.Locked && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
            fill.color = flashOn ? flashColor : Color.white;
        }

        if (barGroup != null)
        {
            float target = (gun.Heat > 0.01f || gun.Locked) ? 1f : 0f;
            barGroup.alpha = Mathf.MoveTowards(barGroup.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
        }
    }

    // Follow the plane but stay level, even when the plane tilts
    void LateUpdate()
    {
        if (bar == null) return;
        bar.position = transform.position + barOffset;
        bar.rotation = Quaternion.identity;
    }

    // Copy the Inspector numbers into the heat model, so tweaking them in Play mode works
    void SyncSettings()
    {
        gun.ShotsToOverheat = shotsToOverheat;
        gun.CoolDelay = coolDelay;
        gun.CoolPerSecond = coolPerSecond;
        gun.CoolingMultiplier = coolingMultiplier;
        gun.LockTime = overheatLockTime;
        gun.UnlockBelow = unlockBelow;
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (audioSource != null) audioSource.PlayOneShot(clip, volume);
        else if (Camera.main != null) AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, volume);
    }
}