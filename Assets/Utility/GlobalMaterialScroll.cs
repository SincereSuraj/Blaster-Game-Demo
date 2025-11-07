using System;
using UnityEngine;

public class GlobalMaterialScroll : MonoBehaviour
{
    public Material sharedMaterial;
    public float speed = 2f;
    public float MaxOffset = 0.5f;
    void Update()
    {
        float offsetValue = (Time.time * speed) % MaxOffset;
        Vector2 offset = new Vector2(offsetValue, MaxOffset - offsetValue);
        sharedMaterial.SetTextureOffset("_BaseMap", offset);
    }
}