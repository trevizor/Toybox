using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_ProceduralGenerationConfig_ScriptableObject))]
        public class MAPGrid_ProceduralGenerationConfigScriptableObject_Editor : Editor
        {
            private MAPGrid_ProceduralGenerationConfig_ScriptableObject editorTarget;

            private void OnEnable()
            {
                editorTarget = (MAPGrid_ProceduralGenerationConfig_ScriptableObject)target;
            }

            public override void OnInspectorGUI()
            {
                serializedObject.Update();

                EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);
                GUILayout.Label("Placement Logic", MAPGrid_Master_Editor.GetWindowTitleGUIStyle());
                EditorGUILayout.BeginHorizontal();
                DrawRandomizerGateGUI(ref (editorTarget.randomizerGates));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();

                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(editorTarget);
            }

            private void DrawRandomizerGateGUI(ref MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate[] thisRandomizerGateArray)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                int deleteIndex = -1;

                for (int i = 0; i < thisRandomizerGateArray.Length; i++)
                {
                    MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate thisRandomizerGate = thisRandomizerGateArray[i];

                    GUI.color = thisRandomizerGate.isEnabled ? Color.white : new Color(1f, 0.75f, 0.75f, 1f);

                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                    GUILayout.Space(2);

                    EditorGUILayout.BeginHorizontal();
                    MAPGUI.DrawScaledLabel("Random:", 6);
                    thisRandomizerGate.type = (MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate.RandomType)MAPGUI.DrawScaledEnumPopup(thisRandomizerGate.type);
                    if (thisRandomizerGate.type == MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate.RandomType.PercentChance)
                    {
                        MAPGUI.DrawScaledLabel(":", 0);
                        thisRandomizerGate.percentChance = EditorGUILayout.IntField(thisRandomizerGate.percentChance, MAPGUI.GetLabelWidth(thisRandomizerGate.percentChance.ToString(), 12));
                    }
                    GUILayout.FlexibleSpace();

                    GUI.color = thisRandomizerGate.isEnabled ? new Color(0.55f, 1f, 0.55f, 1f) : new Color(1f, 0.55f, 0.55f, 1f);
                    if (GUILayout.Button(thisRandomizerGate.isEnabled ? "On" : "Off", GUILayout.Width(32)))
                    {
                        thisRandomizerGate.isEnabled = !thisRandomizerGate.isEnabled;
                    }
                    GUI.color = Color.white;

                    GUILayout.Space(8);

                    if (GUILayout.Button("x", GUILayout.Width(16)))
                    {
                        deleteIndex = i;
                    }
                    GUILayout.Space(4);
                    EditorGUILayout.EndHorizontal();

                    if (thisRandomizerGate.type == MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate.RandomType.Noise)
                    {
                        GUILayout.Space(4);

                        EditorGUILayout.BeginHorizontal();
                        MAPGUI.DrawScaledLabel("Noise Type:", 6);
                        thisRandomizerGate.noiseType = (MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate.NoiseType)MAPGUI.DrawScaledEnumPopup(thisRandomizerGate.noiseType);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(2);

                        EditorGUILayout.BeginHorizontal();
                        MAPGUI.DrawScaledLabel("Noise Threshold:", 6);
                        thisRandomizerGate.noiseThreshold = EditorGUILayout.Slider(thisRandomizerGate.noiseThreshold, 0f, 1f);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(2);

                        EditorGUILayout.BeginHorizontal();
                        MAPGUI.DrawScaledLabel("Noise Scale:", 6);
                        if (thisRandomizerGate.noiseScale == Vector3.zero)
                        {
                            thisRandomizerGate.noiseScale = Vector3.one;
                        }
                        thisRandomizerGate.noiseScale = EditorGUILayout.Vector3Field("", thisRandomizerGate.noiseScale, GUILayout.Width(128));
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(2);

                        EditorGUILayout.BeginHorizontal();
                        MAPGUI.DrawScaledLabel("Noise Offset:", 6);
                        thisRandomizerGate.noiseOffset = EditorGUILayout.Vector3Field("", thisRandomizerGate.noiseOffset, GUILayout.Width(128));
                        EditorGUILayout.EndHorizontal();
                    }

                    GUILayout.Space(2);

                    EditorGUILayout.EndVertical();

                    GUI.color = Color.white;

                    thisRandomizerGateArray[i] = thisRandomizerGate;
                }

                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("+"))
                {
                    MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate[] tempArray = new MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate[thisRandomizerGateArray.Length + 1];

                    for (int tempIndex = 0; tempIndex < thisRandomizerGateArray.Length; tempIndex++)
                    {
                        tempArray[tempIndex] = thisRandomizerGateArray[tempIndex];
                    }

                    tempArray[tempArray.Length - 1] = new MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate(MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate.RandomType.PercentChance, 100, MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate.NoiseType.Perlin, 0.5f, Vector3.one, Vector3.zero);

                    thisRandomizerGateArray = tempArray;
                }
                if (deleteIndex > -1)
                {
                    List<MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate> tempList = new List<MAPGrid_ProceduralGenerationConfig_ScriptableObject.RandomizerGate>();

                    for (int tempIndex = 0; tempIndex < thisRandomizerGateArray.Length; tempIndex++)
                    {
                        if (tempIndex != deleteIndex)
                        {
                            tempList.Add(thisRandomizerGateArray[tempIndex]);
                        }
                    }

                    thisRandomizerGateArray = tempList.ToArray();
                }
                GUILayout.Space(4);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
            }
        }
    }
}