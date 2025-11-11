using UnityEngine;

/// <summary>
/// Creates animated texture scrolling effect on shared materials
/// Provides dynamic visual feedback for surprise color elements
/// </summary>
public class GlobalMaterialScroll : MonoBehaviour
{
    public Material sharedMaterial;
    public float speed = 2f;
    public float MaxOffset = 0.5f;

    /// <summary>
    /// Updates texture offset each frame to create scrolling animation
    /// Creates diagonal scrolling pattern with complementary offsets
    /// </summary>
    void Update()
    {
        float offsetValue = (Time.time * speed) % MaxOffset;
        Vector2 offset = new Vector2(offsetValue, MaxOffset - offsetValue);
        sharedMaterial.SetTextureOffset("_BaseMap", offset);
    }
}