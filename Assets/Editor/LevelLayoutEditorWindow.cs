using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom editor for visually designing LevelData.
/// Grid shows 10 fixed columns (Z-axis) and flexible rows (X-axis).
/// Each grid cell defines block color and vertical stack count (Y-axis).
/// </summary>
public class LevelLayoutEditorWindow : EditorWindow
{
    public ColorMaterialReference colorMaterialRef;
    private LevelData levelData;
    private Vector2 scroll;
    private int maxStackEditable = 3;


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
            colorMaterialRef = AssetDatabase.LoadAssetAtPath<ColorMaterialReference>("Assets/BlockTray/SOData/DefaultThemeBlockColorReference.asset");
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

        DrawGrid();

        EditorGUILayout.Space();
        DrawFooter();
    }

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
        if (GUILayout.Button("Add Row at top"))
            AddRowTop();

        if (GUILayout.Button("Remove Row at top"))
            RemoveRowTop();

        GUILayout.Space(50);

        if (GUILayout.Button($"Remove Row at {operateIndex}"))
            RemoveRowAt(operateIndex);

        operateIndex = EditorGUILayout.IntField(operateIndex, GUILayout.Width(20));

        GUILayout.FlexibleSpace();
        maxStackEditable = EditorGUILayout.IntSlider("Max Stack (Y)", maxStackEditable, 1, 10);
        EditorGUILayout.EndHorizontal();
    }

    private int selectedRow = 0;
    private void DrawGrid()
    {
        int maxRows = levelData.MaxRowCount();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        // Draw rows top-down (higher X values appear at top)
        for (int x = maxRows - 1; x >= 0; x--)
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical();
            if (GUILayout.Button($"X{x}", GUILayout.Width(25)))
            {
                selectedRow = x;
            }
            if (x == selectedRow)
            {
                EditorGUILayout.Space();
                GUILayout.Label("->", GUILayout.Width(25));
            }
            //GUILayout.Label($"X{x}", GUILayout.Width(25));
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
                    GUILayout.Space(1);

                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("<", GUILayout.Width(25)))
                    {
                        int tempColorIndex = (int)stack.color;
                        tempColorIndex--;
                        stack.color = (BlockColor)(tempColorIndex < 0 ? 0 : tempColorIndex);
                    }
                    EditorGUILayout.Space(10);
                    if (GUILayout.Button(">", GUILayout.Width(25)))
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
                    GUILayout.Space(27);
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(29);
                    GUILayout.Label($"{stack.blockCount}", bigCenterStyle, GUILayout.MinHeight(13), GUILayout.MaxHeight(14), GUILayout.MinWidth(11), GUILayout.MaxWidth(11));
                    GUILayout.Space(29);
                    EditorGUILayout.EndHorizontal();
                    GUILayout.Space(27);
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawFooter()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label($"Rows (X): {levelData.MaxRowCount()}", GUILayout.Width(140));
        GUILayout.Label($"Total Blocks: {levelData.TotalBlockCount()}", GUILayout.Width(140));
        if (GUILayout.Button("Save Asset", GUILayout.Width(120)))
            SaveAsAsset();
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
        EditorUtility.SetDirty(levelData);
        Selection.activeObject = levelData;
    }
    private void CountBlocks()
    {
        levelData.EnsureColumns();
        levelData.blocksCount = new Dictionary<BlockColor, int>();
        foreach (var col in levelData.columns)
        {
            foreach (var stack in col.vertStacks)
            {
                if (stack.color == BlockColor.Unassigned)
                    continue;
                if (!levelData.blocksCount.ContainsKey(stack.color))
                    levelData.blocksCount.Add(stack.color, 0);

                levelData.blocksCount[stack.color] += stack.blockCount;
            }
        }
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
}
