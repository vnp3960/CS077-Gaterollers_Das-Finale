using UnityEngine;
using UnityEngine.SceneManagement;
using PilotCat.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseManager : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("UI References")]
    public GameObject pauseMenuPanel;

    bool CanPause()
    {
        return ScoreKeeper.mission.State != MissionState.Briefing && !ScoreKeeper.mission.IsOver;
    }

    void Start()
    {
        IsPaused = false;
        AudioListener.pause = false;

        if (CanPause())
            Time.timeScale = 1f;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    void Update()
    {
        // Ignore P / Escape during Briefing, Win, or Game Over
        if (!CanPause())
        {
            IsPaused = false;
            return;
        }

        bool pausePressed = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            (Keyboard.current.pKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
        {
            pausePressed = true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
        {
            pausePressed = true;
        }
#endif

        if (pausePressed)
        {
            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (!CanPause()) return;

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!CanPause()) return;

        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    public void SaveGame()
    {
        if (ScoreKeeper.instance == null) return;

        if (ScoreKeeper.mission.State == MissionState.BossFight)
        {
            ScoreKeeper.instance.ShowMessage("Cannot save during boss fight!");
            return;
        }

        if (ScoreKeeper.mission.State == MissionState.Briefing || ScoreKeeper.mission.IsOver)
            return;

        ScoreKeeper.instance.SaveCurrentProgress();
    }

    public void RestartLevel()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SaveManager.PendingLoad = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void QuitToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("MainMenu");
    }
}