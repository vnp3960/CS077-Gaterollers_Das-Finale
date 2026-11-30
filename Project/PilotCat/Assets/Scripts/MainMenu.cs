using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using PilotCat.Core;

// Title screen: Start, Load (placeholder), Controls, Exit.
// Hook each button's On Click to one of the public methods below.
public class MainMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string gameScene = "MainScene";

    [Header("Title Screen")]
    public GameObject menuButtons;     // the MenuButtons group, hidden while the Controls page is open

    [Header("Controls Page")]
    public GameObject controlsPanel;   // full-screen panel with the text and a Back button
    public TMP_Text controlsText;
    [TextArea(3, 8)]
    public string storyText =
        "Duke, the Watch Dogs are patrolling the Catlantic tonight.\nFill your hold with Cat Nip and make your delivery.";
    // Keep these the same as ScoreKeeper and PlayerMover in the game scene
    public int catNipGoal = 50;
    public int marketFishNeeded = 3;
    public int fishPerShield = 3;

    [Header("Messages")]
    public TMP_Text messageText;       // short pop-ups like "Load is coming soon"
    public float messageTime = 2f;
    float messageTimer;

    void Start()
    {
        Time.timeScale = 1f; // in case we arrive from a frozen game screen
        HideControls();
        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    void Update()
    {
        // Hide the pop-up message after a moment
        if (messageText != null && messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) messageText.gameObject.SetActive(false);
        }

        // Esc also closes the Controls page
        if (controlsPanel != null && controlsPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            HideControls();
        }
    }

    public void StartGame()
    {
        SceneManager.LoadScene(gameScene);
    }

    public void LoadGame()
    {
        // Placeholder until the save system is in (Req. 2)
        ShowMessage("Load is coming soon");
    }

    public void ShowControls()
    {
        if (controlsPanel == null) return;
        controlsPanel.SetActive(true);
        if (menuButtons != null) menuButtons.SetActive(false);
        if (controlsText != null)
        {
            controlsText.text = Briefing.Build(storyText, catNipGoal, marketFishNeeded, fishPerShield,
                                               "Press Esc or click Back to return");
        }
    }

    public void HideControls()
    {
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (menuButtons != null) menuButtons.SetActive(true);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Quit does nothing in the Editor, so stop Play mode
#else
        Application.Quit();
#endif
    }

    void ShowMessage(string msg)
    {
        if (messageText == null) return;
        messageText.text = msg;
        messageText.gameObject.SetActive(true);
        messageTimer = messageTime;
    }
}