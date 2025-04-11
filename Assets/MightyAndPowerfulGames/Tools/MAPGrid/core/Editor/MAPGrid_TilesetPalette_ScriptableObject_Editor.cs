using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_TilesetPalette_ScriptableObject))]
        public class MAPGrid_TilesetPalette_ScriptableObject_Editor : Editor
        {
            private static MAPGrid_TilesetPalette_ScriptableObject currentEditingTilesetPalette;

            private void OnEnable()
            {
                currentEditingTilesetPalette = (MAPGrid_TilesetPalette_ScriptableObject)target;
            }

            public void OnDisable()
            {
                AssetDatabase.SaveAssetIfDirty(currentEditingTilesetPalette);
            }

            public override void OnInspectorGUI()
            {
                serializedObject.Update();

                // Get and parse the data stored in the DragAndDrop handler
                Object[] objectsBeingDragged = DragAndDrop.objectReferences;
                bool hasDragData = objectsBeingDragged.Length > 0;

                Event evt = Event.current;

                GUILayout.Space(4);

                //GUI.color = GUI.color = new Color(1f, 1f, 0.5f, 1f);
                EditorGUILayout.HelpBox("WARNING: Do NOT remove or reorder Tilesets in this palette if you have used it in the creation of a Tilemap, " +
                    "doing so will result in breaking your Tilemap and potentially losing your work. " +
                    "You may ADD tilesets, but removing/reordering Tilesets may cause problems if you've already used them in a Tilemap.", MessageType.Warning);
                GUI.color = Color.white;

                GUILayout.Space(4);

                Rect dragRect = EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);

                EditorGUILayout.BeginHorizontal();
                string foldoutContent = " - Tilesets";
                currentEditingTilesetPalette.isFoldoutOpen = EditorGUILayout.Foldout(currentEditingTilesetPalette.isFoldoutOpen, foldoutContent, true);
                EditorGUILayout.EndHorizontal();

                if (currentEditingTilesetPalette.isFoldoutOpen)
                {
                    EditorGUILayout.BeginVertical();
                    GUILayout.Space(10);
                    int deleteIndex = -1;
                    for (int i = 0; i < currentEditingTilesetPalette.tilesets.Length; i++)
                    {
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        GUILayout.Space(5);
                        currentEditingTilesetPalette.tilesets[i] = EditorGUILayout.ObjectField(currentEditingTilesetPalette.tilesets[i], typeof(MAPGrid_Tileset_ScriptableObject), false, GUILayout.Height(EditorGUIUtility.singleLineHeight)) as MAPGrid_Tileset_ScriptableObject;

                        GUILayout.Space(8);

                        if (currentEditingTilesetPalette.tilesets[i] != null)
                        {
                            Color oldColor = currentEditingTilesetPalette.tilesets[i].editorColor;
                            currentEditingTilesetPalette.tilesets[i].editorColor = EditorGUILayout.ColorField(currentEditingTilesetPalette.tilesets[i].editorColor, GUILayout.Width(48));
                            if (currentEditingTilesetPalette.tilesets[i].editorColor != oldColor)
                            {
                                EditorUtility.SetDirty(currentEditingTilesetPalette.tilesets[i]);
                                IEnumerable<string> paths = new List<string>() { AssetDatabase.GetAssetPath(currentEditingTilesetPalette.tilesets[i]) };
                                AssetDatabase.ForceReserializeAssets(paths);
                            }
                        }

                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button(new GUIContent("X", "Remove from Palette"), GUILayout.Width(EditorGUIUtility.singleLineHeight), GUILayout.Height(EditorGUIUtility.singleLineHeight)))
                        {
                            deleteIndex = i;
                        }
                        GUILayout.Space(8);
                        EditorGUILayout.EndHorizontal();
                        GUILayout.Space(2);
                    }

                    if (deleteIndex >= 0)
                    {
                        List<MAPGrid_Tileset_ScriptableObject> tempList = new List<MAPGrid_Tileset_ScriptableObject>();

                        for (int tempIndex = 0; tempIndex < currentEditingTilesetPalette.tilesets.Length; tempIndex++)
                        {
                            if (tempIndex != deleteIndex)
                            {
                                tempList.Add(currentEditingTilesetPalette.tilesets[tempIndex]);
                            }
                        }

                        currentEditingTilesetPalette.tilesets = tempList.ToArray();

                        currentEditingTilesetPalette.serializableTilesetInteractionMatrix.RemoveAt(deleteIndex);

                        for (int matrixIndex = 0; matrixIndex < currentEditingTilesetPalette.serializableTilesetInteractionMatrix.Count; matrixIndex++)
                        {
                            currentEditingTilesetPalette.serializableTilesetInteractionMatrix[matrixIndex].list.RemoveAt(deleteIndex);
                        }
                    }
                    EditorGUILayout.EndVertical();

                    GUILayout.Space(8);

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.FlexibleSpace();
                    GUI.color = new Color(0.65f, 1f, 0.65f, 1f);
                    if (GUILayout.Button("+", GUILayout.Width(16)))
                    {
                        MAPGrid_Tileset_ScriptableObject[] tempArray = new MAPGrid_Tileset_ScriptableObject[currentEditingTilesetPalette.tilesets.Length + 1];

                        for (int tempIndex = 0; tempIndex < currentEditingTilesetPalette.tilesets.Length; tempIndex++)
                        {
                            tempArray[tempIndex] = currentEditingTilesetPalette.tilesets[tempIndex];
                        }

                        currentEditingTilesetPalette.tilesets = tempArray;

                        currentEditingTilesetPalette.ResizeTilesetInteractionMatrix();
                    }
                    GUI.color = Color.white;
                    GUILayout.Space(8);
                    EditorGUILayout.EndHorizontal();
                }

                GUILayout.Space(4);
                EditorGUILayout.EndVertical();

                bool isMouseOver = dragRect.Contains(Event.current.mousePosition);

                switch (evt.type)
                {
                    case EventType.DragUpdated:
                    case EventType.DragPerform:

                        if (!isMouseOver)
                        {
                            break;
                        }

                        if (hasDragData)
                        {
                            List<MAPGrid_Tileset_ScriptableObject> draggedTilesets = new List<MAPGrid_Tileset_ScriptableObject>();

                            for (int i = 0; i < objectsBeingDragged.Length; i++)
                            {
                                if ((objectsBeingDragged[i] as MAPGrid_Tileset_ScriptableObject) != null)
                                {
                                    draggedTilesets.Add(objectsBeingDragged[i] as MAPGrid_Tileset_ScriptableObject);
                                }
                            }

                            if (draggedTilesets.Count > 0)
                            {
                                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                            }
                            else
                            {
                                DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
                            }

                            if (evt.type == EventType.DragPerform)
                            {
                                DragAndDrop.AcceptDrag();

                                MAPGrid_Tileset_ScriptableObject[] tempArray = new MAPGrid_Tileset_ScriptableObject[currentEditingTilesetPalette.tilesets.Length + draggedTilesets.Count];

                                for (int tempIndex = 0; tempIndex < currentEditingTilesetPalette.tilesets.Length; tempIndex++)
                                {
                                    tempArray[tempIndex] = currentEditingTilesetPalette.tilesets[tempIndex];
                                }

                                int startIndex = currentEditingTilesetPalette.tilesets.Length;

                                for (int tempIndex = startIndex; tempIndex < tempArray.Length; tempIndex++)
                                {
                                    tempArray[tempIndex] = draggedTilesets[tempIndex - startIndex];
                                }

                                currentEditingTilesetPalette.tilesets = tempArray;

                                currentEditingTilesetPalette.ResizeTilesetInteractionMatrix();
                            }
                        }
                        break;
                }

                GUILayout.Space(8);

                EditorGUILayout.BeginHorizontal();

                GUILayout.FlexibleSpace();

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();

                GUILayout.Space(16);

                EditorGUILayout.BeginVertical();
                GUILayout.Label("Tileset Interaction Matrix", MAPGrid_Master_Editor.GetWindowTitleGUIStyle());
                GUILayout.Space(6);
                EditorGUILayout.BeginHorizontal();


                string longestTitle = "";
                for (int i = 0; i < currentEditingTilesetPalette.tilesets.Length; i++)
                {
                    if (currentEditingTilesetPalette.tilesets[i] != null && longestTitle.Length < currentEditingTilesetPalette.tilesets[i].name.Length)
                    {
                        longestTitle = currentEditingTilesetPalette.tilesets[i].name;
                    }
                }
                GUIContent longestTitleContent = new GUIContent(longestTitle);

                GUILayout.Space(GUI.skin.label.CalcSize(longestTitleContent).x - 32);

                for (int x = currentEditingTilesetPalette.serializableTilesetInteractionMatrix.Count - 1; x >= 0; x--)
                {
                    EditorGUILayout.BeginVertical();

                    if (x == currentEditingTilesetPalette.serializableTilesetInteractionMatrix.Count - 1)
                    {
                        EditorGUILayout.EndVertical();
                        GUILayout.Space(32);
                        EditorGUILayout.BeginVertical();
                    }

                    // ROTATED LABEL
                    GUILayout.Space(GUI.skin.label.CalcSize(longestTitleContent).x - 32);

                    GUIContent labelContent = new GUIContent((currentEditingTilesetPalette.tilesets[x] == null ? "Empty Tileset" : currentEditingTilesetPalette.tilesets[x].name) + ": ");

                    Matrix4x4 cachedGUIMatrix = GUI.matrix;

                    GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
                    labelStyle.alignment = TextAnchor.LowerRight;
                    labelStyle.clipping = TextClipping.Overflow;

                    Rect labelRect = GUILayoutUtility.GetRect(labelContent, labelStyle, GUILayout.Width(16), GUILayout.Height(16));

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(-8);
                    GUIUtility.RotateAroundPivot(90f, labelRect.position + (Vector2.up * 32));
                    GUILayout.Label(labelContent, labelStyle, GUILayout.Width(16), GUILayout.Height(16));
                    EditorGUILayout.EndHorizontal();

                    GUI.matrix = cachedGUIMatrix;

                    int yIndexOffset = (currentEditingTilesetPalette.serializableTilesetInteractionMatrix.Count - 1) - x;

                    for (int y = 0; y < currentEditingTilesetPalette.serializableTilesetInteractionMatrix[x].list.Count - yIndexOffset; y++)
                    {
                        EditorGUILayout.BeginHorizontal();
                        if (x == currentEditingTilesetPalette.serializableTilesetInteractionMatrix.Count - 1)
                        {
                            GUILayout.Space(-16);

                            labelContent = new GUIContent((currentEditingTilesetPalette.tilesets[y] == null ? "Empty Tileset" : currentEditingTilesetPalette.tilesets[y].name) + ": ");

                            GUILayout.Label(labelContent, labelStyle, GUILayout.Width(16), GUILayout.Height(16));
                        }

                        string tilesetInteractionName = (currentEditingTilesetPalette.tilesets[x] == null ? "Empty Tileset" : currentEditingTilesetPalette.tilesets[x].name) + "/" + (currentEditingTilesetPalette.tilesets[y] == null ? "Empty Tileset" : currentEditingTilesetPalette.tilesets[y].name);

                        currentEditingTilesetPalette.serializableTilesetInteractionMatrix[x].list[y] = GUILayout.Toggle(currentEditingTilesetPalette.serializableTilesetInteractionMatrix[x].list[y], new GUIContent("", tilesetInteractionName), GUILayout.Width(16), GUILayout.Height(16));
                        currentEditingTilesetPalette.serializableTilesetInteractionMatrix[y].list[x] = currentEditingTilesetPalette.serializableTilesetInteractionMatrix[x].list[y];
                        EditorGUILayout.EndHorizontal();
                    }
                    EditorGUILayout.EndVertical();
                }
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();

                GUILayout.Space(16);

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(12);

                EditorGUILayout.EndVertical();

                GUILayout.FlexibleSpace();

                EditorGUILayout.EndHorizontal();

                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(currentEditingTilesetPalette);
            }
        }
    }
}