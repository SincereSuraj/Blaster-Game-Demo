using System.Collections.Generic;
using UnityEngine;

namespace HappyLemonGames.Blast
{
    /// <summary>
    /// Handles grid-based positioning for tower placement and platform management
    /// Provides base functionality for tower grid systems with extensible position calculation
    /// </summary>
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

        /// <summary>
        /// Sets up grid layout based on specified dimensions and element count
        /// Positions platforms in grid formation and activates required数量的
        /// </summary>
        /// <param name="gridX">Number of horizontal positions in the grid</param>
        /// <param name="elementCount">Total number of elements to place in grid</param>
        /// <returns>Number of vertical rows used in the grid layout</returns>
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

        /// <summary>
        /// Calculates world position for platform based on grid index
        /// Uses row and column positioning with cumulative vertical spacing
        /// </summary>
        /// <param name="index">Linear index of the platform in grid sequence</param>
        /// <returns>World position for the platform placement</returns>
        protected Vector3 CalculatePositionForPlatforms(int index)
        {
            int row = index / gridX;
            int column = index % gridX;

            float rowSpace = 0;
            int count = Mathf.Min(row, spacingZ.Length - 1);
            for (int i = 0; i <= count; i++)
            {
                rowSpace += spacingZ[i];
            }

            Vector3 localPos = new Vector3(startX + column * spacingX, 0f, -rowSpace);
            return transform.TransformPoint(localPos);
        }

        /// <summary>
        /// Returns world position for specified grid index
        /// Provides safe access to platform positions with bounds checking
        /// </summary>
        /// <param name="index">Linear index of the platform in grid sequence</param>
        /// <returns>World position of the platform or fallback position if invalid</returns>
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

        /// <summary>
        /// Gets the position of the last platform in specified column
        /// Useful for finding bottom positions in column-based layouts
        /// </summary>
        /// <param name="column">Column index to query</param>
        /// <returns>World position of last platform in column or fallback position</returns>
        public Vector3 GetLastPosAtColumn(int column)
        {
            if (column < 0 || column >= gridX || activePlatform.Count == 0)
            {
                return new Vector3(0, 0, -10);
            }

            int totalRows = Mathf.CeilToInt((float)activePlatform.Count / gridX);
            int lastIndexInColumn = (totalRows - 1) * gridX + column;

            if (lastIndexInColumn >= activePlatform.Count)
            {
                lastIndexInColumn -= gridX;
            }

            return activePlatform[lastIndexInColumn].position;
        }

        /// <summary>
        /// Checks if there are 2 consecutive spaces available
        /// Virtual method for derived classes to implement specific availability logic
        /// </summary>
        /// <returns>True if two consecutive positions are available</returns>
        public virtual bool HasSpotForTowerPair()
        {
            return false;
        }

        /// <summary>
        /// Returns 2 consecutive positions or empty list
        /// Virtual method for derived classes to implement pair positioning
        /// </summary>
        /// <returns>List of two consecutive positions or empty list</returns>
        public virtual List<Vector3> GetConsecutivePositionsForPair()
        {
            return new List<Vector3>();
        }

        /// <summary>
        /// Frees platform position for reuse
        /// Virtual method for derived classes to implement position management
        /// </summary>
        /// <param name="position">World position to free</param>
        public virtual void FreePlatformAtPosition(Vector3 position)
        {
        }
    }
}