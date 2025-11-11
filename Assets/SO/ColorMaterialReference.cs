using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Maps block colors to materials for runtime material lookup
    /// ScriptableObject that provides centralized material management for block visuals
    /// </summary>
    [CreateAssetMenu(fileName = "NewBlockColorReference", menuName = "SO/Block Color Reference", order = 0)]
    public class ColorMaterialReference : ScriptableObject
    {
        [Header("Reference Color Materials")]
        public List<BlockColorMaterialPair> colors = new List<BlockColorMaterialPair>();

        private Dictionary<BlockColor, Material> lookup;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Initializes internal dictionary for fast material lookup
        /// Called automatically on first access if not already initialized
        /// </summary>
        public void Initialize()
        {
            if (lookup != null || colors.Count <= 0) return;
            lookup = colors.ToDictionary(colors => colors.color, colors => colors.material);
        }

        // ===== MATERIAL ACCESS METHODS =====

        /// <summary>
        /// Retrieves material for specified block color
        /// </summary>
        /// <param name="color">Block color to get material for</param>
        /// <returns>Material associated with the color, or null if not found</returns>
        public Material GetMaterial(BlockColor color)
        {
            if (lookup == null) Initialize();

            if (lookup.TryGetValue(color, out Material mat))
                return mat;

            Debug.LogWarning($"No material found for color {color}");
            return null;
        }

        /// <summary>
        /// Gets complete color-material pair data including outline material
        /// </summary>
        /// <param name="color">Block color to get pair for</param>
        /// <returns>Complete BlockColorMaterialPair or null if not found</returns>
        public BlockColorMaterialPair GetColorMaterialPair(BlockColor color)
        {
            return colors.Find(pair => pair.color == color);
        }

        /// <summary>
        /// Gets all available colors in this reference
        /// </summary>
        /// <returns>Array of all defined block colors</returns>
        public BlockColor[] GetAvailableColors()
        {
            return colors.Select(pair => pair.color).ToArray();
        }

        /// <summary>
        /// Checks if a specific color is defined in this reference
        /// </summary>
        /// <param name="color">Color to check</param>
        /// <returns>True if color is available</returns>
        public bool HasColor(BlockColor color)
        {
            return colors.Any(pair => pair.color == color);
        }
    }

    // ===== SUPPORTING DATA STRUCTURES =====

    /// <summary>
    /// Pairs block color with corresponding material and outline material
    /// Used for tower and block visual representation
    /// </summary>
    [Serializable]
    public class BlockColorMaterialPair
    {
        public BlockColor color;
        public Material material;
        public Material outlineMaterial;
    }

    /// <summary>
    /// Defines available block colors for game blocks
    /// Used throughout the game for block type identification and targeting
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
        Skyblue,
        Pig
    }
}