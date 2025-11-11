using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Forwards click events from UI or 3D objects to tower selection system
    /// Acts as bridge between input system and tower interaction logic
    /// </summary>
    public class TowerClickMessageForward : MonoBehaviour, IPointerDownHandler
    {
        public Action<PointerEventData> onTowerClick;

        /// <summary>
        /// Handles UI pointer click events for tower selection
        /// Invokes click event with detailed pointer information
        /// </summary>
        /// <param name="eventData">Pointer event data containing click position and device information</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            onTowerClick?.Invoke(eventData);
        }

        /// <summary>
        /// Handles 3D object click events for tower selection
        /// Invokes click event with null pointer data for 3D interactions
        /// </summary>
        public void OnPointerDown3D()
        {
            onTowerClick?.Invoke(null);
        }
    }
}