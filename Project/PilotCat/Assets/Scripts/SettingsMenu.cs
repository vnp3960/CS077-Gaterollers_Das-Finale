using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PilotCat.Core;

// Settings page on the title screen. The difficulty is saved the moment you click it.
// Button On Click hookups:
//   SettingsButton -> Open      EasyButton -> SetEasy      NormalButton -> SetNormal
//   HardButton -> SetHard       Back button -> Close
public class SettingsMenu : MonoBehaviour
{
    [Header("Pages")]
    public GameObject menuButtons;      // MainMenuGroup: hidden while Settings is open
    public GameObject settingsPanel;    // the Settings page

    [Header("Difficulty")]
    public Button easyButton;
    public Button normalButton;
    public Button hardButton;
    public TMP_Text infoText;           // shows the chosen difficulty and what it changes
    public Color selectedColor = new Color(1f, 0.8f, 0.4f);   // highlight on the chosen button

    [TextArea(2, 4)]
    public string easyInfo =
        "Fewer and slower Watch Dogs.\nBossDogg is weaker, and you get 5 hearts.";
    [TextArea(2, 4)]
    public string normalInfo =
        "Pilot Cat the way it was meant to be flown.\nYou get 3 hearts against BossDogg.";
    [TextArea(2, 4)]
    public string hardInfo =
        "More and faster Watch Dogs.\nBossDogg is tougher and shoots faster, and you only get 2 hearts.";

    Button[] buttons;
    Color[] originalColors;

    void Awake()
    {
        // Same order as the Difficulty list: Easy, Normal, Hard
        buttons = new[] { easyButton, normalButton, hardButton };
        originalColors = new Color[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].targetGraphic != null)
                originalColors[i] = buttons[i].targetGraphic.color;
        }
    }

    void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        Refresh();
    }

    void Update()
    {
        // Esc also closes the Settings page
        if (settingsPanel != null && settingsPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    public void Open()
    {
        if (settingsPanel == null) return;
        settingsPanel.SetActive(true);
        if (menuButtons != null) menuButtons.SetActive(false);
        Refresh();
    }

    public void Close()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (menuButtons != null) menuButtons.SetActive(true);
    }

    public void SetEasy() { Choose(Difficulty.Easy); }
    public void SetNormal() { Choose(Difficulty.Normal); }
    public void SetHard() { Choose(Difficulty.Hard); }

    void Choose(Difficulty difficulty)
    {
        GameSettings.CurrentDifficulty = difficulty;   // saved right away
        Refresh();
    }

    void Refresh()
    {
        Difficulty current = GameSettings.CurrentDifficulty;

        // Highlight the chosen button, put the others back to their own color
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null || buttons[i].targetGraphic == null) continue;
            buttons[i].targetGraphic.color = (int)current == i ? selectedColor : originalColors[i];
        }

        if (infoText != null)
        {
            infoText.text = "<size=140%><b>SETTINGS</b></size>\n\n"
                          + "Difficulty: <b>" + DifficultyRules.Label(current) + "</b>    Score <b>x" + DifficultyRules.MultiplierNumber(DifficultyRules.ScoreMultiplier(current)) + "</b>\n"
                          + InfoFor(current);
        }
    }

    string InfoFor(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return easyInfo;
            case Difficulty.Hard: return hardInfo;
            default: return normalInfo;
        }
    }
}