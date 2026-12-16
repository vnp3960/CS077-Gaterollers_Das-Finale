using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ArrowKeySelect : MonoBehaviour
{
    [SerializeField] private Selectable firstButton;
    [Tooltip("Optional parent container for this menu's buttons. Leave empty if placed on EventSystem.")]
    [SerializeField] private Transform menuScope;

    private void OnEnable()
    {
        SelectFirstButton();
    }

    private void Update()
    {
        if (EventSystem.current == null || firstButton == null || !firstButton.isActiveAndEnabled || !firstButton.interactable)
            return;

        if (SelectionGuard.Holding)
            return;

        GameObject current = EventSystem.current.currentSelectedGameObject;
        bool hasValidSelection = current != null
            && current.activeInHierarchy
            && IsSelectableAndInteractable(current)
            && (menuScope == null || current.transform.IsChildOf(menuScope));

        if (!hasValidSelection && WasArrowPressed())
        {
            GameObject target = ButtonHoverScale.CurrentHovered != null
                && ButtonHoverScale.CurrentHovered.activeInHierarchy
                && IsSelectableAndInteractable(ButtonHoverScale.CurrentHovered)
                && (menuScope == null || ButtonHoverScale.CurrentHovered.transform.IsChildOf(menuScope))
                    ? ButtonHoverScale.CurrentHovered
                    : firstButton.gameObject;

            EventSystem.current.SetSelectedGameObject(target);
        }
    }

    private static bool IsSelectableAndInteractable(GameObject go)
    {
        Selectable s = go.GetComponent<Selectable>();
        return s != null && s.isActiveAndEnabled && s.interactable;
    }

    private void SelectFirstButton()
    {
        if (EventSystem.current != null && firstButton != null && firstButton.isActiveAndEnabled && firstButton.interactable)
        {
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }
    }

    private bool WasArrowPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current.upArrowKey.wasPressedThisFrame
                || Keyboard.current.downArrowKey.wasPressedThisFrame
                || Keyboard.current.leftArrowKey.wasPressedThisFrame
                || Keyboard.current.rightArrowKey.wasPressedThisFrame
                || Keyboard.current.wKey.wasPressedThisFrame
                || Keyboard.current.sKey.wasPressedThisFrame
                || Keyboard.current.aKey.wasPressedThisFrame
                || Keyboard.current.dKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.UpArrow)
            || Input.GetKeyDown(KeyCode.DownArrow)
            || Input.GetKeyDown(KeyCode.LeftArrow)
            || Input.GetKeyDown(KeyCode.RightArrow)
            || Input.GetKeyDown(KeyCode.W)
            || Input.GetKeyDown(KeyCode.S)
            || Input.GetKeyDown(KeyCode.A)
            || Input.GetKeyDown(KeyCode.D);
#else
        return false;
#endif
    }
}