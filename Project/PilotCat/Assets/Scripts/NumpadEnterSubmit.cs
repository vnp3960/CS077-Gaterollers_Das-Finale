using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Lets Numpad Enter and Space press the highlighted button (regular Enter already works).
// In the game scene Space also shoots, so there it only presses buttons while the game is frozen
// (briefing, pause menu, end screen).
public class NumpadEnterSubmit : MonoBehaviour
{
    [Tooltip("Space presses the highlighted button too")]
    public bool spaceSubmits = true;

    bool inGameScene;

    private void Start()
    {
        // The game scene is the one with the player in it
        inGameScene = FindAnyObjectByType<PlayerMover>() != null;
    }

    private void Update()
    {
        bool numpadPressed = false;
        bool spacePressed = false;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current != null)
        {
            numpadPressed = Keyboard.current.numpadEnterKey.wasPressedThisFrame;
            spacePressed = Keyboard.current.spaceKey.wasPressedThisFrame;
        }
#else
        numpadPressed = Input.GetKeyDown(KeyCode.KeypadEnter);
        spacePressed = Input.GetKeyDown(KeyCode.Space);
#endif

        // While flying, Space is the shoot button, so leave the buttons alone
        if (spacePressed && (!spaceSubmits || (inGameScene && Time.timeScale > 0f)))
            spacePressed = false;

        if (!numpadPressed && !spacePressed) return;
        if (EventSystem.current == null) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy) return;

        Button selectedButton = selected.GetComponent<Button>();
        if (selectedButton != null && selectedButton.interactable)
        {
            selectedButton.onClick.Invoke();
        }
    }
}