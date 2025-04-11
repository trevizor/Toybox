using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using UnityEngine.Profiling;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [RequireComponent(typeof(MAPGrid_UndoHandler))]
        [RequireComponent(typeof(MAPGrid_CullingGroup))]

        [ExecuteInEditMode]
        [System.Serializable]
        public class MAPGrid_Master : MonoBehaviour
        {
            public MAPGrid_UndoHandler undoHandler;

            private Dictionary<int, MAPGrid_UndoStack> undoStack = new Dictionary<int, MAPGrid_UndoStack>();
            public int undoStackLimit = 64;

            [System.Serializable]
            private struct MAPGrid_UndoStack
            {
                public List<MAPGrid_UndoTile> editedTiles;
                public bool wereTilesRemoved;
            }
            [System.Serializable]
            private struct MAPGrid_UndoTile
            {
                public Vector3 worldPosition;
                public Vector3 customRotation;

                public int indexOfTileset;
                public int indexOfTileInTileset;
                public MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct customAttributes;

                public MAPGrid_UndoTile(Vector3 newWorldPosition, Vector3 newRotation, int newIndexOfTileset, int newIndexOfTileInTileset, MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct newAttributes)
                {
                    worldPosition = newWorldPosition;
                    customRotation = newRotation;
                    indexOfTileset = newIndexOfTileset;
                    indexOfTileInTileset = newIndexOfTileInTileset;
                    customAttributes = newAttributes;
                }
            }

            public int GetCurrentUndoStackCount()
            {
                return undoStack.Count;
            }

            public void ResetUndoStack()
            {
                undoStack.Clear();
                undoHandler.currentUndoStackIndex = 0;
            }

            public void IncrementUndoStack(int stackID)
            {
                MAPGrid_UndoStack newUndoStack = new MAPGrid_UndoStack();
                newUndoStack.editedTiles = new List<MAPGrid_UndoTile>();

                if (!undoStack.ContainsKey(stackID))
                {
                    undoStack.Add(stackID, newUndoStack);

                    if (undoStack.Keys.Count > undoStackLimit)
                    {
                        Dictionary<int, MAPGrid_UndoStack> tempDict = new Dictionary<int, MAPGrid_UndoStack>();

                        for (int i = 0; i < undoStack.Keys.Count; i++)
                        {
                            if (i != 0)
                            {
                                tempDict.Add(undoStack.Keys.ElementAt(i), undoStack[undoStack.Keys.ElementAt(i)]);
                            }
                        }

                        undoStack = tempDict;
                    }
                }
                else
                {
                    undoStack.Remove(stackID);
                    undoStack.Add(stackID, newUndoStack);
                }
            }

            public void AddToExistingStack(int stackID, Vector3 tileWorldPosition, Vector3 tileRotation, MAPGrid_PlacedTile thePlacedTile, bool wasRemoved)
            {
                if (undoStack.ContainsKey(stackID))
                {
                    MAPGrid_UndoStack thisStack = new MAPGrid_UndoStack();

                    thisStack.editedTiles = undoStack[stackID].editedTiles;
                    thisStack.wereTilesRemoved = wasRemoved;

                    MAPGrid_UndoTile newUndoTile = new MAPGrid_UndoTile(tileWorldPosition, tileRotation, thePlacedTile.indexOfTileset, thePlacedTile.indexOfTileInTileset, thePlacedTile.customAttributes);

                    thisStack.editedTiles.Add(newUndoTile);

                    undoStack.Remove(stackID);
                    undoStack.Add(stackID, thisStack);
                }
            }

            public void TryPerformUndoRedo(bool isRedo)
            {
                int stackID = undoHandler.currentUndoStackIndex - (isRedo ? 1 : 0);

                if (undoStack.ContainsKey(stackID) && stackID >= 0)
                {
                    MAPGrid_UndoStack currentUndoStack = undoStack[stackID];

                    bool undoShouldRemoveTiles = !currentUndoStack.wereTilesRemoved;

                    if (isRedo)
                    {
                        undoShouldRemoveTiles = !undoShouldRemoveTiles;
                    }

                    bool success = false;

                    float progressBarValue = 0f;
                    float progressBarIncrement = 0.5f / currentUndoStack.editedTiles.Count;

                    MAPGrid_PlacedTile theTile;
                    List<MAPGrid_PlacedTile> solveTheseRuleTiles = new List<MAPGrid_PlacedTile>();

                    for (int i = 0; i < currentUndoStack.editedTiles.Count; i++)
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorUtility.DisplayProgressBar(isRedo ? "Redo" : "Undo", undoShouldRemoveTiles ? "Removing Tiles..." : "Placing Tiles...", progressBarValue);
                        progressBarValue += progressBarIncrement;
#endif
                        if (undoShouldRemoveTiles)
                        {
                            TryRemoveTileByWorldPosition(currentUndoStack.editedTiles[i].worldPosition, out theTile, false);

                            success = true;
                        }
                        else
                        {
                            MAPGrid_UndoTile currentUndoTile = currentUndoStack.editedTiles[i];

                            thisTilemap.ForcePlaceTile(currentUndoTile.worldPosition, currentUndoTile.customRotation, transform, currentUndoTile.indexOfTileset, currentUndoTile.indexOfTileInTileset, currentUndoTile.customAttributes, thisTilesetPalette, out theTile, false, false);

                            success = true;
                        }

                        if (theTile != null)
                        {
                            solveTheseRuleTiles.Add(theTile);
                        }
                    }

                    for (int i = 0; i < solveTheseRuleTiles.Count; i++)
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorUtility.DisplayProgressBar("Generating Terrain", "Solving Rule Tiles", progressBarValue);
                        progressBarValue += progressBarIncrement;
#endif
                        thisTilemap.SolveRuleTileGroup(solveTheseRuleTiles[i], thisTilesetPalette, false, transform);
                    }

#if UNITY_EDITOR
                    UnityEditor.EditorUtility.ClearProgressBar();
#endif


                    if (success)
                    {
                        RebuildPendingChunks(false);
                    }
                }
            }

            [SerializeField]
            public MAPGrid_Tilemap thisTilemap = new MAPGrid_Tilemap();

            public MAPGrid_CullingGroup cullingHandler;


            // Editor Values
#if UNITY_EDITOR
            [NonSerialized] public bool isSelectedInEditor = false;
            [NonSerialized] public int numActiveEditors = 0;

            //foldouts
            public bool isFoldoutOpen_Tilemap = true;
            public bool isFoldoutOpen_EditorSettings = true;
            public bool isFoldoutOpen_BrushSettings = true;
            public bool isFoldoutOpen_TilesetPalette = true;
            //

            public MAPGrid_BrushPack_ScriptableObject brushPack;
            public int currentBrushIndex = 0;

            public bool showCursorAxes = false;

            public bool showGridWhenSelected = true;
            public bool alwaysShowGrid = false;
            public bool showGridBounds = false;
            public bool showChunkBoxes = false;

            public bool debugShowUsedTileNames = false;

            public bool useFillBrush = false;

            public bool onlyEraseCurrentTileType = false;
            public bool isErasing = false;

            public Vector3 currentGridCursorPosition;

            public List<Vector3> paintingPositions = new List<Vector3>();

            public LayerMask[] raycastLayermaskPresets = new LayerMask[4];
            public KeyCode[] raycastLayermaskKeycodes = new KeyCode[4];
            public int currentRaycastLayermaskIndex = 0;

            public LayerMask GetCurrentRaycastLayermask()
            {
                return raycastLayermaskPresets[currentRaycastLayermaskIndex];
            }
#endif

            public Vector3 cellSize = new Vector3(1f, 1f, 1f);
            public Vector3Int chunkSize = new Vector3Int(16, 16, 16);
            public Vector3Int gridSizeInChunks = new Vector3Int(1, 1, 1);

            public enum BrushPositionMode
            {
                Raycast,
                Manual
            }

            public BrushPositionMode brushPositionMode;

            public float manualBrushPositionY = 0;

            public int brushWidth = 1;
            [NonSerialized] public int maxBrushWidth = 41;

            //public MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct placeTileAttributes = new MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct(false, false);
            public MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct[][] editorPlaceTileAttributes = new MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct[0][];

            private void TryResizeCurrentEditorTileAttributeList()
            {
                if (editorPlaceTileAttributes.Length != thisTilesetPalette.tilesets.Length)
                {
                    editorPlaceTileAttributes = new MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct[thisTilesetPalette.tilesets.Length][];
                    for (int i = 0; i < editorPlaceTileAttributes.Length; i++)
                    {
                        editorPlaceTileAttributes[i] = new MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct[thisTilesetPalette.tilesets[i].tiles.Count];
                    }
                }

                if (editorPlaceTileAttributes[indexOfTileset].Length != thisTilesetPalette.tilesets[indexOfTileset].tiles.Count)
                {
                    editorPlaceTileAttributes[indexOfTileset] = new MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct[thisTilesetPalette.tilesets[indexOfTileset].tiles.Count];
                }
            }

            public MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct GetCurrentEditorTileAttributes()
            {
                TryResizeCurrentEditorTileAttributeList();
                return editorPlaceTileAttributes[indexOfTileset][indexOfTileInTileset];
            }

            public void SetCurrentEditorTileAttributes(MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct newValue)
            {
                TryResizeCurrentEditorTileAttributeList();
                editorPlaceTileAttributes[indexOfTileset][indexOfTileInTileset] = newValue;
            }

            public int brushHeight = 1;
            [NonSerialized] public int maxBrushHeight = 41;

            public MAPGrid_TilesetPalette_ScriptableObject thisTilesetPalette;

            public int indexOfTileset = 0;
            public int indexOfTileInTileset = 0;

            public bool useAsynchronousChunkBuilding = true;

            public void ResetGrid()
            {
                thisTilemap.cellSize = cellSize;
                thisTilemap.chunkSize = chunkSize;
                thisTilemap.gridSizeInChunks = gridSizeInChunks;

                thisTilemap.ResetTilemap(transform, this);

#if UNITY_EDITOR
                RecalculateRenderingData();
#endif
            }

            public void RebuildTilemap()
            {
                if (thisTilemap == null)
                {
                    return;
                }
                thisTilemap.RebuildTilemap(transform, thisTilesetPalette, true, true);
            }

            public void RemoveOccludedTiles()
            {
                thisTilemap.RemoveOccludedTilesAndRebuild(transform, thisTilesetPalette, useAsynchronousChunkBuilding);
            }

            [RuntimeInitializeOnLoadMethod]
            private void Awake()
            {
#if UNITY_EDITOR
                RecalculateRenderingData();
#endif

                if (undoHandler == null)
                {
                    undoHandler = GetComponent<MAPGrid_UndoHandler>();
                }

                if (cullingHandler == null)
                {
                    cullingHandler = GetComponent<MAPGrid_CullingGroup>();
                }

                if (Application.isPlaying)
                {
                    thisTilemap.LoadTilemap();
                }
            }

            public void TryPlaceTile(Vector3 worldPosition, Vector3 customRotation, out MAPGrid_PlacedTile theTile, bool solveTilesRules = true, bool rebuildChunk = false)
            {
                if (thisTilesetPalette.TryGetTileDefinition(indexOfTileset, indexOfTileInTileset).useCustomAttributes)
                {
                    thisTilemap.TryPlaceTile(thisTilemap.SnapToGrid(worldPosition), customRotation, transform, indexOfTileset, indexOfTileInTileset, GetCurrentEditorTileAttributes(), thisTilesetPalette, out theTile, solveTilesRules, rebuildChunk);
                }
                else
                {
                    thisTilemap.TryPlaceTile(thisTilemap.SnapToGrid(worldPosition), customRotation, transform, indexOfTileset, indexOfTileInTileset, new MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct(false, false), thisTilesetPalette, out theTile, solveTilesRules, rebuildChunk);
                }
            }

            public void TrySetTileAttributes(Vector3 worldPosition, MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct newAttributes, out MAPGrid_PlacedTile theTile, bool rebuildChunk = false)
            {
                thisTilemap.TrySetTileAttributes(thisTilemap.SnapToGrid(worldPosition), newAttributes, transform, thisTilesetPalette, out theTile, rebuildChunk);
            }

            public void TryRemoveTileByWorldPosition(Vector3 worldPosition, out MAPGrid_PlacedTile theTile, bool solveTilesRules, bool rebuildChunk = false)
            {
                thisTilemap.TryRemoveTileByWorldPosition(transform, thisTilemap.SnapToGrid(worldPosition), thisTilesetPalette, out theTile, solveTilesRules, rebuildChunk);
            }

            public void RebuildAllChunks(bool async)
            {
                if (async)
                {
                    if (Application.isEditor && !Application.isPlaying)
                    {
                        MightyAndPowerfulGames.SpecialCoroutines.EditorCoroutines.Execute(thisTilemap.RebuildAllChunksAsync(transform, thisTilemap, thisTilesetPalette));
                    }
                    else
                    {
                        StartCoroutine(thisTilemap.RebuildAllChunksAsync(transform, thisTilemap, thisTilesetPalette));
                    }
                }
                else
                {
                    thisTilemap.RebuildAllChunks(transform, thisTilemap, thisTilesetPalette, true);
                }
            }

            public void RebuildPendingChunks(bool async)
            {
                if (async)
                {
                    if (Application.isEditor && !Application.isPlaying)
                    {
                        MightyAndPowerfulGames.SpecialCoroutines.EditorCoroutines.Execute(thisTilemap.RebuildPendingChunksAsync(transform, thisTilesetPalette));
                    }
                    else
                    {
                        StartCoroutine(thisTilemap.RebuildPendingChunksAsync(transform, thisTilesetPalette));
                    }
                }
                else
                {
                    thisTilemap.RebuildPendingChunks(transform, thisTilesetPalette);
                }
            }

            public void SetBrushSize(int newWidth, int newHeight)
            {
                brushWidth = Mathf.Clamp(newWidth.RoundToNearestOddInt(), 1, maxBrushWidth);
                brushHeight = Mathf.Clamp(newHeight, 1, maxBrushHeight);
            }

#if UNITY_EDITOR
            private void OnDrawGizmos()
            {
                if (!thisTilemap.isInitialized || thisTilemap.chunkMap == null || thisTilemap.chunkMap.Length == 0)
                {
                    return;
                }

                if (showChunkBoxes)
                {
                    for (int chunkX = 0; chunkX < thisTilemap.chunkMap.GetLength(0); chunkX++)
                    {
                        for (int chunkY = 0; chunkY < thisTilemap.chunkMap.GetLength(1); chunkY++)
                        {
                            for (int chunkZ = 0; chunkZ < thisTilemap.chunkMap.GetLength(2); chunkZ++)
                            {
                                if (thisTilemap.chunkMap[chunkX, chunkY, chunkZ] == null)
                                {
                                    continue;
                                }

                                if (thisTilemap.chunkMap[chunkX, chunkY, chunkZ].isFull)
                                {
                                    Gizmos.color = MAPGrid_GlobalSettings_ScriptableObject.GetColor_TilemapChunkFull();
                                }
                                else
                                {
                                    Gizmos.color = MAPGrid_GlobalSettings_ScriptableObject.GetColor_TilemapChunkEmpty();
                                }

                                Gizmos.DrawWireCube(thisTilemap.chunkMap[chunkX, chunkY, chunkZ].worldPosition - (Vector3.up * (cellSize.y / 2f)), thisTilemap.scaledChunkSize);
                            }
                        }
                    }
                }

                if (showGridBounds && isSelectedInEditor)
                {
                    Vector3 chunkScale = Vector3.Scale(thisTilemap.cellSize, thisTilemap.chunkSize);
                    Vector3 gridScale = Vector3.Scale(thisTilemap.gridSizeInChunks, chunkScale);

                    chunkScale.y = 0f;

                    Gizmos.color = MAPGrid_GlobalSettings_ScriptableObject.GetColor_TilemapBounds();
                    Gizmos.DrawWireCube((thisTilemap.chunkmapPosition + (gridScale / 2f)) - (Vector3.up * cellSize.y * 0.5f) - (chunkScale / 2f), gridScale);
                }
            }

            private struct RenderingInstanceData
            {
                public Matrix4x4 objectToWorld;
                public uint renderingLayerMask;
            };

            public void DrawEditorGraphics()
            {
#if UNITY_EDITOR
                EditorGraphics_DrawBlueprint();
                EditorGraphics_PlaceTiles_Calculate();
#endif
            }

#if UNITY_EDITOR
            private string GetAssetPath()
            {
                return UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.MonoScript.FromMonoBehaviour(this)).Replace(nameof(MAPGrid_Master) + ".cs", "");
            }
#endif

            private void LoadRenderingAssets()
            {
#if UNITY_EDITOR
                string currentPath = GetAssetPath() + "Graphics/loadable/";

                editorArrowMaterial = (Material)UnityEditor.AssetDatabase.LoadAssetAtPath(currentPath + "mat_arrow.mat", typeof(Material));

                blueprintCellMaterial = (Material)UnityEditor.AssetDatabase.LoadAssetAtPath(currentPath + "mat_grid_cell.mat", typeof(Material));
                blueprintChunkMaterial = (Material)UnityEditor.AssetDatabase.LoadAssetAtPath(currentPath + "mat_grid_chunk.mat", typeof(Material));
                placeTilesMaterial = (Material)UnityEditor.AssetDatabase.LoadAssetAtPath(currentPath + "mat_placetile.mat", typeof(Material));

                var meshes = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(currentPath + "mesh_quad.fbx");

                for (int i = 0; i < meshes.Length; i++)
                {
                    if (meshes[i].GetType() == typeof(Mesh) && meshes[i].ToString().Contains("mesh_quad"))
                    {
                        editorGraphicsMesh = meshes[i] as Mesh;
                        break;
                    }
                }

                meshes = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(currentPath + "mesh_tileplace.fbx");
                for (int i = 0; i < meshes.Length; i++)
                {
                    if (meshes[i].GetType() == typeof(Mesh) && meshes[i].ToString().Contains("mesh_tileplace"))
                    {
                        placeTilesMesh = meshes[i] as Mesh;
                        break;
                    }
                }
#endif
            }

            public void TryClearRenderingData()
            {
                if (alwaysShowGrid)
                {
                    return;
                }

                editorGraphics_CellInstancedData.Clear();
                editorGraphics_ChunkInstancedData.Clear();
                editorGraphics_CellBoundsData.Clear();
                placeTilesInstancedData.Clear();
            }

            public void RecalculateRenderingData()
            {
                LoadRenderingAssets();

                bool wasTilemapLoaded = true;
                if (!thisTilemap.IsLoaded())
                {
                    wasTilemapLoaded = false;
                    thisTilemap.LoadTilemap();
                }

                int cellInstanceIndex = 0;
                int chunkInstanceIndex = 0;

                editorGraphics_CellInstancedData.Clear();
                editorGraphics_ChunkInstancedData.Clear();
                editorGraphics_CellBoundsData.Clear();

                editorGraphics_CellInstancedData.Add(new List<RenderingInstanceData>());
                editorGraphics_ChunkInstancedData.Add(new List<RenderingInstanceData>());

                for (int chunkX = 0; chunkX < thisTilemap.chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkZ = 0; chunkZ < thisTilemap.chunkMap.GetLength(2); chunkZ++)
                    {
                        if (thisTilemap.chunkMap[chunkX, 0, chunkZ] == null)
                        {
                            continue;
                        }

                        RenderingInstanceData newInstance = new RenderingInstanceData();
                        newInstance.objectToWorld = Matrix4x4.TRS((thisTilemap.chunkMap[chunkX, 0, chunkZ].worldPosition - ((Vector3.up * (cellSize.y / 2f) + (Vector3.up * (thisTilemap.scaledChunkSize.y / 2f)))) + (Vector3.up * 0.025f)), Quaternion.identity, thisTilemap.scaledChunkSize);
                        newInstance.renderingLayerMask = 1u;
                        editorGraphics_ChunkInstancedData[chunkInstanceIndex].Add(newInstance);

                        if (editorGraphics_ChunkInstancedData[chunkInstanceIndex].Count > 1000)
                        {
                            chunkInstanceIndex++;
                            editorGraphics_ChunkInstancedData.Add(new List<RenderingInstanceData>());
                        }

                        Vector3 tileDrawStartPos = (thisTilemap.chunkMap[chunkX, 0, chunkZ].worldPosition - (Vector3.Scale(thisTilemap.chunkSize, thisTilemap.cellSize) / 2f)) + (cellSize / 2f);

                        for (int tileX = 0; tileX < thisTilemap.chunkMap[chunkX, 0, chunkZ].tileGrid.GetLength(0); tileX++)
                        {
                            for (int tileZ = 0; tileZ < thisTilemap.chunkMap[chunkX, 0, chunkZ].tileGrid.GetLength(2); tileZ++)
                            {
                                Vector3 thisCellPos = tileDrawStartPos + Vector3.Scale(new Vector3(tileX, 0f, tileZ), cellSize);

                                Vector3 usingCellScale = thisTilemap.cellSize;

                                newInstance = new RenderingInstanceData();
                                newInstance.objectToWorld = Matrix4x4.TRS(thisCellPos + (Vector3.up * thisTilemap.cellSize.y * -1f), Quaternion.identity, usingCellScale);
                                newInstance.renderingLayerMask = 1u;
                                editorGraphics_CellInstancedData[cellInstanceIndex].Add(newInstance);

                                if (editorGraphics_CellInstancedData[cellInstanceIndex].Count > 1000)
                                {
                                    cellInstanceIndex++;
                                    editorGraphics_CellInstancedData.Add(new List<RenderingInstanceData>());
                                }
                            }
                        }
                    }
                }

                for (int rootIndex = 0; rootIndex < editorGraphics_CellInstancedData.Count; rootIndex++)
                {
                    Vector3 min = Vector3.positiveInfinity;
                    Vector3 max = Vector3.negativeInfinity;

                    // Iterate through each point to find the min and max
                    for (int i = 0; i < editorGraphics_CellInstancedData[rootIndex].Count; i++)
                    {
                        min = Vector3.Min(min, editorGraphics_CellInstancedData[rootIndex][i].objectToWorld.GetPosition());
                        max = Vector3.Max(max, editorGraphics_CellInstancedData[rootIndex][i].objectToWorld.GetPosition());
                    }

                    // Calculate the center and size of the bounds
                    Vector3 center = (min + max) / 2f;
                    Vector3 size = max - min;

                    editorGraphics_CellBoundsData.Add(new Bounds(center, size));
                }

                if (!wasTilemapLoaded)
                {
                    thisTilemap.UnloadTilemapFromMemory();
                }
            }

            public Material placeTilesMaterial;
            public Mesh placeTilesMesh;
            private List<RenderingInstanceData> placeTilesInstancedData = new List<RenderingInstanceData>();
            private void EditorGraphics_PlaceTiles_Calculate()
            {
                if (isErasing)
                {
                    placeTilesMaterial.color = new Color(1f, 0f, 0f, 1f);
                }
                else
                {
                    placeTilesMaterial.color = new Color(0f, 1f, 0.25f, 1f);
                }

                RenderingInstanceData newInstance;

                for (int i = 0; i < paintingPositions.Count; i++)
                {
                    newInstance = new RenderingInstanceData();
                    newInstance.objectToWorld = Matrix4x4.TRS(paintingPositions[i], Quaternion.identity, thisTilemap.cellSize * 1.01f);
                    newInstance.renderingLayerMask = 1u;
                    placeTilesInstancedData.Add(newInstance);

                    if (placeTilesInstancedData.Count > 1000)
                    {
                        EditorGraphics_PlaceTiles_Draw();
                    }
                }

                if (placeTilesInstancedData.Count > 0)
                {
                    EditorGraphics_PlaceTiles_Draw();
                }
            }
            private void EditorGraphics_PlaceTiles_Draw()
            {
                if (placeTilesInstancedData.Count > 0)
                {
                    RenderParams placeTileRenderParams = new RenderParams(placeTilesMaterial);
                    Graphics.RenderMeshInstanced(placeTileRenderParams, placeTilesMesh, 0, placeTilesInstancedData);
                    placeTilesInstancedData.Clear();
                }
            }

            // EDITOR GRAPHICS
            public Material editorArrowMaterial;

            // GRID DRAWING
            public Material blueprintCellMaterial;
            public Material blueprintChunkMaterial;
            public Mesh editorGraphicsMesh;
            private List<List<RenderingInstanceData>> editorGraphics_CellInstancedData = new List<List<RenderingInstanceData>>();
            private List<Bounds> editorGraphics_CellBoundsData = new List<Bounds>();

            private List<List<RenderingInstanceData>> editorGraphics_ChunkInstancedData = new List<List<RenderingInstanceData>>();

            private void EditorGraphics_DrawBlueprint()
            {
                
                // Check if the grid should be shown, return early if not
                if (!((showGridWhenSelected && isSelectedInEditor) || alwaysShowGrid))
                {
                    return;
                }

                // Cache render parameters outside the loop to avoid recreating them
                var chunkRenderParams = new RenderParams(blueprintChunkMaterial);
                var cellRenderParams = new RenderParams(blueprintCellMaterial);

                // Because Unity sucks, it is necessary to set the target camera. Unity 6 introduced some heavy performance issues that weren't a problem before.
                chunkRenderParams.camera = UnityEditor.SceneView.lastActiveSceneView.camera;
                cellRenderParams.camera = UnityEditor.SceneView.lastActiveSceneView.camera;

                // Batching the chunk rendering
                for (int chunkInstanceIndex = 0; chunkInstanceIndex < editorGraphics_ChunkInstancedData.Count; chunkInstanceIndex++)
                {
                    // Skip empty batches
                    if (editorGraphics_ChunkInstancedData[chunkInstanceIndex].Count == 0)
                    {
                        continue;
                    }

                    // Render the chunks in batches
                    Graphics.RenderMeshInstanced(chunkRenderParams, editorGraphicsMesh, 0, editorGraphics_ChunkInstancedData[chunkInstanceIndex]);
                }

                // Batching the cell rendering
                for (int cellInstanceIndex = 0; cellInstanceIndex < editorGraphics_CellInstancedData.Count; cellInstanceIndex++)
                {
                    // Skip empty batches
                    if (editorGraphics_CellInstancedData[cellInstanceIndex].Count == 0)
                    {
                        continue;
                    }

                    // Render the cells in batches
                    cellRenderParams.worldBounds = editorGraphics_CellBoundsData[cellInstanceIndex];
                    Graphics.RenderMeshInstanced(cellRenderParams, editorGraphicsMesh, 0, editorGraphics_CellInstancedData[cellInstanceIndex]);
                }
            }
#endif

            private void OnDestroy()
            {
                for (int i = 0; i < 1000; i++)
                {
                    Transform obj = transform.Find("TilemapDataMaster - DO NOT DELETE");

                    if (obj != null)
                    {
                        DestroyImmediate(obj.gameObject);
                    }
                    else
                    {
                        break;
                    }
                }
            }
        }

        public static class MAPGrid_HelperFunctions
        {
            public static List<Vector3> BresenhamLine3D(Vector3 positionA, Vector3 positionB, Vector3 cellSize)
            {
                List<Vector3> ListOfPoints = new List<Vector3>();
                ListOfPoints.Add(positionA);
                int x0 = (int)(positionA.x / cellSize.x);
                int y0 = (int)(positionA.y / cellSize.y);
                int z0 = (int)(positionA.z / cellSize.z);
                int x1 = (int)(positionB.x / cellSize.x);
                int y1 = (int)(positionB.y / cellSize.y);
                int z1 = (int)(positionB.z / cellSize.z);
                int dx = Math.Abs(x1 - x0);
                int dy = Math.Abs(y1 - y0);
                int dz = Math.Abs(z1 - z0);
                int xs;
                int ys;
                int zs;

                if (x1 > x0)
                {
                    xs = 1;
                }
                else
                {
                    xs = -1;
                }

                if (y1 > y0)
                {
                    ys = 1;
                }
                else
                {
                    ys = -1;
                }

                if (z1 > z0)
                {
                    zs = 1;
                }
                else
                {
                    zs = -1;
                }

                // Driving axis is X-axis"
                if (dx >= dy && dx >= dz)
                {
                    int p1 = 2 * dy - dx;
                    int p2 = 2 * dz - dx;
                    while (x0 != x1)
                    {
                        x0 += xs;
                        if (p1 >= 0)
                        {
                            y0 += ys;
                            p1 -= 2 * dx;
                        }
                        if (p2 >= 0)
                        {
                            z0 += zs;
                            p2 -= 2 * dx;
                        }
                        p1 += 2 * dy;
                        p2 += 2 * dz;
                        ListOfPoints.Add(new Vector3(x0 * cellSize.x, y0 * cellSize.y, z0 * cellSize.z));
                    }

                    // Driving axis is Y-axis"
                }
                else if (dy >= dx && dy >= dz)
                {
                    int p1 = 2 * dx - dy;
                    int p2 = 2 * dz - dy;
                    while (y0 != y1)
                    {
                        y0 += ys;
                        if (p1 >= 0)
                        {
                            x0 += xs;
                            p1 -= 2 * dy;
                        }
                        if (p2 >= 0)
                        {
                            z0 += zs;
                            p2 -= 2 * dy;
                        }
                        p1 += 2 * dx;
                        p2 += 2 * dz;
                        ListOfPoints.Add(new Vector3(x0 * cellSize.x, y0 * cellSize.y, z0 * cellSize.z));
                    }

                    // Driving axis is Z-axis"
                }
                else
                {
                    int p1 = 2 * dy - dz;
                    int p2 = 2 * dx - dz;
                    while (z0 != z1)
                    {
                        z0 += zs;
                        if (p1 >= 0)
                        {
                            y0 += ys;
                            p1 -= 2 * dz;
                        }
                        if (p2 >= 0)
                        {
                            x0 += xs;
                            p2 -= 2 * dz;
                        }
                        p1 += 2 * dy;
                        p2 += 2 * dx;
                        ListOfPoints.Add(new Vector3(x0 * cellSize.x, y0 * cellSize.y, z0 * cellSize.z));
                    }
                }
                return ListOfPoints;
            }

            public static Vector3 GetNearestWorldAxisFromDirection(Vector3 inputDir)
            {
                float dotX = Vector3.Dot(inputDir, Vector3.right);
                float dotY = Vector3.Dot(inputDir, Vector3.up);
                float dotZ = Vector3.Dot(inputDir, Vector3.forward);

                float absDotX = Mathf.Abs(dotX);
                float absDotY = Mathf.Abs(dotY);
                float absDotZ = Mathf.Abs(dotZ);

                if (absDotX > absDotY && absDotX > absDotZ) // right
                {
                    return dotX.SignOf() * Vector3.right;
                }
                else if (absDotY > absDotX && absDotY > absDotZ) // up
                {
                    return dotY.SignOf() * Vector3.up;
                }
                else if (absDotZ > absDotX && absDotZ > absDotY) // forward
                {
                    return dotZ.SignOf() * Vector3.forward;
                }

                return Vector3.zero;
            }
        }
    }
}