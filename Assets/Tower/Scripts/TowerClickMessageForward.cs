using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HappyLemonGames.Blast
{
    // Forwards click events from UI or 3D objects to tower selection system
    public class TowerClickMessageForward : MonoBehaviour, IPointerDownHandler
    {
        public Action<PointerEventData> onTowerClick;

        // Handles UI pointer click events for tower selection
        public void OnPointerDown(PointerEventData eventData)
        {
            onTowerClick?.Invoke(eventData);
        }

        // Handles 3D object click events for tower selection
        public void OnPointerDown3D()
        {
            onTowerClick?.Invoke(null);
        }
    }
}