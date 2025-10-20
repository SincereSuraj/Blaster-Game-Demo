using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "newFeatureList", menuName = "SO/FeatureList", order = 3)]
public class FeatureList : ScriptableObject
{
    [SerializeField] private List<FeatureInfo> featureList = new();

    private Dictionary<int, FeatureInfo> featureDict;
    private void EnsureDictionary()
    {
        if (featureList.Count > 0 && featureDict == null)
            featureDict = featureList.ToDictionary(feature => feature.index, feature => feature);
    }

    public FeatureInfo GetFeatureOfIndex(int index)
    {
        EnsureDictionary();
        if (featureDict.ContainsKey(index))
            return featureDict[index];

        return null;
    }
}
[Serializable]
public class FeatureInfo
{
    public string name;
    public int index;
    public float progressPerLevel;
    public Sprite featureSprite;
}
