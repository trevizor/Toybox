using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        public class MAPGrid_GlobalSettings_ScriptableObject : ScriptableObject
        {
#if UNITY_EDITOR
            [Header("Appearance:")]
            public Color color_tilemapGrid = new Color(1f, 1f, 1f, 0.01f);
            public Color color_tilemapChunkEmpty = new Color(1f, 0f, 0f, 0.05f);
            public Color color_tilemapChunkFull = new Color(0f, 1f, 0f, 0.1f);
            public Color color_tilemapBounds = new Color(0f, 0.45f, 1f, 0.6f);

            [Header("Hotkeys:")]
            public KeyCode hotkey_RadialTileMenu = KeyCode.M;
            public KeyCode hotkey_BrushMenu = KeyCode.Comma;
            public KeyCode hotkey_BrushWidth = KeyCode.B;
            public KeyCode hotkey_BrushHeight = KeyCode.N;
            public KeyCode hotkey_BrushPosY = KeyCode.Period;
            public KeyCode hotkey_RotateTile = KeyCode.G;
            public KeyCode hotkey_RotateChangeAxis = KeyCode.V;
            public KeyCode hotkey_UseCustomAttributeA = KeyCode.J;
            public KeyCode hotkey_UseCustomAttributeB = KeyCode.K;

            public KeyCode hotkey_RaycastLayer1 = KeyCode.U;
            public KeyCode hotkey_RaycastLayer2 = KeyCode.I;
            public KeyCode hotkey_RaycastLayer3 = KeyCode.O;
            public KeyCode hotkey_RaycastLayer4 = KeyCode.P;

            [Header("Raycasting:")]
            public bool useHybridRaycaster = false;

            private static MAPGrid_GlobalSettings_ScriptableObject instanceOfSelf = null;

            private static void TryGetInstanceOfSelf()
            {
                if (instanceOfSelf == null)
                {
                    var paths = AssetDatabase.FindAssets($"t:Script {nameof(MAPGrid_GlobalSettings_ScriptableObject)}");
                    string rootPath = "";

                    // For whatever reason, the paths list also contains the path to "MAPGrid_GlobalSettings_ScriptableObject_Editor", So we need to filter that out \(._.)/
                    for (int i = 0; i < paths.Length; i++)
                    {
                        string p = AssetDatabase.GUIDToAssetPath(paths[i]);
                        if (!p.Contains("Editor"))
                        {
                            rootPath = p.Replace(nameof(MAPGrid_GlobalSettings_ScriptableObject) + ".cs", "");
                            break;
                        }
                    }

                    if (rootPath != "")
                    {
                        rootPath = rootPath.Replace("core/ScriptableObjects/", "");
                        instanceOfSelf = AssetDatabase.LoadAssetAtPath(rootPath + "Settings.asset", typeof(MAPGrid_GlobalSettings_ScriptableObject)) as MAPGrid_GlobalSettings_ScriptableObject;

                        if (instanceOfSelf == null)
                        {
                            instanceOfSelf = new MAPGrid_GlobalSettings_ScriptableObject();
                            AssetDatabase.CreateAsset(instanceOfSelf, rootPath + "Settings.asset");
                            AssetDatabase.SaveAssets();
                        }
                    }
                }
            }

            public void SaveSettings()
            {
                EditorUtility.SetDirty(this);
                IEnumerable<string> path = new List<string>() { AssetDatabase.GetAssetPath(this) };
                AssetDatabase.ForceReserializeAssets(path);
            }

            public static Color GetColor_TilemapGrid()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.color_tilemapGrid;
            }
            public static Color GetColor_TilemapChunkFull()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.color_tilemapChunkFull;
            }
            public static Color GetColor_TilemapChunkEmpty()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.color_tilemapChunkEmpty;
            }
            public static Color GetColor_TilemapBounds()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.color_tilemapBounds;
            }

            public static KeyCode GetHotKey_RadialMenu()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_RadialTileMenu;
            }

            public static KeyCode GetHotKey_BrushMenu()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_BrushMenu;
            }

            public static KeyCode GetHotKey_BrushWidth()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_BrushWidth;
            }

            public static KeyCode GetHotKey_BrushHeight()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_BrushHeight;
            }

            public static KeyCode GetHotKey_BrushPosY()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_BrushPosY;
            }

            public static KeyCode GetHotKey_RotateTile()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_RotateTile;
            }

            public static KeyCode GetHotKey_ChangeRotationAxis()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_RotateChangeAxis;
            }

            public static KeyCode GetHotKey_UseCustomAttribute_A()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_UseCustomAttributeA;
            }

            public static KeyCode GetHotKey_UseCustomAttribute_B()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_UseCustomAttributeB;
            }

            public static KeyCode GetHotKey_RaycastLayermask1()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_RaycastLayer1;
            }

            public static KeyCode GetHotKey_RaycastLayermask2()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_RaycastLayer2;
            }

            public static KeyCode GetHotKey_RaycastLayermask3()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_RaycastLayer3;
            }

            public static KeyCode GetHotKey_RaycastLayermask4()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.hotkey_RaycastLayer4;
            }

            public static bool GetShouldUseHybridRaycaster()
            {
                TryGetInstanceOfSelf();
                return instanceOfSelf.useHybridRaycaster;
            }
#endif
        }
    }
}