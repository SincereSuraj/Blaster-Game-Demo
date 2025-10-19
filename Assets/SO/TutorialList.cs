using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "newTutorialList", menuName = "SO/TutorialList", order = 2)]
public class TutorialList : ScriptableObject
{
    [SerializeField] private List<TutorialInfo> tutorialRef = new();

    private Dictionary<int, GameObject> tutorialPrefabsDict;
    private void EnsureDictionary()
    {
        if (tutorialRef.Count > 0 && tutorialPrefabsDict == null)
            tutorialPrefabsDict = tutorialRef.ToDictionary(a => a.level, a => a.messagePrefab);
    }
    public GameObject GetTutorialPrefab(int level)
    {
        EnsureDictionary();
        if (tutorialPrefabsDict.ContainsKey(level))
            return tutorialPrefabsDict[level];

        return null;
    }
}
[Serializable]
public class TutorialInfo
{
    public int level;
    public GameObject messagePrefab;
}
