using UnityEngine;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_GlobalSettings_ScriptableObject))]
        public class MAPGrid_GlobalSettings_ScriptableObject_Editor : Editor
        {
            private static MAPGrid_GlobalSettings_ScriptableObject settingsObject;

            private void OnEnable()
            {
                settingsObject = (MAPGrid_GlobalSettings_ScriptableObject)target;
            }

            public override void OnInspectorGUI()
            {
                EditorGUI.BeginChangeCheck();

                GUILayout.Space(6);

                EditorGUILayout.BeginVertical(MAPGrid_Master_Editor.GetWindowGUIStyle());
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Brush:", MAPGrid_Master_Editor.GetWindowTitleGUIStyle());
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Tile Menu (hotkey):", "Hotkey for opening the Tile Menu"));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_RadialTileMenu = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_RadialTileMenu);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Brush Menu (hotkey):", "Hotkey for opening the Brush Menu"));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_BrushMenu = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_BrushMenu);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Brush Height (hotkey):", "Hotkey for changing the brush height, scroll while holding."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_BrushHeight = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_BrushHeight);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Brush Width (hotkey):", "Hotkey for changing the brush width, scroll while holding."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_BrushWidth = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_BrushWidth);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Manual Brush Y Position (hotkey):", "Hotkey for moving the brush up and down while in manual brush mode, scroll while holding."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_BrushPosY = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_BrushPosY);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Toggle Custom Tile Attribute 1 (hotkey)):", "Hotkey for toggling the first custom tile attribute."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_UseCustomAttributeA = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_UseCustomAttributeA);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(2);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Hotkey (toggle custom tile attribute 2):", "Hotkey for toggling the second custom tile attribute."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_UseCustomAttributeB = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_UseCustomAttributeB);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);
                EditorGUILayout.EndVertical();

                GUILayout.Space(8);

                EditorGUILayout.BeginVertical(MAPGrid_Master_Editor.GetWindowGUIStyle());
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Raycast:", MAPGrid_Master_Editor.GetWindowTitleGUIStyle());
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(6);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Hotkey (raycast preset 1):", "Hotkey for switching the raycast layermask to preset 1. Layermasks are used to filter which tiles can be detected by the raycaster."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_RaycastLayer1 = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_RaycastLayer1);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Hotkey (raycast preset 2):", "Hotkey for switching the raycast layermask to preset 2. Layermasks are used to filter which tiles can be detected by the raycaster."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_RaycastLayer2 = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_RaycastLayer2);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Hotkey (raycast preset 3):", "Hotkey for switching the raycast layermask to preset 3. Layermasks are used to filter which tiles can be detected by the raycaster."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_RaycastLayer3 = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_RaycastLayer3);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Hotkey (raycast preset 4):", "Hotkey for switching the raycast layermask to preset 4. Layermasks are used to filter which tiles can be detected by the raycaster."));
                GUILayout.FlexibleSpace();
                settingsObject.hotkey_RaycastLayer4 = (KeyCode)EditorGUILayout.EnumPopup(settingsObject.hotkey_RaycastLayer4);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(6);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Use Hybrid Raycaster:", "The Hybrid Raycaster utilizes both \"Physics.Raycast\" and mesh-based raycasting. " +
                "The advantage being that it doesn't require a collider in order to detect a hit. Use the Hybrid Raycaster if any of your tiles don't have colliders, such as grass, bushes, etc."));
                GUILayout.FlexibleSpace();
                settingsObject.useHybridRaycaster = EditorGUILayout.Toggle(settingsObject.useHybridRaycaster);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label("Note: Using the Hybrid Raycaster may have innacurate results \nif a tile's mesh is much bigger than one grid cell.");
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);
                EditorGUILayout.EndVertical();

                GUILayout.Space(8);

                EditorGUILayout.BeginVertical(MAPGrid_Master_Editor.GetWindowGUIStyle());
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Appearance:", MAPGrid_Master_Editor.GetWindowTitleGUIStyle());
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(6);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Tilemap Grid Color:", ""));
                GUILayout.FlexibleSpace();
                settingsObject.color_tilemapGrid = EditorGUILayout.ColorField(settingsObject.color_tilemapGrid);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(6);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Tilemap Chunk Color (empty):", ""));
                GUILayout.FlexibleSpace();
                settingsObject.color_tilemapChunkEmpty = EditorGUILayout.ColorField(settingsObject.color_tilemapChunkEmpty);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(3);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Tilemap Chunk Color (full):", ""));
                GUILayout.FlexibleSpace();
                settingsObject.color_tilemapChunkFull = EditorGUILayout.ColorField(settingsObject.color_tilemapChunkFull);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent("Tilemap Bounds Color:", ""));
                GUILayout.FlexibleSpace();
                settingsObject.color_tilemapBounds = EditorGUILayout.ColorField(settingsObject.color_tilemapBounds);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(4);
                EditorGUILayout.EndVertical();

                GUILayout.Space(6);

                if (EditorGUI.EndChangeCheck())
                {
                    EditorUtility.SetDirty(settingsObject);
                }
            }
        }
    }
}