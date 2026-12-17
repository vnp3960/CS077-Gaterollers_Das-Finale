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
    public PilotInventory pilotInventory;

    [Header("Briefing")]
    public GameObject briefingPanel;
    [TextArea(3, 8)]
    public string briefingText =
        "Duke, the Watch Dogs are patrolling the Catlantic tonight.\nFill your hold with Cat Nip and make your delivery.";

    [Header("Pause")]
    public GameObject pauseButton;
    public GameObject pauseMenuPanel;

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
    public AudioClip beaconSound;
    [Range(0f, 1f)] public float beaconVolume = 0.85f;
    public AudioClip bossMusic;
    [Range(0f, 1f)] public float bossMusicVolume = 0.55f;
    [Range(0.1f, 3f)] public float musicFadeTime = 0.9f;
    public AudioClip victorySound;
    [Range(0f, 1f)] public float victoryVolume = 0.85f;
    public AudioClip loseSound;
    [Range(0f, 1f)] public float loseVolume = 0.8f;
    public AudioSource music;
    Coroutine musicTransition;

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

        if (SaveManager.PendingLoad)
        {
            SaveManager.PendingLoad = false;
            PilotCatSaveData data = SaveManager.LoadGame();
            if (data != null)
            {
                ApplyLoadedSave(data);
                return;
            }

            ShowBriefing();
            ShowMessage("Invalid or corrupted save ignored.");
            return;
        }

        ShowBriefing();
    }

    void ApplyLoadedSave(PilotCatSaveData data)
    {
        cargo = new CargoHold(goal);
        if (data.catNip > 0)
            cargo.TryAdd(ItemType.CatNip, Mathf.Min(data.catNip, goal));
        if (data.fishSnacks > 0)
            cargo.TryAdd(ItemType.FishSnack, data.fishSnacks);

        kills = Mathf.Max(0, data.kills);

        PlayerMover player = FindAnyObjectByType<PlayerMover>();
        if (player != null)
        {
            player.RestoreState(new Vector3(data.playerX, data.playerY, data.playerZ), data.hasShield);
        }

        mission.TryChange(MissionState.Flying);
        if (briefingPanel != null) briefingPanel.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        Time.timeScale = 1f;
        UpdateHud();
        ShowMessage("Progress Loaded!");
    }

    public void SaveCurrentProgress()
    {
        PlayerMover player = FindAnyObjectByType<PlayerMover>();
        Vector3 pos = player != null ? player.transform.position : Vector3.zero;

        PilotCatSaveData data = new PilotCatSaveData
        {
            catNip = catNip,
            fishSnacks = cargo.Count(ItemType.FishSnack),
            kills = kills,
            playerX = pos.x,
            playerY = pos.y,
            playerZ = pos.z,
            hasShield = player != null && player.HasShield
        };

        SaveManager.SaveGame(data);
        ShowMessage("Game Saved!");
    }

    void ShowBriefing()
    {
        Time.timeScale = 0f; // the world waits until takeoff
        if (pauseButton != null) pauseButton.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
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

    public void UpdateHud()
    {
        int nip = cargo.Count(ItemType.CatNip);
        int fish = cargo.Count(ItemType.FishSnack);

        if (pilotInventory != null)
        {
            pilotInventory.SetCount(ItemType.CatNip, nip);
            pilotInventory.SetCount(ItemType.FishSnack, fish);
        }

        if (catNipText != null) catNipText.text = nip + " / " + goal;
        if (fishText != null) fishText.text = fish.ToString();
        if (killsText != null) killsText.text = kills.ToString();
    }

    void Update()
    {
        // Briefing: Space/Enter submits the highlighted button (or starts if none is selected)
        if (mission.State == MissionState.Briefing)
        {
            if (pauseMenuPanel != null && pauseMenuPanel.activeSelf)
                pauseMenuPanel.SetActive(false);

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

        // After an ending, keep pause closed and allow R to restart
        if (mission.IsOver)
        {
            if (pauseMenuPanel != null && pauseMenuPanel.activeSelf)
                pauseMenuPanel.SetActive(false);

            if (Input.GetKeyDown(KeyCode.R) && !LeaderboardUI.IsTyping)
                RestartGame();
        }
    }

    public void StartMission()
    {
        if (mission.State == MissionState.Briefing && mission.TryChange(MissionState.Flying))
        {
            if (briefingPanel != null) briefingPanel.SetActive(false);
            if (pauseButton != null) pauseButton.SetActive(true);
            Time.timeScale = 1f;
        }
    }

    public void RestartGame()
    {
        if (!mission.IsOver) return;
        SaveManager.PendingLoad = false;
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

        if (beaconSound != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(beaconSound, Camera.main.transform.position, beaconVolume);
        }

        // Delivered: BossDogg shows up before the ending is paid out.
        if (BossFight.instance != null)
        {
            if (musicTransition != null) StopCoroutine(musicTransition);
            musicTransition = StartCoroutine(TransitionToBossMusic());
            BossFight.instance.Begin();
        }
        else
        {
            BossDefeated();
        }
    }

    System.Collections.IEnumerator TransitionToBossMusic()
    {
        float introDuration = BossFight.instance != null ? BossFight.instance.introTime : 0.5f;
        float fadeOutDuration = Mathf.Min(musicFadeTime, introDuration * 0.5f);

        // 1. Smoothly fade out the regular flight music so Beacon_Reach and Boss_Warning breathe
        if (music != null && music.isPlaying)
        {
            float startVol = music.volume;
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                music.volume = Mathf.Lerp(startVol, 0f, elapsed / fadeOutDuration);
                yield return null;
            }
            music.Stop();
        }

        // 2. Hold silence for the rest of the "BOSS INCOMING" siren & BossDogg's rise
        float remainingIntro = Mathf.Max(0f, introDuration - fadeOutDuration - 0.35f);
        if (remainingIntro > 0f)
            yield return new WaitForSeconds(remainingIntro);

        // 3. Swell in the boss music right as BossDogg reaches fighting position
        if (music != null && bossMusic != null && !mission.IsOver)
        {
            music.clip = bossMusic;
            music.volume = 0f;
            music.loop = true;
            music.Play();

            float elapsed = 0f;
            while (elapsed < musicFadeTime && !mission.IsOver)
            {
                elapsed += Time.deltaTime;
                music.volume = Mathf.Lerp(0f, bossMusicVolume, elapsed / musicFadeTime);
                yield return null;
            }
            if (!mission.IsOver)
                music.volume = bossMusicVolume;
        }

        musicTransition = null;
    }

    // Called by BossFight when BossDogg goes down: show the ending picked at the beacon
    public void BossDefeated()
    {
        if (!mission.TryWinBoss()) return;

        if (musicTransition != null)
        {
            StopCoroutine(musicTransition);
            musicTransition = null;
        }

        // Cut boss music completely—just like Lose()—so the victory fanfare stands out
        if (music != null) music.Stop();

        if (victorySound != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(victorySound, Camera.main.transform.position, victoryVolume);
        }

        ShowEnd(mission.State == MissionState.MarketDelivery ? marketEndingText : orphanageEndingText);
    }

    public void Lose()
    {
        // Only once, and never after a delivery
        if (!mission.TryChange(MissionState.ShotDown)) return;

        if (musicTransition != null)
        {
            StopCoroutine(musicTransition);
            musicTransition = null;
        }

        if (music != null) music.Stop();

        if (loseSound != null)
        {
            AudioSource.PlayClipAtPoint(loseSound, Camera.main.transform.position, loseVolume);
        }

        ShowEnd("Shot Down!");
    }

    void ShowEnd(string title)
    {
        if (pauseButton != null) pauseButton.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

        int finalScore = ScoreMultipliers.FinalScore();
        string doubled = mission.State == MissionState.MarketDelivery ? " x 2" : "";

        if (winMessage != null)
        {
            TMP_Text endText = winMessage.GetComponent<TMP_Text>();
            if (endText != null)
            {
                endText.text = title + "\n"
                    + "Cat Nip " + catNip + " x Kill Points " + ScoreMultipliers.KillPoints + doubled + "  (" + ScoreMultipliers.DifficultyText + ")\n"
                    + "Score: " + finalScore + "\n"
                    + "Press R to play again";
            }
            winMessage.SetActive(true);
        }

        Time.timeScale = 0f;
    }
}