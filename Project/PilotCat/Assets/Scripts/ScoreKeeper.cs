using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using PilotCat.Core;

public class ScoreKeeper : MonoBehaviour
{
    public static ScoreKeeper instance;

    // Duke's cargo hold (Cat Nip + Fish Snacks)
    public static CargoHold cargo = new CargoHold();

    // Other scripts can still read ScoreKeeper.catNip
    public static int catNip => cargo.Count(ItemType.CatNip);

    public static int kills;

    // Where the mission is: Briefing, Flying, ExtractionReady, BossFight or an ending
    public static MissionMachine mission = new MissionMachine();

    [Header("HUD")]
    public TMP_Text catNipText;    // e.g. "45 / 50"
    public TMP_Text fishText;      // e.g. "0"
    public TMP_Text killsText;     // e.g. "0"

    [Header("Cargo")]
    public int goal = 50;          // Cat Nip hold size; a full hold calls the beacons
    public TMP_Text cargoPanel;    // shown while Tab is held
    public TMP_Text messageText;   // short pop-ups like "Hold full!"
    public float messageTime = 1.5f;
    float messageTimer;

    [Header("Briefing")]
    public GameObject briefingPanel;
    [TextArea(3, 8)]
    public string briefingText =
        "Duke, the Watch Dogs are patrolling the Catlantic tonight.\nFill your hold with Cat Nip and make your delivery.";

    [Header("Extraction")]
    public int marketFishNeeded = 3;          // fish Duke must carry for the Market to trade
    public GameObject marketBeaconPrefab;     // gold, high
    public GameObject orphanageBeaconPrefab;  // green, low
    public float beaconX = 12f;
    public float marketBeaconY = 3f;
    public float orphanageBeaconY = -3f;
    GameObject marketBeacon;
    GameObject orphanageBeacon;

    [Header("Endings")]
    public GameObject winMessage;
    [TextArea(2, 6)]
    public string marketEndingText =
        "Delivery Complete!\nThe Catmerica market paid double.";
    [TextArea(2, 6)]
    public string orphanageEndingText =
        "Special Delivery!\nThe orphanages of Settaria eat well tonight.";

    [Header("End Sounds")]
    public AudioClip loseSound;
    [Range(0f, 1f)] public float loseVolume = 0.8f;
    public AudioSource music;

    void Awake()
    {
        instance = this;
        cargo = new CargoHold(goal);                    // fresh hold every load; fish have no limit
        mission = new MissionMachine(marketFishNeeded); // every load starts at Briefing
    }

    void Start()
    {
        kills = 0;
        if (winMessage != null) winMessage.SetActive(false);
        if (cargoPanel != null) cargoPanel.gameObject.SetActive(false);
        if (messageText != null)
        {
            messageText.gameObject.SetActive(true);
            messageText.transform.parent.gameObject.SetActive(false);
        }
        ShowBriefing();
    }

    void ShowBriefing()
    {
        Time.timeScale = 0f; // the world waits until takeoff
        UpdateHud();
        if (briefingPanel == null) return;
        briefingPanel.SetActive(true);
        TMP_Text t = briefingPanel.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = BuildBriefing();
    }

    // Story text from the Inspector, then controls and endings built from the real settings
    string BuildBriefing()
    {
        PlayerMover player = FindAnyObjectByType<PlayerMover>();
        int shieldCost = player != null ? player.fishPerShield : 3;
        return Briefing.Build(briefingText, goal, marketFishNeeded, shieldCost, "");
    }

    void UpdateHud()
    {
        int fish = cargo.Count(ItemType.FishSnack);

        if (catNipText != null) catNipText.text = catNip + " / " + goal;
        if (fishText != null) fishText.text = fish.ToString();
        if (killsText != null) killsText.text = kills.ToString();
    }

    void Update()
    {
        // Briefing: Space/Enter submits the highlighted button (or starts if none is selected)
        if (mission.State == MissionState.Briefing)
        {
            UpdateHud();
            GameObject selected = EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject
                : null;
            if (selected == null && Input.GetKeyDown(KeyCode.Space))
            {
                StartMission();
            }
            return;
        }

        int fish = cargo.Count(ItemType.FishSnack);
        UpdateHud();

        // Hold Tab to inspect the cargo hold
        if (cargoPanel != null)
        {
            bool show = Input.GetKey(KeyCode.Tab);
            cargoPanel.gameObject.SetActive(show);
            if (show)
            {
                cargoPanel.text = "CARGO HOLD\n"
                    + "Cat Nip  " + catNip + " / " + cargo.Capacity(ItemType.CatNip) + "\n"
                    + "Fish Snacks  " + fish;
            }
        }

        // Hide the pop-up message after a moment
        if (messageText != null)
        {
            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f)
                    messageText.transform.parent.gameObject.SetActive(false);
            }
            else if (messageText.transform.parent.gameObject.activeSelf)
            {
                messageText.transform.parent.gameObject.SetActive(false);
            }
        }

        // Full hold: Flying -> ExtractionReady
        mission.CheckHold(catNip, goal);

        // Extraction: send the beacons (and again if all were missed)
        if (mission.State == MissionState.ExtractionReady && marketBeacon == null && orphanageBeacon == null)
        {
            SendBeacons();
        }

        // After an ending, R restarts
        if (mission.IsOver && Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }
    }

    public void StartMission()
    {
        if (mission.State == MissionState.Briefing && mission.TryChange(MissionState.Flying))
        {
            if (briefingPanel != null) briefingPanel.SetActive(false);
            Time.timeScale = 1f;
        }
    }

    public void RestartGame()
    {
        if (!mission.IsOver) return;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ExitToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    // The fish decide the ending: enough fish brings the Market beacon, otherwise the Orphanage
    void SendBeacons()
    {
        if (mission.CanEnterMarket(cargo.Count(ItemType.FishSnack)))
        {
            if (marketBeaconPrefab != null)
                marketBeacon = Instantiate(marketBeaconPrefab, new Vector3(beaconX, marketBeaconY, 0f), Quaternion.identity);
            ShowMessage("The Catmerica Market will trade! Fly into the gold beacon");
        }
        else
        {
            if (orphanageBeaconPrefab != null)
                orphanageBeacon = Instantiate(orphanageBeaconPrefab, new Vector3(beaconX, orphanageBeaconY, 0f), Quaternion.identity);
            ShowMessage("Not enough fish for the Market. Fly into the green beacon");
        }
    }

    public void ShowMessage(string msg)
    {
        if (messageText == null) return;
        messageText.text = msg;
        messageText.gameObject.SetActive(true);
        messageText.transform.parent.gameObject.SetActive(true);
        messageTimer = messageTime;
    }

    // Called by PlayerMover when Duke touches a beacon
    public void Deliver(MissionState ending)
    {
        if (!mission.TryDeliver(ending, cargo.Count(ItemType.FishSnack)))
        {
            // Spent fish on a shield after the Market beacon arrived
            if (ending == MissionState.MarketDelivery && mission.State == MissionState.ExtractionReady)
                ShowMessage("The Market wants " + marketFishNeeded + " fish!");
            return;
        }

        // Delivered: BossDogg shows up before the ending is paid out.
        // (No BossFight object in the scene = straight to the ending, like before.)
        if (BossFight.instance != null) BossFight.instance.Begin();
        else BossDefeated();
    }

    // Called by BossFight when BossDogg goes down: show the ending picked at the beacon
    public void BossDefeated()
    {
        if (!mission.TryWinBoss()) return;
        ShowEnd(mission.State == MissionState.MarketDelivery ? marketEndingText : orphanageEndingText);
    }

    public void Lose()
    {
        // Only once, and never after a delivery
        if (!mission.TryChange(MissionState.ShotDown)) return;

        if (music != null) music.Stop();

        if (loseSound != null)
        {
            AudioSource.PlayClipAtPoint(loseSound, Camera.main.transform.position, loseVolume);
        }

        ShowEnd("Shot Down!");
    }

    void ShowEnd(string title)
    {
        int finalScore = MissionMachine.FinalScore(mission.State, catNip, kills);
        string doubled = mission.State == MissionState.MarketDelivery ? " x 2" : "";

        if (winMessage != null)
        {
            TMP_Text endText = winMessage.GetComponent<TMP_Text>();
            if (endText != null)
            {
                endText.text = title + "\n"
                    + "Cat Nip " + catNip + " x Kills " + kills + doubled + "\n"
                    + "Score: " + finalScore + "\n"
                    + "Press R to play again";
            }
            winMessage.SetActive(true);
        }

        Time.timeScale = 0f;
    }
}