using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PilotCat.Core;

public enum CargoActionId
{
    CatNip_Speed2x_3s,
    CatNip_DualGun_3s,
    FishSnack_Shield_2s,
    FishSnack_Invulnerable_6s
}

[Serializable]
public class CargoActionOption
{
    public CargoActionId actionId;
    public ItemType itemType;
    public int cost;
    public string title;
    public string effectSummary;
    public Sprite icon;
}

public class CargoTierMenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private PilotInventory inventory;
    [SerializeField] private Transform listContainer;
    [SerializeField] private CargoActionRowUI rowPrefab;
    [SerializeField] private Button activateButton;
    [SerializeField] private TMP_Text footerStatusText;

    [Header("Cat Glow (6s Invulnerability)")]
    [Tooltip("Optional: Drag PilotCat_Aircraft here. If left empty, uses inventory's GameObject.")]
    [SerializeField] private Transform catRoot;
    [Tooltip("Optional: Assign specific Renderers. If left empty, auto-finds all child Renderers under Cat Root.")]
    [SerializeField] private Renderer[] catRenderers;
    [SerializeField] private Color invulnerableGlowColor = new Color(1f, 0.831f, 0.231f, 1f);
    [SerializeField] private float glowPulseSpeed = 10f;
    [SerializeField] private float emissionStrength = 1.6f;
    [SerializeField] private float glowFadeDuration = 1.5f;

    [Header("Icons")]
    [SerializeField] private Sprite catNipIcon;
    [SerializeField] private Sprite fishSnackIcon;

    [Header("Audio")]
    [SerializeField] private AudioSource uiAudioSource;
    [Tooltip("Optional: Drag your background music AudioSource here. If left empty, auto-detects any looping AudioSource.")]
    [SerializeField] private AudioSource musicAudioSource;
    [SerializeField] private float invulnerableMusicPitch = 1.25f;
    [SerializeField] private AudioClip selectSound;
    [SerializeField] private AudioClip activateSound;
    [SerializeField] private AudioClip transformSound;
    [SerializeField] private AudioClip lockedSound;
    [Range(0f, 1f)][SerializeField] private float uiVolume = 0.7f;
    [Range(0f, 1f)][SerializeField] private float transformVolume = 0.85f;
    [SerializeField] private Vector2 selectPitchRange = new Vector2(0.96f, 1.04f);

    [Header("Buff Tuning")]
    [SerializeField] private float speedMultiplier = 2f;
    [SerializeField] private float speedDuration = 3f;
    [SerializeField] private float dualGunDuration = 3f;
    [SerializeField] private int shortShieldCost = 3;
    [SerializeField] private float shortShieldDuration = 2f;
    [SerializeField] private int longShieldCost = 6;
    [SerializeField] private float longShieldDuration = 6f;
    [SerializeField] private float invulnerableSpeedMultiplier = 1.5f;

    public event Action<float> OnSpeedMultiplierChanged;
    public event Action<bool> OnDualGunChanged;
    public event Action<bool> OnShieldChanged;
    public event Action<bool> OnInvulnerabilityChanged;

    private struct MaterialSnapshot
    {
        public Material material;
        public bool hasColor;
        public Color baseColor;
        public bool hasEmissionColor;
        public Color baseEmissionColor;
        public bool emissionWasEnabled;
    }

    private readonly List<CargoActionOption> options = new List<CargoActionOption>();
    private readonly List<CargoActionRowUI> spawnedRows = new List<CargoActionRowUI>();
    private readonly List<MaterialSnapshot> materialSnapshots = new List<MaterialSnapshot>();

    private int selectedIndex = 0;
    private int openFrameCount = -1;
    private bool isOpen = false;
    private bool reopenedPauseOnClose = false;
    private float normalMusicPitch = 1f;

    private float boostSpeedMultiplier = 1f;
    private float invulnSpeedMultiplier = 1f;
    private float currentSpeedMultiplier = 1f;
    private bool isDualGunActive = false;
    private bool isShieldActive = false;
    private bool isInvulnerable = false;

    private Coroutine speedRoutine;
    private Coroutine dualGunRoutine;
    private Coroutine shieldRoutine;
    private Coroutine invulnerabilityRoutine;

    public float CurrentSpeedMultiplier => currentSpeedMultiplier;
    public bool IsDualGunActive => isDualGunActive;
    public bool IsShieldActive => isShieldActive;
    public bool IsInvulnerable => isInvulnerable;
    public bool IsOpen => isOpen;

    private void Awake()
    {
        ResolveCatRenderers();
        CacheRendererMaterials();
        ApplyGlowState(false, 0f, 0f);
        BuildDefaultOptions();

        if (musicAudioSource != null)
            normalMusicPitch = musicAudioSource.pitch;

        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (activateButton != null)
            activateButton.onClick.AddListener(TriggerSelectedOption);
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnItemChanged += HandleItemChanged;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnItemChanged -= HandleItemChanged;

        boostSpeedMultiplier = 1f;
        invulnSpeedMultiplier = 1f;
        RecalculateSpeedMultiplier();

        ApplyGlowState(false, 0f, 0f);

        if (musicAudioSource != null)
            musicAudioSource.pitch = normalMusicPitch;

        if (isOpen)
        {
            isOpen = false;
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (isOpen) Close();
            else Open();
            return;
        }

        if (!isOpen) return;

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            if (panelRoot == null || !EventSystem.current.currentSelectedGameObject.transform.IsChildOf(panelRoot.transform))
                EventSystem.current.SetSelectedGameObject(null);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            MoveSelection(1);
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            MoveSelection(-1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            TriggerSelectedOption();
    }

    private bool IsOptionUnlocked(int index)
    {
        if (index < 0 || index >= options.Count || inventory == null) return false;
        var opt = options[index];
        return inventory.GetCount(opt.itemType) >= opt.cost;
    }

    private int FindFirstUnlockedIndex()
    {
        for (int i = 0; i < options.Count; i++)
        {
            if (IsOptionUnlocked(i))
                return i;
        }
        return -1;
    }

    private void MoveSelection(int delta)
    {
        if (options.Count == 0) return;

        int start = IsOptionUnlocked(selectedIndex) ? selectedIndex : FindFirstUnlockedIndex();
        if (start == -1)
        {
            PlayUiClip(lockedSound);
            RefreshFooterAndButton();
            return;
        }

        for (int step = 1; step <= options.Count; step++)
        {
            int candidate = (start + delta * step + options.Count * options.Count) % options.Count;
            if (IsOptionUnlocked(candidate))
            {
                SelectIndex(candidate, playSound: true);
                return;
            }
        }

        PlayUiClip(lockedSound);
    }

    private void BuildDefaultOptions()
    {
        options.Clear();
        options.Add(new CargoActionOption
        {
            actionId = CargoActionId.CatNip_Speed2x_3s,
            itemType = ItemType.CatNip,
            cost = 3,
            title = "Cat Nip Boost",
            effectSummary = $"Speed x{speedMultiplier:0.#} for {speedDuration:0.#}s",
            icon = catNipIcon
        });
        options.Add(new CargoActionOption
        {
            actionId = CargoActionId.CatNip_DualGun_3s,
            itemType = ItemType.CatNip,
            cost = 4,
            title = "Cat Nip Barrage",
            effectSummary = $"2-Directional Gun for {dualGunDuration:0.#}s",
            icon = catNipIcon
        });
        options.Add(new CargoActionOption
        {
            actionId = CargoActionId.FishSnack_Shield_2s,
            itemType = ItemType.FishSnack,
            cost = shortShieldCost,
            title = "Quick Fish Shield",
            effectSummary = $"Shield for {shortShieldDuration:0.#}s",
            icon = fishSnackIcon
        });
        options.Add(new CargoActionOption
        {
            actionId = CargoActionId.FishSnack_Invulnerable_6s,
            itemType = ItemType.FishSnack,
            cost = longShieldCost,
            title = "Fish Invulnerability",
            effectSummary = $"Invulnerable + Speed x{invulnerableSpeedMultiplier:0.#} for {longShieldDuration:0.#}s",
            icon = fishSnackIcon
        });
    }

    public void Open()
    {
        isOpen = true;
        Time.timeScale = 0f;

        if (pauseMenuPanel != null && pauseMenuPanel.activeSelf)
        {
            pauseMenuPanel.SetActive(false);
            reopenedPauseOnClose = true;
        }
        else
        {
            reopenedPauseOnClose = false;
        }

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (panelRoot != null)
            panelRoot.SetActive(true);

        RefreshRows();
        openFrameCount = Time.frameCount;

        int firstUnlocked = FindFirstUnlockedIndex();
        if (firstUnlocked >= 0)
        {
            SelectIndex(IsOptionUnlocked(selectedIndex) ? selectedIndex : firstUnlocked, playSound: false);
            PlayUiClip(selectSound);
        }
        else
        {
            UpdateHighlights();
            RefreshFooterAndButton();
        }
    }

    public void Close()
    {
        isOpen = false;
        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (reopenedPauseOnClose && pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
            reopenedPauseOnClose = false;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void HandleItemChanged(ItemType type, int newCount)
    {
        if (isOpen)
        {
            RefreshRows();
            if (!IsOptionUnlocked(selectedIndex))
            {
                int fallback = FindFirstUnlockedIndex();
                if (fallback >= 0)
                    SelectIndex(fallback, playSound: false);
                else
                    RefreshFooterAndButton();
            }
            else
            {
                RefreshFooterAndButton();
            }
        }
    }

    private void RefreshRows()
    {
        foreach (var row in spawnedRows)
        {
            if (row != null)
                Destroy(row.gameObject);
        }
        spawnedRows.Clear();

        if (inventory == null || rowPrefab == null || listContainer == null) return;

        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            int stock = inventory.GetCount(opt.itemType);
            bool unlocked = stock >= opt.cost;

            var row = Instantiate(rowPrefab, listContainer);
            row.transform.localScale = Vector3.one;
            row.Bind(i, opt, stock, HandleRowSelectedOrHovered, TriggerOptionAtIndex);

            var selectable = row.GetComponentInChildren<Selectable>();
            if (selectable != null)
                selectable.interactable = unlocked;

            var canvasGroup = row.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = unlocked ? 1f : 0.45f;
                canvasGroup.interactable = unlocked;
                canvasGroup.blocksRaycasts = unlocked;
            }

            spawnedRows.Add(row);
        }

        if (listContainer is RectTransform listRect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(listRect);

        UpdateHighlights();
    }

    private void HandleRowSelectedOrHovered(int index)
    {
        if (Time.frameCount - openFrameCount <= 1)
        {
            if (IsOptionUnlocked(index) && index != selectedIndex)
                SelectIndex(index, playSound: false);
            return;
        }

        if (!IsOptionUnlocked(index))
        {
            PlayUiClip(lockedSound);
            return;
        }

        if (index != selectedIndex)
            SelectIndex(index, playSound: true);
    }

    private void SelectIndex(int index, bool playSound)
    {
        if (options.Count == 0 || !IsOptionUnlocked(index)) return;

        selectedIndex = Mathf.Clamp(index, 0, options.Count - 1);
        UpdateHighlights();

        if (playSound)
            PlayUiClip(selectSound);

        RefreshFooterAndButton();
    }

    private void RefreshFooterAndButton()
    {
        int unlockedIndex = IsOptionUnlocked(selectedIndex) ? selectedIndex : FindFirstUnlockedIndex();
        bool hasUnlocked = unlockedIndex >= 0;

        if (activateButton != null)
            activateButton.interactable = hasUnlocked;

        if (footerStatusText != null)
        {
            if (!hasUnlocked)
            {
                footerStatusText.text = "Locked — collect more CN or FS";
                return;
            }

            var opt = options[unlockedIndex];
            string unit = opt.itemType == ItemType.CatNip ? "CN" : "FS";
            footerStatusText.text = $"{opt.cost} {unit}: {opt.effectSummary}";
        }
    }

    private void UpdateHighlights()
    {
        int activeHighlight = IsOptionUnlocked(selectedIndex) ? selectedIndex : -1;

        for (int i = 0; i < spawnedRows.Count; i++)
        {
            bool selected = i == activeHighlight;
            spawnedRows[i].transform.localScale = Vector3.one;
            spawnedRows[i].SetSelected(selected);
        }
    }

    private void TriggerSelectedOption()
    {
        if (!IsOptionUnlocked(selectedIndex))
        {
            int fallback = FindFirstUnlockedIndex();
            if (fallback >= 0)
                selectedIndex = fallback;
            else
            {
                PlayUiClip(lockedSound);
                RefreshFooterAndButton();
                return;
            }
        }

        TriggerOptionAtIndex(selectedIndex);
    }

    private void TriggerOptionAtIndex(int index)
    {
        if (index < 0 || index >= options.Count || inventory == null) return;

        if (!IsOptionUnlocked(index))
        {
            PlayUiClip(lockedSound);
            return;
        }

        var opt = options[index];
        if (!inventory.TrySpendItem(opt.itemType, opt.cost))
        {
            PlayUiClip(lockedSound);
            RefreshRows();
            RefreshFooterAndButton();
            return;
        }

        PlayUiClip(activateSound);
        PlayTransformClip(transformSound);

        if (ScoreKeeper.cargo != null)
        {
            ScoreKeeper.cargo.TryRemove(opt.itemType, opt.cost);
        }
        if (ScoreKeeper.instance != null)
        {
            ScoreKeeper.instance.UpdateHud();
        }

        switch (opt.actionId)
        {
            case CargoActionId.CatNip_Speed2x_3s:
                StartTimedBuff(ref speedRoutine, SpeedCoroutine(speedMultiplier, speedDuration));
                break;

            case CargoActionId.CatNip_DualGun_3s:
                StartTimedBuff(ref dualGunRoutine, DualGunCoroutine(dualGunDuration));
                break;

            case CargoActionId.FishSnack_Shield_2s:
                StartTimedBuff(ref shieldRoutine, ShieldCoroutine(shortShieldDuration));
                break;

            case CargoActionId.FishSnack_Invulnerable_6s:
                StartTimedBuff(ref invulnerabilityRoutine, InvulnerabilityCoroutine(longShieldDuration));
                break;
        }

        Close();
    }

    private void PlayUiClip(AudioClip clip)
    {
        if (clip == null) return;

        if (uiAudioSource != null)
        {
            float prevPitch = uiAudioSource.pitch;
            if (clip == selectSound)
                uiAudioSource.pitch = UnityEngine.Random.Range(selectPitchRange.x, selectPitchRange.y);

            uiAudioSource.PlayOneShot(clip, uiVolume);
            uiAudioSource.pitch = prevPitch;
        }
        else if (Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, uiVolume);
        }
    }

    private void PlayTransformClip(AudioClip clip)
    {
        if (clip == null) return;

        if (uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(clip, transformVolume);
        }
        else if (Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, transformVolume);
        }
    }

    private AudioSource ResolveMusicSource()
    {
        if (musicAudioSource != null)
            return musicAudioSource;

        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] != null && sources[i] != uiAudioSource && sources[i].isPlaying && sources[i].loop)
            {
                musicAudioSource = sources[i];
                normalMusicPitch = musicAudioSource.pitch;
                return musicAudioSource;
            }
        }
        return null;
    }

    private void StartTimedBuff(ref Coroutine slot, IEnumerator routine)
    {
        if (slot != null)
            StopCoroutine(slot);
        slot = StartCoroutine(routine);
    }

    private void RecalculateSpeedMultiplier()
    {
        float nextMultiplier = Mathf.Max(1f, boostSpeedMultiplier, invulnSpeedMultiplier);
        if (!Mathf.Approximately(currentSpeedMultiplier, nextMultiplier))
        {
            currentSpeedMultiplier = nextMultiplier;
            OnSpeedMultiplierChanged?.Invoke(currentSpeedMultiplier);
        }
    }

    private IEnumerator SpeedCoroutine(float mult, float duration)
    {
        boostSpeedMultiplier = Mathf.Max(1f, mult);
        RecalculateSpeedMultiplier();
        yield return new WaitForSeconds(duration);
        boostSpeedMultiplier = 1f;
        RecalculateSpeedMultiplier();
        speedRoutine = null;
    }

    private IEnumerator DualGunCoroutine(float duration)
    {
        isDualGunActive = true;
        OnDualGunChanged?.Invoke(true);
        yield return new WaitForSeconds(duration);
        isDualGunActive = false;
        OnDualGunChanged?.Invoke(false);
        dualGunRoutine = null;
    }

    private IEnumerator ShieldCoroutine(float duration)
    {
        isShieldActive = true;
        OnShieldChanged?.Invoke(true);
        yield return new WaitForSeconds(duration);
        isShieldActive = false;
        OnShieldChanged?.Invoke(false);
        shieldRoutine = null;
    }

    private IEnumerator InvulnerabilityCoroutine(float duration)
    {
        isInvulnerable = true;
        invulnSpeedMultiplier = Mathf.Max(1f, invulnerableSpeedMultiplier);
        RecalculateSpeedMultiplier();
        OnInvulnerabilityChanged?.Invoke(true);

        AudioSource activeMusic = ResolveMusicSource();
        float fadeTime = Mathf.Clamp(glowFadeDuration, 0f, duration);
        float fadeStart = duration - fadeTime;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            if (activeMusic != null)
                activeMusic.pitch = invulnerableMusicPitch;

            float fadeProgress = 0f;
            if (fadeTime > 0f && elapsed >= fadeStart)
                fadeProgress = Mathf.Clamp01((elapsed - fadeStart) / fadeTime);

            float intensity = 1f - fadeProgress;
            float currentPulseSpeed = Mathf.Lerp(glowPulseSpeed, glowPulseSpeed * 0.4f, fadeProgress);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * currentPulseSpeed);
            ApplyGlowState(true, pulse, intensity);
            yield return null;
        }

        isInvulnerable = false;
        invulnSpeedMultiplier = 1f;
        RecalculateSpeedMultiplier();
        ApplyGlowState(false, 0f, 0f);

        if (activeMusic != null)
            activeMusic.pitch = normalMusicPitch;

        OnInvulnerabilityChanged?.Invoke(false);
        invulnerabilityRoutine = null;
    }

    private void ResolveCatRenderers()
    {
        bool hasAnyAssigned = false;
        if (catRenderers != null)
        {
            for (int i = 0; i < catRenderers.Length; i++)
            {
                if (catRenderers[i] != null)
                {
                    hasAnyAssigned = true;
                    break;
                }
            }
        }

        if (hasAnyAssigned) return;

        Transform targetRoot = catRoot != null ? catRoot : (inventory != null ? inventory.transform : null);
        if (targetRoot != null)
        {
            catRenderers = targetRoot.GetComponentsInChildren<Renderer>(true);
        }
    }

    private void CacheRendererMaterials()
    {
        materialSnapshots.Clear();
        if (catRenderers == null) return;

        for (int i = 0; i < catRenderers.Length; i++)
        {
            var r = catRenderers[i];
            if (r == null) continue;

            var mats = r.materials;
            for (int m = 0; m < mats.Length; m++)
            {
                var mat = mats[m];
                if (mat == null) continue;

                bool hasColor = mat.HasProperty("_BaseColor") || mat.HasProperty("_Color");
                Color baseCol = Color.white;
                if (mat.HasProperty("_BaseColor"))
                    baseCol = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    baseCol = mat.GetColor("_Color");

                bool hasEmission = mat.HasProperty("_EmissionColor");
                Color baseEmission = hasEmission ? mat.GetColor("_EmissionColor") : Color.black;
                bool emissionEnabled = mat.IsKeywordEnabled("_EMISSION");

                materialSnapshots.Add(new MaterialSnapshot
                {
                    material = mat,
                    hasColor = hasColor,
                    baseColor = baseCol,
                    hasEmissionColor = hasEmission,
                    baseEmissionColor = baseEmission,
                    emissionWasEnabled = emissionEnabled
                });
            }
        }
    }

    private void ApplyGlowState(bool active, float pulse, float intensity = 1f)
    {
        if (materialSnapshots.Count == 0)
        {
            ResolveCatRenderers();
            CacheRendererMaterials();
        }

        intensity = Mathf.Clamp01(intensity);

        for (int i = 0; i < materialSnapshots.Count; i++)
        {
            var snap = materialSnapshots[i];
            var mat = snap.material;
            if (mat == null) continue;

            if (!active || intensity <= 0.001f)
            {
                if (snap.hasColor)
                {
                    if (mat.HasProperty("_BaseColor"))
                        mat.SetColor("_BaseColor", snap.baseColor);
                    if (mat.HasProperty("_Color"))
                        mat.SetColor("_Color", snap.baseColor);
                }

                if (snap.hasEmissionColor)
                {
                    mat.SetColor("_EmissionColor", snap.baseEmissionColor);
                    if (!snap.emissionWasEnabled)
                        mat.DisableKeyword("_EMISSION");
                }
            }
            else
            {
                float blend = (0.35f + 0.65f * pulse) * intensity;

                if (snap.hasColor)
                {
                    Color tinted = Color.Lerp(snap.baseColor, invulnerableGlowColor, blend * 0.75f);
                    tinted.a = snap.baseColor.a;
                    if (mat.HasProperty("_BaseColor"))
                        mat.SetColor("_BaseColor", tinted);
                    if (mat.HasProperty("_Color"))
                        mat.SetColor("_Color", tinted);
                }

                if (snap.hasEmissionColor)
                {
                    mat.EnableKeyword("_EMISSION");
                    Color targetEmission = invulnerableGlowColor * (emissionStrength * (0.4f + 0.6f * pulse));
                    Color glowHdr = Color.Lerp(snap.baseEmissionColor, targetEmission, intensity);
                    mat.SetColor("_EmissionColor", glowHdr);
                }
            }
        }
    }
}