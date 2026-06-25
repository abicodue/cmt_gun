using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class ShopSlotHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public event Action<int> OnHoverEntered;
    public event Action<int> OnHoverExited;

    public int slotIndex;

    public void OnPointerEnter(PointerEventData eventData)
    {
        OnHoverEntered?.Invoke(slotIndex);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        OnHoverExited?.Invoke(slotIndex);
    }
}
