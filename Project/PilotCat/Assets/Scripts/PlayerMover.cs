using System.Collections;
using UnityEngine;
using PilotCat.Core;

public class PlayerMover : MonoBehaviour
{
    [Header("Flight Parameters")]
    public float verticalSpeed = 8.0f;
    public float minY = -4f;
    public float maxY = 4f;
    public float horizontalSpeed = 8.0f;
    public float minX = -9f;
    public float maxX = 6f;

    [Header("Cargo Tier Buffs")]
    public CargoTierMenuController cargoTierMenu;
    public float dualGunVerticalOffset = 0.45f;
    public float dualGunSpreadAngle = 8f; // 0 = parallel top/bottom shots, >0 = slight spread

    private float cargoSpeedMultiplier = 1f;
    private bool cargoDualGunActive = false;
    private bool cargoInvulnerableActive = false;

    [Header("Shooting")]
    public GameObject bulletPrefab;

    [Header("Audio Settings")]
    public AudioSource pickupAudio;
    public AudioClip shootSound;
    [Range(0f, 1f)] public float shootVolume = 0.3f;
    public AudioClip pickupSound;
    [Range(0f, 3f)] public float pickupVolume = 2f;

    [Header("Fish Shield")]
    public int fishPerShield = 3;     // fish spent for one shield
    public GameObject shieldVisual;   // optional bubble shown while the shield is up
    bool shieldUp;
    bool restoredFromSave;

    public bool HasShield => shieldUp;

    [Header("Boss Fight")]
    public float hitRecoverTime = 1.2f;   // blinking, can't be hit again, after losing a heart
    public float bossFightMaxX = 3f;      // how far right Duke can fly while BossDogg is on screen
    Health hearts;
    float hitCooldown;
    bool controlsLocked;
    Renderer[] planeRenderers;

    [Header("Debug")]
    public bool invulnerable = false;   // tick to fly through Watch Dogs while testing
    public int startingCatNip = 0;      // Cat Nip already in the hold at takeoff (Editor only)
    public int startingFish = 0;        // Fish Snacks already in the hold at takeoff (Editor only)

    private bool IsCurrentlyInvulnerable => (invulnerable && Application.isEditor) || cargoInvulnerableActive;

    void OnEnable()
    {
        if (cargoTierMenu != null)
        {
            cargoTierMenu.OnSpeedMultiplierChanged += HandleSpeedMultiplierChanged;
            cargoTierMenu.OnDualGunChanged += HandleDualGunChanged;
            cargoTierMenu.OnShieldChanged += HandleShieldChanged;
            cargoTierMenu.OnInvulnerabilityChanged += HandleInvulnerabilityChanged;

            cargoSpeedMultiplier = cargoTierMenu.CurrentSpeedMultiplier;
            cargoDualGunActive = cargoTierMenu.IsDualGunActive;
            cargoInvulnerableActive = cargoTierMenu.IsInvulnerable;
            if (cargoTierMenu.IsShieldActive)
                SetShield(true);
        }
    }

    void OnDisable()
    {
        if (cargoTierMenu != null)
        {
            cargoTierMenu.OnSpeedMultiplierChanged -= HandleSpeedMultiplierChanged;
            cargoTierMenu.OnDualGunChanged -= HandleDualGunChanged;
            cargoTierMenu.OnShieldChanged -= HandleShieldChanged;
            cargoTierMenu.OnInvulnerabilityChanged -= HandleInvulnerabilityChanged;
        }
    }

    void HandleSpeedMultiplierChanged(float multiplier)
    {
        cargoSpeedMultiplier = Mathf.Max(0.1f, multiplier);
    }

    void HandleDualGunChanged(bool active)
    {
        cargoDualGunActive = active;
    }

    void HandleShieldChanged(bool active)
    {
        SetShield(active);
        if (active)
            Say("Shield up!");
    }

    void HandleInvulnerabilityChanged(bool active)
    {
        cargoInvulnerableActive = active;
        if (active)
        {
            SetVisible(true);
            Say("Invulnerable for 6s!");
        }
    }

    void Start()
    {
        if (!restoredFromSave)
            SetShield(false);

        // The plane's own renderers (not the shield bubble), for blinking after a hit
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (shieldVisual != null && r.transform.IsChildOf(shieldVisual.transform)) continue;
            list.Add(r);
        }
        planeRenderers = list.ToArray();

        // Debug: start with cargo already in the hold (only works in the Editor, and skipped on save load)
        if (Application.isEditor && !restoredFromSave)
        {
            if (startingCatNip > 0)
            {
                int amount = Mathf.Min(startingCatNip, ScoreKeeper.cargo.Capacity(ItemType.CatNip));
                ScoreKeeper.cargo.TryAdd(ItemType.CatNip, amount);
            }
            if (startingFish > 0) ScoreKeeper.cargo.TryAdd(ItemType.FishSnack, startingFish);
        }
    }

    public void RestoreState(Vector3 position, bool shield)
    {
        restoredFromSave = true;
        transform.position = position;
        SetShield(shield);
    }

    void Update()
    {
        // Game is frozen during the briefing and after an ending
        if (Time.timeScale == 0f) return;

        // Blink while recovering from a hit (unless invulnerable)
        if (hitCooldown > 0f)
        {
            hitCooldown -= Time.deltaTime;
            if (IsCurrentlyInvulnerable)
                SetVisible(true);
            else
                SetVisible(hitCooldown <= 0f || Mathf.Repeat(hitCooldown, 0.2f) > 0.1f);
        }

        // No control while the boss makes his entrance
        if (controlsLocked) return;

        // W/S or Up/Down = vertical, A/D or Left/Right = horizontal
        float vInput = Input.GetAxis("Vertical");
        float hInput = Input.GetAxis("Horizontal");
        float activeHozSpeed = horizontalSpeed * cargoSpeedMultiplier;
        float activeVertSpeed = verticalSpeed * cargoSpeedMultiplier;
        Vector3 move = new Vector3(hInput * activeHozSpeed, vInput * activeVertSpeed, 0f);
        transform.Translate(move * Time.deltaTime, Space.World);

        // Keep the plane on screen
        Vector3 pos = transform.position;
        float rightLimit = InBossFight ? Mathf.Min(maxX, bossFightMaxX) : maxX;
        pos.x = Mathf.Clamp(pos.x, minX, rightLimit);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        transform.position = pos;

        // Spacebar shoots (single or 2-directional when Cat Nip Barrage is active)
        if (Input.GetKeyDown(KeyCode.Space) && bulletPrefab != null && GunHeat.TryFire())
        {
            FireBullets();
            if (pickupAudio != null && shootSound != null) pickupAudio.PlayOneShot(shootSound, shootVolume);
        }

        // E spends fish for a one-hit shield
        if (Input.GetKeyDown(KeyCode.E)) EatFish();
    }

    void FireBullets()
    {
        Vector3 baseSpawn = transform.position + Vector3.right * 1.5f;

        if (!cargoDualGunActive)
        {
            Instantiate(bulletPrefab, baseSpawn, Quaternion.identity);
            return;
        }

        Vector3 upperSpawn = baseSpawn + Vector3.up * dualGunVerticalOffset;
        Vector3 lowerSpawn = baseSpawn - Vector3.up * dualGunVerticalOffset;

        Quaternion upperRot = Quaternion.Euler(0f, 0f, dualGunSpreadAngle);
        Quaternion lowerRot = Quaternion.Euler(0f, 0f, -dualGunSpreadAngle);

        Instantiate(bulletPrefab, upperSpawn, upperRot);
        Instantiate(bulletPrefab, lowerSpawn, lowerRot);
    }

    void EatFish()
    {
        if (shieldUp) { Say("Shield already up!"); return; }

        int have = ScoreKeeper.cargo.Count(ItemType.FishSnack);
        if (!ScoreKeeper.cargo.TryRemove(ItemType.FishSnack, fishPerShield))
        {
            Say("Need " + fishPerShield + " fish! (" + have + "/" + fishPerShield + ")");
            return;
        }
        SetShield(true);
        Say("Shield up!");
    }

    void SetShield(bool on)
    {
        shieldUp = on;
        if (shieldVisual != null) shieldVisual.SetActive(on);
    }

    void SetVisible(bool on)
    {
        if (planeRenderers == null) return;
        foreach (Renderer r in planeRenderers) if (r != null) r.enabled = on;
    }

    void Say(string msg)
    {
        if (ScoreKeeper.instance != null) ScoreKeeper.instance.ShowMessage(msg);
    }

    void PlayPickup()
    {
        if (pickupAudio == null || pickupSound == null) return;
        // Stack copies to go louder than 1
        float v = pickupVolume;
        while (v > 0f)
        {
            pickupAudio.PlayOneShot(pickupSound, Mathf.Min(v, 1f));
            v -= 1f;
        }
    }

    // ---------- Boss fight ----------

    // Called by BossFight when BossDogg appears: fresh hearts, controls locked for the intro
    public void BeginBossFight(int heartCount)
    {
        hearts = new Health(heartCount);
        hitCooldown = 0f;
        SetVisible(true);
        controlsLocked = true;
    }

    public void EndBossIntro()
    {
        controlsLocked = false;
    }

    public void GlideTo(Vector3 target, float time)
    {
        StartCoroutine(Glide(target, time));
    }

    IEnumerator Glide(Vector3 target, float time)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        transform.position = target;
    }

    // A boss bullet or BossDogg himself: the shield takes it first, then a heart
    void TakeBossHit()
    {
        if (IsCurrentlyInvulnerable) return;
        if (hearts == null || hearts.IsDead || hitCooldown > 0f) return;

        if (shieldUp)
        {
            SetShield(false);
            Say("Shield broke!");
            hitCooldown = 0.5f;
            return;
        }

        hearts.TakeDamage();
        if (BossFight.instance != null) BossFight.instance.ShowHearts(hearts.Current, hearts.Max);

        if (hearts.IsDead)
        {
            SetVisible(true);
            if (ScoreKeeper.instance != null) ScoreKeeper.instance.Lose();
            return;
        }
        hitCooldown = hitRecoverTime;
    }

    static bool IsBossBody(Collider other)
    {
        BossDogg boss = other.GetComponentInParent<BossDogg>();
        return boss != null && boss.IsDangerous;
    }

    bool InBossFight => ScoreKeeper.mission.State == MissionState.BossFight;

    // ---------- Collisions ----------

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("CatNip"))
        {
            // Hold full: the bag is left behind and scrolls away
            if (!ScoreKeeper.cargo.TryAdd(ItemType.CatNip)) { Say("Hold full! Head for the beacon"); return; }
            PlayPickup();
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("FishSnack"))
        {
            // No limit on fish
            ScoreKeeper.cargo.TryAdd(ItemType.FishSnack);
            PlayPickup();
            Destroy(other.gameObject);
            if (ScoreKeeper.mission.State == MissionState.Flying &&
                ScoreKeeper.cargo.Count(ItemType.FishSnack) == ScoreKeeper.mission.MarketFishNeeded)
                Say("Market unlocked! Keep your fish to trade there");
        }
        else if (other.CompareTag("Hazard"))
        {
            // Invulnerable from 6s Fish buff or Editor debug toggle: smash/destroy the hazard without taking damage
            if (IsCurrentlyInvulnerable)
            {
                Destroy(other.gameObject);
                return;
            }

            // In the boss fight a Watch Dog costs a heart like everything else
            if (InBossFight)
            {
                TakeBossHit();
                Destroy(other.gameObject);
                return;
            }

            // The shield absorbs one hit
            if (shieldUp)
            {
                SetShield(false);
                Destroy(other.gameObject);
                Say("Shield broke!");
                return;
            }

            if (ScoreKeeper.instance != null) ScoreKeeper.instance.Lose();
        }
        else if (other.CompareTag("BeaconMarket"))
        {
            if (ScoreKeeper.instance != null) ScoreKeeper.instance.Deliver(MissionState.MarketDelivery);
        }
        else if (other.CompareTag("BeaconOrphanage"))
        {
            if (ScoreKeeper.instance != null) ScoreKeeper.instance.Deliver(MissionState.OrphanageDrop);
        }
        else if (other.GetComponent<BossBullet>() != null)
        {
            if (IsCurrentlyInvulnerable)
            {
                Destroy(other.gameObject);
                return;
            }

            TakeBossHit();
            Destroy(other.gameObject);
        }
        else if (IsBossBody(other))
        {
            TakeBossHit();
        }
    }

    // Staying inside BossDogg keeps hurting (once per recovery time)
    private void OnTriggerStay(Collider other)
    {
        if (IsBossBody(other)) TakeBossHit();
    }
}