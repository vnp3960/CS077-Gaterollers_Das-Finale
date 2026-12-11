using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PilotCat.Core;

public class CargoActionRowUI : MonoBehaviour, IPointerEnterHandler
{
    [Header("Row References")]
    [SerializeField] private Button rowButton;
    [SerializeField] private GameObject selectedHighlight;
    [SerializeField] private Image highlightImage;
    [SerializeField] private GameObject selectionAccentBar;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private TMP_Text stockText;

    [Header("Highlight Colors")]
    [SerializeField] private Color selectedFillColor = new Color(1f, 0.831f, 0.231f, 0.32f); // #FFD43B highlight
    [SerializeField] private Color selectedTitleColor = new Color(1f, 0.88f, 0.42f, 1f);
    [SerializeField] private Color selectedDetailColor = Color.white;
    [SerializeField] private Color selectedStockColor = new Color(1f, 0.94f, 0.72f, 1f);

    private int index;
    private bool isUnlocked;
    private Action<int> onSelect;
    private Action<int> onUse;

    private Color unlockedTitleColor;
    private Color unlockedDetailColor;
    private Color unlockedStockColor;
    private Color unlockedIconColor;
    private bool colorsCached;

    private void Awake()
    {
        CacheUnlockedColors();

        if (highlightImage == null && selectedHighlight != null)
            highlightImage = selectedHighlight.GetComponent<Image>();
    }

    private void CacheUnlockedColors()
    {
        if (colorsCached) return;
        colorsCached = true;

        unlockedIconColor = iconImage != null ? iconImage.color : Color.white;
        unlockedTitleColor = titleText != null ? titleText.color : Color.white;
        unlockedDetailColor = detailText != null ? detailText.color : new Color(1f, 0.85f, 0.35f, 1f);
        unlockedStockColor = stockText != null ? stockText.color : Color.white;
    }

    public void Bind(
        int rowIndex,
        CargoActionOption option,
        int currentStock,
        Action<int> selectCallback,
        Action<int> useCallback)
    {
        CacheUnlockedColors();

        index = rowIndex;
        onSelect = selectCallback;
        onUse = useCallback;
        isUnlocked = currentStock >= option.cost;

        string unit = option.itemType == ItemType.CatNip ? "CN" : "FS";

        if (iconImage != null)
        {
            iconImage.sprite = option.icon;
            iconImage.enabled = option.icon != null;
            iconImage.color = isUnlocked ? unlockedIconColor : new Color(1f, 1f, 1f, 0.35f);
        }

        if (titleText != null)
        {
            titleText.text = $"{option.title} ({option.cost} {unit})";
            titleText.color = isUnlocked ? unlockedTitleColor : new Color(0.75f, 0.75f, 0.75f, 0.45f);
        }

        if (detailText != null)
        {
            detailText.text = option.effectSummary;
            detailText.color = isUnlocked ? unlockedDetailColor : new Color(0.75f, 0.75f, 0.75f, 0.4f);
        }

        if (stockText != null)
        {
            stockText.text = option.itemType == ItemType.CatNip
                ? $"Have: {currentStock}/50"
                : $"Have: {currentStock}";
            stockText.color = isUnlocked ? unlockedStockColor : new Color(0.85f, 0.45f, 0.45f, 0.65f);
        }

        if (rowButton != null)
        {
            rowButton.interactable = isUnlocked;
            rowButton.onClick.RemoveAllListeners();
            rowButton.onClick.AddListener(() =>
            {
                if (!isUnlocked) return;
                onSelect?.Invoke(index);
                onUse?.Invoke(index);
            });
        }

        SetSelected(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isUnlocked) return;
        onSelect?.Invoke(index);
    }

    public void SetSelected(bool selected)
    {
        CacheUnlockedColors();

        bool showSelection = selected && isUnlocked;

        if (selectedHighlight != null)
            selectedHighlight.SetActive(showSelection);

        if (selectionAccentBar != null)
            selectionAccentBar.SetActive(showSelection);

        if (highlightImage != null && showSelection)
            highlightImage.color = selectedFillColor;

        if (!isUnlocked) return;

        if (iconImage != null)
            iconImage.color = showSelection ? Color.white : unlockedIconColor;

        if (titleText != null)
            titleText.color = showSelection ? selectedTitleColor : unlockedTitleColor;

        if (detailText != null)
            detailText.color = showSelection ? selectedDetailColor : unlockedDetailColor;

        if (stockText != null)
            stockText.color = showSelection ? selectedStockColor : unlockedStockColor;
    }
}