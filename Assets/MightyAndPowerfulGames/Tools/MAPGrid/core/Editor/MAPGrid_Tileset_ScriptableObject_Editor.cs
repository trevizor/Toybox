using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_Tileset_ScriptableObject))]
        public class MAPGrid_Tileset_ScriptableObject_Editor : Editor
        {
            private MAPGrid_Tileset_ScriptableObject currentEditingTileset;

            private Texture2D neighborNoneTex;
            private Texture2D neighborOnTex;
            private Texture2D neighborOffTex;

            private Texture2D newTileTex;
            private Texture2D deleteTileTex;

            private Texture2D addRuleTex;
            private Texture2D ruleTex;

            private int gridButtonSize = 150;

            private Color deleteItemColor = new Color(1f, 0.1f, 0.1f, 1);

            // Clipboard
            private static MAPGrid_TileDefinition clipboard_CopiedSingleTileDefinition;

            private static MAPGrid_TileDefinition.TileRuleConfig clipboard_CopiedSingleRuleConfig;

            private static ClipboardList<MAPGrid_TileDefinition.TileRuleConfig> clipboard_CopiedRuleConfigList = new ClipboardList<MAPGrid_TileDefinition.TileRuleConfig>(new List<MAPGrid_TileDefinition.TileRuleConfig>());
            private static ClipboardList<int> clipboard_CurrentCopiedRuleIndices = new ClipboardList<int>(new List<int>());

            private struct ClipboardList<T>
            {
                public List<T> theList;

                public ClipboardList(List<T> newList)
                {
                    theList = newList;
                }
            }

            private void OnEnable()
            {
                currentEditingTileset = (MAPGrid_Tileset_ScriptableObject)target;

                string currentPath = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(currentEditingTileset)).Replace("ScriptableObjects/" + nameof(MAPGrid_Tileset_ScriptableObject) + ".cs", "");

                neighborNoneTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_blank.png", typeof(Texture2D));
                neighborOnTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_on.png", typeof(Texture2D));
                neighborOffTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_off.png", typeof(Texture2D));

                newTileTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_new.png", typeof(Texture2D));
                deleteTileTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_delete.png", typeof(Texture2D));

                addRuleTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_rule_add.png", typeof(Texture2D));
                ruleTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_rule.png", typeof(Texture2D));

                // Load User Settings from file
                MAPGrid_RuleTileLayerManager.LoadLayerNamesFromFile();
            }

            public void OnDisable()
            {
                AssetDatabase.SaveAssets();
            }

            private GUIStyle windowGUIStyle;
            private GUIStyle windowTitleGUIStyle;

            public override void OnInspectorGUI()
            {
                serializedObject.Update();

                // Define styles
                windowGUIStyle = GUI.skin.window;
                windowTitleGUIStyle = EditorStyles.boldLabel;
                windowGUIStyle.padding.top = windowGUIStyle.padding.bottom;
                windowTitleGUIStyle.alignment = TextAnchor.MiddleCenter;
                //

                GUILayout.Space(8);

                // STYLE FOR THE NAME FIELD
                GUIStyle tilesetTitleStyle = new GUIStyle(GUI.skin.textField);
                tilesetTitleStyle.fontStyle = FontStyle.Bold;
                tilesetTitleStyle.normal.textColor = Color.white;
                tilesetTitleStyle.fontSize = 16;
                tilesetTitleStyle.fixedHeight = 28;
                //compoundRuleNameStyle.fixedWidth = compoundRuleNameStyle.CalcSize(new GUIContent(currentCompoundRule.name)).x;

                tilesetTitleStyle.alignment = TextAnchor.MiddleCenter;

                EditorGUILayout.BeginHorizontal(EditorStyles.largeLabel);
                GUILayout.FlexibleSpace();

                string newTilesetName = EditorGUILayout.DelayedTextField(currentEditingTileset.name, tilesetTitleStyle, GUILayout.Width(tilesetTitleStyle.CalcSize(new GUIContent(currentEditingTileset.name + "      ")).x), GUILayout.Height(20));

                if (currentEditingTileset.name != newTilesetName && newTilesetName.Length > 0 && !newTilesetName.Contains("\n"))
                {
                    AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(currentEditingTileset), newTilesetName);
                }

                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(8);

                for (int indexOfTileIndex = 0; indexOfTileIndex < currentEditingTileset.tileIndexList.Count; indexOfTileIndex++)
                {
                    MAPGrid_TileDefinition currentTile = currentEditingTileset.tiles[currentEditingTileset.tileIndexList[indexOfTileIndex]];

                    GUILayout.Space(12);

                    EditorGUILayout.BeginHorizontal(EditorStyles.objectFieldThumb);

                    string foldoutContent = " - " + currentTile.name;

                    currentTile.isTileFoldoutOpen = EditorGUILayout.Foldout(currentTile.isTileFoldoutOpen, foldoutContent, true);

                    GUILayout.Space(GUI.skin.label.CalcSize(new GUIContent(currentTile.name)).x);
                    currentTile.editorColor = EditorGUILayout.ColorField(currentTile.editorColor, GUILayout.Width(50));

                    if (currentTile.rules.Count > 0)
                    {
                        GUILayout.Label(new GUIContent(ruleTex, "This tile has rules."), GUILayout.Width(EditorGUIUtility.singleLineHeight), GUILayout.Height(EditorGUIUtility.singleLineHeight));
                    }

                    GUILayout.FlexibleSpace();

                    if (GUILayout.Button(new GUIContent("Copy", "Copy the entire Tile")))
                    {
                        clipboard_CopiedSingleTileDefinition = currentTile.CopySelf();
                    }

                    if (clipboard_CopiedSingleTileDefinition != null)
                    {
                        GUILayout.Space(8);

                        if (GUILayout.Button(new GUIContent("Paste", "Paste the copied Tile")))
                        {
                            //int savedIndexOfTileIndex = currentEditingTileset.tileIndexList[indexOfTileIndex];

                            bool savedFoldoutOpen = currentTile.isTileFoldoutOpen;
                            currentEditingTileset.tiles[currentEditingTileset.tileIndexList[indexOfTileIndex]] = clipboard_CopiedSingleTileDefinition.CopySelf();
                            currentTile = currentEditingTileset.tiles[currentEditingTileset.tileIndexList[indexOfTileIndex]];
                            currentTile.isTileFoldoutOpen = savedFoldoutOpen;

                        }
                    }

                    GUILayout.Space(20);

                    MAPGUI.ReorderableListHandle(EditorGUIUtility.singleLineHeight, EditorGUIUtility.singleLineHeight, ref currentEditingTileset.tileIndexList, indexOfTileIndex, "MAPGrid_TileDefinition_Reorderable");

                    GUILayout.Space(20);

                    // DELETE THIS RULE
                    GUI.contentColor = deleteItemColor;

                    bool shouldDeleteThisTile = GUILayout.Button(new GUIContent("X", "Delete this Tile."), GUILayout.Width(EditorGUIUtility.singleLineHeight), GUILayout.Height(EditorGUIUtility.singleLineHeight));

                    if (shouldDeleteThisTile && EditorUtility.DisplayDialog("Delete Tile?", "If any tilemaps contain this tile, they'll break when you delete it. Are you sure you want to delete this tile?", "Delete Tile", "Cancel"))
                    {
                        for (int currentIndex = 0; currentIndex < currentEditingTileset.tileIndexList.Count; currentIndex++)
                        {
                            if (currentEditingTileset.tileIndexList[currentIndex] > currentEditingTileset.tileIndexList[indexOfTileIndex])
                            {
                                currentEditingTileset.tileIndexList[currentIndex]--;
                            }
                        }
                        currentEditingTileset.tileIndexList.Remove(currentEditingTileset.tileIndexList[indexOfTileIndex]);
                        currentEditingTileset.tiles.Remove(currentTile);
                        break;
                    }

                    GUI.contentColor = Color.white;

                    GUILayout.Space(2);

                    EditorGUILayout.EndHorizontal();

                    if (currentTile.isTileFoldoutOpen)
                    {
                        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                        GUILayout.Space(10);

                        // TILE NAME
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(5);
                        GUILayout.Label("Tile Name:");
                        GUILayout.Space(50);
                        currentTile.name = EditorGUILayout.TextField(currentTile.name);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(4);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(6);
                        GUILayout.Label("Show Settings:");
                        currentTile.tileDefinitionType = (MAPGrid_TileDefinition.TileType)EditorGUILayout.EnumPopup(currentTile.tileDefinitionType);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(18);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(6);

                        currentTile.tilePlacementMask = MAPGrid_RuleTileLayerManager.DrawRuleTileLayerMaskField(new GUIContent("Placement Mask:", "This stops you from painting on unwanted surfaces. For example, don't allow trees on water."), currentTile.tilePlacementMask);

                        GUILayout.Space(2);

                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(18);

                        #region RULE TILE SETTINGS
                        MAPGrid_TileDefinition.TileMeshConfig meshConfigStruct = currentTile.meshConfig;

                        EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);

                        GUILayout.Label("Default Tile:", MAPGrid_Master_Editor.GetWindowTitleGUIStyle());

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        meshConfigStruct.tileLayer = MAPGrid_RuleTileLayerManager.DrawRuleTileLayerMaskField(new GUIContent("Tile Layer:"), meshConfigStruct.tileLayer);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(4);

                        if (currentTile.tileDefinitionType == MAPGrid_TileDefinition.TileType.All || currentTile.tileDefinitionType == MAPGrid_TileDefinition.TileType.Mesh)
                        {
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUI.color = MAPGrid_Tileset_ScriptableObject.guiMesh_Color;
                            GUILayout.Label("Mesh:");
                            GUI.color = Color.white;
                            GUILayout.FlexibleSpace();
                            meshConfigStruct.mesh = EditorGUILayout.ObjectField(meshConfigStruct.mesh, typeof(Mesh), false, GUILayout.Height(EditorGUIUtility.singleLineHeight)) as Mesh;
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUI.color = MAPGrid_Tileset_ScriptableObject.guiMesh_Color;
                            GUILayout.Label("Mesh Material:");
                            GUI.color = Color.white;
                            GUILayout.FlexibleSpace();
                            currentTile.material = EditorGUILayout.ObjectField(currentTile.material, typeof(Material), false, GUILayout.Height(EditorGUIUtility.singleLineHeight)) as Material;
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUI.color = MAPGrid_Tileset_ScriptableObject.guiMesh_Color;
                            GUILayout.Label(new GUIContent("Smooth Mesh Seams:", "Attempt to smooth the normals of overlapping vertices. Can be slow, so it's not recommended on tiles that will be edited at runtime. (currently only works on tiles in the same chunk)"));
                            GUI.color = Color.white;
                            GUILayout.FlexibleSpace();
                            currentTile.smoothMeshSeams = EditorGUILayout.Toggle(currentTile.smoothMeshSeams);
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            if (currentTile.smoothMeshSeams)
                            {
                                GUILayout.Space(4);

                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(25);
                                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                GUI.color = MAPGrid_Tileset_ScriptableObject.guiMesh_Color;
                                GUILayout.Label(new GUIContent("Smoothing Angle:", "If the angle between the two overlapping seams is GREATER than this angle, they will NOT be smoothed."));
                                GUI.color = Color.white;
                                GUILayout.FlexibleSpace();
                                currentTile.meshSmoothingAngle = EditorGUILayout.IntSlider(currentTile.meshSmoothingAngle, 0, 180);
                                EditorGUILayout.EndHorizontal();
                                EditorGUILayout.EndHorizontal();
                            }

                            GUILayout.Space(8);
                        }

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        meshConfigStruct.meshOffset = EditorGUILayout.Vector3Field(new GUIContent("Offset:", "This offsets the tile contents from the center of the tile relative to it's rotation. This is scaled by Cell Size."), meshConfigStruct.meshOffset);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(1);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        meshConfigStruct.additionalMeshRotation = EditorGUILayout.Vector3Field(new GUIContent("Additional Rotation:", "This adds additional rotation to the tile contents AFTER the rules are evaluated and offset is applied. This value is ADDED to the current rotation."), meshConfigStruct.additionalMeshRotation);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(4);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        GUILayout.Label("Scale With Cell Size:");
                        GUILayout.FlexibleSpace();
                        GUILayout.Label("X:");
                        currentTile.scaleMesh_XAxis = EditorGUILayout.Toggle(currentTile.scaleMesh_XAxis, GUILayout.Width(16));
                        GUILayout.Label("Y:");
                        currentTile.scaleMesh_YAxis = EditorGUILayout.Toggle(currentTile.scaleMesh_YAxis, GUILayout.Width(16));
                        GUILayout.Label("Z:");
                        currentTile.scaleMesh_ZAxis = EditorGUILayout.Toggle(currentTile.scaleMesh_ZAxis, GUILayout.Width(16));
                        GUILayout.FlexibleSpace();
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(4);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        GUILayout.Label("Scale Multiplier:");
                        GUILayout.FlexibleSpace();
                        currentTile.customMeshScale = EditorGUILayout.Vector3Field("", currentTile.customMeshScale);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(4);

                        meshConfigStruct.overrideRuleTileLayer = true;

                        GUILayout.Space(4);

                        meshConfigStruct.overrideOcclusionSettings = true;

                        if (meshConfigStruct.overrideOcclusionSettings)
                        {
                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUI.color = MAPGrid_Tileset_ScriptableObject.guiOcclusion_Color;
                            GUILayout.Label("Can Occlude other tiles:");
                            GUI.color = Color.white;
                            GUILayout.FlexibleSpace();
                            meshConfigStruct.canOccludeOtherTiles = EditorGUILayout.Toggle(meshConfigStruct.canOccludeOtherTiles);
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUI.color = MAPGrid_Tileset_ScriptableObject.guiOcclusion_Color;
                            GUILayout.Label("Can be Occluded:");
                            GUI.color = Color.white;
                            GUILayout.FlexibleSpace();
                            meshConfigStruct.canBeOccluded = EditorGUILayout.Toggle(meshConfigStruct.canBeOccluded);
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();
                        }

                        GUILayout.Space(8);

                        meshConfigStruct.overrideCollider = true;

                        if (meshConfigStruct.overrideCollider)
                        {
                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUI.color = MAPGrid_Tileset_ScriptableObject.guiCollider_Color;
                            GUILayout.Label("Collider :");
                            GUI.color = Color.white;
                            GUILayout.FlexibleSpace();
                            meshConfigStruct.overrideCollider = true;
                            meshConfigStruct.colliderMode = (MAPGrid_TileDefinition.ColliderMode)MAPGUI.DrawScaledEnumPopup(meshConfigStruct.colliderMode, 112);
                            GUILayout.FlexibleSpace();
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            if (meshConfigStruct.colliderMode != MAPGrid_TileDefinition.ColliderMode.None)
                            {
                                if (meshConfigStruct.colliderMode == MAPGrid_TileDefinition.ColliderMode.CustomMesh)
                                {
                                    GUILayout.Space(2);
                                    EditorGUILayout.BeginHorizontal();
                                    GUILayout.Space(15);
                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    GUI.color = MAPGrid_Tileset_ScriptableObject.guiCollider_Color;
                                    GUILayout.Label("Collider Mesh:");
                                    GUI.color = Color.white;
                                    GUILayout.FlexibleSpace();
                                    meshConfigStruct.customColliderMesh = EditorGUILayout.ObjectField(meshConfigStruct.customColliderMesh, typeof(Mesh), false, GUILayout.Height(EditorGUIUtility.singleLineHeight)) as Mesh;
                                    EditorGUILayout.EndHorizontal();
                                    EditorGUILayout.EndHorizontal();
                                }

                                GUILayout.Space(2);
                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(15);
                                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                GUI.color = MAPGrid_Tileset_ScriptableObject.guiCollider_Color;
                                GUILayout.Label("Collider Scale (multiplied by cell size):");
                                GUI.color = Color.white;
                                GUILayout.FlexibleSpace();
                                meshConfigStruct.colliderScale = EditorGUILayout.Vector3Field("", meshConfigStruct.colliderScale);
                                EditorGUILayout.EndHorizontal();
                                EditorGUILayout.EndHorizontal();
                            }
                        }

                        GUILayout.Space(6);

                        EditorGUILayout.EndVertical();

                        GUILayout.Space(4);

                        currentTile.meshConfig = meshConfigStruct;

                        if (currentTile.tileDefinitionType == MAPGrid_TileDefinition.TileType.All || currentTile.tileDefinitionType == MAPGrid_TileDefinition.TileType.Mesh)
                        {
                            GUILayout.Space(4);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUILayout.Label(new GUIContent("World Layer:", "The world layer for the mesh/collider, does NOT apply to prefabs."));
                            GUILayout.FlexibleSpace();
                            currentTile.layer = EditorGUILayout.LayerField(currentTile.layer);
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUILayout.Label("Static Flags:");
                            GUILayout.FlexibleSpace();
                            currentTile.staticFlags = (StaticEditorFlags)EditorGUILayout.EnumFlagsField(currentTile.staticFlags);
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();
                        }

                        GUILayout.Space(18);

                        // TODO: IMPLEMENT USER ASSIGNABLE FLAGS
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        GUI.color = new Color(1f, 1f, 0.5f, 1f);
                        GUILayout.Label("Note: This will be replaced by user assignable flags.");
                        GUI.color = Color.white;
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        GUILayout.Label("Is Diggable:");
                        GUILayout.FlexibleSpace();
                        currentTile.isDiggable = EditorGUILayout.Toggle(currentTile.isDiggable);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndHorizontal();

                        if (currentTile.isDiggable)
                        {
                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUILayout.Label("Required Dig Strength:");
                            GUILayout.FlexibleSpace();
                            currentTile.requiredDigStrength = EditorGUILayout.IntField(currentTile.requiredDigStrength, GUILayout.Width(EditorGUIUtility.fieldWidth));
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();
                        }

                        if (currentTile.tileDefinitionType == MAPGrid_TileDefinition.TileType.All || currentTile.tileDefinitionType == MAPGrid_TileDefinition.TileType.Mesh)
                        {
                            GUILayout.Space(18);

                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            GUILayout.Label("Intersect Adjacent Tiles:", windowTitleGUIStyle);
                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            currentTile.canIntersectTheseTileLayers = MAPGrid_RuleTileLayerManager.DrawRuleTileLayerMaskField(new GUIContent("Can Intersect These Tile Layers:"), currentTile.canIntersectTheseTileLayers);
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(6);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            GUILayout.Label("Allow Diagonal Intersection:");
                            GUILayout.FlexibleSpace();
                            currentTile.allowDiagonalIntersection = EditorGUILayout.Toggle(currentTile.allowDiagonalIntersection);
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(2);

                            EditorGUILayout.EndVertical();
                        }

                        GUILayout.Space(20);

                        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                        GUILayout.Label("Affected By Tile Layers:", windowTitleGUIStyle);
                        GUILayout.Space(3);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(15);
                        GUI.color = new Color(1f, 1f, 0.5f, 1f);
                        GUILayout.Label("Note: These are used by advanced rules. If advanced rules are disabled, only the first layer set is used.");
                        GUI.color = Color.white;
                        EditorGUILayout.EndHorizontal();

                        int deleteThisTileLayerPreset = -1;
                        MAPGrid_TileDefinition.RuleTileLayerPresetStruct tempPreset;
                        for (int tileLayerPresetI = 0; tileLayerPresetI < currentTile.tileLayerPresets.Count; tileLayerPresetI++)
                        {
                            tempPreset = currentTile.tileLayerPresets[tileLayerPresetI];

                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUILayout.Space(15);
                            tempPreset.name = EditorGUILayout.TextField(tempPreset.name, MAPGUI.GetLabelWidth(tempPreset.name, 32));
                            GUILayout.Label(":   ");
                            tempPreset.tileLayer = MAPGrid_RuleTileLayerManager.DrawRuleTileLayerMaskField(tempPreset.tileLayer);
                            GUILayout.FlexibleSpace();
                            GUI.color = new Color(1f, 0.3f, 0.3f, 1f);
                            if (tileLayerPresetI != 0 && GUILayout.Button("X", GUILayout.Width(16)))
                            {
                                deleteThisTileLayerPreset = tileLayerPresetI;
                            }
                            GUI.color = Color.white;
                            GUILayout.Space(4);
                            EditorGUILayout.EndHorizontal();

                            currentTile.tileLayerPresets[tileLayerPresetI] = tempPreset;

                            GUILayout.Space(5);
                        }

                        EditorGUILayout.BeginHorizontal();

                        if (deleteThisTileLayerPreset > -1)
                        {
                            for (int index1 = 0; index1 < currentTile.rules.Count; index1++)
                            {
                                for (int index2 = 0; index2 < currentTile.rules[index1].compoundRules.Count; index2++)
                                {
                                    for (int index3 = 0; index3 < currentTile.rules[index1].compoundRules[index2].editorRuleGrid_TopLayer.tileLayerPresets.Length; index3++)
                                    {
                                        if (currentTile.rules[index1].compoundRules[index2].editorRuleGrid_TopLayer.tileLayerPresets[index3] >= deleteThisTileLayerPreset)
                                        {
                                            MAPGrid_TileDefinition.RuleTileLayer oldLayer = currentTile.tileLayerPresets[currentTile.rules[index1].compoundRules[index2].editorRuleGrid_TopLayer.tileLayerPresets[index3]].tileLayer;

                                            for (int presetI = 0; presetI < currentTile.tileLayerPresets.Count; presetI++)
                                            {
                                                if (currentTile.tileLayerPresets[presetI].tileLayer == oldLayer)
                                                {
                                                    currentTile.rules[index1].compoundRules[index2].editorRuleGrid_TopLayer.tileLayerPresets[index3] = presetI;
                                                    break;
                                                }
                                            }
                                        }
                                    }

                                    currentTile.rules[index1].compoundRules[index2].DefineRulesFromRuleStateGrid();
                                }
                            }

                            for (int index1 = 0; index1 < currentTile.rules.Count; index1++)
                            {
                                for (int index2 = 0; index2 < currentTile.rules[index1].compoundRules.Count; index2++)
                                {
                                    for (int index3 = 0; index3 < currentTile.rules[index1].compoundRules[index2].editorRuleGrid_MiddleLayer.tileLayerPresets.Length; index3++)
                                    {
                                        if (currentTile.rules[index1].compoundRules[index2].editorRuleGrid_MiddleLayer.tileLayerPresets[index3] >= deleteThisTileLayerPreset)
                                        {
                                            MAPGrid_TileDefinition.RuleTileLayer oldLayer = currentTile.tileLayerPresets[currentTile.rules[index1].compoundRules[index2].editorRuleGrid_MiddleLayer.tileLayerPresets[index3]].tileLayer;

                                            for (int presetI = 0; presetI < currentTile.tileLayerPresets.Count; presetI++)
                                            {
                                                if (currentTile.tileLayerPresets[presetI].tileLayer == oldLayer)
                                                {
                                                    currentTile.rules[index1].compoundRules[index2].editorRuleGrid_MiddleLayer.tileLayerPresets[index3] = presetI;
                                                    break;
                                                }
                                            }
                                        }
                                    }

                                    currentTile.rules[index1].compoundRules[index2].DefineRulesFromRuleStateGrid();
                                }
                            }

                            for (int index1 = 0; index1 < currentTile.rules.Count; index1++)
                            {
                                for (int index2 = 0; index2 < currentTile.rules[index1].compoundRules.Count; index2++)
                                {
                                    for (int index3 = 0; index3 < currentTile.rules[index1].compoundRules[index2].editorRuleGrid_BottomLayer.tileLayerPresets.Length; index3++)
                                    {
                                        if (currentTile.rules[index1].compoundRules[index2].editorRuleGrid_BottomLayer.tileLayerPresets[index3] >= deleteThisTileLayerPreset)
                                        {
                                            MAPGrid_TileDefinition.RuleTileLayer oldLayer = currentTile.tileLayerPresets[currentTile.rules[index1].compoundRules[index2].editorRuleGrid_BottomLayer.tileLayerPresets[index3]].tileLayer;

                                            for (int presetI = 0; presetI < currentTile.tileLayerPresets.Count; presetI++)
                                            {
                                                if (currentTile.tileLayerPresets[presetI].tileLayer == oldLayer)
                                                {
                                                    currentTile.rules[index1].compoundRules[index2].editorRuleGrid_BottomLayer.tileLayerPresets[index3] = presetI;
                                                    break;
                                                }
                                            }
                                        }
                                    }

                                    currentTile.rules[index1].compoundRules[index2].DefineRulesFromRuleStateGrid();
                                }
                            }

                            currentTile.tileLayerPresets.RemoveAt(deleteThisTileLayerPreset);
                        }

                        GUILayout.FlexibleSpace();
                        GUI.color = new Color(0.6f, 1f, 0.6f, 1f);
                        if (GUILayout.Button("+", GUILayout.Width(16)))
                        {
                            currentTile.tileLayerPresets.Add(new MAPGrid_TileDefinition.RuleTileLayerPresetStruct("New Preset"));
                        }
                        GUI.color = Color.white;
                        GUILayout.Space(6);
                        EditorGUILayout.EndHorizontal();

                        EditorGUILayout.EndVertical();

                        GUILayout.Space(16);

                        GUILayout.Label("RULE CONFIGURATIONS:", windowTitleGUIStyle);

                        GUILayout.BeginHorizontal();
                        GUILayout.FlexibleSpace();
                        GUIStyle newStyle = new GUIStyle();
                        newStyle.fontSize = 12;
                        newStyle.normal.textColor = new Color(1f, 0.95f, 0.5f, 1f);
                        GUILayout.Label("Rules are evaluated in order. Evaluation stops ONLY if a \"Stop\" action is hit.", newStyle);
                        GUILayout.FlexibleSpace();
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(6);

                        EditorGUILayout.BeginVertical();

                        GUILayout.Space(2);

                        EditorGUILayout.BeginHorizontal(EditorStyles.objectFieldThumb);
                        GUILayout.Space(10);
                        currentTile.isRulesFoldoutOpen = EditorGUILayout.Foldout(currentTile.isRulesFoldoutOpen, "RULE CONFIGURATIONS:", true);
                        GUILayout.FlexibleSpace();
                        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
                        GUILayout.Label(currentTile.rules.Count.ToString());
                        EditorGUILayout.EndHorizontal();
                        GUILayout.Space(2);
                        EditorGUILayout.EndHorizontal();

                        EditorGUILayout.EndVertical();

                        if (currentTile.isRulesFoldoutOpen)
                        {
                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Allow Custom Attributes:");
                            currentTile.useCustomAttributes = EditorGUILayout.Toggle(currentTile.useCustomAttributes, GUILayout.Width(16));
                            GUILayout.FlexibleSpace();
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            if (currentTile.useCustomAttributes)
                            {
                                GUILayout.Space(2);

                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(20);
                                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                GUILayout.Label("Custom Attribute 1:");
                                currentTile.customAttributeName_A = EditorGUILayout.TextField(currentTile.customAttributeName_A, MAPGUI.GetLabelWidth(currentTile.customAttributeName_A, 12));
                                GUILayout.FlexibleSpace();
                                EditorGUILayout.EndHorizontal();
                                EditorGUILayout.EndHorizontal();

                                GUILayout.Space(2);

                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(20);
                                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                GUILayout.Label("Custom Attribute 2:");
                                currentTile.customAttributeName_B = EditorGUILayout.TextField(currentTile.customAttributeName_B, MAPGUI.GetLabelWidth(currentTile.customAttributeName_B, 12));
                                GUILayout.FlexibleSpace();
                                EditorGUILayout.EndHorizontal();
                                EditorGUILayout.EndHorizontal();
                            }

                            GUILayout.Space(4);

                            // RULE GRIDS
                            for (int indexOfCompoundRuleIndex = 0; indexOfCompoundRuleIndex < currentTile.ruleIndexList.Count; indexOfCompoundRuleIndex++)
                            {
                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(8);
                                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                GUILayout.Space(10);
                                EditorGUILayout.BeginVertical();

                                MAPGrid_TileDefinition.TileRuleConfig currentCompoundRuleList = currentTile.rules[currentTile.ruleIndexList[indexOfCompoundRuleIndex]];

                                EditorGUILayout.BeginHorizontal(EditorStyles.objectFieldThumb);
                                string ruleNameSuffix = "";
                                if (!currentCompoundRuleList.isEnabled)
                                {
                                    GUI.contentColor = new Color(1f, 0.3f, 0.3f, 0.75f);
                                    ruleNameSuffix = " - Disabled";

                                }
                                currentCompoundRuleList.isFoldoutOpen = EditorGUILayout.Foldout(currentCompoundRuleList.isFoldoutOpen, " " + currentCompoundRuleList.name + ruleNameSuffix, true);
                                GUI.contentColor = Color.white;

                                GUILayout.FlexibleSpace();

                                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                                currentCompoundRuleList.isEnabled = EditorGUILayout.Toggle(currentCompoundRuleList.isEnabled, GUILayout.Width(EditorGUIUtility.singleLineHeight), GUILayout.Height(EditorGUIUtility.singleLineHeight));
                                EditorGUILayout.EndVertical();

                                GUILayout.Space(4);

                                MAPGUI.ReorderableListHandle(EditorGUIUtility.singleLineHeight, EditorGUIUtility.singleLineHeight, ref currentTile.ruleIndexList, indexOfCompoundRuleIndex, "MAPGrid_CompoundRule_Reorderable");

                                GUILayout.Space(32);

                                // TRY DELETE THIS RULE
                                bool shouldDeleteThisRule = GUILayout.Button(new GUIContent("X", "Delete this Rule."), GUILayout.Width(EditorGUIUtility.singleLineHeight), GUILayout.Height(EditorGUIUtility.singleLineHeight));

                                if (shouldDeleteThisRule && EditorUtility.DisplayDialog("Delete Rule?", "Are you sure you want to delete this rule? This action cannot be undone.", "Yes, I'm a fool.", "Nah bro."))
                                {
                                    for (int currentIndex = 0; currentIndex < currentTile.ruleIndexList.Count; currentIndex++)
                                    {
                                        if (currentTile.ruleIndexList[currentIndex] > currentTile.ruleIndexList[indexOfCompoundRuleIndex])
                                        {
                                            currentTile.ruleIndexList[currentIndex]--;
                                        }
                                    }

                                    currentTile.ruleIndexList.Remove(currentTile.ruleIndexList[indexOfCompoundRuleIndex]);
                                    currentTile.rules.Remove(currentCompoundRuleList);
                                    break;
                                }

                                EditorGUILayout.EndHorizontal();

                                if (currentCompoundRuleList.isFoldoutOpen)
                                {
                                    using (var horizontalScope = new GUILayout.HorizontalScope())
                                    {
                                        GUILayout.Space(-8);

                                        EditorGUILayout.BeginVertical();
                                        GUILayout.Space(5);

                                        // STYLE FOR THE NAME FIELD
                                        GUIStyle compoundRuleNameStyle = new GUIStyle(GUI.skin.textField);
                                        compoundRuleNameStyle.fontStyle = FontStyle.Bold;
                                        compoundRuleNameStyle.normal.textColor = Color.white;
                                        compoundRuleNameStyle.fontSize = 16;
                                        compoundRuleNameStyle.fixedHeight = 28;

                                        compoundRuleNameStyle.alignment = TextAnchor.MiddleCenter;

                                        EditorGUILayout.BeginHorizontal(EditorStyles.largeLabel);
                                        GUILayout.FlexibleSpace();
                                        currentCompoundRuleList.name = EditorGUILayout.TextField(currentCompoundRuleList.name, compoundRuleNameStyle, GUILayout.Width(compoundRuleNameStyle.CalcSize(new GUIContent(currentCompoundRuleList.name + "      ")).x), GUILayout.Height(20));
                                        GUILayout.FlexibleSpace();
                                        EditorGUILayout.EndHorizontal();

                                        GUILayout.Space(10);

                                        if (currentTile.canIntersectTheseTileLayers != MAPGrid_TileDefinition.RuleTileLayer.None)
                                        {
                                            GUILayout.Space(5);

                                            EditorGUILayout.BeginHorizontal();
                                            GUILayout.Space(4);
                                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                            GUILayout.Label("Ignore if Intersecting:");
                                            currentCompoundRuleList.ignoreIfIntersecting = EditorGUILayout.Toggle(currentCompoundRuleList.ignoreIfIntersecting);
                                            GUILayout.FlexibleSpace();
                                            EditorGUILayout.EndHorizontal();
                                            EditorGUILayout.EndHorizontal();
                                        }

                                        GUILayout.Space(20);

                                        EditorGUILayout.BeginHorizontal();
                                        GUILayout.Space(4);
                                        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                                        GUILayout.Space(2);
                                        GUILayout.Label(currentCompoundRuleList.tileVariations.Count > 0 ? (currentCompoundRuleList.tileVariations.Count + " Tile State" + (currentCompoundRuleList.tileVariations.Count > 1 ? "s" : "")) : " No Tile States", windowTitleGUIStyle);
                                        GUILayout.Space(4);
                                        int deleteThisTileVariationIndex = -1;
                                        for (int tileVariationI = 0; tileVariationI < currentCompoundRuleList.tileVariations.Count; tileVariationI++)
                                        {
                                            MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usingCompoundRuleActionBlock = currentCompoundRuleList.tileVariations[tileVariationI];

                                            EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);
                                            EditorGUILayout.BeginHorizontal();
                                            string tileVariationFoldoutContent = " - ";
                                            usingCompoundRuleActionBlock.isBaseFoldoutOpen = EditorGUILayout.Foldout(usingCompoundRuleActionBlock.isBaseFoldoutOpen, tileVariationFoldoutContent, true);
                                            usingCompoundRuleActionBlock.name = EditorGUILayout.TextField(usingCompoundRuleActionBlock.name, MAPGUI.GetLabelWidth(usingCompoundRuleActionBlock.name, 10));
                                            //GUILayout.Space(GUI.skin.label.CalcSize(new GUIContent(usingCompoundRuleActionBlock.name)).x);
                                            currentCompoundRuleList.tileVariations[tileVariationI] = usingCompoundRuleActionBlock;

                                            GUILayout.FlexibleSpace();
                                            GUI.color = new Color(1f, 0.3f, 0.3f, 1f);
                                            if (GUILayout.Button("X", GUILayout.Width(16)))
                                            {
                                                deleteThisTileVariationIndex = tileVariationI;
                                            }
                                            GUI.color = Color.white;
                                            GUILayout.Space(2);

                                            EditorGUILayout.EndHorizontal();

                                            if (currentCompoundRuleList.tileVariations[tileVariationI].isBaseFoldoutOpen)
                                            {
                                                GUILayout.Space(2);
                                                currentCompoundRuleList.tileVariations[tileVariationI] = currentCompoundRuleList.tileVariations[tileVariationI].DrawGUI(currentTile.customAttributeName_A, currentTile.customAttributeName_B);
                                                GUILayout.Space(2);
                                            }

                                            EditorGUILayout.EndVertical();

                                            GUILayout.Space(2);
                                        }

                                        if (deleteThisTileVariationIndex > -1)
                                        {
                                            currentCompoundRuleList.tileVariations.RemoveAt(deleteThisTileVariationIndex);
                                        }

                                        EditorGUILayout.BeginHorizontal();
                                        GUILayout.FlexibleSpace();
                                        GUI.color = new Color(0.6f, 1f, 0.6f, 1f);
                                        if (GUILayout.Button("+", GUILayout.Width(16)))
                                        {
                                            currentCompoundRuleList.tileVariations.Add(new MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock(false));
                                        }
                                        GUI.color = Color.white;
                                        GUILayout.Space(2);
                                        EditorGUILayout.EndHorizontal();

                                        EditorGUILayout.EndVertical();
                                        GUILayout.Space(4);
                                        EditorGUILayout.EndHorizontal();

                                        GUILayout.Space(15);

                                        EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);
                                        string relationRulesHeaderText = "No Relation Rules";
                                        if (currentCompoundRuleList.compoundRules.Count == 1)
                                        {
                                            relationRulesHeaderText = "1 Relation Rule";
                                        }
                                        else if (currentCompoundRuleList.compoundRules.Count > 1)
                                        {
                                            relationRulesHeaderText = currentCompoundRuleList.compoundRules.Count + " Relation Rules";
                                        }
                                        currentCompoundRuleList.isCompoundRuleFoldoutOpen = EditorGUILayout.Foldout(currentCompoundRuleList.isCompoundRuleFoldoutOpen, relationRulesHeaderText + " (evaluated as OR)", true);
                                        if (currentCompoundRuleList.isCompoundRuleFoldoutOpen)
                                        {
                                            GUILayout.Space(5);
                                            currentCompoundRuleList.anyRotationIsEnabledForAtLeastOneRule = false;
                                            int deleteThisCompoundRuleIndex = -1;
                                            for (int compoundRuleIndex = 0; compoundRuleIndex < currentCompoundRuleList.compoundRules.Count; compoundRuleIndex++)
                                            {
                                                currentCompoundRuleList.compoundRules[compoundRuleIndex] = DrawCompoundRuleGUI(currentTile, currentCompoundRuleList.compoundRules[compoundRuleIndex], compoundRuleIndex, out bool deleteThisComoundRule);

                                                if (deleteThisComoundRule)
                                                {
                                                    deleteThisCompoundRuleIndex = compoundRuleIndex;
                                                }

                                                if (currentCompoundRuleList.compoundRules[compoundRuleIndex].anyRotation)
                                                {
                                                    currentCompoundRuleList.anyRotationIsEnabledForAtLeastOneRule = true;
                                                }

                                                GUILayout.Space(15);
                                            }

                                            GUILayout.Space(5);

                                            EditorGUILayout.BeginHorizontal();
                                            GUILayout.FlexibleSpace();
                                            GUI.color = GUI.color = new Color(0.6f, 1f, 0.6f, 1f); ;
                                            if (GUILayout.Button("New Relation Rule", GUILayout.Width(128)))
                                            {
                                                if (currentCompoundRuleList.compoundRules.Count > 0)
                                                {
                                                    currentCompoundRuleList.compoundRules.Add(currentCompoundRuleList.compoundRules[currentCompoundRuleList.compoundRules.Count - 1].CopySelf());
                                                }
                                                else
                                                {
                                                    currentCompoundRuleList.compoundRules.Add(new MAPGrid_TileDefinition.TileRuleConfig.CompoundRule(false));
                                                }
                                            }
                                            GUI.color = Color.white;
                                            GUILayout.Space(4f);
                                            if (deleteThisCompoundRuleIndex > -1)
                                            {
                                                if (EditorUtility.DisplayDialog("Delete Relation Rule?", "Do you want to delete this Relation Rule? This action cannot be undone.", "Yas", "Nah"))
                                                {
                                                    currentCompoundRuleList.compoundRules.RemoveAt(deleteThisCompoundRuleIndex);
                                                }
                                            }
                                            GUILayout.Space(4);
                                            EditorGUILayout.EndHorizontal();
                                        }
                                        EditorGUILayout.EndVertical();



                                        GUILayout.Space(15);

                                        EditorGUILayout.BeginHorizontal();
                                        GUILayout.FlexibleSpace();
                                        // Copy Rules
                                        if (GUILayout.Button("Copy", GUILayout.Width(48), GUILayout.Height(48)))
                                        {
                                            clipboard_CopiedSingleRuleConfig = currentCompoundRuleList;
                                        }
                                        GUILayout.Space(2);
                                        // Paste Rules
                                        if (GUILayout.Button("Paste", GUILayout.Width(48), GUILayout.Height(48)) && clipboard_CopiedSingleRuleConfig != null)
                                        {
                                            bool savedFoldoutOpen = currentTile.rules[currentTile.ruleIndexList[indexOfCompoundRuleIndex]].isFoldoutOpen;
                                            currentTile.rules[currentTile.ruleIndexList[indexOfCompoundRuleIndex]] = clipboard_CopiedSingleRuleConfig.CopySelf();
                                            currentTile.rules[currentTile.ruleIndexList[indexOfCompoundRuleIndex]].isFoldoutOpen = savedFoldoutOpen;
                                        }
                                        EditorGUILayout.EndHorizontal();

                                        GUILayout.Space(4);

                                        EditorGUILayout.EndVertical();

                                    }
                                }

                                EditorGUILayout.EndVertical();
                                EditorGUILayout.EndHorizontal();
                                EditorGUILayout.EndHorizontal();
                            }

                            GUILayout.Space(15);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.FlexibleSpace();

                            // Copy Rules
                            if (GUILayout.Button("Copy", GUILayout.Width(48), GUILayout.Height(48)))
                            {
                                List<MAPGrid_TileDefinition.TileRuleConfig> tempRuleList = new List<MAPGrid_TileDefinition.TileRuleConfig>();
                                List<int> tempIndexList = new List<int>();

                                for (int i = 0; i < currentTile.rules.Count; i++)
                                {
                                    tempRuleList.Add(currentTile.rules[i].CopySelf());
                                }

                                for (int i = 0; i < currentTile.ruleIndexList.Count; i++)
                                {
                                    tempIndexList.Add(currentTile.ruleIndexList[i]);
                                }

                                clipboard_CopiedRuleConfigList = new ClipboardList<MAPGrid_TileDefinition.TileRuleConfig>(tempRuleList);
                                clipboard_CurrentCopiedRuleIndices = new ClipboardList<int>(tempIndexList);
                            }
                            GUILayout.Space(2);
                            // Paste Rules
                            if (GUILayout.Button("Paste", GUILayout.Width(48), GUILayout.Height(48)))
                            {
                                int pasteDecision = -1;

                                if (currentTile.rules.Count == 0)
                                {
                                    // Replace
                                    currentTile.rules.Clear();
                                    currentTile.ruleIndexList.Clear();

                                    for (int i = 0; i < clipboard_CopiedRuleConfigList.theList.Count; i++)
                                    {
                                        currentTile.rules.Add(clipboard_CopiedRuleConfigList.theList[i].CopySelf());
                                    }

                                    for (int i = 0; i < clipboard_CurrentCopiedRuleIndices.theList.Count; i++)
                                    {
                                        currentTile.ruleIndexList.Add(clipboard_CurrentCopiedRuleIndices.theList[i]);
                                    }

                                    break;
                                }
                                else
                                {
                                    pasteDecision = EditorUtility.DisplayDialogComplex("Overwrite existing Rules?", "This Tile already has Rules associated with it, you may either Replace the existing rules or add the copied Rules to the existing ones.", "Cancel", "Replace Rules", "Append Rules");

                                    if (pasteDecision == 0)
                                    {
                                        // Cancel
                                        break;
                                    }
                                    else if (pasteDecision == 1)
                                    {
                                        currentTile.rules.Clear();
                                        currentTile.ruleIndexList.Clear();

                                        for (int i = 0; i < clipboard_CopiedRuleConfigList.theList.Count; i++)
                                        {
                                            currentTile.rules.Add(clipboard_CopiedRuleConfigList.theList[i].CopySelf());
                                        }

                                        for (int i = 0; i < clipboard_CurrentCopiedRuleIndices.theList.Count; i++)
                                        {
                                            currentTile.ruleIndexList.Add(clipboard_CurrentCopiedRuleIndices.theList[i]);
                                        }

                                        break;
                                    }
                                    else if (pasteDecision == 2)
                                    {
                                        // Append

                                        for (int i = 0; i < clipboard_CopiedRuleConfigList.theList.Count; i++)
                                        {
                                            currentTile.rules.Add(clipboard_CopiedRuleConfigList.theList[i].CopySelf());
                                            currentTile.ruleIndexList.Add(currentTile.ruleIndexList.Count);
                                        }

                                        break;
                                    }
                                }
                            }

                            // Add new rule
                            if (GUILayout.Button(new GUIContent(addRuleTex, "New Rule Configuration."), GUILayout.Width(48), GUILayout.Height(48)))
                            {
                                currentTile.rules.Add(new MAPGrid_TileDefinition.TileRuleConfig());
                                currentTile.ruleIndexList.Add(currentTile.ruleIndexList.Count);
                            }
                            EditorGUILayout.EndHorizontal();
                        }
                        #endregion

                        GUILayout.Space(10);

                        EditorGUILayout.EndVertical();
                    }
                }

                GUILayout.Space(15);

                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                // Add new tile
                if (GUILayout.Button(newTileTex, GUILayout.Width(48), GUILayout.Height(48)))
                {
                    currentEditingTileset.tiles.Add(new MAPGrid_TileDefinition());
                    currentEditingTileset.tileIndexList.Add(currentEditingTileset.tileIndexList.Count);
                }
                EditorGUILayout.EndHorizontal();

                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(currentEditingTileset);
            }

            private MAPGrid_TileDefinition.TileRuleConfig.CompoundRule DrawCompoundRuleGUI(MAPGrid_TileDefinition currentTile, MAPGrid_TileDefinition.TileRuleConfig.CompoundRule thisCompoundRule, int indexOfItem, out bool deleteThisCompoundRule)
            {
                EditorGUILayout.BeginVertical(windowGUIStyle);

                GUILayout.Space(4);

                deleteThisCompoundRule = false;

                bool ruleSelectionChanged = false;

                MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid[] ruleLayers = new MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid[3];
                ruleLayers[0] = thisCompoundRule.editorRuleGrid_BottomLayer;
                ruleLayers[1] = thisCompoundRule.editorRuleGrid_MiddleLayer;
                ruleLayers[2] = thisCompoundRule.editorRuleGrid_TopLayer;

                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                GUILayout.Label("Relation Rule - " + indexOfItem, windowTitleGUIStyle);
                GUILayout.FlexibleSpace();
                GUI.color = new Color(1f, 0.3f, 0.3f, 1f);
                if (GUILayout.Button("X"))
                {
                    deleteThisCompoundRule = true;
                }
                GUI.color = Color.white;
                GUILayout.Space(2);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(2);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(4);
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label("Free Y Axis:");
                thisCompoundRule.anyRotation = EditorGUILayout.Toggle(thisCompoundRule.anyRotation);
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(15);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(4);
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label("Use Advanced Rules:");
                bool prevUseAdvancedRules = thisCompoundRule.useAdvancedRules;
                thisCompoundRule.useAdvancedRules = EditorGUILayout.Toggle(thisCompoundRule.useAdvancedRules);
                if (prevUseAdvancedRules != thisCompoundRule.useAdvancedRules)
                {
                    ruleSelectionChanged = true;
                }
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(16);

                GUILayout.BeginHorizontal();

                GUILayout.FlexibleSpace();

                for (int currentLayerIndex = 0; currentLayerIndex < ruleLayers.Length; currentLayerIndex++)
                {
                    MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid currentRuleLayer = ruleLayers[currentLayerIndex];

                    GUIContent[] buttonGridContent = new GUIContent[9];

                    // If the rule grid doesn't exist, recreate it.
                    if (currentRuleLayer.ruleStatesGrid.Length == 0)
                    {
                        currentRuleLayer.ruleStatesGrid = new MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid.RuleState[9];
                    }

                    for (int gridButtonIndex = 0; gridButtonIndex < currentRuleLayer.ruleStatesGrid.Length; gridButtonIndex++)
                    {
                        if (currentLayerIndex == 1 && gridButtonIndex == 4)
                        {
                            // This is the tile itself and so it should NOT have a rule button
                            //buttonGridContent[gridButtonIndex] = new GUIContent(AssetPreview.GetAssetPreview(thisCompoundRule.meshConfig.mesh));
                            buttonGridContent[gridButtonIndex] = new GUIContent("Tile");
                        }
                        else
                        {
                            buttonGridContent[gridButtonIndex] = new GUIContent();

                            buttonGridContent[gridButtonIndex].image = neighborNoneTex;

                            if (currentRuleLayer.ruleStatesGrid[gridButtonIndex] == MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid.RuleState.Exists)
                            {
                                buttonGridContent[gridButtonIndex].image = neighborOnTex;
                            }
                            else if (currentRuleLayer.ruleStatesGrid[gridButtonIndex] == MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid.RuleState.Does_Not_Exist)
                            {
                                buttonGridContent[gridButtonIndex].image = neighborOffTex;
                            }
                        }
                    }

                    EditorGUILayout.BeginVertical(windowGUIStyle);

                    string buttonGridLabel = "Below";

                    if (currentLayerIndex == 1)
                    {
                        buttonGridLabel = "Adjacent";
                    }
                    else if (currentLayerIndex == 2)
                    {
                        buttonGridLabel = "Above";
                    }

                    GUILayout.Label(buttonGridLabel, windowTitleGUIStyle);

                    // CHECK MARK GRID
                    Rect previewRectPosition = EditorGUILayout.BeginHorizontal();
                    int gridButtonSelection = GUILayout.SelectionGrid(-1, buttonGridContent, 3, GUILayout.Width(gridButtonSize), GUILayout.Height(gridButtonSize));

                    if (gridButtonSelection > -1)
                    {
                        if (!(gridButtonSelection == 4 && currentLayerIndex == 1))
                        {
                            // Increment it's state by one, effectively cycling through the states with each press.
                            currentRuleLayer.ruleStatesGrid[gridButtonSelection] = (MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid.RuleState)((int)currentRuleLayer.ruleStatesGrid[gridButtonSelection] + 1).Wrap(Enum.GetValues(typeof(MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid.RuleState)).Length);

                            ruleSelectionChanged = true;
                        }
                    }
                    EditorGUILayout.EndHorizontal();

                    GUILayout.Space(8);

                    // RULE TILE LAYER GRID
                    if (thisCompoundRule.useAdvancedRules)
                    {
                        int thisIndex = 0;
                        for (int layerY = 0; layerY < 3; layerY++)
                        {
                            EditorGUILayout.BeginHorizontal();
                            for (int layerX = 0; layerX < 3; layerX++)
                            {
                                int lastLayer = (int)currentRuleLayer.tileLayersGrid[thisIndex];
                                if (currentRuleLayer.ruleStatesGrid[thisIndex] != MAPGrid_TileDefinition.TileRuleConfig.TileEditorRuleGrid.RuleState.None)
                                {
                                    GUIContent[] presetNames = new GUIContent[currentTile.tileLayerPresets.Count];

                                    for (int presetI = 0; presetI < presetNames.Length; presetI++)
                                    {
                                        presetNames[presetI] = new GUIContent(currentTile.tileLayerPresets[presetI].name, ConvertRuleTileFlagsToString(currentTile.tileLayerPresets[presetI].tileLayer));
                                    }

                                    currentRuleLayer.tileLayerPresets[thisIndex] = EditorGUILayout.Popup(currentRuleLayer.tileLayerPresets[thisIndex], presetNames, GUILayout.Width(48));

                                    if (currentRuleLayer.tileLayerPresets[thisIndex] < 0 || currentRuleLayer.tileLayerPresets[thisIndex] >= currentTile.tileLayerPresets.Count)
                                    {
                                        currentRuleLayer.tileLayerPresets[thisIndex] = currentTile.tileLayerPresets.Count - 1;
                                    }

                                    currentRuleLayer.tileLayersGrid[thisIndex] = currentTile.tileLayerPresets[currentRuleLayer.tileLayerPresets[thisIndex]].tileLayer;
                                }
                                else
                                {
                                    GUILayout.Label("", GUILayout.Width(48));
                                }
                                if (lastLayer != (int)currentRuleLayer.tileLayersGrid[thisIndex])
                                {
                                    ruleSelectionChanged = true;
                                }
                                thisIndex++;
                            }
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(8);
                        }
                    }

                    EditorGUILayout.EndVertical();



                    GUILayout.FlexibleSpace();
                }

                GUILayout.FlexibleSpace();

                GUILayout.EndHorizontal();

                if (thisCompoundRule.useAdvancedRules)
                {
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(4);
                    EditorGUILayout.BeginVertical();
                    GUILayout.Space(8);
                    for (int presetI = 0; presetI < currentTile.tileLayerPresets.Count; presetI++)
                    {
                        if (currentTile.tileLayerPresets[presetI].tileLayer != MAPGrid_TileDefinition.RuleTileLayer.Any)
                        {
                            GUILayout.Label(currentTile.tileLayerPresets[presetI].name + " = " + ConvertRuleTileFlagsToString(currentTile.tileLayerPresets[presetI].tileLayer));
                        }
                        else
                        {
                            GUILayout.Label(currentTile.tileLayerPresets[presetI].name + " = Any");
                        }

                        GUILayout.Space(4);
                    }
                    EditorGUILayout.EndVertical();
                    EditorGUILayout.EndHorizontal();
                }

                ruleSelectionChanged = true;
                if (ruleSelectionChanged)
                {
                    thisCompoundRule.DefineRulesFromRuleStateGrid();
                }

                GUILayout.Space(6);

                EditorGUILayout.EndVertical();

                return thisCompoundRule;
            }

            public static string ConvertRuleTileFlagsToString(MAPGrid_TileDefinition.RuleTileLayer flags)
            {
                // If the flag is None, return "None"
                if (flags == MAPGrid_TileDefinition.RuleTileLayer.None)
                {
                    return MAPGrid_TileDefinition.RuleTileLayer.None.ToString();
                }

                // Get all flag names
                var flagNames = Enum.GetValues(typeof(MAPGrid_TileDefinition.RuleTileLayer));
                string result = "";

                foreach (MAPGrid_TileDefinition.RuleTileLayer flag in flagNames)
                {
                    // Check if the current flag is set in the flags variable
                    if (flag != MAPGrid_TileDefinition.RuleTileLayer.None && flags.HasFlag(flag))
                    {
                        // Add the flag name to the result
                        if (result.Length > 0)
                            result += ", "; // Add a comma between flags

                        int nameIndex = Array.IndexOf(Enum.GetValues(typeof(MAPGrid_TileDefinition.RuleTileLayer)), flag) - 1;

                        if (nameIndex >= 0 && nameIndex < MAPGrid_RuleTileLayerManager.setting_TileLayerNames.Count)
                        {
                            result += MAPGrid_RuleTileLayerManager.setting_TileLayerNames[nameIndex];
                        }
                    }
                }

                return result;
            }
        }
    }
}