using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public static GameObject CurrentHovered { get; private set; }

    public float enlargedScale = 1.08f;
    public float speed = 12f;

    private bool isHovered;
    private bool isSelected;

    private void Update()
    {
        if (isHovered && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject != gameObject)
        {
            isHovered = false;
        }

        float target = (isHovered || isSelected) ? enlargedScale : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target, Time.unscaledDeltaTime * speed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        CurrentHovered = gameObject;

        // Clears keyboard selection so moving the mouse never leaves a stuck highlight
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        if (CurrentHovered == gameObject)
        {
            CurrentHovered = null;
        }
    }

    public void OnSelect(BaseEventData eventData) => isSelected = true;
    public void OnDeselect(BaseEventData eventData) => isSelected = false;

    private void OnDisable()
    {
        isHovered = false;
        isSelected = false;
        if (CurrentHovered == gameObject)
        {
            CurrentHovered = null;
        }
        transform.localScale = Vector3.one;
    }
}