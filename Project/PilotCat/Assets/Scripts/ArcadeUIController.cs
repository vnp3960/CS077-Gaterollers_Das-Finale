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
    public GameObject endingCard;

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

        bool hasEnding = !controlsOpen
            && winText != null
            && winText.gameObject.activeInHierarchy
            && !string.IsNullOrWhiteSpace(winText.text);
        if (endingCard != null)
            endingCard.SetActive(hasEnding);

        if (hasEnding)
        {
            string cleaned = winText.text
                .Replace("\nPress R to play again", "")
                .Replace("Press R to play again", "")
                .Trim();

            if (!cleaned.StartsWith("<color="))
            {
                int newline = cleaned.IndexOf('\n');
                if (newline > 0)
                {
                    string title = cleaned.Substring(0, newline);
                    string body = cleaned.Substring(newline);
                    cleaned = $"<color=#6B2D26><size=145%><b>{title}</b></size></color>{body}";
                }
            }

            if (winText.text != cleaned)
                winText.text = cleaned;
        }
    }
}