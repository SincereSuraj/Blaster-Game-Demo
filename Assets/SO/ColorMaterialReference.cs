using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// ScriptableObject that maps BlockColor to its corresponding Material to lookup materials at runtime.
/// </summary>
[CreateAssetMenu(fileName = "NewBlockColorReference", menuName = "SO/Block Color Reference",order = 0)]
public class ColorMaterialReference : ScriptableObject
{
    [Header("Reference Color Materials")]
    public List<BlockColorMaterialPair> colors = new List<BlockColorMaterialPair>();

    private Dictionary<BlockColor, Material> lookup;    // Internal dictionary used at runtime for fast lookup.

    /// <summary>
    /// Initializes the internal dictionary. Should be called once before runtime usage.
    /// Ensures that each BlockColor maps to its assigned Material.
    /// </summary>
    public void Initialize()
    {
        if (lookup != null || colors.Count <= 0) return;

        lookup = colors.ToDictionary(colors => colors.color, colors => colors.material);
    }

    /// <summary>
    /// Get Material associated with a given BlockColor.
    /// If the color is not found, logs a warning and returns null.
    /// </summary>
    /// <param name="color">The BlockColor to lookup.</param>
    /// <returns>Material corresponding to the given BlockColor, or null if not found.</returns>
    public Material GetMaterial(BlockColor color)
    {
        if (lookup == null) Initialize();

        if (lookup.TryGetValue(color, out Material mat))
            return mat;

        Debug.LogWarning($"No material found for color {color}");
        return null;
    }
    public BlockColorMaterialPair GetColorMaterialPair(BlockColor color)
    {
        return colors.Find(pair => pair.color == color);
    }
}

/// <summary>
/// Encapsulating class for pairing BlockColor with its Material.
/// </summary>
[Serializable]
public class BlockColorMaterialPair
{
    public BlockColor color;
    public Material material;
    public Material outlineMaterial;
}
/// <summary>
/// Block colors for assignment and material mapping.
/// </summary>
public enum BlockColor
{
    Unassigned,
    Red,
    Blue,
    Green,
    Yellow,
    Purple,
    Pink,
    Orange,
    Pig
}