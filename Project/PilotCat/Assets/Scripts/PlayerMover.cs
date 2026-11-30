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

    [Header("Debug")]
    public bool invulnerable = false;   // tick to fly through Watch Dogs while testing
    public int startingCatNip = 0;      // Cat Nip already in the hold at takeoff (Editor only)
    public int startingFish = 0;        // Fish Snacks already in the hold at takeoff (Editor only)

    void Start()
    {
        SetShield(false);

        // Debug: start with cargo already in the hold (only works in the Editor)
        if (Application.isEditor)
        {
            if (startingCatNip > 0)
            {
                int amount = Mathf.Min(startingCatNip, ScoreKeeper.cargo.Capacity(ItemType.CatNip));
                ScoreKeeper.cargo.TryAdd(ItemType.CatNip, amount);
            }
            if (startingFish > 0) ScoreKeeper.cargo.TryAdd(ItemType.FishSnack, startingFish);
        }
    }

    void Update()
    {
        // Game is frozen during the briefing and after an ending
        if (Time.timeScale == 0f) return;

        // W/S or Up/Down = vertical, A/D or Left/Right = horizontal
        float vInput = Input.GetAxis("Vertical");
        float hInput = Input.GetAxis("Horizontal");
        Vector3 move = new Vector3(hInput * horizontalSpeed, vInput * verticalSpeed, 0f);
        transform.Translate(move * Time.deltaTime, Space.World);

        // Keep the plane on screen
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        transform.position = pos;

        // Spacebar shoots
        if (Input.GetKeyDown(KeyCode.Space) && bulletPrefab != null)
        {
            Vector3 spawnPos = transform.position + Vector3.right * 1.5f;
            Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
            if (pickupAudio != null && shootSound != null) pickupAudio.PlayOneShot(shootSound, shootVolume);
        }

        // E spends fish for a one-hit shield
        if (Input.GetKeyDown(KeyCode.E)) EatFish();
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
            if (ScoreKeeper.cargo.Count(ItemType.FishSnack) == ScoreKeeper.mission.MarketFishNeeded)
                Say("Market unlocked! Keep your fish to trade there");
        }
        else if (other.CompareTag("Hazard"))
        {
            // Debug: Watch Dogs can't hurt you (only works in the Editor)
            if (invulnerable && Application.isEditor) return;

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
    }
}