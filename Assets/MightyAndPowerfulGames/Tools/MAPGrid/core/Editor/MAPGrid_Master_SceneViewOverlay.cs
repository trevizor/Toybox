using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [Overlay(typeof(SceneView), id: ID_OVERLAY, "", true)]
        public class MAPGrid_Master_SceneViewOverlay : IMGUIOverlay
        {
            private const string ID_OVERLAY = "MAPGrid Editor";

            private static IMGUIOverlay currentWindow;

            private EditorWindow sceneViewWindow;

            private static Vector2 currentScrollView = Vector2.zero;

            private bool isResizing = false;
            private Vector2 oldMousePosition;

            Vector2 currentWindowSize = new Vector2(640, 768);

            Vector2 minWindowSize = new Vector2(256, 256);

            private static bool isTilemapSelectionFoldoutOpen = false;

            private static bool shouldFocusTilemap = false;

            public static void SetWindowActive(bool shouldEnable)
            {
                if (currentWindow == null)
                {
                    currentWindow = new MAPGrid_Master_SceneViewOverlay();
                }

                if (currentWindow != null)
                {
                    currentWindow.displayed = shouldEnable;
                }
            }

            public override void OnCreated()
            {
                base.displayName = "MAPGrid Editor";

                currentWindow = (IMGUIOverlay)this;

                sceneViewWindow = currentWindow.containerWindow;

                base.OnCreated();
            }

            public override void OnWillBeDestroyed()
            {
                base.OnWillBeDestroyed();
            }

            public override void OnGUI()
            {
                if (sceneViewWindow == null)
                {
                    sceneViewWindow = currentWindow.containerWindow;
                }

                EditorGUILayout.BeginHorizontal();

                // Reset Window Size
                GUIStyle shrinkWindowButtonStyle = new GUIStyle(GUI.skin.button);

                if (GUILayout.Button(new GUIContent("]-[", "Reset window size"), GUILayout.Width(16), GUILayout.Height(16)))
                {
                    currentWindowSize = minWindowSize;
                }


                bool hasActiveEditor = true;

                if (!MAPGrid_Master_Editor.isActive || MAPGrid_Master_Editor.currentActiveEditor == null)
                {
                    isTilemapSelectionFoldoutOpen = true;
                    hasActiveEditor = false;
                }

                // Tilemap Selection ScrollView
                EditorGUILayout.BeginVertical();

                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                EditorGUILayout.BeginVertical(MAPGrid_Master_Editor.GetWindowGUIStyle());

                isTilemapSelectionFoldoutOpen = EditorGUILayout.Foldout(isTilemapSelectionFoldoutOpen, "          ", true);

                EditorGUILayout.LabelField("Select Tilemap", MAPGrid_Master_Editor.GetFoldoutTitleGUIStyle());

                if (isTilemapSelectionFoldoutOpen)
                {
                    MAPGrid.MAPGrid_Master[] availableEditors = GameObject.FindObjectsByType<MAPGrid.MAPGrid_Master>(FindObjectsSortMode.None);

                    for (int availableEditorIndex = 0; availableEditorIndex < availableEditors.Length; availableEditorIndex++)
                    {
                        string tilemapName = availableEditors[availableEditorIndex].gameObject.name;

                        if (Selection.activeGameObject == availableEditors[availableEditorIndex].gameObject)
                        {
                            GUI.color = new Color(0f, 0.5f, 1f, 1f);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        }
                        else
                        {
                            EditorGUILayout.BeginHorizontal(EditorStyles.objectFieldThumb);
                        }

                        GUI.color = Color.white;

                        GUILayout.Label(tilemapName + " | ");

                        GUILayout.Space(4);

                        // Set tilemap active
                        if (GUILayout.Button("Select"))
                        {
                            Selection.activeGameObject = availableEditors[availableEditorIndex].gameObject;
                            break;
                        }

                        GUILayout.Space(4);

                        // Focus tilemap
                        if (GUILayout.Button("Focus"))
                        {
                            Selection.activeGameObject = availableEditors[availableEditorIndex].gameObject;
                            shouldFocusTilemap = true;
                            break;
                        }

                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(2);
                    }
                }
                EditorGUILayout.EndVertical();
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();

                if (shouldFocusTilemap)
                {
                    shouldFocusTilemap = false;
                    SceneView.FrameLastActiveSceneView();
                }

                //

                if (!hasActiveEditor)
                {
                    return;
                }

                MAPGrid_Master_Editor.currentActiveEditor.CheckHotkeys();
                MAPGrid_Master_Editor.currentActiveEditor.ApplyHotKeys();

                EditorGUILayout.BeginHorizontal(GUILayout.Width(currentWindowSize.x));
                EditorGUILayout.BeginVertical(GUILayout.Height(currentWindowSize.y));

                EditorGUILayout.BeginVertical();

                GUILayout.Space(8);

                currentScrollView = EditorGUILayout.BeginScrollView(currentScrollView, GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

                MAPGrid_Master_Editor.currentActiveEditor.OnInspectorGUI();

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();

                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                Rect newRect = EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label(new GUIContent(">", "Drag to resize window"), GUILayout.Width(16), GUILayout.Height(16));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();

                if (newRect.Contains(Event.current.mousePosition))
                {
                    if (Event.current.type == EventType.MouseDrag && Event.current.button == 0)
                    {
                        isResizing = true;
                        Event.current.Use();
                    }
                }

                if (isResizing)
                {
                    GUIUtility.hotControl = 3;

                    if (Event.current.type == EventType.MouseUp && Event.current.button == 0)
                    {
                        isResizing = false;
                        GUIUtility.hotControl = 0;
                    }

                    Vector2 mouseDelta = Event.current.mousePosition - oldMousePosition;

                    currentWindowSize += mouseDelta;

                    if (currentWindowSize.x < minWindowSize.x)
                    {
                        currentWindowSize.x = minWindowSize.x;
                    }

                    if (currentWindowSize.y < minWindowSize.y)
                    {
                        currentWindowSize.y = minWindowSize.y;
                    }
                }

                oldMousePosition = Event.current.mousePosition;
            }
        }
    }
}