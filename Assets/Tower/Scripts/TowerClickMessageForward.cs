using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class TowerClickMessageForward : MonoBehaviour, IPointerDownHandler
{
    public Action<PointerEventData> onTowerClick;
    public void OnPointerDown(PointerEventData eventData)
    {
        onTowerClick?.Invoke(eventData);
    }
    public void OnPointerDown3D()
    {
        onTowerClick?.Invoke(null);
    }

}
