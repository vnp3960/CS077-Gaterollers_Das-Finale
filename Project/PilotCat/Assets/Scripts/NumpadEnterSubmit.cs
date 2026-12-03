using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class NumpadEnterSubmit : MonoBehaviour
{
    private void Update()
    {
        bool numpadPressed = false;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current != null)
            numpadPressed = Keyboard.current.numpadEnterKey.wasPressedThisFrame;
#else
        numpadPressed = Input.GetKeyDown(KeyCode.KeypadEnter);
#endif

        if (numpadPressed && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            Button selectedButton = EventSystem.current.currentSelectedGameObject.GetComponent<Button>();
            if (selectedButton != null && selectedButton.interactable)
            {
                selectedButton.onClick.Invoke();
            }
        }
    }
}