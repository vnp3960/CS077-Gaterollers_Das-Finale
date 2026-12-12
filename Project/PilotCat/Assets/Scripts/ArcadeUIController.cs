using UnityEngine;
using TMPro;

public class ArcadeUIController : MonoBehaviour
{
    [Header("Existing UI References")]
    public GameObject briefingPanel;
    public TMP_Text messageText;
    public TMP_Text winText;

    [Header("Styled Containers")]
    public GameObject hudPill;
    public GameObject beaconAlertPill;

    void LateUpdate()
    {
        bool controlsOpen = briefingPanel != null && briefingPanel.activeInHierarchy;

        if (hudPill != null)
            hudPill.SetActive(!controlsOpen);

        bool hasAlert = !controlsOpen
            && messageText != null
            && !string.IsNullOrWhiteSpace(messageText.text);
        if (beaconAlertPill != null)
            beaconAlertPill.SetActive(hasAlert);
    }
}