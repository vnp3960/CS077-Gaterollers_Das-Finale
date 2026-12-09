using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PilotCat.Core;

public class CargoActionRowUI : MonoBehaviour
{
    [SerializeField] private Button rowButton;
    [SerializeField] private GameObject selectedHighlight;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private TMP_Text stockText;

    private int index;
    private Action<int> onSelect;
    private Action<int> onUse;

    public void Bind(
        int rowIndex,
        CargoActionOption option,
        int currentStock,
        Action<int> selectCallback,
        Action<int> useCallback)
    {
        index = rowIndex;
        onSelect = selectCallback;
        onUse = useCallback;

        bool canAfford = currentStock >= option.cost;

        if (iconImage != null)
        {
            iconImage.sprite = option.icon;
            iconImage.enabled = option.icon != null;
        }

        if (titleText != null)
            titleText.text = $"{option.title} ({option.cost} {(option.itemType == ItemType.CatNip ? "CN" : "FS")})";

        if (detailText != null)
            detailText.text = option.effectSummary;

        if (stockText != null)
        {
            stockText.text = option.itemType == ItemType.CatNip
                ? $"Have: {currentStock}/50"
                : $"Have: {currentStock}";
        }

        if (rowButton != null)
        {
            rowButton.interactable = canAfford;
            rowButton.onClick.RemoveAllListeners();
            rowButton.onClick.AddListener(() =>
            {
                onSelect?.Invoke(index);
                if (canAfford)
                    onUse?.Invoke(index);
            });
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectedHighlight != null)
            selectedHighlight.SetActive(selected);
    }
}