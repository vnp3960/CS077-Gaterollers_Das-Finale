using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public float enlargedScale = 1.08f;
    public float speed = 12f;

    private bool isHovered;
    private bool isSelected;

    private void Update()
    {
        float target = (isHovered || isSelected) ? enlargedScale : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target, Time.unscaledDeltaTime * speed);
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
    public void OnPointerExit(PointerEventData eventData) => isHovered = false;
    public void OnSelect(BaseEventData eventData) => isSelected = true;
    public void OnDeselect(BaseEventData eventData) => isSelected = false;

    private void OnDisable()
    {
        isHovered = false;
        isSelected = false;
        transform.localScale = Vector3.one;
    }
}