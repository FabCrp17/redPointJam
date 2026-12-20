using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private TMP_Text label;
    private Color selectedColor;
    private bool pointerInside;

    public void Initialize(TMP_Text buttonLabel, Color activeColor)
    {
        label = buttonLabel;
        selectedColor = activeColor;
        SetSelected(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        SetSelected(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        SetSelected(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetSelected(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (!pointerInside)
        {
            SetSelected(false);
        }
    }

    private void SetSelected(bool selected)
    {
        if (label != null)
        {
            label.color = selected ? selectedColor : new Color32(0x52, 0x06, 0x06, 0xFF);
        }
    }
}
