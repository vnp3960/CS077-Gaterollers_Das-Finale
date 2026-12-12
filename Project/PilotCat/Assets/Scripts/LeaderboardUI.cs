using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using PilotCat.Core;

// Top 10 leaderboard that pops up after the game ends.
// Put this on an object that's always on (e.g. ScoreKeeper). The panel itself is built in the scene,
// so you can move and restyle everything; this script only fills in the text.
// Right-click this component > Clear Leaderboard to wipe the saved scores while testing.
public class LeaderboardUI : MonoBehaviour
{
    public static LeaderboardUI instance;

    [Header("When to show")]
    public bool showOnLose = true;
    public bool showOnWin = false;
    public float delay = 1.5f;              // seconds the small end card shows before the leaderboard

    [Header("Panel (built in the scene)")]
    public GameObject panel;                // LeaderboardPanel
    public TMP_Text boardText;              // title, your run, and the top 10
    public GameObject nameEntry;            // holds the name box and the Save button
    public TMP_InputField nameInput;
    public Selectable selectAfterSaving;    // button to highlight after saving (Play Again)

    [Header("Look")]
    public Color titleColor = new Color(0.42f, 0.18f, 0.15f);      // same brown as the ending card title
    public Color highlightColor = new Color(0.85f, 0.33f, 0.2f);   // your new entry in the list

    // True while the player is typing a name, so R / Q shortcuts don't fire
    public static bool IsTyping =>
        instance != null && instance.nameInput != null && instance.panel != null
        && instance.panel.activeInHierarchy && instance.nameInput.isFocused;

    Leaderboard board;
    bool opened, saved;
    float waitTimer = -1f;
    string title;
    int fish, kills, score;
    int placed = -1;

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Start()
    {
        if (panel != null) panel.SetActive(false);

        if (nameInput != null)
        {
            nameInput.characterLimit = Leaderboard.NameLength;
            nameInput.lineType = TMP_InputField.LineType.SingleLine;
            // Letters and numbers only, always uppercase
            nameInput.onValidateInput = (text, index, c) => char.IsLetterOrDigit(c) ? char.ToUpperInvariant(c) : '\0';
            // Enter saves the name
            nameInput.onSubmit.AddListener(_ => SubmitName());
        }
    }

    void Update()
    {
        if (opened || ScoreKeeper.mission == null || !ScoreKeeper.mission.IsOver) return;

        bool lost = ScoreKeeper.mission.State == MissionState.ShotDown;
        if (lost ? !showOnLose : !showOnWin) return;

        // Let the small "Shot Down!" card show for a moment first (the game is frozen, so use real time)
        if (waitTimer < 0f) { waitTimer = delay; SelectionGuard.Hold(delay + 0.75f); }
        waitTimer -= Time.unscaledDeltaTime;
        if (waitTimer <= 0f) Open(lost);
    }

    void Open(bool lost)
    {
        opened = true;
        title = lost ? "SHOT DOWN!" : "MISSION COMPLETE!";
        fish = ScoreKeeper.cargo.Count(ItemType.FishSnack);
        kills = ScoreKeeper.kills;
        score = ScoreMultipliers.FinalScore();
        board = LeaderboardStore.Load();

        // Swap the small ending card for the leaderboard
        if (ScoreKeeper.instance != null && ScoreKeeper.instance.winMessage != null)
            ScoreKeeper.instance.winMessage.SetActive(false);
        if (panel != null) panel.SetActive(true);

        bool canEnter = board.Qualifies(score);
        if (nameEntry != null) nameEntry.SetActive(canEnter);

        string message;
        if (canEnter) message = "<b>New high score!</b> Type your name and press Enter";
        else if (score > 0) message = "Not in the top 10 this time";
        else message = "No score this run. Score = Cat Nip x Kills";
        Redraw(message);

        if (canEnter && nameInput != null) StartCoroutine(FocusNameBox());
    }

    IEnumerator FocusNameBox()
    {
        yield return null;   // wait a frame so the panel is fully on
        nameInput.text = "";
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(nameInput.gameObject);
        nameInput.ActivateInputField();
    }

    // Hook the Save button's On Click here (Enter in the name box also calls it)
    public void SubmitName()
    {
        if (saved || board == null || !board.Qualifies(score)) return;
        saved = true;

        string typed = nameInput != null ? nameInput.text : "";
        placed = board.Add(typed, fish, kills, score);
        LeaderboardStore.Save(board);

        if (nameEntry != null) nameEntry.SetActive(false);
        Redraw(placed >= 0 ? "Saved! You're <b>#" + (placed + 1) + "</b>" : "");
        StartCoroutine(SelectAfterSaving());
    }

    IEnumerator SelectAfterSaving()
    {
        yield return null;   // a frame later, so the same Enter press can't also click Play Again
        if (selectAfterSaving != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(selectAfterSaving.gameObject);
    }

    void Redraw(string message)
    {
        if (boardText == null || board == null) return;

        string brown = ColorUtility.ToHtmlStringRGB(titleColor);
        string highlight = ColorUtility.ToHtmlStringRGB(highlightColor);
        var text = new StringBuilder();

        text.Append("<color=#").Append(brown).Append("><size=130%><b>").Append(title).Append("</b></size></color>\n");
        text.Append("Fish ").Append(fish).Append("    Kills ").Append(kills).Append("    Score <b>").Append(score).Append("</b>  (").Append(ScoreMultipliers.DifficultyText).Append(")\n");
        if (!string.IsNullOrEmpty(message)) text.Append(message).Append("\n");
        text.Append("\n");

        // Monospace so the columns line up
        text.Append("<mspace=0.6em>");
        text.Append("<color=#").Append(brown).Append("><b>").Append(Row("#", "NAME", "FISH", "KILLS", "SCORE")).Append("</b></color>\n");
        for (int i = 0; i < Leaderboard.MaxEntries; i++)
        {
            string line;
            if (i < board.Count)
            {
                LeaderboardEntry e = board.entries[i];
                line = Row((i + 1) + ".", e.name, e.fish.ToString(), e.kills.ToString(), e.score.ToString());
            }
            else
            {
                line = Row((i + 1) + ".", "-----", "-", "-", "-");
            }

            if (i == placed) line = "<color=#" + highlight + "><b>" + line + "</b></color>";
            text.Append(line).Append("\n");
        }
        text.Append("</mspace>");

        boardText.text = text.ToString();
    }

    static string Row(string rank, string name, string fish, string kills, string score)
    {
        return string.Format("{0,3} {1,-5} {2,5} {3,6} {4,7}", rank, name, fish, kills, score);
    }

    [ContextMenu("Clear Leaderboard")]
    void ClearSavedScores()
    {
        LeaderboardStore.Clear();
        Debug.Log("Leaderboard cleared");
    }
}