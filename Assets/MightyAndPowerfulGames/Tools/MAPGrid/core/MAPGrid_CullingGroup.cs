using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [DefaultExecutionOrder(1)]
        [ExecuteInEditMode]
        [System.Serializable]
        public class MAPGrid_CullingGroup : MonoBehaviour
        {
            public MAPGrid_Master theTileMaster;
            public Vector3 chunkSize;
            public Vector3 cellSize;

            public bool isCullingGroupActive = false;
            public int hiddenChildCount = 0;
            public string currentActiveCullingCameraName = "";

            public enum CullingCamera
            {
                SceneView,
                MainCamera
            }

            public CullingCamera cullingCamera = CullingCamera.MainCamera;

            public CullingGroup tilemapCullingGroup = null;
            private List<Vector3Int> cullingChunks = new List<Vector3Int>();

            public float cullingChunkRadius = 1.2f;
            public float cullingChunkDistance = 1000f;

            public bool useCullingInPlayMode = true;
            public bool useCullingInEditor = false;

            private void Awake()
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.playModeStateChanged -= OnPlaymodeStateChanged;
                UnityEditor.EditorApplication.playModeStateChanged += OnPlaymodeStateChanged;
#endif
                DisposeCullingGroup();

                if (useCullingInEditor && !Application.isPlaying)
                {
                    InitializeCullingGroup();
                }
            }

            private void OnEnable()
            {
                DisposeCullingGroup();

                if (useCullingInEditor && !Application.isPlaying)
                {
                    InitializeCullingGroup();
                }
            }

            private void OnDisable()
            {
                DisposeCullingGroup();
            }

#if UNITY_EDITOR
            private void OnPlaymodeStateChanged(UnityEditor.PlayModeStateChange stateChange)
            {
                DisposeCullingGroup();

                if (stateChange == UnityEditor.PlayModeStateChange.ExitingPlayMode)
                {
                    UnityEditor.EditorApplication.playModeStateChanged -= OnPlaymodeStateChanged;
                }
                else if (stateChange == UnityEditor.PlayModeStateChange.EnteredPlayMode)
                {
                    if ((useCullingInPlayMode && Application.isPlaying))
                    {
                        InitializeCullingGroup();
                    }
                }
            }
#endif


            #region CULLING
            public void InitializeCullingGroup()
            {
                if (theTileMaster == null || theTileMaster.gameObject != gameObject)
                {
                    theTileMaster = GetComponent<MAPGrid_Master>();
                }

                if (theTileMaster != null)
                {
                    chunkSize = theTileMaster.thisTilemap.chunkSize;
                    cellSize = theTileMaster.thisTilemap.cellSize;
                }

                // Culling Group
                if (tilemapCullingGroup != null && isCullingGroupActive)
                {
                    tilemapCullingGroup.Dispose();
                }
                tilemapCullingGroup = new CullingGroup();
                cullingChunks.Clear();

                // Calculate the chunks
                List<BoundingSphere> boundingSphereList = new List<BoundingSphere>();
                List<float> boundingDistancesList = new List<float>();

                if (theTileMaster != null)
                {
                    for (int chunkX = 0; chunkX < theTileMaster.thisTilemap.chunkMap.GetLength(0); chunkX++)
                    {
                        for (int chunkY = 0; chunkY < theTileMaster.thisTilemap.chunkMap.GetLength(1); chunkY++)
                        {
                            for (int chunkZ = 0; chunkZ < theTileMaster.thisTilemap.chunkMap.GetLength(2); chunkZ++)
                            {
                                BoundingSphere newBoundingSphere = new BoundingSphere();
                                newBoundingSphere.position = theTileMaster.thisTilemap.chunkMap[chunkX, chunkY, chunkZ].worldPosition;
                                newBoundingSphere.radius = Mathf.Max(chunkSize.x * cellSize.x, chunkSize.y * cellSize.z, chunkSize.z * cellSize.z) * cullingChunkRadius;

                                boundingSphereList.Add(newBoundingSphere);
                                cullingChunks.Add(new Vector3Int(chunkX, chunkY, chunkZ));

                                theTileMaster.thisTilemap.chunkMap[chunkX, chunkY, chunkZ].ToggleVisibility(false, theTileMaster);
                            }
                        }
                    }
                }
                else
                {
                    hiddenChildCount = 0;

                    for (int childIndex = 0; childIndex < transform.childCount; childIndex++)
                    {
                        Transform thisChild = transform.GetChild(childIndex);

                        List<Vector3> chunkPositions = new List<Vector3>();

                        if (thisChild.hideFlags == HideFlags.HideInInspector)
                        {
                            hiddenChildCount++;
                            chunkPositions.Add(thisChild.GetComponent<MAPGrid_ChunkSavedDataHolder>().serializableChunk.worldPosition);
                        }
                        else
                        {
                            BoundingSphere newBoundingSphere = new BoundingSphere();
                            newBoundingSphere.position = thisChild.position;
                            newBoundingSphere.radius = Mathf.Max(chunkSize.x * cellSize.x, chunkSize.y * cellSize.z, chunkSize.z * cellSize.z) * cullingChunkRadius;

                            boundingSphereList.Add(newBoundingSphere);

                            thisChild.gameObject.SetActive(false);
                        }
                    }
                }

                // Culling

                if (Application.isEditor && !Application.isPlaying && cullingCamera == CullingCamera.SceneView)
                {
#if UNITY_EDITOR
                    SetCamera(UnityEditor.SceneView.lastActiveSceneView.camera);

                    currentActiveCullingCameraName = tilemapCullingGroup.targetCamera.name;

                    // Find the index of the scene camera and add it to the display name
                    Camera[] allSceneCameras = UnityEditor.SceneView.GetAllSceneCameras();

                    for (int camIndex = 0; camIndex < allSceneCameras.Length; camIndex++)
                    {
                        if (allSceneCameras[camIndex] == tilemapCullingGroup.targetCamera)
                        {
                            currentActiveCullingCameraName += " - " + camIndex;
                            break;
                        }
                    }

                    currentActiveCullingCameraName += " (last active scene view)";
#endif
                }
                else if (cullingCamera == CullingCamera.MainCamera)
                {
                    SetCamera(Camera.main);
                    currentActiveCullingCameraName = Camera.main.name;

                    currentActiveCullingCameraName += " (game view)";
                }

                tilemapCullingGroup.SetBoundingSpheres(boundingSphereList.ToArray());
                boundingDistancesList.Add(cullingChunkDistance);
                tilemapCullingGroup.SetBoundingDistances(boundingDistancesList.ToArray());
                tilemapCullingGroup.SetDistanceReferencePoint(tilemapCullingGroup.targetCamera.transform);
                tilemapCullingGroup.onStateChanged += OnCullingStateChanged;

                isCullingGroupActive = true;
            }

            public void SetCamera(Camera newCullingCamera)
            {
                if (tilemapCullingGroup != null)
                {
                    tilemapCullingGroup.targetCamera = newCullingCamera;
                }
            }

            public void DisposeCullingGroup()
            {
                if (tilemapCullingGroup != null && isCullingGroupActive)
                {
                    tilemapCullingGroup.Dispose();
                }

                cullingChunks.Clear();

                if (theTileMaster != null)
                {
                    for (int chunkX = 0; chunkX < theTileMaster.thisTilemap.chunkMap.GetLength(0); chunkX++)
                    {
                        for (int chunkY = 0; chunkY < theTileMaster.thisTilemap.chunkMap.GetLength(1); chunkY++)
                        {
                            for (int chunkZ = 0; chunkZ < theTileMaster.thisTilemap.chunkMap.GetLength(2); chunkZ++)
                            {
                                if (theTileMaster.thisTilemap.chunkMap[chunkX, chunkY, chunkZ] != null)
                                {
                                    theTileMaster.thisTilemap.chunkMap[chunkX, chunkY, chunkZ].ToggleVisibility(true, theTileMaster);
                                }
                            }
                        }
                    }
                }
                else
                {
                    for (int childIndex = 0; childIndex < transform.childCount; childIndex++)
                    {
                        transform.GetChild(childIndex).gameObject.SetActive(true);
                    }
                }

                isCullingGroupActive = false;
            }

            private void OnCullingStateChanged(CullingGroupEvent cullingEvent)
            {
                if (theTileMaster != null) // Culling Tilemap Chunks
                {
                    MAPGrid_TilemapChunk currentChunk = theTileMaster.thisTilemap.chunkMap[cullingChunks[cullingEvent.index].x, cullingChunks[cullingEvent.index].y, cullingChunks[cullingEvent.index].z];

                    // TODO: Make chunks only unload data when the reason they were culled was because of distance, not visibility, because they'll probably need that data shortly thereafter anyways.

                    if (cullingEvent.hasBecomeVisible)
                    {
                        currentChunk.ToggleVisibility(true, theTileMaster);
                    }
                    else if (cullingEvent.hasBecomeInvisible)
                    {
                        currentChunk.ToggleVisibility(false, theTileMaster);
                    }
                }
                else // Cull Children of this transform if no tilemap can be found
                {
                    transform.GetChild(cullingEvent.index + hiddenChildCount).gameObject.SetActive(cullingEvent.hasBecomeVisible);
                }
            }
            #endregion
        }
    }
}