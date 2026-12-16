using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Keeps arrow-key / WASD navigation flowing smoothly between buttons while still
// protecting against accidental presses right after a pause/death freeze and leaving
// TMP_InputField boxes alone.
[DefaultExecutionOrder(1000)]
public class SelectionGuard : MonoBehaviour
{
    [Tooltip("Seconds after the game freezes (death, pause) before keys can highlight a button")]
    public float graceTime = 0.75f;

    [Tooltip("Mouse movement distance in pixels before switching out of keyboard navigation mode")]
    public float mouseMoveThresholdPixels = 6f;

    static float graceUntil;

    bool keyboardMode;
    bool inGameScene;
    float lastTimeScale;
    Vector2 lastMouse;
    GameObject lastSelected;
    GameObject keyboardPicked;
    GameObject waiting;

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

        // Start grace period when the game freezes (pause or end-of-run freeze)
        if (inGameScene && lastTimeScale > 0f && Time.timeScale == 0f)
        {
            Hold(graceTime);
        }
        lastTimeScale = Time.timeScale;

        bool navPressed = NavKeyPressed();
        bool navHeld = NavKeyHeld();

        // Switch to mouse mode only on meaningful mouse movement while not using nav keys
        Vector2 mouse = MousePosition();
        float thresholdSq = mouseMoveThresholdPixels * mouseMoveThresholdPixels;
        if (!navPressed && !navHeld && (mouse - lastMouse).sqrMagnitude > thresholdSq)
        {
            if (ButtonHoverScale.CurrentHovered != null || lastSelected == null)
            {
                keyboardMode = false;
            }
        }
        lastMouse = mouse;

        if (navPressed || navHeld)
        {
            keyboardMode = true;
        }

        GameObject selected = es.currentSelectedGameObject;

        // If nothing is selected and a nav key is pressed, restore the queued/first button
        if ((selected == null || !IsUsable(selected)) && !Holding && navPressed && IsUsable(waiting))
        {
            es.SetSelectedGameObject(waiting);
            selected = waiting;
            keyboardPicked = waiting;
            waiting = null;
        }

        if (selected != null && !IsTextBox(selected))
        {
            // Approve movement to a newly selected button when using arrow keys / WASD
            if (selected != lastSelected && (navPressed || navHeld) && !Holding && IsUsable(selected))
            {
                keyboardPicked = selected;
                keyboardMode = true;
            }

            bool hovered = ButtonHoverScale.CurrentHovered != null && selected == ButtonHoverScale.CurrentHovered;
            bool validKeyPick = keyboardMode && selected == keyboardPicked && IsUsable(selected);
            bool allowed = !Holding && (validKeyPick || hovered);

            if (!allowed)
            {
                if (IsUsable(selected))
                {
                    waiting = selected;
                }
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