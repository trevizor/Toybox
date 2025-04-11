using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_UndoHandler))]
        public class MAPGrid_UndoHandler_Editor : Editor
        {
            private MAPGrid.MAPGrid_Master attachedTilemaster;

            private void OnEnable()
            {
                attachedTilemaster = ((MAPGrid_UndoHandler)target).GetComponent<MAPGrid.MAPGrid_Master>();
            }

            public override void OnInspectorGUI()
            {
                base.OnInspectorGUI();

                if (attachedTilemaster != null)
                {
                    EditorGUILayout.BeginVertical();

                    GUILayout.Space(6);

                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                    GUILayout.Label("Undo Limit:", MAPGUI.GetLabelWidth("Undo Limit:", 12));
                    int prevLimit = attachedTilemaster.undoStackLimit;
                    attachedTilemaster.undoStackLimit = EditorGUILayout.IntField(attachedTilemaster.undoStackLimit, MAPGUI.GetLabelWidth(attachedTilemaster.undoStackLimit.ToString(), 32));
                    if (prevLimit != attachedTilemaster.undoStackLimit)
                    {
                        EditorUtility.SetDirty(attachedTilemaster);
                    }
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.EndVertical();
                }
            }
        }
    }
}