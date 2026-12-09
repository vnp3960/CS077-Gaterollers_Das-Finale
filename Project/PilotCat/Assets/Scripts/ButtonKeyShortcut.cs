using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Button))]
public class ButtonKeyShortcut : MonoBehaviour
{
    [SerializeField] private KeyCode shortcutKey = KeyCode.Escape;
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void Update()
    {
        if (button == null || !button.interactable) return;

        // Typing a name on the leaderboard: R and Q are letters, not shortcuts
        if (LeaderboardUI.IsTyping) return;

        if (WasShortcutPressed())
        {
            button.onClick.Invoke();
        }
    }

    private bool WasShortcutPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current == null) return false;

        return shortcutKey switch
        {
            KeyCode.Escape => Keyboard.current.escapeKey.wasPressedThisFrame,
            KeyCode.Q      => Keyboard.current.qKey.wasPressedThisFrame,
            KeyCode.R      => Keyboard.current.rKey.wasPressedThisFrame,
            _              => false
        };
#else
        return Input.GetKeyDown(shortcutKey);
#endif
    }
}