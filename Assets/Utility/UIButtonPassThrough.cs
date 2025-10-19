using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonPassThrough : Button
{
    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData); // Trigger normal Button behavior

        // Raycast to 3D world below the UI click position
        Ray ray = Camera.main.ScreenPointToRay(eventData.position);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // Notify 3D object if it has a compatible receiver
            hit.collider.gameObject.SendMessage("OnPointerDown3D", SendMessageOptions.DontRequireReceiver);
        }
    }
}
