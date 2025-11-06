using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    // Handles grid-based positioning for tower placement and platform management
    public class TowerGridPositionHandler : MonoBehaviour
    {
        [Header("Grid Setup")]
        [SerializeField] protected float spacingX = 2f;

        [Header("Preview")]
        [SerializeField] protected List<Transform> basePlatforms = new List<Transform>();

        private float[] spacingZ = { 0, 1.14f, 0.88f, 0.88f };
        protected List<Transform> activePlatform = new List<Transform>();
        protected int gridX = 1;
        protected float startX = 0f;

        // Sets up grid layout based on specified dimensions and element count
        public virtual int SetupGridForCount(int gridX, int elementCount)
        {
            this.gridX = gridX;

            float totalWidth = gridX * spacingX;
            startX = spacingX / 2f - totalWidth / 2f;

            int i = 0;
            int count = Mathf.Min(elementCount, basePlatforms.Count);
            for (; i < count; i++)
            {
                basePlatforms[i].transform.position = CalculatePositionForPlatforms(i);
                basePlatforms[i].gameObject.SetActive(true);
                activePlatform.Add(basePlatforms[i]);
            }
            for (; i < basePlatforms.Count; i++)
            {
                basePlatforms[i].gameObject.SetActive(false);
            }
            int gridZ = Mathf.CeilToInt((float)elementCount / gridX);
            return gridZ;
        }

        // Calculates world position for platform based on grid index
        protected Vector3 CalculatePositionForPlatforms(int index)
        {
            int row = index / gridX;
            int column = index % gridX;

            float rowSpace = 0;
            int count = Mathf.Min(row, spacingZ.Length-1);
            for (int i = 0; i <= count; i++)
            {
                rowSpace += spacingZ[i];
            }

            Vector3 localPos = new Vector3(startX + column * spacingX, 0f, -rowSpace);
            return transform.TransformPoint(localPos);
        }

        // Returns world position for specified grid index
        public virtual Vector3 GetWorldPosition(int index)
        {
            if (index < 0 || index > activePlatform.Count - 1)
            {
                return new Vector3(0, 0, -10);
            }
            else
            {
                return activePlatform[index].position;
            }
        }
        public Vector3 GetLastPosAtColumn(int column)
        {
            if (column < 0 || column >= gridX || activePlatform.Count == 0)
            {
                return new Vector3(0, 0, -10);
            }

            // Calculate the index of the last platform in the column
            int totalRows = Mathf.CeilToInt((float)activePlatform.Count / gridX);
            int lastIndexInColumn = (totalRows - 1) * gridX + column;

            // If the calculated index is beyond active platforms, find the previous one
            if (lastIndexInColumn >= activePlatform.Count)
            {
                lastIndexInColumn -= gridX;
            }

            return activePlatform[lastIndexInColumn].position;
        }
        //Checks if there are 2 spaces
        public virtual bool HasSpotForTowerPair()
        {
            // Optional override in derived classes
            return false;
        }
        //returns 2 consecutivePositions or empty
        public virtual List<Vector3> GetConsecutivePositionsForPair()
        {
            // Optional override in derived classes
            return new List<Vector3>();
        }

        // Frees platform position for reuse (override in derived classes)
        public virtual void FreePlatformAtPosition(Vector3 position)
        {
            // Optional override in derived classes
        }
    }
}