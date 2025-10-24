using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HappyLemonGames.Blast;

/// <summary>
/// Custom editor for visually designing LevelData.
/// Grid shows 10 fixed columns (Z-axis) and flexible rows (X-axis).
/// Each grid cell defines block color and vertical stack count (Y-axis).
/// </summary>
public class LevelLayoutEditorWindow : EditorWindow
{
    public ColorMaterialReference colorMaterialRef;
    private LevelData levelData;
    private Vector2 blockGridScroll, pageScroll, towerGridScroll;
    private int maxStackEditable = 3;

    private bool showTowerSettings = true;


    [MenuItem("Tools/Level Layout Editor")]
    public static void OpenWindow()
    {
        GetWindow<LevelLayoutEditorWindow>("Level Layout Editor");
    }
    private bool initializeColor = false;
    private GUIStyle bigCenterStyle;
    private void OnGUI()
    {
        if (!initializeColor)
        {
            colorMaterialRef = AssetDatabase.LoadAssetAtPath<ColorMaterialReference>("Assets/SOData/DefaultThemeBlockColorReference.asset");
            colorMaterialRef.Initialize();
            initializeColor = true;

            bigCenterStyle = new GUIStyle(GUI.skin.label);
            bigCenterStyle.normal.textColor = Color.black;
        }
        EditorGUILayout.Space();
        DrawHeaderSection();

        if (levelData == null)
        {
            EditorGUILayout.HelpBox("Assign or create a LevelData asset to edit layout.", MessageType.Info);
            return;
        }

        EnsureReady();

        EditorGUILayout.Space();
        DrawToolbar();

        EditorGUILayout.Space();

        // Wrap current grid and new tower settings in one main scroll
        pageScroll = EditorGUILayout.BeginScrollView(pageScroll);
        DrawGrid();
        EditorGUILayout.Space(20);
        DrawTowerConfig();
        EditorGUILayout.EndScrollView();


        EditorGUILayout.Space();
        DrawFooter();
    }
    BlockColor pointerColor = BlockColor.Unassigned;
    private void DrawHeaderSection()
    {
        EditorGUILayout.BeginHorizontal();
        levelData = (LevelData)EditorGUILayout.ObjectField("Level Data", levelData, typeof(LevelData), false);

        if (GUILayout.Button("New", GUILayout.Width(60)))
            CreateNewLevel();

        if (GUILayout.Button("Create Asset", GUILayout.Width(100)))
            SaveAsAsset();

        EditorGUILayout.EndHorizontal();
    }
    int operateIndex = 0;
    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Repeating Row at top"))
            AddRowTop();

        if (GUILayout.Button("Add Clear Row at top"))
            AddClearRowTop();

        if (GUILayout.Button("Remove Row at top"))
            RemoveRowTop();

        GUILayout.Space(50);

        if (GUILayout.Button($"Remove Row at {operateIndex}"))
            RemoveRowAt(operateIndex);

        operateIndex = EditorGUILayout.IntField(operateIndex, GUILayout.Width(20));

        GUILayout.FlexibleSpace();


        EditorGUILayout.LabelField("Pointer color", GUILayout.Width(80));
        pointerColor = (BlockColor)EditorGUILayout.EnumPopup(pointerColor);

        GUILayout.FlexibleSpace();
        maxStackEditable = EditorGUILayout.IntSlider("Max Stack (Y)", maxStackEditable, 1, 10);
        EditorGUILayout.EndHorizontal();
    }

    private int selectedRow = 0;
    private void DrawGrid()
    {
        int maxRows = levelData.MaxRowCount();
        blockGridScroll = EditorGUILayout.BeginScrollView(blockGridScroll);
        // Draw rows top-down (higher X values appear at top)
        for (int x = maxRows - 1; x >= 0; x--)
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical();
            if (GUILayout.Button($"X{x}", GUILayout.Width(35)))
            {
                selectedRow = x;
            }
            if (x == selectedRow)
            {
                GUILayout.Space(1);
                GUILayout.Label("->", GUILayout.Width(35));
            }
            EditorGUILayout.EndVertical();

            for (int z = 0; z < 10; z++)
            {
                var column = levelData.columns[z];
                EnsureStackCount(column, x);

                var stack = column.vertStacks[x];

                GUIStyle coloredArea = new GUIStyle(GUI.skin.box);
                coloredArea.normal.background = MakeTex(1, 1, colorMaterialRef.GetMaterial(stack.color).color);

                EditorGUILayout.BeginVertical(coloredArea, GUILayout.Width(70), GUILayout.Height(40));

                if (x == selectedRow)
                {
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("<", GUILayout.Width(20)))
                    {
                        int tempColorIndex = (int)stack.color;
                        tempColorIndex--;
                        stack.color = (BlockColor)(tempColorIndex < 0 ? 0 : tempColorIndex);
                    }
                    if (GUILayout.Button("v", GUILayout.Width(20)))
                    {
                        stack.color = pointerColor;
                    }
                    if (GUILayout.Button(">", GUILayout.Width(20)))
                    {
                        int tempColorIndex = (int)stack.color;
                        tempColorIndex++;
                        int maxColorValue = Enum.GetNames(typeof(BlockColor)).Length - 1;
                        stack.color = (BlockColor)(tempColorIndex > maxColorValue ? maxColorValue : tempColorIndex);
                    }
                    EditorGUILayout.EndHorizontal();

                    GUILayout.Space(4);
                    stack.color = (BlockColor)EditorGUILayout.EnumPopup(stack.color);

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(1.5f);
                    if (GUILayout.Button("-", GUILayout.Width(20)))
                    {
                        if (stack.blockCount > 1)
                        {
                            stack.blockCount--;
                            EditorUtility.SetDirty(levelData);
                        }
                    }
                    stack.blockCount = EditorGUILayout.IntField(stack.blockCount, GUILayout.Width(20));
                    if (GUILayout.Button("+", GUILayout.Width(20)))
                    {
                        if (stack.blockCount < maxStackEditable)
                        {
                            stack.blockCount++;
                            EditorUtility.SetDirty(levelData);
                        }
                    }
                    GUILayout.Space(2.5f);
                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.Space(10);
                    if (GUILayout.Button("v", GUILayout.Height(30)))
                    {
                        stack.color = pointerColor;
                    }
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(29);
                    GUILayout.Label($"{stack.blockCount}", bigCenterStyle, GUILayout.MinHeight(13), GUILayout.MaxHeight(14), GUILayout.MinWidth(11), GUILayout.MaxWidth(11));
                    GUILayout.Space(29);
                    EditorGUILayout.EndHorizontal();
                    GUILayout.Space(10);
                }
                EditorGUILayout.EndVertical();
            }

            //To make the Grid Center Aligned
            EditorGUILayout.BeginVertical();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4);
        }
        EditorGUILayout.EndScrollView();
    }
    private int selectedTowerRow = 0;
    private void DrawTowerConfig()
    {
        showTowerSettings = EditorGUILayout.Foldout(showTowerSettings, "Tower Configuration", true);
        if (!showTowerSettings) return;

        EditorGUILayout.BeginVertical("box");
        levelData.shooterLinePosCount = EditorGUILayout.IntField("Shooter Line Pos Count", levelData.shooterLinePosCount);
        levelData.inlineGridX = EditorGUILayout.IntField("Inline Grid X", levelData.inlineGridX);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Rebuild"))
        {
            RebuildTower(levelData.inlineGridX);
        }
        if (GUILayout.Button("+ Add Row"))
        {
            TowerRow newEntry;
            if (levelData.towerSequence.Count > 0)
            {
                newEntry = new TowerRow(levelData.towerSequence[levelData.towerSequence.Count - 1]);
                towerGridScroll.y = float.MaxValue;
            }
            else
            {

                newEntry = new TowerRow();
                for (int i = 0; i < levelData.inlineGridX; i++)
                {
                    newEntry.AddNewTower(new TowerInfo());
                }
                selectedTowerRow = 0;
            }
            levelData.towerSequence.Add(newEntry);
            selectedTowerRow++;
            EditorUtility.SetDirty(levelData);
        }
        if (GUILayout.Button("- Remove Row"))
        {
            if (levelData.towerSequence.Count > 0)
            {
                levelData.towerSequence.RemoveAt(levelData.towerSequence.Count - 1);
                EditorUtility.SetDirty(levelData);

                if (selectedTowerRow >= levelData.towerSequence.Count)
                    selectedTowerRow--;
            }
        }
        EditorGUILayout.EndHorizontal();
        //GUILayout.Label("Tower Sequence", EditorStyles.boldLabel);

        towerGridScroll = EditorGUILayout.BeginScrollView(towerGridScroll, GUILayout.Height(400));
        int maxTowerRows = levelData.towerSequence.Count;
        for (int i = 0; i < maxTowerRows; i++)
        {
            var towerRow = levelData.towerSequence[i];

            EditorGUILayout.BeginHorizontal();
            // Row selector
            EditorGUILayout.BeginVertical();
            if (GUILayout.Button($"R{i}", GUILayout.Width(35)))
            {
                selectedTowerRow = i;
            }
            if (i == selectedTowerRow)
            {
                GUILayout.Space(1);
                GUILayout.Label("->", GUILayout.Width(35));
            }
            EditorGUILayout.EndVertical();


            // Towers in row
            for (int j = 0; j < towerRow.towers.Count; j++)
            {
                var tower = towerRow.towers[j];

                GUIStyle coloredArea = new GUIStyle(GUI.skin.box);
                coloredArea.normal.background = MakeTex(1, 1, colorMaterialRef.GetMaterial(tower.towerColor).color);

                EditorGUILayout.BeginVertical(coloredArea, GUILayout.Width(70), GUILayout.Height(40));

                if (i == selectedTowerRow)
                {
                    GUILayout.Space(1);

                    // Color picker buttons
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("<", GUILayout.Width(20)))
                    {
                        int tempColorIndex = (int)tower.towerColor;
                        tempColorIndex--;
                        tower.towerColor = (BlockColor)(tempColorIndex < 0 ? 0 : tempColorIndex);
                    }
                    if (GUILayout.Button("v", GUILayout.Width(20)))
                    {
                        tower.towerColor = pointerColor;
                    }
                    if (GUILayout.Button(">", GUILayout.Width(20)))
                    {
                        int tempColorIndex = (int)tower.towerColor;
                        tempColorIndex++;
                        int maxColorValue = Enum.GetNames(typeof(BlockColor)).Length - 1;
                        tower.towerColor = (BlockColor)(tempColorIndex > maxColorValue ? maxColorValue : tempColorIndex);
                    }
                    EditorGUILayout.EndHorizontal();

                    GUILayout.Space(4);
                    tower.towerColor = (BlockColor)EditorGUILayout.EnumPopup(tower.towerColor);

                    // Ball count controls
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(2);
                    if (GUILayout.Button("-", GUILayout.Width(20)))
                    {
                        if (tower.ballCount > 5)
                            tower.ballCount -= 5;
                        EditorUtility.SetDirty(levelData);
                    }
                    tower.ballCount = EditorGUILayout.IntField(tower.ballCount, GUILayout.Width(20));
                    if (GUILayout.Button("+", GUILayout.Width(20)))
                    {
                        tower.ballCount += 5;
                        EditorUtility.SetDirty(levelData);
                        towerGridScroll.y = float.MaxValue;
                    }
                    GUILayout.Space(2);
                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    // Just show the ball count centered
                    GUILayout.Space(10);
                    if (GUILayout.Button("v", GUILayout.Height(30)))
                    {
                        tower.towerColor = pointerColor;
                    }
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(25);
                    GUILayout.Label($"{tower.ballCount}", bigCenterStyle, GUILayout.MinHeight(13), GUILayout.MaxHeight(14), GUILayout.MinWidth(18), GUILayout.MaxWidth(18));
                    GUILayout.Space(25);
                    EditorGUILayout.EndHorizontal();
                    GUILayout.Space(10);
                }

                EditorGUILayout.EndVertical();
            }
            float requiredSpace = GetSpacingValue(levelData.inlineGridX);
            GUILayout.Space(requiredSpace);

            //To make the Grid Center Aligned
            EditorGUILayout.BeginVertical();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4); // Space between rows
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawFooter()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(20);

        GUILayout.Label($"Total Blocks: {levelData.totalBlockCount}");
        GUILayout.Space(10);

        if (GUILayout.Button("Save Asset", GUILayout.Width(120)))
            SaveAsAsset();

        GUILayout.Space(10);
        GUIStyle validColor = new GUIStyle(GUI.skin.box);
        validColor.normal.background = MakeTex(1, 1, Color.green);
        validColor.normal.textColor = Color.black;
        GUIStyle invalidColor = new GUIStyle(GUI.skin.box);
        invalidColor.normal.background = MakeTex(1, 1, Color.red);
        invalidColor.normal.textColor = Color.yellow;

        foreach (BlockColor color in Enum.GetValues(typeof(BlockColor)))
        {
            if (color == BlockColor.Unassigned) // skip unassigned placeholder
                continue;

            int blockCount = 0, towerCount = 0;
            if (levelData.blocksCount != null)
                levelData.blocksCount.TryGetValue(color, out blockCount);
            if (levelData.towerBallCount != null)
                levelData.towerBallCount.TryGetValue(color, out towerCount);

            GUILayout.Label($"| {color}: B-> {blockCount}, T-> {towerCount} |", (blockCount == towerCount) ? validColor : invalidColor);
            GUILayout.Space(10);
        }
        EditorGUILayout.EndHorizontal();
    }
    private void EnsureReady()
    {
        if (levelData == null) return;
        levelData.EnsureColumns();
        foreach (var col in levelData.columns)
            if (col.vertStacks == null)
                col.vertStacks = new System.Collections.Generic.List<VertStackData>();
    }

    private void EnsureStackCount(ColumnData col, int targetIndex)
    {
        while (col.vertStacks.Count <= targetIndex)
            col.vertStacks.Add(new VertStackData());
    }

    private void CreateNewLevel()
    {
        levelData = CreateInstance<LevelData>();
        levelData.EnsureColumns();
        selectedRow = 0;
    }

    private void SaveAsAsset()
    {
        if (levelData == null)
        {
            Debug.LogWarning("No LevelData to save.");
            return;
        }
        string path = AssetDatabase.GetAssetPath(levelData);
        if (string.IsNullOrEmpty(path))
        {
            path = EditorUtility.SaveFilePanelInProject("Save LevelData", "LevelData_", "asset", "Choose location to save LevelData asset");
            if (string.IsNullOrEmpty(path)) return;

            AssetDatabase.CreateAsset(levelData, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        CountBlocks();
        CountTowers();
        EditorUtility.SetDirty(levelData);
        Selection.activeObject = levelData;
    }
    private void CountBlocks()
    {
        int count = 0;
        levelData.EnsureColumns();
        levelData.blocksCount = new Dictionary<BlockColor, int>();
        foreach (var col in levelData.columns)
        {
            foreach (var stack in col.vertStacks)
            {
                stack.blockCount = Mathf.Min(stack.blockCount, maxStackEditable);
                if (stack.color.Equals(BlockColor.Unassigned))
                    continue;
                if (!levelData.blocksCount.ContainsKey(stack.color))
                    levelData.blocksCount.Add(stack.color, 0);

                levelData.blocksCount[stack.color] += stack.blockCount;
                count += stack.blockCount;
            }
        }
        int piggyBlockCount = (levelData.blocksCount.ContainsKey(BlockColor.Pig)) ? levelData.blocksCount[BlockColor.Pig] : 0;
        levelData.piggyBlockCount = piggyBlockCount;

        levelData.totalBlockCount = count - piggyBlockCount;
    }
    private void CountTowers()
    {
        int count = 0;
        levelData.EnsureColumns();
        levelData.towerBallCount = new Dictionary<BlockColor, int>();
        foreach (var towerSeq in levelData.towerSequence)
        {
            foreach (var towerInfo in towerSeq.towers)
            {
                if (towerInfo.towerColor.Equals(BlockColor.Unassigned))
                    continue;

                if (!levelData.towerBallCount.ContainsKey(towerInfo.towerColor))
                    levelData.towerBallCount.Add(towerInfo.towerColor, 0);

                levelData.towerBallCount[towerInfo.towerColor] += towerInfo.ballCount;

                count++;
            }
        }
        levelData.totalTowerCount = count;
    }
    private void AddRowTop()
    {
        EnsureReady();
        foreach (var col in levelData.columns)
        {
            if (col.vertStacks.Count == 0)
                col.vertStacks.Add(new VertStackData());
            else
                col.vertStacks.Add(new VertStackData(col.vertStacks[col.vertStacks.Count - 1]));
        }
        EditorUtility.SetDirty(levelData);
    }
    private void AddClearRowTop()
    {
        EnsureReady();
        foreach (var col in levelData.columns)
        {
            col.vertStacks.Add(new VertStackData());
        }
        EditorUtility.SetDirty(levelData);
    }

    private void RemoveRowTop()
    {
        EnsureReady();
        foreach (var col in levelData.columns)
        {
            if (col.vertStacks.Count > 0)
                col.vertStacks.RemoveAt(col.vertStacks.Count - 1);
        }
        if (selectedRow >= levelData.MaxRowCount())
            selectedRow = levelData.MaxRowCount() - 1;
        EditorUtility.SetDirty(levelData);
    }
    private void RemoveRowAt(int index)
    {
        EnsureReady();
        foreach (var col in levelData.columns)
        {
            if (col.vertStacks.Count > index)
                col.vertStacks.RemoveAt(index);
        }
        if (selectedRow >= index)
            selectedRow--;

        EditorUtility.SetDirty(levelData);
    }

    private void RebuildTower(int newLength)
    {
        if (levelData.towerSequence.Count > 0)
        {

            int currentLength = levelData.towerSequence[0].towers.Count;
            if (newLength > currentLength)
            {
                foreach (var item in levelData.towerSequence)
                {
                    for (int i = currentLength; i < newLength; i++)
                    {
                        item.AddNewTower(new TowerInfo(item.towers[currentLength - 1]));
                    }
                }
            }
            else if (newLength < currentLength)
            {
                foreach (var item in levelData.towerSequence)
                {
                    for (int i = currentLength; i > newLength; i--)
                    {
                        item.towers.RemoveAt(newLength);
                    }
                }
            }
        }
        CountBlocks();
        CountTowers();
    }

    // Helper to make a 1x1 texture
    Texture2D MakeTex(int width, int height, Color col)
    {
        Texture2D tex = new Texture2D(width, height);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    // Returns Y value for given X based on your fitted curve
    float GetSpacingValue(float gridX)  //not accurate but works
    {
        return
            -0.11830357f * Mathf.Pow(gridX, 5) +
             3.38764881f * Mathf.Pow(gridX, 4) -
            36.24404762f * Mathf.Pow(gridX, 3) +
           178.5922619f * Mathf.Pow(gridX, 2) -
           419.5595238f * gridX +
           534.2857143f;
    }

}