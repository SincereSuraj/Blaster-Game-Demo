using System;
using UnityEngine;

public class GlobalMaterialScroll : MonoBehaviour
{
    public Material sharedMaterial;
    public float speed = 2f;
    public float MaxOffset = 0.5f;
    void Update()
    {
        Vector2 offset = new Vector2((Time.time * speed) % MaxOffset, 0);
        sharedMaterial.SetTextureOffset("_BaseMap", offset);
    }
}