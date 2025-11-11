using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Enhanced UI button that forwards click events to 3D objects
/// Bridges UI interaction system with 3D world object selection
/// </summary>
public class UIButtonPassThrough : Button
{
    /// <summary>
    /// Handles pointer down events and forwards to 3D objects
    /// Maintains standard button behavior while enabling 3D interaction
    /// </summary>
    /// <param name="eventData">Pointer event data containing click information</param>
    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);

        // Raycast to 3D world below the UI click position
        Ray ray = Camera.main.ScreenPointToRay(eventData.position);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // Notify 3D object if it has a compatible receiver
            hit.collider.gameObject.SendMessage("OnPointerDown3D", SendMessageOptions.DontRequireReceiver);
        }
    }
}