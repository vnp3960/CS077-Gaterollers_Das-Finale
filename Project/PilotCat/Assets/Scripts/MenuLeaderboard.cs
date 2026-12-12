using System.Text;
using UnityEngine;
using TMPro;
using PilotCat.Core;

// Leaderboard page on the title screen: shows the saved top 10 without having to play.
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

    void Start()
    {
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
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
        Refresh();   // load fresh every time, so new scores always show
        leaderboardPanel.SetActive(true);
        if (menuButtons != null) menuButtons.SetActive(false);
    }

    public void Close()
    {
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (menuButtons != null) menuButtons.SetActive(true);
    }

    void Refresh()
    {
        if (boardText == null) return;

        Leaderboard board = LeaderboardStore.Load();
        string gold = ColorUtility.ToHtmlStringRGB(titleColor);
        var text = new StringBuilder();

        text.Append("<color=#").Append(gold).Append("><size=130%><b>LEADERBOARD</b></size></color>\n");
        text.Append(board.Count == 0 ? emptyMessage : subtitle).Append("\n\n");

        // Monospace so the columns line up (same layout as the end-of-game leaderboard)
        text.Append("<mspace=0.6em>");
        text.Append("<color=#").Append(gold).Append("><b>").Append(Row("#", "NAME", "FISH", "KILLS", "SCORE")).Append("</b></color>\n");
        for (int i = 0; i < Leaderboard.MaxEntries; i++)
        {
            if (i < board.Count)
            {
                LeaderboardEntry e = board.entries[i];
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