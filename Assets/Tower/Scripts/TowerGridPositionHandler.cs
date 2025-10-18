using System.Collections.Generic;
using UnityEngine;

public class TowerGridPositionHandler : MonoBehaviour
{
    [Header("Grid Setup")]
    [SerializeField] protected float spacingX = 2f;
    [SerializeField] private float spacingZ = 2f;

    [Header("Preview")]
    [SerializeField] private List<Transform> basePlatforms = new List<Transform>();


    protected List<Transform> activePlatform = new List<Transform>();
    protected int gridX = 1;
    private float startX = 0f;
    public virtual void SetupGridForCount(int gridX, int elementCount)
    {
        this.gridX = gridX;

        float totalWidth = gridX * spacingX;
        startX = spacingX / 2f - totalWidth / 2f;

        int i = 0;
        for (; i < elementCount; i++)
        {
            basePlatforms[i].transform.position = CalculatePositionForPlatforms(i);
            basePlatforms[i].gameObject.SetActive(true);
            activePlatform.Add(basePlatforms[i]);
        }
        for (; i < basePlatforms.Count; i++)
        {
            basePlatforms[i].gameObject.SetActive(false);
        }
    }
    private Vector3 CalculatePositionForPlatforms(int index)
    {
        int row = index / gridX;
        int column = index % gridX;

        Vector3 localPos = new Vector3(startX + column * spacingX, 0f, -row * spacingZ);
        return transform.TransformPoint(localPos);
    }

    /// <summary>
    /// Returns world position for each grid cell (centered).
    /// </summary>
    public virtual Vector3 GetWorldPosition(int index)
    {
        if (index < 0 || index > activePlatform.Count - 1)
        {
            Debug.LogWarning("Index out of range in GetWorldPosition");
            return Vector3.down;
        }
        else
        {
            return activePlatform[index].position;
        }
    }
    public virtual void FreePlatformAtPosition(Vector3 position)
    {
        // Optional override in derived classes.
    }

    #region Test setup
    [Header("Test Board"), Range(1, 5)]
    public int testGridX = 3;
    [Range(1, 15)]
    public int testElement = 3;
    public bool triggerTestSetup = false;
    private void Update()
    {
        if (triggerTestSetup)
        {
            triggerTestSetup = false;
            SetupGridForCount(testGridX, testElement);
        }
    }
    #endregion
}