using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_BrushPack_ScriptableObject))]
        public class MAPGrid_BrushPack_ScriptableObject_Editor : Editor
        {
            private static MAPGrid_BrushPack_ScriptableObject currentEditingBrushPack;

            private void OnEnable()
            {
                currentEditingBrushPack = (MAPGrid_BrushPack_ScriptableObject)target;
            }

            public void OnDisable()
            {
                AssetDatabase.SaveAssetIfDirty(currentEditingBrushPack);
            }

            public override void OnInspectorGUI()
            {
                serializedObject.Update();

                // Get and parse the data stored in the DragAndDrop handler
                Object[] objectsBeingDragged = DragAndDrop.objectReferences;
                bool hasDragData = objectsBeingDragged.Length > 0;

                Event evt = Event.current;

                Rect dragRect = EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);

                EditorGUILayout.BeginHorizontal();
                string foldoutContent = " - Brushes";
                currentEditingBrushPack.isFoldoutOpen = EditorGUILayout.Foldout(currentEditingBrushPack.isFoldoutOpen, foldoutContent, true);
                EditorGUILayout.EndHorizontal();

                if (currentEditingBrushPack.isFoldoutOpen)
                {
                    EditorGUILayout.BeginVertical();
                    GUILayout.Space(10);
                    int deleteIndex = -1;
                    for (int i = 0; i < currentEditingBrushPack.brushes.Length; i++)
                    {
                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                        GUILayout.Space(5);
                        currentEditingBrushPack.brushes[i] = EditorGUILayout.ObjectField(currentEditingBrushPack.brushes[i], typeof(MAPGrid_Brush_ScriptableObject), false, GUILayout.Height(EditorGUIUtility.singleLineHeight)) as MAPGrid_Brush_ScriptableObject;

                        GUILayout.Space(8);

                        if (currentEditingBrushPack.brushes[i] != null)
                        {
                            Color oldColor = currentEditingBrushPack.brushes[i].editorColor;
                            currentEditingBrushPack.brushes[i].editorColor = EditorGUILayout.ColorField(currentEditingBrushPack.brushes[i].editorColor, GUILayout.Width(48));
                            if (currentEditingBrushPack.brushes[i].editorColor != oldColor)
                            {
                                EditorUtility.SetDirty(currentEditingBrushPack.brushes[i]);
                                IEnumerable<string> paths = new List<string>() { AssetDatabase.GetAssetPath(currentEditingBrushPack.brushes[i]) };
                                AssetDatabase.ForceReserializeAssets(paths);
                            }
                        }

                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button(new GUIContent("X", "Remove"), GUILayout.Width(EditorGUIUtility.singleLineHeight), GUILayout.Height(EditorGUIUtility.singleLineHeight)))
                        {
                            deleteIndex = i;
                        }
                        GUILayout.Space(8);
                        EditorGUILayout.EndHorizontal();
                        GUILayout.Space(2);
                    }
                    if (deleteIndex >= 0)
                    {
                        List<MAPGrid_Brush_ScriptableObject> tempList = new List<MAPGrid_Brush_ScriptableObject>();

                        for (int tempIndex = 0; tempIndex < currentEditingBrushPack.brushes.Length; tempIndex++)
                        {
                            if (tempIndex != deleteIndex)
                            {
                                tempList.Add(currentEditingBrushPack.brushes[tempIndex]);
                            }
                        }

                        currentEditingBrushPack.brushes = tempList.ToArray();
                    }
                    EditorGUILayout.EndVertical();

                    GUILayout.Space(8);

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.FlexibleSpace();
                    GUI.color = new Color(0.65f, 1f, 0.65f, 1f);
                    if (GUILayout.Button("+", GUILayout.Width(16)))
                    {
                        MAPGrid_Brush_ScriptableObject[] tempArray = new MAPGrid_Brush_ScriptableObject[currentEditingBrushPack.brushes.Length + 1];

                        for (int tempIndex = 0; tempIndex < currentEditingBrushPack.brushes.Length; tempIndex++)
                        {
                            tempArray[tempIndex] = currentEditingBrushPack.brushes[tempIndex];
                        }

                        currentEditingBrushPack.brushes = tempArray;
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
                            List<MAPGrid_Brush_ScriptableObject> draggedTilesets = new List<MAPGrid_Brush_ScriptableObject>();

                            for (int i = 0; i < objectsBeingDragged.Length; i++)
                            {
                                if ((objectsBeingDragged[i] as MAPGrid_Brush_ScriptableObject) != null)
                                {
                                    draggedTilesets.Add(objectsBeingDragged[i] as MAPGrid_Brush_ScriptableObject);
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

                                MAPGrid_Brush_ScriptableObject[] tempArray = new MAPGrid_Brush_ScriptableObject[currentEditingBrushPack.brushes.Length + draggedTilesets.Count];

                                for (int tempIndex = 0; tempIndex < currentEditingBrushPack.brushes.Length; tempIndex++)
                                {
                                    tempArray[tempIndex] = currentEditingBrushPack.brushes[tempIndex];
                                }

                                int startIndex = currentEditingBrushPack.brushes.Length;

                                for (int tempIndex = startIndex; tempIndex < tempArray.Length; tempIndex++)
                                {
                                    tempArray[tempIndex] = draggedTilesets[tempIndex - startIndex];
                                }

                                currentEditingBrushPack.brushes = tempArray;
                            }
                        }
                        break;
                }

                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(currentEditingBrushPack);
            }
        }
    }
}