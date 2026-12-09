using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PilotCat.Core;

public enum CargoActionId
{
    CatNip_Speed2x_3s,
    CatNip_DualGun_3s,
    FishSnack_Shield_2s,
    FishSnack_Shield_6s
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
    [SerializeField] private PilotInventory inventory;
    [SerializeField] private Transform listContainer;
    [SerializeField] private CargoActionRowUI rowPrefab;
    [SerializeField] private Button activateButton;
    [SerializeField] private TMP_Text footerStatusText;

    [Header("Icons")]
    [SerializeField] private Sprite catNipIcon;
    [SerializeField] private Sprite fishSnackIcon;

    [Header("Buff Tuning")]
    [SerializeField] private float speedMultiplier = 2f;
    [SerializeField] private float speedDuration = 3f;
    [SerializeField] private float dualGunDuration = 3f;
    [SerializeField] private int shortShieldCost = 3;
    [SerializeField] private float shortShieldDuration = 2f;
    [SerializeField] private int longShieldCost = 6;
    [SerializeField] private float longShieldDuration = 6f;

    public event Action<float> OnSpeedMultiplierChanged;
    public event Action<bool> OnDualGunChanged;
    public event Action<bool> OnShieldChanged;

    private readonly List<CargoActionOption> options = new List<CargoActionOption>();
    private readonly List<CargoActionRowUI> spawnedRows = new List<CargoActionRowUI>();

    private int selectedIndex = 0;
    private bool isOpen = false;

    private float currentSpeedMultiplier = 1f;
    private bool isDualGunActive = false;
    private bool isShieldActive = false;

    private Coroutine speedRoutine;
    private Coroutine dualGunRoutine;
    private Coroutine shieldRoutine;

    public float CurrentSpeedMultiplier => currentSpeedMultiplier;
    public bool IsDualGunActive => isDualGunActive;
    public bool IsShieldActive => isShieldActive;

    private void Awake()
    {
        BuildDefaultOptions();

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

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            SelectIndex((selectedIndex + 1) % options.Count);
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            SelectIndex((selectedIndex - 1 + options.Count) % options.Count);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            TriggerSelectedOption();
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
            actionId = CargoActionId.FishSnack_Shield_6s,
            itemType = ItemType.FishSnack,
            cost = longShieldCost,
            title = "Heavy Fish Shield",
            effectSummary = $"Shield for {longShieldDuration:0.#}s",
            icon = fishSnackIcon
        });
    }

    public void Open()
    {
        isOpen = true;
        if (panelRoot != null)
            panelRoot.SetActive(true);

        RefreshRows();
        SelectIndex(selectedIndex);

        if (panelRoot != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRoot.transform as RectTransform);
    }

    public void Close()
    {
        isOpen = false;
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void HandleItemChanged(ItemType type, int newCount)
    {
        if (isOpen)
        {
            RefreshRows();
            SelectIndex(selectedIndex);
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
            var row = Instantiate(rowPrefab, listContainer);
            row.Bind(i, opt, stock, SelectIndex, TriggerOptionAtIndex);
            spawnedRows.Add(row);
        }

        if (listContainer is RectTransform listRect)
            LayoutRebuilder.ForceRebuildLayoutImmediate(listRect);

        UpdateHighlights();
    }

    private void SelectIndex(int index)
    {
        if (options.Count == 0) return;
        selectedIndex = Mathf.Clamp(index, 0, options.Count - 1);
        UpdateHighlights();

        var opt = options[selectedIndex];
        int stock = inventory != null ? inventory.GetCount(opt.itemType) : 0;
        bool affordable = stock >= opt.cost;

        if (activateButton != null)
            activateButton.interactable = affordable;

        if (footerStatusText != null)
        {
            footerStatusText.text = affordable
                ? $"Press Enter/Click to use {opt.cost} {(opt.itemType == ItemType.CatNip ? "CN" : "FS")}: {opt.effectSummary}"
                : $"Need {opt.cost} {(opt.itemType == ItemType.CatNip ? "CN" : "FS")} (have {stock})";
        }
    }

    private void UpdateHighlights()
    {
        for (int i = 0; i < spawnedRows.Count; i++)
            spawnedRows[i].SetSelected(i == selectedIndex);
    }

    private void TriggerSelectedOption()
    {
        TriggerOptionAtIndex(selectedIndex);
    }

    private void TriggerOptionAtIndex(int index)
    {
        if (index < 0 || index >= options.Count || inventory == null) return;

        var opt = options[index];
        if (!inventory.TrySpendItem(opt.itemType, opt.cost))
        {
            SelectIndex(index);
            return;
        }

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

            case CargoActionId.FishSnack_Shield_6s:
                StartTimedBuff(ref shieldRoutine, ShieldCoroutine(longShieldDuration));
                break;
        }

        RefreshRows();
        SelectIndex(index);
    }

    private void StartTimedBuff(ref Coroutine slot, IEnumerator routine)
    {
        if (slot != null)
            StopCoroutine(slot);
        slot = StartCoroutine(routine);
    }

    private IEnumerator SpeedCoroutine(float mult, float duration)
    {
        currentSpeedMultiplier = mult;
        OnSpeedMultiplierChanged?.Invoke(currentSpeedMultiplier);
        yield return new WaitForSeconds(duration);
        currentSpeedMultiplier = 1f;
        OnSpeedMultiplierChanged?.Invoke(currentSpeedMultiplier);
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
}