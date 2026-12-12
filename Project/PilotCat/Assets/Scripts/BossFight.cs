using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossFight : MonoBehaviour
{
    public static BossFight instance;

    [Header("Boss")]
    public BossDogg bossPrefab;                // your BossDogg prefab or preloaded scene BossDogg
    public string bossName = "BOSSDOGG";

    [Header("Arena")]
    public float bossX = 5.5f;                 // where he sits on the right
    public float bossMinY = -2.5f;
    public float bossMaxY = 2.5f;
    public float riseFromY = -12f;             // starts below the screen
    public Vector2 playerStart = new Vector2(-6f, 0f);
    public float introTime = 3f;               // how long BOSS INCOMING shows while he rises

    [Header("Boss Stats")]
    public int bossHealth = 35;                // bumped from 25 -> 35 so both phases shine
    public float moveSpeed = 2.5f;
    public float dodgeSpeed = 8f;
    [Range(0f, 1f)] public float dodgeChance = 0.5f;
    public float dodgeLookAhead = 6f;

    [Header("Boss Shooting")]
    public int burstMin = 4;
    public int burstMax = 5;
    public float shotSpacing = 0.12f;
    public float burstCooldownMin = 1.6f;
    public float burstCooldownMax = 2.4f;
    public float enragedCooldownScale = 0.7f;
    public float bossBulletSpeed = 9f;
    public float bossBulletSize = 0.4f;
    public Color bossBulletColor = new Color(1f, 0.45f, 0.1f);
    public GameObject bossBulletPrefab;

    [Header("Mid-Fight Cargo Drops (Optional)")]
    [Tooltip("Prefabs dropped by BossDogg at 75%, 50%, and 25% health (e.g., FishSnack / CatNip prefabs).")]
    public GameObject[] bonusCargoPrefabs;

    [Header("Player")]
    public int playerHearts = 3;

    [Header("Effects")]
    public GameObject hitEffect;                // drag BalloonPop here
    public Color hitFlashColor = new Color(1f, 0.35f, 0.35f);
    public AudioClip hitSound;
    [Range(0f, 1f)] public float hitVolume = 0.4f;
    public AudioClip playerHurtSound;
    [Range(0f, 1f)] public float playerHurtVolume = 0.85f;
    public AudioClip defeatSound;
    public AudioClip warningSound;

    [Header("UI")]
    public TMP_FontAsset uiFont;

    bool running;
    int lastHearts;
    BossDogg boss;
    PlayerMover player;
    Material bulletMaterial;
    Sprite heartSprite;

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

    public void Begin()
    {
        if (running) return;
        running = true;
        lastHearts = playerHearts;

        player = FindAnyObjectByType<PlayerMover>();
        StopSpawnersAndClear();
        BuildUI();
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        if (warningGroup != null) warningGroup.SetActive(true);
        PlaySound(warningSound, 0.8f);

        float z = player != null ? player.transform.position.z : 0f;
        if (player != null)
        {
            player.BeginBossFight(playerHearts);
            player.GlideTo(new Vector3(playerStart.x, playerStart.y, z), introTime * 0.6f);
        }

        BossDogg preloaded = FindAnyObjectByType<BossDogg>(FindObjectsInactive.Include);
        if (preloaded == null && bossPrefab == null)
        {
            Debug.LogWarning("BossFight: no Boss Prefab or scene BossDogg found, skipping the boss");
            if (uiRoot != null) uiRoot.SetActive(false);
            if (player != null) player.EndBossIntro();
            if (ScoreKeeper.instance != null) ScoreKeeper.instance.BossDefeated();
            yield break;
        }

        Vector3 fightPos = preloaded != null ? preloaded.transform.position : new Vector3(bossX, 0f, z);
        boss = SpawnBoss(new Vector3(fightPos.x, riseFromY, fightPos.z));
        yield return boss.StartCoroutine(boss.RiseTo(fightPos, introTime));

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

    void StopSpawnersAndClear()
    {
        foreach (Spawner s in FindObjectsByType<Spawner>())
        {
            bool isFish = s.prefab != null && s.prefab.CompareTag("FishSnack");
            if (!isFish) s.enabled = false;
        }

        foreach (ScrollLeft mover in FindObjectsByType<ScrollLeft>())
        {
            if (!mover.CompareTag("FishSnack")) Destroy(mover.gameObject);
        }
    }

    BossDogg SpawnBoss(Vector3 pos)
    {
        BossDogg dogg = FindAnyObjectByType<BossDogg>(FindObjectsInactive.Include);
        if (dogg != null)
        {
            dogg.transform.position = pos;
            dogg.gameObject.SetActive(true);
        }
        else
        {
            dogg = Instantiate(bossPrefab, pos, bossPrefab.transform.rotation);
        }
        dogg.name = bossName;
        dogg.Setup(this, player != null ? player.transform : null);
        return dogg;
    }

    // ---------- Called by BossDogg ----------

    public void FireBossBullet(Vector3 pos, Vector3 dir, float speedMultiplier = 1f, float waveAmp = 0f, float waveFreq = 6f)
    {
        float playZ = player != null ? player.transform.position.z : 0f;
        pos.z = playZ;
        dir.z = 0f;
        if (dir.sqrMagnitude > 0.0001f) dir.Normalize();
        else dir = Vector3.left;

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
        bullet.velocity = dir * (bossBulletSpeed * speedMultiplier);
        bullet.waveAmplitude = waveAmp;
        bullet.waveFrequency = waveFreq;
    }

    public void OnBossEnraged(Vector3 bossCenter)
    {
        SpawnHitEffect(bossCenter);
        PlaySound(warningSound, 0.75f);
        if (ScoreKeeper.instance != null)
            ScoreKeeper.instance.ShowMessage(bossName + " IS ENRAGED!");
    }

    public void SpawnBonusCargo(Vector3 spawnPos)
    {
        if (bonusCargoPrefabs == null || bonusCargoPrefabs.Length == 0) return;

        GameObject prefab = bonusCargoPrefabs[Random.Range(0, bonusCargoPrefabs.Length)];
        if (prefab == null) return;

        float playZ = player != null ? player.transform.position.z : 0f;
        spawnPos.z = playZ;
        Instantiate(prefab, spawnPos, prefab.transform.rotation);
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
        foreach (BossBullet b in FindObjectsByType<BossBullet>()) Destroy(b.gameObject);
    }

    public void BossDefeated()
    {
        PlaySound(defeatSound, 0.9f);
        if (uiRoot != null) uiRoot.SetActive(false);
        if (ScoreKeeper.instance != null) ScoreKeeper.instance.BossDefeated();
    }

    public void ShowHearts(int current, int max)
    {
        if (current < lastHearts && current > 0)
        {
            PlaySound(playerHurtSound, playerHurtVolume);
        }
        lastHearts = current;

        if (heartImages == null) return;
        for (int i = 0; i < heartImages.Length; i++)
        {
            heartImages[i].gameObject.SetActive(i < max);
            heartImages[i].color = i < current ? HeartFull : HeartEmpty;
        }
    }

    void Update()
    {
        if (!running || uiRoot == null) return;

        if (warningGroup.activeSelf)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
            warningText.color = Color.Lerp(new Color(1f, 0.15f, 0.1f), Color.white, pulse * 0.6f);
            float s = 1f + 0.04f * pulse;
            warningText.rectTransform.localScale = new Vector3(s, s, 1f);
        }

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
        if (ScoreKeeper.instance != null && ScoreKeeper.instance.catNipText != null)
            canvas = ScoreKeeper.instance.catNipText.canvas;
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) { Debug.LogWarning("BossFight: no Canvas found for the boss UI"); return; }

        uiRoot = NewUI("BossFightUI", canvas.rootCanvas.transform);
        Stretch(uiRoot.GetComponent<RectTransform>());
        uiRoot.transform.SetAsFirstSibling();

        warningGroup = NewUI("Warning", uiRoot.transform);
        Stretch(warningGroup.GetComponent<RectTransform>());
        Image band = NewImage("Band", warningGroup.transform, new Color(0.45f, 0f, 0f, 0.55f), null);
        Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400f, 220f));
        warningText = NewText("WarningText", warningGroup.transform, "BOSS INCOMING", 120f, Color.red, TextAlignmentOptions.Center);
        Place(warningText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, 200f));
        warningGroup.SetActive(false);

        heartSprite = MakeHeartSprite();
        heartsRoot = NewUI("Hearts", uiRoot.transform);
        Place(heartsRoot.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -160f), new Vector2(300f, 70f));
        heartImages = new Image[Mathf.Max(playerHearts, 1)];
        for (int i = 0; i < heartImages.Length; i++)
        {
            heartImages[i] = NewImage("Heart" + (i + 1), heartsRoot.transform, HeartFull, heartSprite);
            Place(heartImages[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 76f, 0f), new Vector2(64f, 64f));
        }
        heartsRoot.SetActive(false);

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