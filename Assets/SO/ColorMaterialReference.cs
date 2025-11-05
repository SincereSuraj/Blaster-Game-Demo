using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Maps block colors to materials for runtime material lookup
    [CreateAssetMenu(fileName = "NewBlockColorReference", menuName = "SO/Block Color Reference", order = 0)]
    public class ColorMaterialReference : ScriptableObject
    {
        [Header("Reference Color Materials")]
        public List<BlockColorMaterialPair> colors = new List<BlockColorMaterialPair>();

        private Dictionary<BlockColor, Material> lookup;

        // Initializes internal dictionary for fast material lookup
        public void Initialize()
        {
            if (lookup != null || colors.Count <= 0) return;
            lookup = colors.ToDictionary(colors => colors.color, colors => colors.material);
        }

        // Retrieves material for specified block color
        public Material GetMaterial(BlockColor color)
        {
            if (lookup == null) Initialize();

            if (lookup.TryGetValue(color, out Material mat))
                return mat;

            Debug.LogWarning($"No material found for color {color}");
            return null;
        }

        // Gets complete color-material pair data
        public BlockColorMaterialPair GetColorMaterialPair(BlockColor color)
        {
            return colors.Find(pair => pair.color == color);
        }
    }

    // Pairs block color with corresponding material and outline
    [Serializable]
    public class BlockColorMaterialPair
    {
        public BlockColor color;
        public Material material;
        public Material outlineMaterial;
    }

    // Defines available block colors for game blocks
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