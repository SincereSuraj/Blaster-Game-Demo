using UnityEngine;

public class GlobalMaterialScroll : MonoBehaviour
{
    public Material sharedMaterial;
    public float speed = 2f;

    void Update()
    {
        Vector2 offset = new Vector2(Time.time * speed, 0);
        sharedMaterial.mainTextureOffset = offset;
    }
}