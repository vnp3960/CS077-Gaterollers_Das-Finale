using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Runs the boss fight that starts after either delivery.
// Put this on an empty object in MainScene and drag the boss model into Boss Model.
// It builds BossDogg, the "BOSS INCOMING" warning, the player's hearts and the
// boss health bar by itself at runtime, so there's nothing else to set up.
public class BossFight : MonoBehaviour
{
    public static BossFight instance;

    [Header("Boss Look")]
    public GameObject bossModel;               // drag the Watch Dog boss FBX here
    public Texture2D bossTexture;              // optional: the boss colour texture, if the model shows up untextured
    public Vector3 bossModelRotation = new Vector3(-90f, 180f, 0f); // same facing as the Watch Dogs; can be changed live in Play mode
    public float bossSize = 4f;                // his longest side; Watch Dogs are about 1.9
    public string bossName = "BOSSDOGG";

    [Header("Arena")]
    public float bossX = 7.5f;                 // where he sits on the right
    public float bossMinY = -2.5f;
    public float bossMaxY = 2.5f;
    public float riseFromY = -12f;             // starts below the screen
    public Vector2 playerStart = new Vector2(-6f, 0f);
    public float introTime = 3f;               // how long BOSS INCOMING shows while he rises

    [Header("Boss Stats")]
    public int bossHealth = 25;
    public float moveSpeed = 2.5f;
    public float dodgeSpeed = 8f;
    [Range(0f, 1f)] public float dodgeChance = 0.5f;   // chance he dodges each bullet aimed at him
    public float dodgeLookAhead = 6f;                  // how far ahead he notices bullets

    [Header("Boss Shooting")]
    public int burstMin = 4;
    public int burstMax = 5;
    public float shotSpacing = 0.12f;
    public float burstCooldownMin = 1.6f;
    public float burstCooldownMax = 2.4f;
    public float enragedCooldownScale = 0.7f;   // below half health he shoots more often
    public float bossBulletSpeed = 9f;
    public float bossBulletSize = 0.4f;
    public Color bossBulletColor = new Color(1f, 0.45f, 0.1f);
    public GameObject bossBulletPrefab;         // optional: leave empty for glowing orange balls

    [Header("Player")]
    public int playerHearts = 3;

    [Header("Effects")]
    public GameObject hitEffect;                // drag BalloonPop here
    public Color hitFlashColor = new Color(1f, 0.35f, 0.35f);
    public AudioClip hitSound;                  // e.g. the explosion sound
    [Range(0f, 1f)] public float hitVolume = 0.4f;
    public AudioClip defeatSound;
    public AudioClip warningSound;

    [Header("UI")]
    public TMP_FontAsset uiFont;                // optional: e.g. Fredoka-Bold SDF

    bool running;
    BossDogg boss;
    PlayerMover player;
    Material bulletMaterial;
    Sprite heartSprite;

    // UI built at runtime
    GameObject uiRoot, warningGroup, heartsRoot, bossBarRoot;
    TextMeshProUGUI warningText;
    Image[] heartImages;
    Image barFill;
    float barShown = 1f, barTarget = 1f, barFlash;

    static readonly Color HeartFull = new Color(0.93f, 0.16f, 0.24f);
    static readonly Color HeartEmpty = new Color(0.15f, 0.15f, 0.15f, 0.55f);
    static readonly Color BarColor = new Color(0.95f, 0.25f, 0.15f);

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ---------- Start of the fight ----------

    // Called by ScoreKeeper right after a delivery
    public void Begin()
    {
        if (running) return;
        running = true;

        player = FindFirstObjectByType<PlayerMover>();
        StopSpawnersAndClear();
        BuildUI();
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        if (warningGroup != null) warningGroup.SetActive(true);
        PlaySound(warningSound, 0.8f);

        // Duke glides to the left while BossDogg rises on the right
        float z = player != null ? player.transform.position.z : 0f;
        if (player != null)
        {
            player.BeginBossFight(playerHearts);
            player.GlideTo(new Vector3(playerStart.x, playerStart.y, z), introTime * 0.6f);
        }

        boss = SpawnBoss(new Vector3(bossX, riseFromY, z));
        yield return boss.StartCoroutine(boss.RiseTo(new Vector3(bossX, 0f, z), introTime));

        if (uiRoot != null)
        {
            warningGroup.SetActive(false);
            heartsRoot.SetActive(true);
            bossBarRoot.SetActive(true);
            ShowHearts(playerHearts, playerHearts);
        }

        if (player != null) player.EndBossIntro();
        if (ScoreKeeper.instance != null) ScoreKeeper.instance.ShowMessage("Take down " + bossName + "!");
        boss.StartFighting();
    }

    // Cat Nip and Watch Dogs stop; Fish Snacks keep coming so the player can make shields
    void StopSpawnersAndClear()
    {
        foreach (Spawner s in FindObjectsByType<Spawner>(FindObjectsSortMode.None))
        {
            bool isFish = s.prefab != null && s.prefab.CompareTag("FishSnack");
            if (!isFish) s.enabled = false;
        }

        // Clear everything still scrolling (Watch Dogs, Cat Nip, beacons) except fish
        foreach (ScrollLeft mover in FindObjectsByType<ScrollLeft>(FindObjectsSortMode.None))
        {
            if (!mover.CompareTag("FishSnack")) Destroy(mover.gameObject);
        }
    }

    BossDogg SpawnBoss(Vector3 pos)
    {
        GameObject root = new GameObject(bossName);
        root.transform.position = pos;

        Transform model;
        if (bossModel != null)
        {
            model = Instantiate(bossModel, root.transform).transform;
        }
        else
        {
            // No model assigned: a big box stands in so the fight still works
            model = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            model.SetParent(root.transform, false);
            model.localScale = new Vector3(2f, 1f, 1f);
        }
        model.localPosition = Vector3.zero;
        model.localRotation = Quaternion.Euler(bossModelRotation);

        // The script adds its own collider, so remove any that came with the model
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Destroy(c);

        if (bossTexture != null) ApplyTexture(model);

        // Scale the model so its longest side is bossSize, and centre it on the root
        Bounds b = ModelBounds(model, pos);
        float longest = Mathf.Max(b.size.x, b.size.y);
        float k = longest > 0.0001f ? bossSize / longest : 1f;
        model.localScale *= k;
        Vector3 newCenter = pos + (b.center - pos) * k;
        model.position += pos - newCenter;
        Vector3 size = b.size * k;

        // Trigger collider a bit smaller than the model, so hits feel fair
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = new Vector3(size.x * 0.85f, size.y * 0.85f, Mathf.Max(size.z, 2f));

        BossDogg dogg = root.AddComponent<BossDogg>();
        dogg.Setup(this, model, player != null ? player.transform : null);
        return dogg;
    }

    static Bounds ModelBounds(Transform model, Vector3 fallbackCenter)
    {
        Renderer[] rs = model.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(fallbackCenter, Vector3.one);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    void ApplyTexture(Transform model)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = lit != null ? new Material(lit) : new Material(mats[i]);
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", bossTexture);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", bossTexture);
                mats[i] = m;
            }
            r.materials = mats;
        }
    }

    // ---------- Called by BossDogg ----------

    public void FireBossBullet(Vector3 pos, Vector3 dir)
    {
        GameObject b;
        if (bossBulletPrefab != null)
        {
            b = Instantiate(bossBulletPrefab, pos, Quaternion.identity);
        }
        else
        {
            b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "BossBullet";
            b.transform.position = pos;
            b.transform.localScale = Vector3.one * bossBulletSize;
            Renderer r = b.GetComponent<Renderer>();
            r.sharedMaterial = BulletMaterial(r);
        }

        Collider col = b.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        BossBullet bullet = b.GetComponent<BossBullet>();
        if (bullet == null) bullet = b.AddComponent<BossBullet>();
        bullet.velocity = dir * bossBulletSpeed;
    }

    Material BulletMaterial(Renderer r)
    {
        if (bulletMaterial != null) return bulletMaterial;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        bulletMaterial = lit != null ? new Material(lit) : new Material(r.sharedMaterial);
        if (bulletMaterial.HasProperty("_BaseColor")) bulletMaterial.SetColor("_BaseColor", bossBulletColor);
        if (bulletMaterial.HasProperty("_Color")) bulletMaterial.SetColor("_Color", bossBulletColor);
        if (bulletMaterial.HasProperty("_EmissionColor"))
        {
            bulletMaterial.EnableKeyword("_EMISSION");
            bulletMaterial.SetColor("_EmissionColor", bossBulletColor * 1.5f);
        }
        return bulletMaterial;
    }

    public void OnBossHit(Vector3 hitPoint, float healthFraction)
    {
        SpawnHitEffect(hitPoint);
        PlaySound(hitSound, hitVolume);
        barTarget = healthFraction;
        barFlash = 0.12f;
    }

    public void SpawnHitEffect(Vector3 pos)
    {
        if (hitEffect != null) Instantiate(hitEffect, pos, Quaternion.identity);
    }

    public void ClearBossBullets()
    {
        foreach (BossBullet b in FindObjectsByType<BossBullet>(FindObjectsSortMode.None)) Destroy(b.gameObject);
    }

    public void BossDefeated()
    {
        PlaySound(defeatSound, 0.9f);
        if (uiRoot != null) uiRoot.SetActive(false);
        if (ScoreKeeper.instance != null) ScoreKeeper.instance.BossDefeated();
    }

    // ---------- Called by PlayerMover ----------

    public void ShowHearts(int current, int max)
    {
        if (heartImages == null) return;
        for (int i = 0; i < heartImages.Length; i++)
        {
            heartImages[i].gameObject.SetActive(i < max);
            heartImages[i].color = i < current ? HeartFull : HeartEmpty;
        }
    }

    // ---------- UI ----------

    void Update()
    {
        if (!running || uiRoot == null) return;

        // Flashing warning
        if (warningGroup.activeSelf)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
            warningText.color = Color.Lerp(new Color(1f, 0.15f, 0.1f), Color.white, pulse * 0.6f);
            float s = 1f + 0.04f * pulse;
            warningText.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        // Health bar drains smoothly and flashes white on each hit
        if (barFill != null)
        {
            barShown = Mathf.MoveTowards(barShown, barTarget, Time.deltaTime * 1.5f);
            barFill.rectTransform.anchorMax = new Vector2(barShown, 1f);
            barFlash -= Time.deltaTime;
            barFill.color = barFlash > 0f ? Color.white : BarColor;
        }
    }

    void BuildUI()
    {
        Canvas canvas = null;
        if (ScoreKeeper.instance != null && ScoreKeeper.instance.scoreText != null)
            canvas = ScoreKeeper.instance.scoreText.canvas;
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogWarning("BossFight: no Canvas found for the boss UI"); return; }

        uiRoot = NewUI("BossFightUI", canvas.rootCanvas.transform);
        Stretch(uiRoot.GetComponent<RectTransform>());
        uiRoot.transform.SetAsFirstSibling(); // the end-of-game text still draws on top

        // BOSS INCOMING: a dark red band with big flashing text
        warningGroup = NewUI("Warning", uiRoot.transform);
        Stretch(warningGroup.GetComponent<RectTransform>());
        Image band = NewImage("Band", warningGroup.transform, new Color(0.45f, 0f, 0f, 0.55f), null);
        Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400f, 220f));
        warningText = NewText("WarningText", warningGroup.transform, "BOSS INCOMING", 120f, Color.red, TextAlignmentOptions.Center);
        Place(warningText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, 200f));
        warningGroup.SetActive(false);

        // Player hearts: top-left, under the score
        heartSprite = MakeHeartSprite();
        heartsRoot = NewUI("Hearts", uiRoot.transform);
        Place(heartsRoot.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -110f), new Vector2(300f, 70f));
        heartImages = new Image[Mathf.Max(playerHearts, 1)];
        for (int i = 0; i < heartImages.Length; i++)
        {
            heartImages[i] = NewImage("Heart" + (i + 1), heartsRoot.transform, HeartFull, heartSprite);
            Place(heartImages[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 76f, 0f), new Vector2(64f, 64f));
        }
        heartsRoot.SetActive(false);

        // Boss health bar with his name: top-right, above where he flies
        bossBarRoot = NewUI("BossBar", uiRoot.transform);
        Place(bossBarRoot.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(560f, 90f));

        TextMeshProUGUI label = NewText("BossName", bossBarRoot.transform, bossName, 40f, Color.white, TextAlignmentOptions.Center);
        Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 48f));

        Image border = NewImage("Border", bossBarRoot.transform, new Color(0f, 0f, 0f, 0.85f), null);
        Place(border.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 36f));
        Image back = NewImage("Back", border.transform, new Color(0.3f, 0.05f, 0.05f, 1f), null);
        Stretch(back.rectTransform, 4f);
        barFill = NewImage("Fill", back.transform, BarColor, null);
        RectTransform fr = barFill.rectTransform;
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        bossBarRoot.SetActive(false);

        barShown = barTarget = 1f;
    }

    // ---------- Small UI helpers ----------

    static GameObject NewUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static Image NewImage(string name, Transform parent, Color color, Sprite sprite)
    {
        Image img = NewUI(name, parent).AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sprite != null) img.preserveAspect = true;
        return img;
    }

    TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = NewUI(name, parent).AddComponent<TextMeshProUGUI>();
        if (uiFont != null) t.font = uiFont;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    // A white heart drawn in code, tinted red or grey by the Image colour
    static Sprite MakeHeartSprite()
    {
        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float u = ((x + 0.25f + sx * 0.5f) / s - 0.5f) * 2.6f;
                        float v = ((y + 0.25f + sy * 0.5f) / s - 0.42f) * 2.6f;
                        float a = u * u + v * v - 1f;
                        if (a * a * a - u * u * v * v * v <= 0f) inside++;
                    }
                }
                px[y * s + x] = new Color32(255, 255, 255, (byte)(inside * 255 / 4));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    static void PlaySound(AudioClip clip, float volume)
    {
        if (clip != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, volume);
    }
}
