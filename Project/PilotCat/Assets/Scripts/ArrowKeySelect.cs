using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ArrowKeySelect : MonoBehaviour
{
    [SerializeField] private Selectable firstButton;

    private void OnEnable()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void Update()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null)
            return;

        if (WasArrowPressed() && firstButton != null && firstButton.interactable)
        {
            GameObject target = ButtonHoverScale.CurrentHovered != null
                ? ButtonHoverScale.CurrentHovered
                : firstButton.gameObject;

            EventSystem.current.SetSelectedGameObject(target);
        }
    }

    private bool WasArrowPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current == null) return false;

        return Keyboard.current.upArrowKey.wasPressedThisFrame
            || Keyboard.current.downArrowKey.wasPressedThisFrame
            || Keyboard.current.leftArrowKey.wasPressedThisFrame
            || Keyboard.current.rightArrowKey.wasPressedThisFrame
            || Keyboard.current.wKey.wasPressedThisFrame
            || Keyboard.current.sKey.wasPressedThisFrame
            || Keyboard.current.aKey.wasPressedThisFrame
            || Keyboard.current.dKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.UpArrow)
            || Input.GetKeyDown(KeyCode.DownArrow)
            || Input.GetKeyDown(KeyCode.LeftArrow)
            || Input.GetKeyDown(KeyCode.RightArrow)
            || Input.GetKeyDown(KeyCode.W)
            || Input.GetKeyDown(KeyCode.S)
            || Input.GetKeyDown(KeyCode.A)
            || Input.GetKeyDown(KeyCode.D);
#endif
    }
}