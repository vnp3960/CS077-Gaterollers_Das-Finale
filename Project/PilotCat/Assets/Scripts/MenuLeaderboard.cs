using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using PilotCat.Core;
using CoreLeaderboardEntry = PilotCat.Core.LeaderboardEntry;

// Leaderboard page on the title screen: shows the cloud top 10 without having to play.
// Button On Click hookups: LeaderboardButton -> Open, the page's Back button -> Close.
public class MenuLeaderboard : MonoBehaviour
{
    [Header("Pages")]
    public GameObject menuButtons;          // MainMenuGroup: hidden while the leaderboard is open
    public GameObject leaderboardPanel;     // the Leaderboard page
    public TMP_Text boardText;              // where the top 10 is written

    [Header("Look")]
    public Color titleColor = new Color(1f, 0.835f, 0.29f);   // gold, like the briefing
    public string subtitle = "Top 10 pilots";
    public string emptyMessage = "No scores yet. Go set the first one!";

    readonly List<CoreLeaderboardEntry> displayedEntries = new List<CoreLeaderboardEntry>();
    bool isLoading;
    int refreshToken;

    void Start()
    {
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        _ = WarmUpCloudAsync();
    }

    async Task WarmUpCloudAsync()
    {
        await CloudLeaderboardService.EnsureReadyAsync();
    }

    void Update()
    {
        if (leaderboardPanel == null) return;

        if (leaderboardPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                Close();
        }
        else if (Input.GetKeyDown(KeyCode.L))
        {
            Open();
        }
    }

    public void Open()
    {
        if (leaderboardPanel == null) return;
        leaderboardPanel.SetActive(true);
        if (menuButtons != null) menuButtons.SetActive(false);
        _ = RefreshAsync();   // fetch fresh cloud scores every time the page opens
    }

    public void Close()
    {
        refreshToken++; // cancels any in-flight refresh from updating UI after closing
        isLoading = false;
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (menuButtons != null) menuButtons.SetActive(true);
    }

    async Task RefreshAsync()
    {
        if (boardText == null) return;

        int currentToken = ++refreshToken;
        isLoading = true;
        Redraw("Loading cloud leaderboard...");

        List<CoreLeaderboardEntry> cloudEntries =
            await CloudLeaderboardService.GetTopEntriesAsync(Leaderboard.MaxEntries);

        if (currentToken != refreshToken || leaderboardPanel == null || !leaderboardPanel.activeSelf)
            return;

        displayedEntries.Clear();
        if (cloudEntries != null && cloudEntries.Count > 0)
        {
            displayedEntries.AddRange(cloudEntries);
        }

        isLoading = false;
        string statusLine = displayedEntries.Count == 0 ? emptyMessage : subtitle;
        Redraw(statusLine);
    }

    void Redraw(string statusLine)
    {
        if (boardText == null) return;

        string gold = ColorUtility.ToHtmlStringRGB(titleColor);
        var text = new StringBuilder();

        text.Append("<color=#").Append(gold).Append("><size=130%><b>LEADERBOARD</b></size></color>\n");
        text.Append(statusLine).Append("\n\n");

        // Monospace so the columns line up (same layout as the end-of-game leaderboard)
        text.Append("<mspace=0.6em>");
        text.Append("<color=#").Append(gold).Append("><b>").Append(Row("#", "NAME", "FISH", "KILLS", "SCORE")).Append("</b></color>\n");
        for (int i = 0; i < Leaderboard.MaxEntries; i++)
        {
            if (!isLoading && i < displayedEntries.Count)
            {
                CoreLeaderboardEntry e = displayedEntries[i];
                text.Append(Row((i + 1) + ".", e.name, e.fish.ToString(), e.kills.ToString(), e.score.ToString()));
            }
            else
            {
                text.Append(Row((i + 1) + ".", "-----", "-", "-", "-"));
            }
            text.Append("\n");
        }
        text.Append("</mspace>");

        boardText.text = text.ToString();
    }

    static string Row(string rank, string name, string fish, string kills, string score)
    {
        return string.Format("{0,3} {1,-5} {2,5} {3,6} {4,7}", rank, name, fish, kills, score);
    }
}