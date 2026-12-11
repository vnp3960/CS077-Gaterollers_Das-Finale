using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Decides when a button is allowed to stay highlighted (selected), so Space/Enter only press
// a button you meant to pick:
//  - Menus open with nothing highlighted. Arrow keys / WASD highlight a button, the mouse hovers one.
//  - Moving the mouse off a button un-highlights it.
//  - Right after the game freezes (you die, or pause) nothing can be highlighted for a moment,
//    so mashing Space or WASD from flying can't press Play Again by accident.
// Text boxes (the leaderboard name) are always left alone.
// Put one on the EventSystem in each scene.
[DefaultExecutionOrder(1000)]   // runs after the other UI scripts each frame
public class SelectionGuard : MonoBehaviour
{
    [Tooltip("Seconds after the game freezes (death, pause) before keys can highlight a button")]
    public float graceTime = 0.75f;

    static float graceUntil;

    bool keyboardMode;            // true = player is using keys, false = using the mouse
    bool inGameScene;
    float lastTimeScale;
    Vector2 lastMouse;
    GameObject lastSelected;
    GameObject keyboardPicked;    // the button the keys chose
    GameObject waiting;           // a button a menu tried to highlight by itself; the next arrow key picks it

    // Other scripts call this to block key highlighting for a while (e.g. while the leaderboard appears)
    public static void Hold(float seconds)
    {
        graceUntil = Mathf.Max(graceUntil, Time.unscaledTime + seconds);
    }

    public static bool Holding => Time.unscaledTime < graceUntil;

    void Start()
    {
        graceUntil = 0f;
        inGameScene = FindAnyObjectByType<PlayerMover>() != null;
        lastTimeScale = Time.timeScale;
        lastMouse = MousePosition();
    }

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;

        // The game just froze (you died or paused): start the grace period
        if (inGameScene && lastTimeScale > 0f && Time.timeScale == 0f) Hold(graceTime);
        lastTimeScale = Time.timeScale;

        // Which did the player touch last, the keys or the mouse?
        Vector2 mouse = MousePosition();
        if ((mouse - lastMouse).sqrMagnitude > 1f) keyboardMode = false;
        lastMouse = mouse;

        bool navHeld = NavKeyHeld();
        if (navHeld) keyboardMode = true;

        GameObject selected = es.currentSelectedGameObject;

        // Nothing highlighted and an arrow key was pressed: highlight the button the menu wanted
        if (selected == null && !Holding && NavKeyPressed() && IsUsable(waiting))
        {
            es.SetSelectedGameObject(waiting);
            selected = waiting;
            keyboardPicked = waiting;
            waiting = null;
        }

        if (selected != null && !IsTextBox(selected))
        {
            // Picked with the keys this frame (arrow keys moving between buttons count too)
            if (selected != lastSelected && navHeld && !Holding) keyboardPicked = selected;

            bool hovered = selected == ButtonHoverScale.CurrentHovered;
            bool allowed = !Holding && (keyboardMode ? selected == keyboardPicked : hovered);

            if (!allowed)
            {
                waiting = selected;
                es.SetSelectedGameObject(null);
                selected = null;
            }
        }

        lastSelected = selected;
    }

    static bool IsTextBox(GameObject go)
    {
        return go.GetComponent<TMP_InputField>() != null;
    }

    static bool IsUsable(GameObject go)
    {
        if (go == null || !go.activeInHierarchy) return false;
        Selectable s = go.GetComponent<Selectable>();
        return s != null && s.interactable;
    }

    static Vector2 MousePosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null) return Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#else
        return Vector2.zero;
#endif
    }

    // Arrow keys or WASD held down
    static bool NavKeyHeld()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k != null)
            return k.upArrowKey.isPressed || k.downArrowKey.isPressed || k.leftArrowKey.isPressed || k.rightArrowKey.isPressed
                || k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow)
            || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
#else
        return false;
#endif
    }

    // Arrow keys or WASD pressed this frame
    static bool NavKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k != null)
            return k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame
                || k.wKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)
            || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D);
#else
        return false;
#endif
    }
}