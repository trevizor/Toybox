using UnityEngine;
using UnityEditor;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_CullingGroup))]
        public class MAPGrid_CullingGroup_Editor : Editor
        {
            private static MAPGrid_CullingGroup cullingHandler;

            private void OnEnable()
            {
                cullingHandler = (MAPGrid_CullingGroup)target;
            }

            public override void OnInspectorGUI()
            {
                GUILayout.Space(12);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(12);
                EditorGUILayout.BeginVertical(MAPGrid_Master_Editor.GetWindowGUIStyle());

                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal();

                GUILayout.FlexibleSpace();

                if (cullingHandler.isCullingGroupActive)
                {
                    GUI.color = new Color(0.5f, 1f, 0.5f, 1f);
                }

                string cullingActiveText = "- Culling is " + (cullingHandler.isCullingGroupActive ? "ON" : "OFF") + " -";
                if (GUILayout.Button(cullingActiveText, GUI.skin.button))
                {
                    if (cullingHandler.isCullingGroupActive)
                    {
                        cullingHandler.DisposeCullingGroup();
                    }
                    else
                    {
                        cullingHandler.InitializeCullingGroup();
                    }
                }
                GUI.color = Color.white;
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();

                if (cullingHandler.isCullingGroupActive)
                {
                    GUILayout.Space(4);

                    GUILayout.Label(cullingHandler.currentActiveCullingCameraName, MAPGrid_Master_Editor.GetWindowTitleGUIStyle());
                }

                GUILayout.Space(12);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(new GUIContent("Chunk Culling Radius:", "The culling system uses an imaginary sphere around the chunk. The sphere's radius is the chunk size * chunk culling radius. If this sphere is visible to the camera, the chunk will appear."));
                GUILayout.FlexibleSpace();
                cullingHandler.cullingChunkRadius = EditorGUILayout.FloatField(cullingHandler.cullingChunkRadius);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(10);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(new GUIContent("Chunk Culling Distance:", "Cull chunks farther then this distance from the camera."));
                GUILayout.FlexibleSpace();
                cullingHandler.cullingChunkDistance = EditorGUILayout.FloatField(cullingHandler.cullingChunkDistance);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(10);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Culling Camera:", GUILayout.Width(218));
                GUILayout.FlexibleSpace();
                MAPGrid_CullingGroup.CullingCamera oldCullingCamera = cullingHandler.cullingCamera;
                cullingHandler.cullingCamera = (MAPGrid_CullingGroup.CullingCamera)EditorGUILayout.EnumPopup(cullingHandler.cullingCamera, GUILayout.Width(200));
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(2);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Use Culling In Playmode:");
                GUILayout.FlexibleSpace();
                cullingHandler.useCullingInPlayMode = EditorGUILayout.Toggle(cullingHandler.useCullingInPlayMode);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Use Culling In Editor:");
                GUILayout.FlexibleSpace();
                bool oldUseCullingInEditor = cullingHandler.useCullingInEditor;
                cullingHandler.useCullingInEditor = EditorGUILayout.Toggle(cullingHandler.useCullingInEditor);
                EditorGUILayout.EndHorizontal();

                // Reinitialize culling groupd
                if (cullingHandler.isCullingGroupActive && oldCullingCamera != cullingHandler.cullingCamera || (!oldUseCullingInEditor && cullingHandler.useCullingInEditor))
                {
                    cullingHandler.DisposeCullingGroup();
                    cullingHandler.InitializeCullingGroup();
                }

                GUILayout.Space(6);

                EditorGUILayout.EndVertical();
                GUILayout.Space(12);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(12);
            }
        }
    }
}