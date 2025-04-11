#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using System;
using System.IO;
using System.Linq;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        public static class MAPGrid_RuleTileLayerManager
        {
            // Settings
            public static List<string> setting_TileLayerNames = new List<string>();

            public static string GetAbsoluteRootPath()
            {
                var paths = AssetDatabase.FindAssets($"t:Script {nameof(MAPGrid_RuleTileLayerManager)}");
                return Application.dataPath.Replace("Assets", "") + AssetDatabase.GUIDToAssetPath(paths[0]).Replace(nameof(MAPGrid_RuleTileLayerManager) + ".cs", "");
            }

            public static void LoadLayerNamesFromFile()
            {
                string filePath = GetAbsoluteRootPath() + "tilelayerconfig.json";

                if (File.Exists(filePath))
                {
                    if (File.ReadAllText(filePath).Length < 3)
                    {
                        File.WriteAllText(filePath, "");
                    }
                    else
                    {
                        setting_TileLayerNames = File.ReadAllLines(filePath).ToList();
                    }
                }
                else
                {
                    File.CreateText(filePath).Close();

                    setting_TileLayerNames = new List<string>();

                    for (int i = 0; i < Enum.GetNames(typeof(MAPGrid_TileDefinition.RuleTileLayer)).Length; i++)
                    {
                        string thisName = Enum.GetNames(typeof(MAPGrid_TileDefinition.RuleTileLayer))[i];

                        if (thisName != "Any" && thisName != "None")
                        {
                            setting_TileLayerNames.Add(thisName);
                        }
                    }

                    SaveLayerNamesToFile();
                }
            }

            public static void SaveLayerNamesToFile()
            {
                string filePath = GetAbsoluteRootPath() + "tilelayerconfig.json";

                if (!File.Exists(filePath))
                {
                    File.CreateText(filePath).Close();
                }

                File.WriteAllLines(filePath, setting_TileLayerNames);
            }

            public static List<string> GetTileLayerNames()
            {
                if (setting_TileLayerNames.Count == 0)
                {
                    LoadLayerNamesFromFile();
                }

                return setting_TileLayerNames;
            }

            public static MAPGrid_TileDefinition.RuleTileLayer DrawRuleTileLayerMaskField(GUIContent title, MAPGrid_TileDefinition.RuleTileLayer ruleTileLayer)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                MAPGUI.DrawScaledLabel(title, 6);
                GUILayout.FlexibleSpace();
                ruleTileLayer = (MAPGrid_TileDefinition.RuleTileLayer)EditorGUILayout.MaskField((int)ruleTileLayer, setting_TileLayerNames.ToArray());
                DrawTileLayerEditButton();
                EditorGUILayout.EndHorizontal();

                return ruleTileLayer;
            }

            public static MAPGrid_TileDefinition.RuleTileLayer DrawRuleTileLayerMaskField(MAPGrid_TileDefinition.RuleTileLayer ruleTileLayer)
            {
                EditorGUILayout.BeginHorizontal();
                ruleTileLayer = (MAPGrid_TileDefinition.RuleTileLayer)EditorGUILayout.MaskField((int)ruleTileLayer, setting_TileLayerNames.ToArray());
                DrawTileLayerEditButton();
                EditorGUILayout.EndHorizontal();

                return ruleTileLayer;
            }

            public static void DrawTileLayerEditButton()
            {
                if (GUILayout.Button(new GUIContent("[+]", "Rename tile layers")))
                {
                    MAPGrid_TileLayerEditorWindow.ShowWindow(setting_TileLayerNames.ToArray());
                }
            }
        }

        public class MAPGrid_TileLayerEditorWindow : EditorWindow
        {
            public static MAPGrid_TileLayerEditorWindow instance
            {
                get
                {
                    if (!static_Instance)
                    {
                        var hmm = Resources.FindObjectsOfTypeAll(typeof(MAPGrid_TileLayerEditorWindow));
                        if (hmm != null && hmm.Length > 0)
                            static_Instance = (MAPGrid_TileLayerEditorWindow)hmm[0];
                        if (!static_Instance)
                        {
                            static_Instance = CreateInstance<MAPGrid_TileLayerEditorWindow>();
                            static_Instance.wantsMouseMove = true;
                        }
                    }
                    return static_Instance;
                }
            }
            static MAPGrid_TileLayerEditorWindow static_Instance;

            private static string[] tileLayers;

            public static void ShowWindow(string[] newTileLayers)
            {
                MAPGrid_TileLayerEditorWindow wnd = GetWindowWithRect<MAPGrid_TileLayerEditorWindow>(new Rect(0, 0, 400, 640), true, "", true);

                wnd.titleContent = new GUIContent("Edit Tile Layer Names");

                tileLayers = newTileLayers;
            }

            private static Vector2 currentScrollView = Vector2.zero;

            private void OnGUI()
            {
                currentScrollView = EditorGUILayout.BeginScrollView(currentScrollView, GUI.skin.verticalScrollbar, GUI.skin.verticalScrollbar, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

                GUILayout.Space(8);

                EditorGUILayout.BeginHorizontal();

                GUILayout.Space(6);

                GUI.color = new Color(1f, 0.55f, 0.55f, 1f);
                if (GUILayout.Button("Cancel"))
                {
                    Close();
                }
                GUI.color = Color.white;

                GUILayout.Space(4);

                GUILayout.FlexibleSpace();

                GUI.color = new Color(0.55f, 1f, 0.55f, 1f);
                if (GUILayout.Button("Save Layers"))
                {
                    MAPGrid_RuleTileLayerManager.setting_TileLayerNames.Clear();

                    for (int i = 0; i < tileLayers.Length; i++)
                    {
                        MAPGrid_RuleTileLayerManager.setting_TileLayerNames.Add(tileLayers[i]);
                    }

                    MAPGrid_RuleTileLayerManager.SaveLayerNamesToFile();

                    Close();
                }
                GUI.color = Color.white;

                GUILayout.Space(4);

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginVertical();

                GUILayout.Space(10);

                GUILayout.Label("Tile Layers:");

                for (int i = 0; i < tileLayers.Length; i++)
                {
                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

                    GUILayout.Label("Layer " + i);
                    tileLayers[i] = GUILayout.TextField(tileLayers[i]);

                    EditorGUILayout.EndHorizontal();
                }

                GUILayout.Space(6);

                EditorGUILayout.EndVertical();

                EditorGUILayout.EndScrollView();
            }
        }
    }
}
#endif