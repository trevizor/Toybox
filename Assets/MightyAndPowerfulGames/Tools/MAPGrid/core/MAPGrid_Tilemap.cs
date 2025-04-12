using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using Unity.Jobs;
using Unity.Burst;
using Unity.Collections;
using ReadOnlyAttribute = Unity.Collections.ReadOnlyAttribute;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine.Rendering;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        #region TILEMAP CLASS
        [System.Serializable]
        public class MAPGrid_Tilemap
        {
            [SerializeField]
            public bool isInitialized = false;

            [Header("GRID SETTINGS:")]
            [HideInInspector]
            public Vector3 cellSize = new Vector3(1f, 0.75f, 1f);
            [HideInInspector]
            public Vector3Int gridSizeInTiles = new Vector3Int(0, 0, 0);
            [HideInInspector]
            public Vector3Int gridSizeInChunks = new Vector3Int(4, 4, 4);
            [HideInInspector]
            public Vector3Int chunkSize = new Vector3Int(20, 20, 20);
            [HideInInspector]
            public Vector3 scaledChunkSize;
            [HideInInspector]
            public Vector3 chunkSearchOffset;

            [SerializeField]
            public Transform mainTransform;
            [SerializeField]
            public Vector3 chunkmapPosition;
            [SerializeField]
            public float baseYPosition = 0f;

            // Tilemap 
            [NonSerialized]
            public MAPGrid_TilemapChunk[,,] chunkMap = new MAPGrid_TilemapChunk[1, 1, 1];
            [SerializeField]
            public Vector3Int serializableChunkMapSize;

            private List<Vector3Int> pendingChunksToUpdate = new List<Vector3Int>();

            [SerializeField]
            public Transform chunkDataHolderParent;
            [NonSerialized]
            public List<MAPGrid_ChunkSavedDataHolder> chunkSavedDataHolders = new List<MAPGrid_ChunkSavedDataHolder>();
#if UNITY_EDITOR
            [NonSerialized]
            private List<UnityEditor.SerializedObject> chunkSavedDataSerializedObjects = new List<UnityEditor.SerializedObject>();
#endif

            public bool ForcePlaceTile(Vector3 worldPosition, Vector3 customRotation, Transform tilemapTransform, int indexOfTileset, int indexOfTileInTileset, MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct customAttributes, MAPGrid_TilesetPalette_ScriptableObject theTilePalette, out MAPGrid_PlacedTile theTile, bool solveTilesRules = true, bool rebuildChunk = false)
            {
                theTile = null;

                MAPGrid_PlacedTile theTileWereEditing = null;

                if (!TryGetTileByPosition(worldPosition, out MAPGrid_PlacedTile tempTile) && tempTile == null)
                {
                    if (TryGetChunkByPosition(worldPosition, out MAPGrid_TilemapChunk theChunk, out Vector3Int usedIndex))
                    {
                        theTileWereEditing = theChunk.CreateTileAtPosition(worldPosition, this);
                    }
                }

                if (theTileWereEditing != null || TryGetTileByPosition(worldPosition, out theTileWereEditing))
                {
                    MAPGrid_TilemapChunk thisChunk = chunkMap[theTileWereEditing.indexInChunkMap.x, theTileWereEditing.indexInChunkMap.y, theTileWereEditing.indexInChunkMap.z];

                    if (thisChunk != null && !theTileWereEditing.isFull)
                    {
                        theTileWereEditing.isFull = true;

                        theTileWereEditing.indexOfTileset = indexOfTileset;
                        theTileWereEditing.indexOfTileInTileset = indexOfTileInTileset;

                        theTileWereEditing.indexOfRuleSubTile = -1;
                        theTileWereEditing.indexOfRuleState = -1;

                        theTileWereEditing.customAttributes = customAttributes;

                        theTileWereEditing.meshRotation = Vector3.zero;
                        theTileWereEditing.customTileRotation = customRotation;
                        theTileWereEditing.usedRuleRotation = Vector3.zero;

                        // Add it to the chunk, and rebuild.
                        thisChunk.placedTilesInChunk.Add(theTileWereEditing.indexInChunk);

                        // BITMASK CODE
                        //List<MAPGrid_PlacedTile> allConnectedTilesOfSameType = new List<MAPGrid_PlacedTile>();
                        //GetAllConnectedTilesOfSameType(new List<MAPGrid_PlacedTile>(1) { theTileWereEditing }, ref allConnectedTilesOfSameType, true);

                        if (solveTilesRules)
                        {
                            SolveRuleTileGroup(theTileWereEditing, theTilePalette, rebuildChunk, tilemapTransform);
                        }

                        if (rebuildChunk)
                        {
                            bool shouldSaveChunk = thisChunk.hasChanged;
                            thisChunk.UpdateChunk(tilemapTransform, this, theTilePalette);
                            if (shouldSaveChunk)
                            {
                                TrySaveChunk(thisChunk);
                            }
                        }
                        else
                        {
                            TryAddChunkToPendingList(thisChunk.indexInChunkMap);
                        }

                        theTile = theTileWereEditing;

                        return true;
                    }
                }

                return false;
            }

            public bool TryPlaceTile(Vector3 worldPosition, Vector3 customRotation, Transform tilemapTransform, int indexOfTileset, int indexOfTileInTileset, MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct customAttributes, MAPGrid_TilesetPalette_ScriptableObject theTilePalette, out MAPGrid_PlacedTile theTile, bool solveTilesRules = true, bool rebuildChunk = false)
            {
                theTile = null;

                MAPGrid_TileDefinition thisTileDef = theTilePalette.TryGetTileDefinition(indexOfTileset, indexOfTileInTileset);

                if (thisTileDef == null)
                {
                    return false;
                }

                /*
                // Initial randomizer logic
                RandomizerGate[] randomizerGates = thisTileDef.randomizerGates;

                bool randomizerGatePasses = true;

                for (int gateIndex = 0; gateIndex < randomizerGates.Length; gateIndex++)
                {
                    if (!randomizerGates[gateIndex].DoesPass(worldPosition))
                    {
                        randomizerGatePasses = false;
                        break;
                    }
                }
                */

                // Create the Tile if missing
                if (!TryGetTileByPosition(worldPosition, out MAPGrid_PlacedTile tempTile) && tempTile == null)
                {
                    if (TryGetChunkByPosition(worldPosition, out MAPGrid_TilemapChunk theChunk, out Vector3Int usedIndex))
                    {
                        theChunk.CreateTileAtPosition(worldPosition, this);
                    }
                }

                // Tile Layer Mask Check
                bool tileLayerMaskPasses = false;

                if (TryGetTileByPosition(worldPosition, out tempTile))
                {
                    Vector3 downPos = tempTile.worldPosition;
                    downPos.y -= cellSize.y;

                    bool isTileBelow = TryGetTileByPosition(downPos, out tempTile) && tempTile.isFull;

                    if (isTileBelow)
                    {
                        if (MAPGrid_TileDefinition.DoesTileLayerShareFlag(thisTileDef.tilePlacementMask, tempTile.GetRuleTileLayer(theTilePalette)) || thisTileDef.tilePlacementMask == MAPGrid_TileDefinition.RuleTileLayer.Any)
                        {
                            tileLayerMaskPasses = true;
                        }
                    }
                    else if (thisTileDef.tilePlacementMask == MAPGrid_TileDefinition.RuleTileLayer.None || thisTileDef.tilePlacementMask == MAPGrid_TileDefinition.RuleTileLayer.Any)
                    {
                        tileLayerMaskPasses = true;
                    }
                }

                if (tileLayerMaskPasses)
                {
                    rebuildChunk = false; //only builds when forced
                    return ForcePlaceTile(worldPosition, customRotation, tilemapTransform, indexOfTileset, indexOfTileInTileset, customAttributes, theTilePalette, out theTile, solveTilesRules, rebuildChunk);
                }

                return false;
            }

            public bool TrySetTileAttributes(Vector3 worldPosition, MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct newAttributes, Transform tilemapTransform, MAPGrid_TilesetPalette_ScriptableObject theTilePalette, out MAPGrid_PlacedTile theTile, bool rebuildChunk = false)
            {
                theTile = null;

                if (TryGetTileByPosition(worldPosition, out MAPGrid_PlacedTile theTileWereEditing))
                {
                    MAPGrid_TilemapChunk thisChunk = chunkMap[theTileWereEditing.indexInChunkMap.x, theTileWereEditing.indexInChunkMap.y, theTileWereEditing.indexInChunkMap.z];

                    if (thisChunk != null && theTileWereEditing.isFull)
                    {
                        theTileWereEditing.customAttributes = newAttributes;

                        // Add it to the chunk, and rebuild.
                        thisChunk.placedTilesInChunk.Add(theTileWereEditing.indexInChunk);

                        SolveRuleTileGroup(theTileWereEditing, theTilePalette, rebuildChunk, tilemapTransform);

                        if (rebuildChunk)
                        {
                            bool shouldSaveChunk = thisChunk.hasChanged;
                            thisChunk.UpdateChunk(tilemapTransform, this, theTilePalette);
                            if (shouldSaveChunk)
                            {
                                TrySaveChunk(thisChunk);
                            }
                        }
                        else
                        {
                            TryAddChunkToPendingList(thisChunk.indexInChunkMap);
                        }

                        theTile = theTileWereEditing;
                    }
                }

                return false;
            }

            public bool TryRemoveTileByWorldPosition(Transform tilemapTransform, Vector3 worldPosition, MAPGrid_TilesetPalette_ScriptableObject theTilePalette, out MAPGrid_PlacedTile theTile, bool solveTilesRules, bool rebuildChunk = false)
            {
                theTile = null;

                if (TryGetTileByPosition(worldPosition, out MAPGrid_PlacedTile theTileWereEditing))
                {
                    if (TryRemoveTile(tilemapTransform.parent, theTileWereEditing, theTilePalette, solveTilesRules, rebuildChunk))
                    {
                        theTile = theTileWereEditing;
                        return true;
                    }
                }

                return false;
            }

            public bool TryRemoveTile(Transform tilemapTransform, MAPGrid_PlacedTile theTileWereEditing, MAPGrid_TilesetPalette_ScriptableObject theTilePalette, bool solveTilesRules, bool rebuildChunk = false)
            {
                if (theTileWereEditing.isFull)
                {
                    theTileWereEditing.isFull = false;
                    theTileWereEditing.isOccluded = false;

                    theTileWereEditing.indexOfRuleSubTile = -1;
                    theTileWereEditing.indexOfRuleState = -1;

                    theTileWereEditing.meshOffset = Vector3.zero;
                    theTileWereEditing.meshRotation = Vector3.zero;
                    theTileWereEditing.customTileRotation = Vector3.zero;
                    theTileWereEditing.usedRuleRotation = Vector3.zero;

                    // Remove it from the chunk, and rebuild.
                    MAPGrid_TilemapChunk thisChunk = chunkMap[theTileWereEditing.indexInChunkMap.x, theTileWereEditing.indexInChunkMap.y, theTileWereEditing.indexInChunkMap.z];

                    thisChunk.UpdatePrefabInstance(theTileWereEditing.indexInChunk, theTilePalette);

                    thisChunk.placedTilesInChunk.Remove(theTileWereEditing.indexInChunk);

                    if (solveTilesRules)
                    {
                        SolveRuleTileGroup(theTileWereEditing, theTilePalette, rebuildChunk, tilemapTransform);
                    }

                    thisChunk.DestroyTileAtIndex(theTileWereEditing.indexInChunk);

                    if (rebuildChunk)
                    {
                        bool shouldSaveChunk = thisChunk.hasChanged;
                        thisChunk.UpdateChunk(tilemapTransform, this, theTilePalette);
                        if (shouldSaveChunk)
                        {
                            TrySaveChunk(thisChunk);
                        }
                    }
                    else
                    {
                        TryAddChunkToPendingList(thisChunk.indexInChunkMap);
                    }

                    return true;
                }

                return false;
            }

            public void TryAddChunkToPendingList(Vector3Int indexOfChunkToAdd)
            {
                if (!pendingChunksToUpdate.Contains(indexOfChunkToAdd))
                {
                    pendingChunksToUpdate.Add(indexOfChunkToAdd);
                }
            }

            public void RebuildSingleChunk(Vector3Int indexOfChunk, MAPGrid_TilesetPalette_ScriptableObject currentTilesetPalette)
            {
                MAPGrid_TilemapChunk thisChunk = chunkMap[indexOfChunk.x, indexOfChunk.y, indexOfChunk.z];
#if UNITY_EDITOR
                float progressBarValue = 0f;
                float progressBarIncrement = 0f;
                progressBarIncrement = 1f / (thisChunk.tileGrid.GetLength(0) * thisChunk.tileGrid.GetLength(1) * thisChunk.tileGrid.GetLength(2));
#endif
                if (thisChunk.isFull)
                {
                    for (int tileX = 0; tileX < thisChunk.tileGrid.GetLength(0); tileX++)
                    {
                        for (int tileY = 0; tileY < thisChunk.tileGrid.GetLength(1); tileY++)
                        {
                            for (int tileZ = 0; tileZ < thisChunk.tileGrid.GetLength(2); tileZ++)
                            {
#if UNITY_EDITOR
                                UnityEditor.EditorUtility.DisplayProgressBar("Rebuilding Chunk", "Solving Rule Tiles", progressBarValue);
                                progressBarValue += progressBarIncrement;
#endif
                                MAPGrid_PlacedTile thisTile = thisChunk.tileGrid[tileX, tileY, tileZ];
                                if (thisTile != null)
                                {
                                    SolveIndiviudualRuleTile(thisChunk.tileGrid[tileX, tileY, tileZ], currentTilesetPalette);
                                }
                            }
                        }
                    }
                }
#if UNITY_EDITOR
                UnityEditor.EditorUtility.ClearProgressBar();
#endif
            }

            public void RebuildPendingChunks(Transform tilemapTransform, MAPGrid_TilesetPalette_ScriptableObject thePalette)
            {
                for (int chunkIndex = pendingChunksToUpdate.Count - 1; chunkIndex >= 0; chunkIndex--)
                {
                    chunkMap[pendingChunksToUpdate[chunkIndex].x, pendingChunksToUpdate[chunkIndex].y, pendingChunksToUpdate[chunkIndex].z].UpdateChunk(tilemapTransform, this, thePalette);
                    TrySaveChunk(chunkMap[pendingChunksToUpdate[chunkIndex].x, pendingChunksToUpdate[chunkIndex].y, pendingChunksToUpdate[chunkIndex].z]);
                }

                pendingChunksToUpdate.Clear();
            }


            public IEnumerator RebuildPendingChunksAsync(Transform tilemapTransform, MAPGrid_TilesetPalette_ScriptableObject thePalette)
            {
                for (int chunkIndex = pendingChunksToUpdate.Count - 1; chunkIndex >= 0; chunkIndex--)
                {
                    if (chunkIndex <= pendingChunksToUpdate.Count - 1 && chunkIndex >= 0 && chunkMap.IsIndexValid(pendingChunksToUpdate[chunkIndex]))
                    {
                        chunkMap[pendingChunksToUpdate[chunkIndex].x, pendingChunksToUpdate[chunkIndex].y, pendingChunksToUpdate[chunkIndex].z].UpdateChunk(tilemapTransform, this, thePalette);
                        TrySaveChunk(chunkMap[pendingChunksToUpdate[chunkIndex].x, pendingChunksToUpdate[chunkIndex].y, pendingChunksToUpdate[chunkIndex].z]);
                        yield return null;
                    }
                }

                pendingChunksToUpdate.Clear();
            }

            public void RebuildAllChunks(Transform tilemapTransform, MAPGrid_Tilemap theTilemap, MAPGrid_TilesetPalette_ScriptableObject thePalette, bool showProgressBarInEditor)
            {
#if UNITY_EDITOR
                float progressBarValue = 0f;
                float progressBarIncrement = 0f;
                if (showProgressBarInEditor)
                {
                    progressBarIncrement = 1f / (chunkMap.GetLength(0) * chunkMap.GetLength(1) * chunkMap.GetLength(2));
                }
#endif
                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            if (showProgressBarInEditor)
                            {
                                UnityEditor.EditorUtility.DisplayProgressBar("Building Terrain", "Building Mesh", progressBarValue);
                                progressBarValue += progressBarIncrement;
                            }
#endif
                            bool shouldSaveChunk = chunkMap[chunkX, chunkY, chunkZ].hasChanged;
                            chunkMap[chunkX, chunkY, chunkZ].UpdateChunk(tilemapTransform, theTilemap, thePalette);
                            if (shouldSaveChunk)
                            {
                                TrySaveChunk(chunkMap[chunkX, chunkY, chunkZ]);
                            }
                        }
                    }
                }

                pendingChunksToUpdate.Clear();

#if UNITY_EDITOR
                if (showProgressBarInEditor)
                {
                    UnityEditor.EditorUtility.ClearProgressBar();
                }
#endif
            }


            public IEnumerator RebuildAllChunksAsync(Transform tilemapTransform, MAPGrid_Tilemap theTilemap, MAPGrid_TilesetPalette_ScriptableObject thePalette)
            {
                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
                            bool shouldSaveChunk = chunkMap[chunkX, chunkY, chunkZ].hasChanged;
                            chunkMap[chunkX, chunkY, chunkZ].UpdateChunk(tilemapTransform, theTilemap, thePalette);
                            if (shouldSaveChunk)
                            {
                                TrySaveChunk(chunkMap[chunkX, chunkY, chunkZ]);
                            }
                            yield return null;
                        }
                    }
                }

                pendingChunksToUpdate.Clear();
            }

            public void SolveAllRuleTiles(MAPGrid_TilesetPalette_ScriptableObject theCurrentTilesetPalette, bool showProgressBarInEditor)
            {
#if UNITY_EDITOR
                float progressBarValue = 0f;
                float progressBarIncrement = 0f;
                if (showProgressBarInEditor)
                {
                    progressBarIncrement = 1f / (chunkMap.GetLength(0) * chunkMap.GetLength(1) * chunkMap.GetLength(2));
                }
#endif

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            if (showProgressBarInEditor)
                            {
                                UnityEditor.EditorUtility.DisplayProgressBar("Building Terrain", "Solving Rule Tiles", progressBarValue);
                                progressBarValue += progressBarIncrement;
                            }
#endif
                            MAPGrid_TilemapChunk thisChunk = chunkMap[chunkX, chunkY, chunkZ];

                            if (thisChunk.isFull)
                            {
                                for (int tileX = 0; tileX < thisChunk.tileGrid.GetLength(0); tileX++)
                                {
                                    for (int tileY = 0; tileY < thisChunk.tileGrid.GetLength(1); tileY++)
                                    {
                                        for (int tileZ = 0; tileZ < thisChunk.tileGrid.GetLength(2); tileZ++)
                                        {
                                            MAPGrid_PlacedTile thisTile = thisChunk.tileGrid[tileX, tileY, tileZ];
                                            if (thisTile != null)
                                            {
                                                SolveIndiviudualRuleTile(thisTile, theCurrentTilesetPalette);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
#if UNITY_EDITOR
                if (showProgressBarInEditor)
                {
                    UnityEditor.EditorUtility.ClearProgressBar();
                }
#endif
            }

            public void RebuildTilemap(Transform tilemapTransform, MAPGrid_TilesetPalette_ScriptableObject theCurrentTilesetPalette, bool solveRuleTiles, bool showProgressBarInEditor)
            {
                if (solveRuleTiles)
                {
                    SolveAllRuleTiles(theCurrentTilesetPalette, showProgressBarInEditor);
                }

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
                            MAPGrid_TilemapChunk thisChunk = chunkMap[chunkX, chunkY, chunkZ];

                            if (!solveRuleTiles)
                            {
                                thisChunk.hasChanged = true;
                            }
                        }
                    }
                }

                // Rebuild every chunk.
                RebuildAllChunks(tilemapTransform, this, theCurrentTilesetPalette, showProgressBarInEditor);
            }

            public void RemoveOccludedTilesAndRebuild(Transform tilemapTransform, MAPGrid_TilesetPalette_ScriptableObject theCurrentTilesetPalette, bool async)
            {
                SolveAllRuleTiles(theCurrentTilesetPalette, true);

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
                            if (chunkMap[chunkX, chunkY, chunkZ].TryRemoveOccludedTiles())
                            {
                                TryAddChunkToPendingList(new Vector3Int(chunkX, chunkY, chunkZ));
                            }
                        }
                    }
                }

                if (async)
                {
                    RebuildPendingChunksAsync(tilemapTransform, theCurrentTilesetPalette);
                }
                else
                {
                    RebuildPendingChunks(tilemapTransform, theCurrentTilesetPalette);
                }
            }

            private void GetAllConnectedTilesOfSameType(List<MAPGrid_PlacedTile> checkTheseTiles, ref List<MAPGrid_PlacedTile> allConnectedTiles, bool ignoreOccludedTiles)
            {
                MAPGrid_PlacedTile currentTile;
                MAPGrid_PlacedTile currentNeighbor;

                List<MAPGrid_PlacedTile> checkTheseNext = new List<MAPGrid_PlacedTile>();

                for (int i = 0; i < checkTheseTiles.Count; i++)
                {
                    currentTile = checkTheseTiles[i];

                    MAPGrid_PlacedTile[] neighbors = MAPGrid_TileDefinition.TileRelation.GetNeighboringTiles_0_Degrees_Y(this, currentTile);

                    for (int neighborI = 0; neighborI < neighbors.Length; neighborI++)
                    {
                        // If it's not diagonal...
                        if (neighborI != 0 && neighborI != 2 && neighborI != 6 && neighborI != 8 &&
                            neighborI != 9 && neighborI != 11 && neighborI != 15 && neighborI != 17 &&
                            neighborI != 18 && neighborI != 20 && neighborI != 24 && neighborI != 26)
                        {
                            currentNeighbor = neighbors[neighborI];

                            // ...and it's the same type of tile, and we haven't already checked it.
                            if (currentNeighbor != null && currentNeighbor.isFull && !(currentNeighbor.isOccluded && ignoreOccludedTiles) && !allConnectedTiles.Contains(currentNeighbor) && currentTile.indexOfTileset == currentNeighbor.indexOfTileset && currentTile.indexOfTileInTileset == currentNeighbor.indexOfTileInTileset)
                            {
                                checkTheseNext.Add(currentNeighbor);
                                allConnectedTiles.Add(currentNeighbor);
                            }
                        }
                    }
                }

                if (checkTheseNext.Count > 0)
                {
                    GetAllConnectedTilesOfSameType(checkTheseNext, ref allConnectedTiles, ignoreOccludedTiles);
                }
            }

            /// <summary>
            /// Solve a rule tile and all it's neighbors. Takes a Tile, The Current Palette, Whether or not the chunk(s) should be rebuilt, and the Transform holding the tilemap chunks.
            /// </summary>
            /// <param name="theCenterTile"></param>
            /// <param name="currentTilePalette"></param>
            /// <param name="rebuildChunks"></param>
            /// <param name="tilemapTransform"></param>
            public void SolveRuleTileGroup(MAPGrid_PlacedTile theCenterTile, MAPGrid_TilesetPalette_ScriptableObject currentTilePalette, bool rebuildChunks, Transform tilemapTransform, List<MAPGrid_PlacedTile.ChunkmapTileIndex> recursionIgnoreTheseTiles = null)
            {
                if (recursionIgnoreTheseTiles == null)
                {
                    recursionIgnoreTheseTiles = new List<MAPGrid_PlacedTile.ChunkmapTileIndex>();
                }

                recursionIgnoreTheseTiles.Add(theCenterTile.GetFullTilemapIndex());

                SolveIndiviudualRuleTile(theCenterTile, currentTilePalette);

                MAPGrid_PlacedTile[] neighborTiles = MAPGrid_TileDefinition.TileRelation.GetNeighboringTiles_0_Degrees_Y(this, theCenterTile);
                List<MAPGrid_PlacedTile> resolveTiles = new List<MAPGrid_PlacedTile>();

                // Solve neighbors once
                MAPGrid_PlacedTile currentNeighbor;
                for (int currentNeighborIndex = 0; currentNeighborIndex < neighborTiles.Length; currentNeighborIndex++)
                {
                    currentNeighbor = neighborTiles[currentNeighborIndex];

                    if (currentNeighbor != null && currentNeighbor.isFull)
                    {
                        MAPGrid_TileDefinition.RuleTileLayer prevLayer = currentNeighbor.GetRuleTileLayer(currentTilePalette);

                        SolveIndiviudualRuleTile(currentNeighbor, currentTilePalette);

                        if (prevLayer != currentNeighbor.GetRuleTileLayer(currentTilePalette) && !recursionIgnoreTheseTiles.Contains(currentNeighbor.GetFullTilemapIndex()))
                        {
                            resolveTiles.Add(currentNeighbor);
                        }
                    }
                }

                // For every tile that has changed something vital to the surrounding tiles, solve it and it's neighbors.
                for (int resolveIndex = 0; resolveIndex < resolveTiles.Count; resolveIndex++)
                {
                    if (!recursionIgnoreTheseTiles.Contains(resolveTiles[resolveIndex].GetFullTilemapIndex()))
                    {
                        SolveRuleTileGroup(resolveTiles[resolveIndex], currentTilePalette, false, tilemapTransform, recursionIgnoreTheseTiles);
                    }
                }

                // Better call Solve!
                SolveIndiviudualRuleTile(theCenterTile, currentTilePalette);

                if (rebuildChunks)
                {
                    List<Vector3Int> rebuiltChunks = new List<Vector3Int>();

                    for (int currentNeighborIndex = 0; currentNeighborIndex < neighborTiles.Length; currentNeighborIndex++)
                    {
                        currentNeighbor = neighborTiles[currentNeighborIndex];

                        if (currentNeighbor != null)
                        {
                            if (!rebuiltChunks.Contains(currentNeighbor.indexInChunkMap))
                            {
                                rebuiltChunks.Add(currentNeighbor.indexInChunkMap);
                                chunkMap[currentNeighbor.indexInChunkMap.x, currentNeighbor.indexInChunkMap.y, currentNeighbor.indexInChunkMap.z].UpdateChunk(tilemapTransform, this, currentTilePalette);
                            }
                        }
                    }
                }
            }
            /// <summary>
            /// Solve an Individual Rule Tile. Takes a Tile, the Current Palette, whether or not we should use a Virtual set of Neighbors (optional), and the list of Virtual Neighbors (optional).
            /// </summary>
            /// <param name="theTileToEdit"></param>
            /// <param name="theTilePalette"></param>
            /// <param name="useVirtualNeighbors"></param>
            /// <param name="virtualNeighbors"></param>
            public void SolveIndiviudualRuleTile(MAPGrid_PlacedTile theTileToEdit, MAPGrid_TilesetPalette_ScriptableObject theTilePalette, bool useVirtualNeighbors = false, MAPGrid_PlacedTile[] virtualNeighbors = null)
            {
                MAPGrid_TileDefinition theRuleTileToReference = theTileToEdit.GetTileDefinition(theTilePalette);

                if (theRuleTileToReference == null)
                {
                    return;
                }

                // THIS SHOULD HAPPEN BEFORE WE CHECK IF THE TILE IS ALREADY FULL, BECAUSE WE MAY HAVE REMOVED A TILE!
                if (!useVirtualNeighbors)
                {
                    chunkMap[theTileToEdit.indexInChunkMap.x, theTileToEdit.indexInChunkMap.y, theTileToEdit.indexInChunkMap.z].hasChanged = true;
                    chunkMap[theTileToEdit.indexInChunkMap.x, theTileToEdit.indexInChunkMap.y, theTileToEdit.indexInChunkMap.z].TryCalculateNeighboringTiles(this);
                    TryAddChunkToPendingList(theTileToEdit.indexInChunkMap);
                }

                // This should happen AFTER adding the chunk to the pending list because we may have removed a tile.
                if (!theTileToEdit.isFull)
                {
                    return;
                }

                MAPGrid_PlacedTile[] neighborPositions_0_Degrees = virtualNeighbors;

                if (!useVirtualNeighbors)
                {
                    neighborPositions_0_Degrees = MAPGrid_TileDefinition.TileRelation.GetNeighboringTiles_0_Degrees_Y(this, theTileToEdit);
                }

                // Occlusion of individual tiles
                int occluderCount = 0;

                if (theTileToEdit.GetCanBeOccluded(theTilePalette))
                {
                    MAPGrid_PlacedTile currentNeighbor;
                    for (int currentNeighborIndex = 0; currentNeighborIndex < neighborPositions_0_Degrees.Length; currentNeighborIndex++)
                    {
                        currentNeighbor = neighborPositions_0_Degrees[currentNeighborIndex];

                        if (currentNeighbor != null && currentNeighbor.isFull && currentNeighbor.GetIsOccluder(theTilePalette))
                        {
                            occluderCount++;
                        }
                    }
                }

                // If the tile is surrounded by occluders, this tile must be occluded.
                theTileToEdit.isOccluded = occluderCount >= 27;

                if (theTileToEdit.isOccluded)
                {
                    return;
                }

                // Set the default values for the tile

                int previousTileID = theTileToEdit.indexOfRuleSubTile + theTileToEdit.indexOfRuleState;

                Vector3 tempRotation = theRuleTileToReference.meshConfig.additionalMeshRotation;
                Vector3 tempOffset = theRuleTileToReference.meshConfig.meshOffset;
                Vector3 tempScale = theRuleTileToReference.customMeshScale;

                bool ruleSucceeded = false;

                MAPGrid_TileDefinition.TileRuleConfig currentRule;
                MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock currentVariation;
                for (int indexOfRuleIndex = 0; indexOfRuleIndex < theRuleTileToReference.ruleIndexList.Count; indexOfRuleIndex++)
                {
                    int i = theRuleTileToReference.ruleIndexList[indexOfRuleIndex];

                    currentRule = theRuleTileToReference.rules[i];

                    // Check if this rule passes
                    if (currentRule.DoRelationRulesPass(neighborPositions_0_Degrees, theTileToEdit, theTilePalette, currentRule.anyRotationIsEnabledForAtLeastOneRule ? Vector3.zero : theTileToEdit.meshRotation, useVirtualNeighbors, out Vector3 rotationThatSucceeded))
                    {
                        for (int variationI = 0; variationI < currentRule.tileVariations.Count; variationI++)
                        {
                            currentVariation = currentRule.tileVariations[variationI];

                            if (currentVariation.DoConditionsPass(theTileToEdit))
                            {
                                theTileToEdit.indexOfRuleSubTile = i;
                                theTileToEdit.indexOfRuleState = variationI;

                                // Add/Set rotation and offset
                                tempRotation += currentVariation.GetRotation();

                                theTileToEdit.usedRuleRotation = rotationThatSucceeded;

                                if (currentVariation.shouldOverwriteMeshOffset)
                                {
                                    tempOffset = Vector3.zero;
                                }

                                if (currentVariation.shouldOverwriteMeshScale)
                                {
                                    tempScale = Vector3.zero;
                                }

                                tempOffset += Quaternion.Euler(rotationThatSucceeded.x, rotationThatSucceeded.y, rotationThatSucceeded.z) * currentVariation.GetOffset();

                                tempScale += Quaternion.Euler(rotationThatSucceeded.x + tempRotation.x, rotationThatSucceeded.y + tempRotation.y, rotationThatSucceeded.z + tempRotation.z) * currentVariation.GetScale();

                                if (currentVariation.hasStopState)
                                {
                                    ruleSucceeded = true;
                                    break;
                                }
                            }
                        }

                        if (ruleSucceeded)
                        {
                            break;
                        }
                    }
                }

                if (!ruleSucceeded)
                {
                    theTileToEdit.indexOfRuleSubTile = -1;
                    theTileToEdit.indexOfRuleState = -1;
                }

                if (theTileToEdit.indexOfRuleState + theTileToEdit.indexOfRuleSubTile != previousTileID || Application.isEditor)
                {
                    theTileToEdit.meshRotation = tempRotation;

                    Vector3 meshOffsetToUse = Vector3.zero;
                    meshOffsetToUse.y = -0.5f * (1f - theTilePalette.tilesets[theTileToEdit.indexOfTileset].tiles[theTileToEdit.indexOfTileInTileset].customMeshScale.y);

                    meshOffsetToUse += tempOffset;

                    meshOffsetToUse = Vector3.Scale(meshOffsetToUse, cellSize);

                    theTileToEdit.meshOffset = meshOffsetToUse;

                    // If the mesh is rotated, adjust it's scale to fit in the grid cell.
                    Vector3 meshScaleToUse = Vector3.one;

                    // Scale the mesh if we are supposed to.
                    meshScaleToUse.x = theTilePalette.tilesets[theTileToEdit.indexOfTileset].tiles[theTileToEdit.indexOfTileInTileset].scaleMesh_XAxis ? cellSize.x : 1f;
                    meshScaleToUse.y = theTilePalette.tilesets[theTileToEdit.indexOfTileset].tiles[theTileToEdit.indexOfTileInTileset].scaleMesh_YAxis ? cellSize.y : 1f;
                    meshScaleToUse.z = theTilePalette.tilesets[theTileToEdit.indexOfTileset].tiles[theTileToEdit.indexOfTileInTileset].scaleMesh_ZAxis ? cellSize.z : 1f;

                    meshScaleToUse = Vector3.Scale(meshScaleToUse, tempScale);

                    theTileToEdit.meshScale = meshScaleToUse;
                }
            }

            /// <summary>
            /// Solve an individual Rule Tile using a Virtual Array of Tiles, essentially pretending that it has these neighbors. Takes A Tile, the Current Palette, and an Array of Tiles.
            /// </summary>
            /// <param name="theTileToEdit"></param>
            /// <param name="theTilePalette"></param>
            /// <param name="customNeighbors"></param>
            // Solve a Tile's rules using a set of adjacent tiles;
            public void SolveVirtualRuleTile(MAPGrid_PlacedTile theTileToEdit, MAPGrid_TilesetPalette_ScriptableObject theTilePalette, MAPGrid_PlacedTile[] customNeighbors)
            {
                SolveIndiviudualRuleTile(theTileToEdit, theTilePalette, true, customNeighbors);
            }

            private void DestroyChunkMeshes()
            {
                if (chunkMap == null)
                {
                    return;
                }

                // Destroy all the existing chunk layers in the scene
                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
                            if (chunkMap[chunkX, chunkY, chunkZ] != null)
                            {
                                chunkMap[chunkX, chunkY, chunkZ].DestroyChunkObject();
                            }
                        }
                    }
                }
            }

            public bool IsPositionAdjacentToTilemap(Vector3 worldPosition, out Vector3 adjacentChunkPosition, out Vector3 offsetFromTilemap)
            {
                TryGetChunkByPosition(worldPosition + (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtPositiveX, out Vector3Int usedChunkIndex);
                TryGetChunkByPosition(worldPosition + (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtPositiveY, out usedChunkIndex);
                TryGetChunkByPosition(worldPosition + (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtPositiveZ, out usedChunkIndex);

                TryGetChunkByPosition(worldPosition - (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtNegativeX, out usedChunkIndex);
                TryGetChunkByPosition(worldPosition - (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtNegativeY, out usedChunkIndex);
                TryGetChunkByPosition(worldPosition - (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtNegativeZ, out usedChunkIndex);

                offsetFromTilemap = Vector3.zero;
                adjacentChunkPosition = Vector3.zero;
                bool isAdjacent = false;

                // X
                if (chunkAtPositiveX != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.x -= scaledChunkSize.x;
                    adjacentChunkPosition = chunkAtPositiveX.worldPosition;
                }
                else if (chunkAtNegativeX != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.x += scaledChunkSize.x;
                    adjacentChunkPosition = chunkAtNegativeX.worldPosition;
                }
                // Y
                if (chunkAtPositiveY != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.y -= scaledChunkSize.y;
                    adjacentChunkPosition = chunkAtPositiveY.worldPosition;
                }
                else if (chunkAtNegativeY != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.y += scaledChunkSize.y;
                    adjacentChunkPosition = chunkAtNegativeY.worldPosition;
                }
                // Z
                if (chunkAtPositiveZ != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.z -= scaledChunkSize.z;
                    adjacentChunkPosition = chunkAtPositiveZ.worldPosition;
                }
                else if (chunkAtNegativeZ != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.z += scaledChunkSize.z;
                    adjacentChunkPosition = chunkAtNegativeZ.worldPosition;
                }

                return isAdjacent;
            }
            /*
            public bool IsPositionOnEdgeOfTilemap(Vector3 worldPosition, out Vector3 chunkPosition, out Vector3 offsetFromTilemap)
            {

                TryGetChunkByPosition(worldPosition + (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtPositiveX, out Vector3Int usedChunkIndex);
                TryGetChunkByPosition(worldPosition + (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtPositiveY, out usedChunkIndex);
                TryGetChunkByPosition(worldPosition + (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtPositiveZ, out usedChunkIndex);

                TryGetChunkByPosition(worldPosition - (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtNegativeX, out usedChunkIndex);
                TryGetChunkByPosition(worldPosition - (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtNegativeY, out usedChunkIndex);
                TryGetChunkByPosition(worldPosition - (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtNegativeZ, out usedChunkIndex);

                offsetFromTilemap = Vector3.zero;
                adjacentChunkPosition = Vector3.zero;
                bool isAdjacent = false;

                // X
                if (chunkAtPositiveX != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.x -= scaledChunkSize.x;
                    adjacentChunkPosition = chunkAtPositiveX.worldPosition;
                }
                else if (chunkAtNegativeX != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.x += scaledChunkSize.x;
                    adjacentChunkPosition = chunkAtNegativeX.worldPosition;
                }
                // Y
                if (chunkAtPositiveY != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.y -= scaledChunkSize.y;
                    adjacentChunkPosition = chunkAtPositiveY.worldPosition;
                }
                else if (chunkAtNegativeY != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.y += scaledChunkSize.y;
                    adjacentChunkPosition = chunkAtNegativeY.worldPosition;
                }
                // Z
                if (chunkAtPositiveZ != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.z -= scaledChunkSize.z;
                    adjacentChunkPosition = chunkAtPositiveZ.worldPosition;
                }
                else if (chunkAtNegativeZ != null)
                {
                    isAdjacent = true;
                    offsetFromTilemap.z += scaledChunkSize.z;
                    adjacentChunkPosition = chunkAtNegativeZ.worldPosition;
                }

                return isAdjacent;
            }
            */
            public void TryAddChunkAtPosition(Vector3 tryPosition, MAPGrid_Master tilemapMaster)
            {
                TryGetChunkByPosition(tryPosition + (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtPositiveX, out Vector3Int usedChunkIndex);
                TryGetChunkByPosition(tryPosition + (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtPositiveY, out usedChunkIndex);
                TryGetChunkByPosition(tryPosition + (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtPositiveZ, out usedChunkIndex);

                TryGetChunkByPosition(tryPosition - (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtNegativeX, out usedChunkIndex);
                TryGetChunkByPosition(tryPosition - (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtNegativeY, out usedChunkIndex);
                TryGetChunkByPosition(tryPosition - (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtNegativeZ, out usedChunkIndex);

                Vector3Int newChunkMapSize = new Vector3Int(chunkMap.GetLength(0), chunkMap.GetLength(1), chunkMap.GetLength(2));
                Vector3Int addChunksOffset = Vector3Int.zero;
                Vector3 newChunkmapOffset = Vector3.zero;

                bool shouldRebuildTilemap = false;

                // X
                if (chunkAtPositiveX != null)
                {
                    shouldRebuildTilemap = true;

                    newChunkMapSize.x++;

                    addChunksOffset.x++;

                    newChunkmapOffset.x = -scaledChunkSize.x;
                }
                else if (chunkAtNegativeX != null)
                {
                    shouldRebuildTilemap = true;

                    newChunkMapSize.x++;
                }
                // Y
                if (chunkAtPositiveY != null)
                {
                    shouldRebuildTilemap = true;

                    newChunkMapSize.y++;

                    addChunksOffset.y++;

                    newChunkmapOffset.y = -scaledChunkSize.y;
                }
                else if (chunkAtNegativeY != null)
                {
                    shouldRebuildTilemap = true;

                    newChunkMapSize.y++;
                }
                // Z
                if (chunkAtPositiveZ != null)
                {
                    shouldRebuildTilemap = true;

                    newChunkMapSize.z++;

                    addChunksOffset.z++;

                    newChunkmapOffset.z = -scaledChunkSize.z;
                }
                else if (chunkAtNegativeZ != null)
                {
                    shouldRebuildTilemap = true;

                    newChunkMapSize.z++;
                }

                if (!shouldRebuildTilemap)
                {
                    return;
                }

                //DestroyChunkMeshes();

                MAPGrid_TilemapChunk[,,] oldChunkMap = chunkMap;

                gridSizeInChunks = newChunkMapSize;

                chunkMap = new MAPGrid_TilemapChunk[gridSizeInChunks.x, gridSizeInChunks.y, gridSizeInChunks.z];
                serializableChunkMapSize = new Vector3Int(gridSizeInChunks.x, gridSizeInChunks.y, gridSizeInChunks.z);

                TryCreateChunkSavedDataHolder();

                float progressBarValue = 0f;
                float progressBarIncrement = 1f / (oldChunkMap.GetLength(0) * oldChunkMap.GetLength(1) * oldChunkMap.GetLength(2));

                for (int chunkX = 0; chunkX < oldChunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < oldChunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < oldChunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorUtility.DisplayProgressBar("Expanding Tilemap...", "Expanding Chunk Map", progressBarValue);
                            progressBarValue += progressBarIncrement;
#endif

                            Vector3Int newChunkIndex = Vector3Int.zero;

                            newChunkIndex.x = chunkX + addChunksOffset.x;
                            newChunkIndex.y = chunkY + addChunksOffset.y;
                            newChunkIndex.z = chunkZ + addChunksOffset.z;

                            chunkMap[newChunkIndex.x, newChunkIndex.y, newChunkIndex.z] = oldChunkMap[chunkX, chunkY, chunkZ];

                            chunkMap[newChunkIndex.x, newChunkIndex.y, newChunkIndex.z].SetIndexInChunkMap(newChunkIndex);
                        }
                    }
                }

                chunkmapPosition += newChunkmapOffset;

                progressBarValue = 0f;
                progressBarIncrement = 1f / (chunkMap.GetLength(0) * chunkMap.GetLength(1) * chunkMap.GetLength(2));
                // Calculate the chunks
                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorUtility.DisplayProgressBar("Expanding Tilemap...", "Recalculating Existing Chunks", progressBarValue);
                            progressBarValue += progressBarIncrement;
#endif
                            if (chunkMap[chunkX, chunkY, chunkZ] == null)
                            {
                                chunkMap[chunkX, chunkY, chunkZ] = new MAPGrid_TilemapChunk();
                                MAPGrid_TilemapChunk thisChunk = chunkMap[chunkX, chunkY, chunkZ];

                                Vector3 chunksOffset = new Vector3(0f, scaledChunkSize.y / 2f, 0f);

                                // Calculate the chunk's world position
                                Vector3 chunkWorldPosition = chunkmapPosition + new Vector3(chunkX * scaledChunkSize.x, chunkY * scaledChunkSize.y, chunkZ * scaledChunkSize.z) + chunksOffset;

                                // Build the chunk
                                thisChunk.CreateChunk(this, chunkWorldPosition, new Vector3Int(chunkX, chunkY, chunkZ));
                            }

                            //Saved Data
                            CreateChunkSavedData(chunkMap[chunkX, chunkY, chunkZ]);
                            //
                        }
                    }
                }

                progressBarValue = 0f;

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorUtility.DisplayProgressBar("Expanding Tilemap...", "Recalculating Neighbors", progressBarValue);
                            progressBarValue += progressBarIncrement;
#endif

                            chunkMap[chunkX, chunkY, chunkZ].hasCalculatedNeighbors = false;
                            if (chunkMap[chunkX, chunkY, chunkZ].isFull)
                            {
                                chunkMap[chunkX, chunkY, chunkZ].TryCalculateNeighboringTiles(this);
                            }
                        }
                    }
                }

                SetBasePosition();

#if UNITY_EDITOR
                UnityEditor.EditorUtility.ClearProgressBar();
                tilemapMaster.RecalculateRenderingData();
#endif
            }

            public void TryRemoveChunkAtPosition(Vector3 tryPosition, MAPGrid_Master tilemapMaster, Vector3 axisBias)
            {
                TryGetChunkByPosition(tryPosition, out MAPGrid_TilemapChunk chunkAtCenterPos, out _);

                TryGetChunkByPosition(tryPosition + (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtPositiveX, out _);
                TryGetChunkByPosition(tryPosition + (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtPositiveY, out _);
                TryGetChunkByPosition(tryPosition + (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtPositiveZ, out _);

                TryGetChunkByPosition(tryPosition - (Vector3.right * scaledChunkSize.x), out MAPGrid_TilemapChunk chunkAtNegativeX, out _);
                TryGetChunkByPosition(tryPosition - (Vector3.up * scaledChunkSize.y), out MAPGrid_TilemapChunk chunkAtNegativeY, out _);
                TryGetChunkByPosition(tryPosition - (Vector3.forward * scaledChunkSize.z), out MAPGrid_TilemapChunk chunkAtNegativeZ, out _);

                Vector3Int newChunkMapSize = new Vector3Int(chunkMap.GetLength(0), chunkMap.GetLength(1), chunkMap.GetLength(2));
                Vector3Int addChunksOffset = Vector3Int.zero;
                Vector3 newChunkmapOffset = Vector3.zero;

                bool shouldRebuildTilemap = false;

                if (chunkAtCenterPos != null)
                {
                    if (chunkAtPositiveX != null && chunkAtNegativeX == null && axisBias == Vector3.right) // Remove X - start
                    {
                        shouldRebuildTilemap = true;

                        newChunkMapSize.x--;

                        addChunksOffset.x--;

                        newChunkmapOffset.x = scaledChunkSize.x;
                    }
                    else if (chunkAtNegativeX != null && chunkAtPositiveX == null && axisBias == Vector3.left) // Remove X - end
                    {
                        shouldRebuildTilemap = true;

                        newChunkMapSize.x--;
                    }

                    if (chunkAtPositiveY != null && chunkAtNegativeY == null && axisBias == Vector3.up) // Remove Y - start
                    {
                        shouldRebuildTilemap = true;

                        newChunkMapSize.y--;

                        addChunksOffset.y--;

                        newChunkmapOffset.y = scaledChunkSize.y;
                    }
                    else if (chunkAtNegativeY != null && chunkAtPositiveY == null && axisBias == Vector3.down) // Remove Y - end
                    {
                        shouldRebuildTilemap = true;

                        newChunkMapSize.y--;
                    }

                    if (chunkAtPositiveZ != null && chunkAtNegativeZ == null && axisBias == Vector3.forward) // Remove Z - start
                    {
                        shouldRebuildTilemap = true;

                        newChunkMapSize.z--;

                        addChunksOffset.z--;

                        newChunkmapOffset.z = scaledChunkSize.z;
                    }
                    else if (chunkAtNegativeZ != null && chunkAtPositiveZ == null && axisBias == Vector3.back) // Remove Z - end
                    {
                        shouldRebuildTilemap = true;

                        newChunkMapSize.z--;
                    }
                }

                if (!shouldRebuildTilemap)
                {
                    return;
                }

#if UNITY_EDITOR
                bool shouldDisplayConfirmationDialog = false;
                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
                            bool isPositiveChunk =
                                ((chunkX >= newChunkMapSize.x + addChunksOffset.x) && axisBias == Vector3.left) ||
                                ((chunkY >= newChunkMapSize.y + addChunksOffset.y) && axisBias == Vector3.down) ||
                                ((chunkZ >= newChunkMapSize.z + addChunksOffset.z) && axisBias == Vector3.back);

                            bool isNegativeChunk =
                                (chunkX == 0 && axisBias == Vector3.right) ||
                                (chunkY == 0 && axisBias == Vector3.up) ||
                                (chunkZ == 0 && axisBias == Vector3.forward);

                            if (isPositiveChunk || isNegativeChunk)
                            {
                                if (chunkMap[chunkX, chunkY, chunkZ] != null && chunkMap[chunkX, chunkY, chunkZ].isFull)
                                {
                                    shouldDisplayConfirmationDialog = true;
                                    break;
                                }
                            }
                        }
                        if (shouldDisplayConfirmationDialog) break;
                    }
                    if (shouldDisplayConfirmationDialog) break;
                }

                if (shouldDisplayConfirmationDialog)
                {
                    if (!UnityEditor.EditorUtility.DisplayDialog("Destroy Chunks?", "The Chunks you're trying to remove contain tiles, are you sure you want to destroy them? This action cannot be undone!", "Ice 'em", "I don't have the guts."))
                    {
                        return;
                    }
                }
#endif

                //DestroyChunkMeshes();

                MAPGrid_TilemapChunk[,,] oldChunkMap = chunkMap;

                gridSizeInChunks = newChunkMapSize;

                chunkMap = new MAPGrid_TilemapChunk[gridSizeInChunks.x, gridSizeInChunks.y, gridSizeInChunks.z];
                serializableChunkMapSize = new Vector3Int(gridSizeInChunks.x, gridSizeInChunks.y, gridSizeInChunks.z);

                TryCreateChunkSavedDataHolder();

                float progressBarValue = 0f;
                float progressBarIncrement = 1f / (oldChunkMap.GetLength(0) * oldChunkMap.GetLength(1) * oldChunkMap.GetLength(2));

                List<MAPGrid_TilemapChunk> usedChunks = new List<MAPGrid_TilemapChunk>();

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorUtility.DisplayProgressBar("Expanding Tilemap...", "Expanding Chunk Map", progressBarValue);
                            progressBarValue += progressBarIncrement;
#endif

                            Vector3Int newChunkIndex = Vector3Int.zero;

                            newChunkIndex.x = chunkX - addChunksOffset.x;
                            newChunkIndex.y = chunkY - addChunksOffset.y;
                            newChunkIndex.z = chunkZ - addChunksOffset.z;

                            chunkMap[chunkX, chunkY, chunkZ] = oldChunkMap[newChunkIndex.x, newChunkIndex.y, newChunkIndex.z];

                            chunkMap[chunkX, chunkY, chunkZ].SetIndexInChunkMap(new Vector3Int(chunkX, chunkY, chunkZ));

                            usedChunks.Add(chunkMap[chunkX, chunkY, chunkZ]);
                        }
                    }
                }

                // Destroy Unused Chunks
                for (int chunkX = 0; chunkX < oldChunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < oldChunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < oldChunkMap.GetLength(2); chunkZ++)
                        {
                            if (!usedChunks.Contains(oldChunkMap[chunkX, chunkY, chunkZ]))
                            {
                                oldChunkMap[chunkX, chunkY, chunkZ].DestroyChunkObject();
                            }
                        }
                    }
                }

                chunkmapPosition += newChunkmapOffset;

                progressBarValue = 0f;
                progressBarIncrement = 1f / (chunkMap.GetLength(0) * chunkMap.GetLength(1) * chunkMap.GetLength(2));
                // Calculate the chunks
                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorUtility.DisplayProgressBar("Shrinking Tilemap...", "Recalculating Chunks", progressBarValue);
                            progressBarValue += progressBarIncrement;
#endif
                            //Saved Data
                            CreateChunkSavedData(chunkMap[chunkX, chunkY, chunkZ]);
                            //
                        }
                    }
                }

                progressBarValue = 0f;

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorUtility.DisplayProgressBar("Shrinking Tilemap...", "Recalculating Neighbors", progressBarValue);
                            progressBarValue += progressBarIncrement;
#endif
                            chunkMap[chunkX, chunkY, chunkZ].hasCalculatedNeighbors = false;
                            if (chunkMap[chunkX, chunkY, chunkZ].isFull)
                            {
                                chunkMap[chunkX, chunkY, chunkZ].TryCalculateNeighboringTiles(this);
                            }
                        }
                    }
                }

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
                            if (chunkX == 0 || chunkX == chunkMap.GetLength(0) - 1 || chunkY == 0 || chunkY == chunkMap.GetLength(1) - 1 || chunkZ == 0 || chunkZ == chunkMap.GetLength(2) - 1)
                            {
                                if (chunkMap[chunkX, chunkY, chunkZ].isFull)
                                {
                                    TryAddChunkToPendingList(new Vector3Int(chunkX, chunkY, chunkZ));
                                }
                            }
                        }
                    }
                }

                SetBasePosition();

#if UNITY_EDITOR
                UnityEditor.EditorUtility.ClearProgressBar();
                tilemapMaster.RecalculateRenderingData();
#endif
            }

            public void ResetTilemap(Transform newTransform, MAPGrid_Master tilemapMaster)
            {
                scaledChunkSize = Vector3.Scale(chunkSize.ToVector3(), cellSize);
                chunkSearchOffset = scaledChunkSize / 2f;
                chunkSearchOffset.y = cellSize.y / 2f;

                mainTransform = newTransform;

                // For some reason doing this twice gives more consistent results \(*o*)/
                mainTransform.position = SnapToGrid(mainTransform.position) - new Vector3(cellSize.x, 0f, cellSize.z) / 2f;
                mainTransform.position = SnapToGrid(mainTransform.position) - new Vector3(cellSize.x, 0f, cellSize.z) / 2f;

                chunkmapPosition = mainTransform.position;

                DestroyChunkMeshes();

                // Saved Data
                TryCreateChunkSavedDataHolder();
                //

                gridSizeInTiles = new Vector3Int(gridSizeInChunks.x * chunkSize.x, gridSizeInChunks.y * chunkSize.y, gridSizeInChunks.z * chunkSize.z);

                chunkMap = new MAPGrid_TilemapChunk[gridSizeInChunks.x, gridSizeInChunks.y, gridSizeInChunks.z];
                ResetChunkSavedData();
                serializableChunkMapSize = new Vector3Int(gridSizeInChunks.x, gridSizeInChunks.y, gridSizeInChunks.z);

                // Calculate the chunks
                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
                            chunkMap[chunkX, chunkY, chunkZ] = new MAPGrid_TilemapChunk();
                            MAPGrid_TilemapChunk thisChunk = chunkMap[chunkX, chunkY, chunkZ];

                            Vector3 chunksOffset = new Vector3(0f, scaledChunkSize.y / 2f, 0f);

                            // Calculate the chunk's world position
                            Vector3 chunkWorldPosition = chunkmapPosition + new Vector3(chunkX * scaledChunkSize.x, chunkY * scaledChunkSize.y, chunkZ * scaledChunkSize.z) + chunksOffset;

                            // Build the chunk
                            thisChunk.CreateChunk(this, chunkWorldPosition, new Vector3Int(chunkX, chunkY, chunkZ));

                            //Saved Data
                            CreateChunkSavedData(chunkMap[chunkX, chunkY, chunkZ]);
                            //
                        }
                    }
                }

                SetBasePosition();

                isInitialized = true;
            }

            private void SetBasePosition()
            {
                if (chunkMap.IsIndexValid(new Vector3Int(0, 0, 0)) && chunkMap[0, 0, 0].tileGrid.IsIndexValid(new Vector3Int(0, 0, 0)))
                {
                    bool isTileNull = chunkMap[0, 0, 0].tileGrid[0, 0, 0] == null;
                    if (isTileNull)
                    {
                        chunkMap[0, 0, 0].CreateTileAtIndex(Vector3Int.zero, this);
                    }

                    baseYPosition = chunkMap[0, 0, 0].tileGrid[0, 0, 0].worldPosition.y;

                    if (isTileNull)
                    {
                        chunkMap[0, 0, 0].DestroyTileAtIndex(new Vector3Int(0, 0, 0));
                    }
                }
            }


            public void TryCreateChunkSavedDataHolder()
            {
                chunkSavedDataHolders.Clear();
#if UNITY_EDITOR
                chunkSavedDataSerializedObjects.Clear();
#endif
                chunkDataHolderParent = mainTransform.Find("TilemapDataMaster - DO NOT DELETE");

                if (chunkDataHolderParent != null)
                {
                    for (int childIndex = chunkDataHolderParent.childCount - 1; childIndex >= 0; childIndex--)
                    {
                        GameObject.DestroyImmediate(chunkDataHolderParent.GetChild(childIndex).gameObject);
                    }
                }
                else
                {
                    GameObject dataHolderObject = new GameObject("TilemapDataMaster - DO NOT DELETE");
                    dataHolderObject.transform.parent = mainTransform;
                    dataHolderObject.transform.localPosition = Vector3.zero;

                    chunkDataHolderParent = dataHolderObject.transform;
                }
                chunkDataHolderParent.hideFlags = HideFlags.HideInHierarchy;
            }

            public void CreateChunkSavedData(MAPGrid_TilemapChunk theChunk)
            {
                GameObject childDataHolderObject = new GameObject("TilemapDataChild - DO NOT DELETE");
                childDataHolderObject.transform.parent = chunkDataHolderParent;
                childDataHolderObject.transform.localPosition = Vector3.zero;

                childDataHolderObject.hideFlags = HideFlags.HideInHierarchy;

                chunkSavedDataHolders.Add(childDataHolderObject.AddComponent<MAPGrid_ChunkSavedDataHolder>());
                chunkSavedDataHolders[chunkSavedDataHolders.Count - 1].SetData(theChunk);
                theChunk.indexOfSavedData = chunkSavedDataHolders.Count - 1;

#if UNITY_EDITOR
                chunkSavedDataSerializedObjects.Add(new UnityEditor.SerializedObject(chunkSavedDataHolders[chunkSavedDataHolders.Count - 1]));
#endif
            }

            public void FindChunkSavedDataHolders()
            {
                if (chunkDataHolderParent == null)
                {
                    return;
                }

                chunkSavedDataHolders.Clear();
#if UNITY_EDITOR
                chunkSavedDataSerializedObjects.Clear();
#endif

                for (int childIndex = 0; childIndex < chunkDataHolderParent.childCount; childIndex++)
                {
                    chunkSavedDataHolders.Add(chunkDataHolderParent.GetChild(childIndex).GetComponent<MAPGrid_ChunkSavedDataHolder>());
#if UNITY_EDITOR
                    chunkSavedDataSerializedObjects.Add(new UnityEditor.SerializedObject(chunkSavedDataHolders[chunkSavedDataHolders.Count - 1]));
#endif
                }
            }

            public void ResetChunkSavedData()
            {
                for (int i = 0; i < chunkSavedDataHolders.Count; i++)
                {
                    chunkSavedDataHolders[i].ClearData();
                }

                chunkSavedDataHolders.Clear();
#if UNITY_EDITOR
                chunkSavedDataSerializedObjects.Clear();
#endif
            }

            public void TrySaveChunk(MAPGrid_TilemapChunk thisChunk)
            {
#if UNITY_EDITOR
                if (Application.isEditor && !Application.isPlaying)
                {
                    if (thisChunk.indexOfSavedData >= chunkSavedDataSerializedObjects.Count)
                    {
                        chunkSavedDataSerializedObjects.Add(new UnityEditor.SerializedObject(chunkSavedDataHolders[thisChunk.indexOfSavedData]));
                    }

                    if (thisChunk.indexOfSavedData >= 0)
                    {
                        if (chunkSavedDataSerializedObjects[thisChunk.indexOfSavedData].targetObject == null)
                        {
                            chunkSavedDataSerializedObjects.RemoveAt(thisChunk.indexOfSavedData);
                            chunkSavedDataSerializedObjects.Add(new UnityEditor.SerializedObject(chunkSavedDataHolders[thisChunk.indexOfSavedData]));
                        }

                        chunkSavedDataSerializedObjects[thisChunk.indexOfSavedData].ApplyModifiedPropertiesWithoutUndo();
                    }
                }
#endif
            }

            public void LoadTilemap(string editorProgressBarMessage = "Loading Tilemap...")
            {
                gridSizeInChunks = serializableChunkMapSize;

                if (chunkMap.GetLength(0) != gridSizeInChunks.x || chunkMap.GetLength(1) != gridSizeInChunks.y || chunkMap.GetLength(2) != gridSizeInChunks.z)
                {
                    chunkMap = new MAPGrid_TilemapChunk[gridSizeInChunks.x, gridSizeInChunks.y, gridSizeInChunks.z];
                }

                if (chunkDataHolderParent == null)
                {
                    return;
                }

                FindChunkSavedDataHolders();

#if UNITY_EDITOR
                float progressBarValue = 0f;
                float progressBarIncrement = 0.5f / chunkSavedDataHolders.Count;
#endif

                MAPGrid_TilemapChunk savedChunk;
                List<int> deleteTheseIndices = new List<int>();
                for (int i = 0; i < chunkSavedDataHolders.Count; i++)
                {
#if UNITY_EDITOR
                    UnityEditor.EditorUtility.DisplayProgressBar(editorProgressBarMessage, "Loading Chunks", progressBarValue);
                    progressBarValue += progressBarIncrement;
#endif
                    if (chunkSavedDataHolders[i].serializableChunk != null && chunkSavedDataHolders[i].serializableChunk.indexOfSavedData != -1)
                    {
                        savedChunk = chunkSavedDataHolders[chunkSavedDataHolders[i].serializableChunk.indexOfSavedData].GetData();
                        chunkMap[savedChunk.indexInChunkMap.x, savedChunk.indexInChunkMap.y, savedChunk.indexInChunkMap.z] = savedChunk;
                        chunkMap[savedChunk.indexInChunkMap.x, savedChunk.indexInChunkMap.y, savedChunk.indexInChunkMap.z].LoadChunkData();
                    }
                }

#if UNITY_EDITOR
                progressBarValue = 0f;
                progressBarIncrement = 0.5f / (chunkMap.GetLength(0) * chunkMap.GetLength(1) * chunkMap.GetLength(2));
#endif

                for (int chunkX = 0; chunkX < chunkMap.GetLength(0); chunkX++)
                {
                    for (int chunkY = 0; chunkY < chunkMap.GetLength(1); chunkY++)
                    {
                        for (int chunkZ = 0; chunkZ < chunkMap.GetLength(2); chunkZ++)
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorUtility.DisplayProgressBar(editorProgressBarMessage, "Loading Chunks", progressBarValue);
                            progressBarValue += progressBarIncrement;
#endif
                            if (chunkMap[chunkX, chunkY, chunkZ] == null)
                            {
                                chunkMap[chunkX, chunkY, chunkZ] = new MAPGrid_TilemapChunk();
                                Vector3 chunksOffset = new Vector3(0f, scaledChunkSize.y / 2f, 0f);
                                Vector3 chunkWorldPosition = chunkmapPosition + new Vector3(chunkX * scaledChunkSize.x, chunkY * scaledChunkSize.y, chunkZ * scaledChunkSize.z) + chunksOffset;
                                chunkMap[chunkX, chunkY, chunkZ].CreateChunk(this, chunkWorldPosition, new Vector3Int(chunkX, chunkY, chunkZ));
                            }
                        }
                    }
                }

#if UNITY_EDITOR
                UnityEditor.EditorUtility.ClearProgressBar();
#endif

                SetBasePosition();
            }

            public void UnloadTilemapFromMemory()
            {
                chunkSavedDataHolders.Clear();
#if UNITY_EDITOR
                for (int i = 0; i < chunkSavedDataSerializedObjects.Count; i++)
                {
                    chunkSavedDataSerializedObjects[i].Dispose();
                }
                chunkSavedDataSerializedObjects.Clear();
#endif
            }

            public bool IsLoaded()
            {
                return chunkSavedDataHolders.Count > 0 && chunkMap.GetLength(0) != 0;
            }


            public Vector3 SnapToGrid(Vector3 thePos)
            {
                thePos.x = Mathf.RoundToInt(thePos.x / cellSize.x) * cellSize.x;
                thePos.y = Mathf.RoundToInt(thePos.y / cellSize.y) * cellSize.y;
                thePos.z = Mathf.RoundToInt(thePos.z / cellSize.z) * cellSize.z;
                return thePos;
            }

            public Vector3 SnapToGrid_Floor(Vector3 thePos)
            {
                thePos.x = Mathf.Floor(thePos.x / cellSize.x) * cellSize.x;
                thePos.y = Mathf.Floor(thePos.y / cellSize.y) * cellSize.y;
                thePos.z = Mathf.Floor(thePos.z / cellSize.z) * cellSize.z;
                return thePos;
            }

            public Vector3 SnapToGrid_Ceil(Vector3 thePos)
            {
                thePos.x = Mathf.Ceil(thePos.x / cellSize.x) * cellSize.x;
                thePos.y = Mathf.Ceil(thePos.y / cellSize.y) * cellSize.y;
                thePos.z = Mathf.Ceil(thePos.z / cellSize.z) * cellSize.z;
                return thePos;
            }


            public bool TryGetChunkByPosition(Vector3 worldPosition, out MAPGrid_TilemapChunk resultingChunk, out Vector3Int usedIndex)
            {
                resultingChunk = null;

                usedIndex = new Vector3Int(Mathf.RoundToInt(MathF.Floor((worldPosition.x + chunkSearchOffset.x - chunkmapPosition.x) / scaledChunkSize.x)),
                    Mathf.RoundToInt(MathF.Floor((worldPosition.y + chunkSearchOffset.y - chunkmapPosition.y) / scaledChunkSize.y)),
                    Mathf.RoundToInt(MathF.Floor((worldPosition.z + chunkSearchOffset.z - chunkmapPosition.z) / scaledChunkSize.z)));

                if (chunkMap.IsIndexValid(usedIndex))
                {
                    resultingChunk = chunkMap[usedIndex.x, usedIndex.y, usedIndex.z];

                    return resultingChunk != null;
                }

                return false;
            }

            public bool TryGetChunkByIndex(Vector3Int chunkIndex, out MAPGrid_TilemapChunk resultingChunk)
            {
                resultingChunk = null;
                if (chunkMap.IsIndexValid(chunkIndex))
                {
                    resultingChunk = chunkMap[chunkIndex.x, chunkIndex.y, chunkIndex.z];

                    return resultingChunk != null;
                }

                return false;
            }

            public bool TryGetTileByPosition(Vector3 worldPosition, out MAPGrid_PlacedTile theTile, MAPGrid_TilemapChunk useThisChunk = null)
            {
                theTile = null;

                if (useThisChunk == null)
                {
                    TryGetChunkByPosition(worldPosition, out useThisChunk, out Vector3Int usedChunkIndex);
                }

                if (useThisChunk != null)
                {
                    theTile = useThisChunk.TryGetTileByPosition(worldPosition);
                    return theTile != null;
                }

                return false;
            }

            public bool TryGetTileByIndex(MAPGrid_PlacedTile.ChunkmapTileIndex indexHolder, out MAPGrid_PlacedTile theTile)
            {
                theTile = null;

                if (chunkMap.IsIndexValid(indexHolder.indexOfChunk))
                {
                    MAPGrid_TilemapChunk thisChunk = chunkMap[indexHolder.indexOfChunk.x, indexHolder.indexOfChunk.y, indexHolder.indexOfChunk.z];

                    if (thisChunk.tileGrid.IsIndexValid(indexHolder.tileIndexInChunk))
                    {
                        thisChunk.TryCalculateNeighboringTiles(this);
                        theTile = thisChunk.GetTileByIndex(indexHolder.tileIndexInChunk);
                        return theTile != null;
                    }
                }

                return false;
            }
        }
        #endregion

        #region PLACED TILE CLASS
        [System.Serializable]
        public class MAPGrid_PlacedTile
        {
            // DON'T FORGET TO ADD ADDITIONAL VARIABLES TO THE "COPYSELF" METHOD!!!
            public MAPGrid_PlacedTile CopySelf()
            {
                MAPGrid_PlacedTile newTile = new MAPGrid_PlacedTile();

                newTile.isFull = isFull;
                newTile.isOccluded = isOccluded;

                newTile.spawnedPrefabInstance = spawnedPrefabInstance;
                newTile.hadPrefabInstance = hadPrefabInstance;

                newTile.indexOfTileset = indexOfTileset;
                newTile.indexOfTileInTileset = indexOfTileInTileset;
                newTile.indexOfRuleSubTile = indexOfRuleSubTile;
                newTile.indexOfRuleState = indexOfRuleState;

                newTile.customAttributes = customAttributes;

                newTile.worldPosition = worldPosition;
                newTile.meshRotation = meshRotation;
                newTile.customTileRotation = customTileRotation;
                newTile.usedRuleRotation = usedRuleRotation;
                newTile.meshScale = meshScale;
                newTile.meshOffset = meshOffset;
                newTile.indexInChunk = indexInChunk;
                newTile.indexInChunkMap = indexInChunkMap;

                if (neighboringTiles != null)
                {
                    newTile.neighboringTiles = new ChunkmapTileIndex[27];

                    for (int i = 0; i < neighboringTiles.Length; i++)
                    {
                        newTile.neighboringTiles[i] = neighboringTiles[i];
                    }
                }

                return newTile;
            }

            public static readonly MAPGrid_PlacedTile blankTile = new MAPGrid_PlacedTile();
            [NonSerialized] public ChunkmapTileIndex[] neighboringTiles = null;

            // Precompute neighbor offsets
            private static Vector3Int[] neighborOffsets = new Vector3Int[]
                {
                // Top Layer (y = 1)
                new Vector3Int(-1, 1, 1), new Vector3Int(0, 1, 1), new Vector3Int(1, 1, 1),
                new Vector3Int(-1, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(1, 1, 0),
                new Vector3Int(-1, 1, -1), new Vector3Int(0, 1, -1), new Vector3Int(1, 1, -1),
                // Middle Layer (y = 0)
                new Vector3Int(-1, 0, 1), new Vector3Int(0, 0, 1), new Vector3Int(1, 0, 1),
                new Vector3Int(-1, 0, 0), new Vector3Int(0, 0, 0), new Vector3Int(1, 0, 0),
                new Vector3Int(-1, 0, -1), new Vector3Int(0, 0, -1), new Vector3Int(1, 0, -1),
                // Bottom Layer (y = -1)
                new Vector3Int(-1, -1, 1), new Vector3Int(0, -1, 1), new Vector3Int(1, -1, 1),
                new Vector3Int(-1, -1, 0), new Vector3Int(0, -1, 0), new Vector3Int(1, -1, 0),
                new Vector3Int(-1, -1, -1), new Vector3Int(0, -1, -1), new Vector3Int(1, -1, -1)
                };
            private static Vector3Int neighborOutOfRangeIndex = new Vector3Int(-999, -999, -999);

            public ChunkmapTileIndex GetFullTilemapIndex()
            {
                return new ChunkmapTileIndex(indexInChunkMap, indexInChunk);
            }

            public void CalculateNeighboringTiles(MAPGrid_Tilemap theTilemap)
            {
                if (neighboringTiles == null)
                {
                    neighboringTiles = new ChunkmapTileIndex[27];
                }

                ChunkmapTileIndex currentNeighborIndices;
                // Iterate over all neighbors (27 offsets precomputed)
                for (int i = 0; i < 27; i++)
                {
                    currentNeighborIndices = new ChunkmapTileIndex(indexInChunkMap, indexInChunk + neighborOffsets[i]);

                    if (currentNeighborIndices.tileIndexInChunk.x > theTilemap.chunkSize.x - 1)
                    {
                        currentNeighborIndices.indexOfChunk.x++;
                        currentNeighborIndices.tileIndexInChunk.x = 0;
                    }
                    else if (currentNeighborIndices.tileIndexInChunk.x < 0)
                    {
                        currentNeighborIndices.indexOfChunk.x--;
                        currentNeighborIndices.tileIndexInChunk.x = theTilemap.chunkSize.x - 1;
                    }

                    if (currentNeighborIndices.tileIndexInChunk.y > theTilemap.chunkSize.y - 1)
                    {
                        currentNeighborIndices.indexOfChunk.y++;
                        currentNeighborIndices.tileIndexInChunk.y = 0;
                    }
                    else if (currentNeighborIndices.tileIndexInChunk.y < 0)
                    {
                        currentNeighborIndices.indexOfChunk.y--;
                        currentNeighborIndices.tileIndexInChunk.y = theTilemap.chunkSize.y - 1;
                    }

                    if (currentNeighborIndices.tileIndexInChunk.z > theTilemap.chunkSize.z - 1)
                    {
                        currentNeighborIndices.indexOfChunk.z++;
                        currentNeighborIndices.tileIndexInChunk.z = 0;
                    }
                    else if (currentNeighborIndices.tileIndexInChunk.z < 0)
                    {
                        currentNeighborIndices.indexOfChunk.z--;
                        currentNeighborIndices.tileIndexInChunk.z = theTilemap.chunkSize.z - 1;
                    }

                    if (!theTilemap.chunkMap.IsIndexValid(currentNeighborIndices.indexOfChunk))
                    {
                        currentNeighborIndices.indexOfChunk = neighborOutOfRangeIndex;
                        currentNeighborIndices.tileIndexInChunk = neighborOutOfRangeIndex;
                    }

                    neighboringTiles[i] = currentNeighborIndices;
                }
            }

            public void ClearNeighboringTileIndices()
            {
                neighboringTiles = null;
            }

            [System.Serializable]
            public struct ChunkmapTileIndex
            {
                [SerializeField]
                public Vector3Int indexOfChunk;
                [SerializeField]
                public Vector3Int tileIndexInChunk;

                public ChunkmapTileIndex(Vector3Int newIndexOfChunk, Vector3Int newIndexOfTileInChunk)
                {
                    indexOfChunk = newIndexOfChunk;
                    tileIndexInChunk = newIndexOfTileInChunk;
                }
            }


            [SerializeField] public bool isFull;

            [SerializeField] public bool isOccluded = false;

            [SerializeReference] public GameObject spawnedPrefabInstance;
            [SerializeField] public bool hadPrefabInstance = false;

            /// <summary>
            /// The index of the tileset in the tileset palette.
            /// </summary>
            [SerializeField] public int indexOfTileset;
            /// <summary>
            /// The index of the tile in the tileset.
            /// </summary>
            [SerializeField] public int indexOfTileInTileset;
            /// <summary>
            /// The index of the specific version of this tile that is being used, this is determined by which rule succeeded.
            /// </summary>
            [SerializeField] public int indexOfRuleSubTile;
            [SerializeField] public int indexOfRuleState;
            /// <summary>
            /// Custom attributes that allow the user to create/use tile variations for each rule in the tileset.
            /// </summary>
            [SerializeField] public MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct customAttributes = new MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct(false, false);
            /// <summary>
            /// The tile's position in world space.
            /// </summary>
            [SerializeField] public Vector3 worldPosition;

            [SerializeField] public Vector3 meshRotation;
            [SerializeField] public Vector3 customTileRotation;
            [SerializeField] public Vector3 usedRuleRotation;
            /// <summary>
            /// The scale to use when rendering the mesh.
            /// </summary>
            [SerializeField] public Vector3 meshScale;
            /// <summary>
            /// The offset to use when rendering the mesh.
            /// </summary>
            [SerializeField] public Vector3 meshOffset;
            /// <summary>
            /// The index of this tile's chunk in the 3d array of tiles.
            /// </summary>
            [SerializeField] public Vector3Int indexInChunk;
            /// <summary>
            /// The index of this tile's chunk in the 3d array of chunks.
            /// </summary>
            [SerializeField] public Vector3Int indexInChunkMap;

            // DON'T FORGET TO ADD ADDITIONAL VARIABLES TO THE "COPYSELF" METHOD!!!

            public string GetUsedName(MAPGrid_TilesetPalette_ScriptableObject usedTilesetPalette)
            {
                MAPGrid_TileDefinition tileDef = GetTileDefinition(usedTilesetPalette);

                string result = tileDef.name;

                if (indexOfRuleSubTile > -1 && indexOfRuleSubTile < tileDef.rules.Count)
                {
                    result = tileDef.rules[indexOfRuleSubTile].name;
                }

                return result;
            }

            public MAPGrid_TileDefinition GetTileDefinition(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                return tilesetPalette.TryGetTileDefinition(indexOfTileset, indexOfTileInTileset);
            }
            public MAPGrid_TileDefinition.RuleTileLayer GetAffectedRuleTileLayers(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                if (isFull)
                {
                    return tilesetPalette.TryGetTileDefinition(indexOfTileset, indexOfTileInTileset).tileLayerPresets[0].tileLayer;
                }
                else
                {
                    return MAPGrid_TileDefinition.RuleTileLayer.Any;
                }
            }
            public int GetUsedRenderLayer(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                return tilesetPalette.TryGetTileDefinition(indexOfTileset, indexOfTileInTileset).layer;
            }


            public MAPGrid_TileDefinition.RuleTileLayer GetTileIntersectionLayers(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                return tilesetPalette.TryGetTileDefinition(indexOfTileset, indexOfTileInTileset).canIntersectTheseTileLayers;
            }
            public bool GetUsedTileState(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState)
            {
                if (indexOfTileset >= 0 && indexOfTileset < tilesetPalette.tilesets.Length &&
                    indexOfTileInTileset >= 0 && indexOfTileInTileset < tilesetPalette.tilesets[indexOfTileset].tiles.Count &&
                    indexOfRuleSubTile >= 0 && indexOfRuleSubTile < tilesetPalette.tilesets[indexOfTileset].tiles[indexOfTileInTileset].rules.Count &&
                    indexOfRuleState >= 0 && indexOfRuleState < tilesetPalette.tilesets[indexOfTileset].tiles[indexOfTileInTileset].rules[indexOfRuleSubTile].tileVariations.Count)
                {
                    usedTileState = tilesetPalette.tilesets[indexOfTileset].tiles[indexOfTileInTileset].rules[indexOfRuleSubTile].tileVariations[indexOfRuleState];
                    return true;
                }
                usedTileState = new MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock(false);
                return false;
            }
            public Mesh GetUsedMesh(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                Mesh result = null;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasMesh)
                {
                    result = usedTileState.GetUsedMesh();
                }
                else
                {
                    result = tilesetPalette.tilesets[indexOfTileset].tiles[indexOfTileInTileset].meshConfig.mesh;
                }

                return result;
            }

            public GameObject GetUsedPrefab(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                GameObject result = null;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasPrefab)
                {
                    result = usedTileState.usedPrefab;
                }
                else
                {
                    //result = tilesetPalette.tilesets[indexOfTileset].tiles[indexOfTileInTileset].meshConfig.mesh;
                }

                return result;
            }

            public MAPGrid_TileDefinition.RuleTileLayer GetRuleTileLayer(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                MAPGrid_TileDefinition.RuleTileLayer result;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasTileLayer)
                {
                    result = usedTileState.GetUsedTileLayer();
                }
                else
                {
                    MAPGrid_TileDefinition thisTileDef = GetTileDefinition(tilesetPalette);
                    result = thisTileDef.meshConfig.tileLayer;
                }

                return result;
            }
            public bool GetCanBeOccluded(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                bool result;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasOcclusionSetting)
                {
                    result = usedTileState.GetCanBeOccluded();
                }
                else
                {
                    MAPGrid_TileDefinition thisTileDef = GetTileDefinition(tilesetPalette);
                    result = thisTileDef.meshConfig.canBeOccluded;
                }

                return result;
            }
            public bool GetIsOccluder(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                bool result;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasOcclusionSetting)
                {
                    result = usedTileState.GetCanOccludeOtherTiles();
                }
                else
                {
                    MAPGrid_TileDefinition thisTileDef = GetTileDefinition(tilesetPalette);
                    result = thisTileDef.meshConfig.canOccludeOtherTiles;
                }

                return result;
            }
            public bool GetHasCollider(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                bool result;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasCollider)
                {
                    result = usedTileState.GetUsedColliderMode() != MAPGrid_TileDefinition.ColliderMode.None;
                }
                else
                {
                    MAPGrid_TileDefinition thisTileDef = GetTileDefinition(tilesetPalette);

                    result = thisTileDef.meshConfig.colliderMode != MAPGrid_TileDefinition.ColliderMode.None;
                }

                return result;
            }
            public Mesh GetColliderMesh(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                MAPGrid_TileDefinition thisTileDef = GetTileDefinition(tilesetPalette);
                Mesh result = null;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasColliderMesh)
                {
                    result = usedTileState.GetUsedColliderMesh();
                }
                else if (thisTileDef.meshConfig.customColliderMesh != null)
                {
                    result = thisTileDef.meshConfig.customColliderMesh;
                }

                return result;
            }
            public MAPGrid_TileDefinition.ColliderMode GetColliderMode(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                MAPGrid_TileDefinition.ColliderMode result;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasCollider)
                {
                    result = usedTileState.GetUsedColliderMode();
                }
                else
                {
                    MAPGrid_TileDefinition thisTileDef = GetTileDefinition(tilesetPalette);
                    result = thisTileDef.meshConfig.colliderMode;
                }

                return result;
            }
            public Vector3 GetColliderSize(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                Vector3 result;

                if (GetUsedTileState(tilesetPalette, out MAPGrid_TileDefinition.TileRuleConfig.CompoundRuleActionBlock usedTileState) && usedTileState.hasCollider)
                {
                    result = usedTileState.GetUsedColliderScale();
                }
                else
                {
                    MAPGrid_TileDefinition thisTileDef = GetTileDefinition(tilesetPalette);
                    result = thisTileDef.meshConfig.colliderScale;
                }

                return result;
            }
            public Material GetUsedMaterial(MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                return tilesetPalette.TryGetTileDefinition(indexOfTileset, indexOfTileInTileset).material;
            }
        }
        #endregion

        #region CHUNK CLASS
        [System.Serializable]
        public class MAPGrid_TilemapChunk
        {
            // Tilemap
            [NonSerialized] public bool isCulled = false;

            [SerializeField] public bool isFull = false;

            [SerializeField] public Vector3Int indexInChunkMap;
            [SerializeField] public int indexOfSavedData = -1;

            [SerializeField] public Vector3 worldPosition;

            [SerializeField] public Vector3Int unscaledChunkSize;
            [SerializeField] public Vector3 cellSize = Vector3.one;

            [NonSerialized] public MAPGrid_PlacedTile[,,] tileGrid = new MAPGrid_PlacedTile[1, 1, 1];
            [SerializeReference] public List<MAPGrid_PlacedTile> serializableTileList = new List<MAPGrid_PlacedTile>();
            [SerializeField] public List<Vector3Int> placedTilesInChunk = new List<Vector3Int>();

            // Prefab Tile Type Stuff
            private List<Vector3Int> prefabTilesToUpdate = new List<Vector3Int>();
            //

            [SerializeField] public bool hasChanged = true;

            // Scene
            [SerializeField] public MAPGrid_ChunkLayer[] chunkLayers = new MAPGrid_ChunkLayer[0];
            [SerializeField] public GameObject thisSceneObject;

            [SerializeField] public int indexOfSceneObject = -1;

            [SerializeField] private Mesh internal_PrimitiveMesh_Cube;

            private Transform cached_TilemapTransform;
            private MAPGrid_Tilemap cached_Tilemap;
            private MAPGrid_TilesetPalette_ScriptableObject cached_palette;

            public void CreateChunk(MAPGrid_Tilemap theTilemap, Vector3 newWorldPosition, Vector3Int newIndexInChunkMap)
            {
                hasCalculatedNeighbors = false;

                indexInChunkMap = newIndexInChunkMap;

                worldPosition = newWorldPosition;

                unscaledChunkSize = theTilemap.chunkSize;
                cellSize = theTilemap.cellSize;

                tileGrid = new MAPGrid_PlacedTile[unscaledChunkSize.x, unscaledChunkSize.y, unscaledChunkSize.z];

                for (int x = 0; x < tileGrid.GetLength(0); x++)
                {
                    for (int y = 0; y < tileGrid.GetLength(1); y++)
                    {
                        for (int z = 0; z < tileGrid.GetLength(2); z++)
                        {
                            tileGrid[x, y, z] = null;
                            serializableTileList.Add(tileGrid[x, y, z]);
                        }
                    }
                }
            }

            public MAPGrid_PlacedTile CreateTileAtPosition(Vector3 position, MAPGrid_Tilemap theTilemap)
            {
                return CreateTileAtIndex(GetTileIndexByPosition(position), theTilemap);
            }

            public MAPGrid_PlacedTile CreateTileAtIndex(Vector3Int tileIndex, MAPGrid_Tilemap theTilemap)
            {
                if (tileGrid[tileIndex.x, tileIndex.y, tileIndex.z] != null)
                {
                    return tileGrid[tileIndex.x, tileIndex.y, tileIndex.z];
                }

                Vector3 halfSize = unscaledChunkSize;
                halfSize.x /= 2f;
                halfSize.y /= 2f;
                halfSize.z /= 2f;

                Vector3 gridPosition = Vector3.zero;
                gridPosition.Set(tileIndex.x - halfSize.x, tileIndex.y - halfSize.y, tileIndex.z - halfSize.z);
                Vector3 cellPos = theTilemap.SnapToGrid(worldPosition) + Vector3.Scale(gridPosition, theTilemap.cellSize);

                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z] = new MAPGrid_PlacedTile();

                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].indexInChunk = new Vector3Int(tileIndex.x, tileIndex.y, tileIndex.z);

                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].isFull = false;
                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].worldPosition = cellPos;
                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].meshRotation = Vector3.zero;
                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].customTileRotation = Vector3.zero;
                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].usedRuleRotation = Vector3.zero;

                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].indexInChunkMap = indexInChunkMap;

                serializableTileList[(tileIndex.x * tileGrid.GetLength(1) * tileGrid.GetLength(2)) + (tileIndex.y * tileGrid.GetLength(2) + tileIndex.z)] = tileGrid[tileIndex.x, tileIndex.y, tileIndex.z];

                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z].CalculateNeighboringTiles(theTilemap);

                MAPGrid_PlacedTile[] neighbors = MAPGrid_TileDefinition.TileRelation.GetNeighboringTiles_0_Degrees_Y(theTilemap, tileGrid[tileIndex.x, tileIndex.y, tileIndex.z]);

                for (int i = 0; i < neighbors.Length; i++)
                {
                    if (neighbors[i] != null)
                    {
                        neighbors[i].CalculateNeighboringTiles(theTilemap);
                    }
                }

                return tileGrid[tileIndex.x, tileIndex.y, tileIndex.z];
            }

            public void DestroyTileAtIndex(Vector3Int tileIndex)
            {
                serializableTileList[(tileIndex.x * tileGrid.GetLength(1) * tileGrid.GetLength(2)) + (tileIndex.y * tileGrid.GetLength(2) + tileIndex.z)] = null;
                tileGrid[tileIndex.x, tileIndex.y, tileIndex.z] = null;

                hasChanged = true;
            }

            [NonSerialized] public bool hasCalculatedNeighbors = false;
            public void TryCalculateNeighboringTiles(MAPGrid_Tilemap theTilemap)
            {
                if (hasCalculatedNeighbors)
                {
                    return;
                }

                hasCalculatedNeighbors = true;

                int gridX = tileGrid.GetLength(0);
                int gridY = tileGrid.GetLength(1);
                int gridZ = tileGrid.GetLength(2);

                // Iterate through the grid
                for (int x = 0; x < gridX; x++)
                {
                    for (int y = 0; y < gridY; y++)
                    {
                        for (int z = 0; z < gridZ; z++)
                        {
                            if (tileGrid[x, y, z] != null)
                            {
                                tileGrid[x, y, z].CalculateNeighboringTiles(theTilemap);
                            }
                        }
                    }
                }
            }

            public void ClearNeighboringTileIndices()
            {
                if (!hasCalculatedNeighbors)
                {
                    return;
                }

                hasCalculatedNeighbors = false;

                int gridX = tileGrid.GetLength(0);
                int gridY = tileGrid.GetLength(1);
                int gridZ = tileGrid.GetLength(2);

                // Iterate through the grid
                for (int x = 0; x < gridX; x++)
                {
                    for (int y = 0; y < gridY; y++)
                    {
                        for (int z = 0; z < gridZ; z++)
                        {
                            if (tileGrid[x, y, z] != null)
                            {
                                tileGrid[x, y, z].ClearNeighboringTileIndices();
                            }
                        }
                    }
                }
            }

            public void DestroyChunkObject()
            {
                if (thisSceneObject != null)
                {
                    GameObject.DestroyImmediate(thisSceneObject);
                }
            }

            public void SetIndexInChunkMap(Vector3Int newIndex)
            {
                indexInChunkMap = newIndex;

                for (int x = 0; x < tileGrid.GetLength(0); x++)
                {
                    for (int y = 0; y < tileGrid.GetLength(1); y++)
                    {
                        for (int z = 0; z < tileGrid.GetLength(2); z++)
                        {
                            if (tileGrid[x, y, z] != null)
                            {
                                tileGrid[x, y, z].indexInChunkMap = newIndex;
                            }
                        }
                    }
                }
            }

            public void LoadChunkData()
            {
                tileGrid = new MAPGrid_PlacedTile[unscaledChunkSize.x, unscaledChunkSize.y, unscaledChunkSize.z];

                int serializedTileIndex = 0;

                for (int x = 0; x < tileGrid.GetLength(0); x++)
                {
                    for (int y = 0; y < tileGrid.GetLength(1); y++)
                    {
                        for (int z = 0; z < tileGrid.GetLength(2); z++)
                        {
                            if (serializableTileList[serializedTileIndex] != null && !serializableTileList[serializedTileIndex].isFull)
                            {
                                serializableTileList[serializedTileIndex] = null;
                            }
                            tileGrid[x, y, z] = serializableTileList[serializedTileIndex];
                            serializedTileIndex++;
                        }
                    }
                }
            }

            public MAPGrid_PlacedTile GetTileByIndex(Vector3Int index)
            {
                return tileGrid[index.x, index.y, index.z];
            }

            public MAPGrid_PlacedTile TryGetTileByPosition(Vector3 lookupPosition)
            {
                Vector3Int tileIndex = GetTileIndexByPosition(lookupPosition);

                return tileGrid[tileIndex.x, tileIndex.y, tileIndex.z];
            }

            public Vector3Int GetTileIndexByPosition(Vector3 lookupPosition)
            {
                Vector3 tileSearchOffset = cellSize / 2f;
                Vector3 halfChunkSize = Vector3.Scale(unscaledChunkSize, cellSize) / 2f;

                Vector3Int tileIndex = new Vector3Int(Mathf.RoundToInt(MathF.Floor(((lookupPosition.x - worldPosition.x + halfChunkSize.x)) / cellSize.x)),
                Mathf.RoundToInt(MathF.Floor(((lookupPosition.y - worldPosition.y + halfChunkSize.y + tileSearchOffset.y)) / cellSize.y)),
                Mathf.RoundToInt(MathF.Floor(((lookupPosition.z - worldPosition.z + halfChunkSize.z)) / cellSize.z)));

                return tileIndex;
            }

            public void ToggleVisibility(bool isVisible, MAPGrid_Master tileMasterScript)
            {
                bool shouldRebuild = false;

                if (isCulled && isVisible)
                {
                    shouldRebuild = true;
                }

                isCulled = !isVisible;

                if (thisSceneObject != null)
                {
                    thisSceneObject.SetActive(isVisible);
                }

                if (shouldRebuild && cached_TilemapTransform != null && cached_Tilemap != null && cached_palette)
                {
                    UpdateChunk(cached_TilemapTransform, cached_Tilemap, cached_palette);
                }

                if (isCulled)
                {
                    ClearNeighboringTileIndices();
                }
                else if (tileMasterScript != null && tileMasterScript.gameObject.activeSelf)
                {
                    tileMasterScript.StartCoroutine(TryCalculateNeighboringTiles_Async(tileMasterScript.thisTilemap));
                }
            }

            public IEnumerator TryCalculateNeighboringTiles_Async(MAPGrid_Tilemap theTilemap)
            {
                int gridX = tileGrid.GetLength(0);
                int gridY = tileGrid.GetLength(1);
                int gridZ = tileGrid.GetLength(2);

                if (!hasCalculatedNeighbors)
                {
                    // Iterate through the grid
                    for (int x = 0; x < gridX; x++)
                    {
                        for (int y = 0; y < gridY; y++)
                        {
                            for (int z = 0; z < gridZ; z++)
                            {
                                if (tileGrid[x, y, z] != null)
                                {
                                    tileGrid[x, y, z].CalculateNeighboringTiles(theTilemap);
                                }
                            }

                            yield return new WaitForEndOfFrame();
                        }
                    }

                    hasCalculatedNeighbors = true;
                }
            }

            public void UpdatePrefabInstance(Vector3Int indexOfTile, MAPGrid_TilesetPalette_ScriptableObject theTilesetPalette)
            {
                MAPGrid_PlacedTile thisPlacedTile = tileGrid[indexOfTile.x, indexOfTile.y, indexOfTile.z];

                if (thisPlacedTile == null)
                {
                    return;
                }

                GameObject prefabDefinition = thisPlacedTile.GetUsedPrefab(theTilesetPalette);

                if (thisPlacedTile.spawnedPrefabInstance != null)
                {
                    bool shouldDestroyExistingObject = !thisPlacedTile.isFull;

                    if (Application.isEditor && !Application.isPlaying)
                    {
#if UNITY_EDITOR
                        if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(thisPlacedTile.spawnedPrefabInstance) && thisPlacedTile.spawnedPrefabInstance != prefabDefinition)
                        {
                            shouldDestroyExistingObject = true;
                        }
#endif
                    }

                    if (shouldDestroyExistingObject)
                    {
                        GameObject.DestroyImmediate(thisPlacedTile.spawnedPrefabInstance);
                        thisPlacedTile.hadPrefabInstance = false;
                    }
                }

                if (thisPlacedTile.spawnedPrefabInstance == null && thisPlacedTile.isFull)
                {
                    if (Application.isPlaying && !thisPlacedTile.hadPrefabInstance)
                    {
                        thisPlacedTile.spawnedPrefabInstance = GameObject.Instantiate(prefabDefinition, thisPlacedTile.worldPosition + thisPlacedTile.meshOffset, Quaternion.Euler(thisPlacedTile.usedRuleRotation + thisPlacedTile.meshRotation));
                    }
                    else if (Application.isEditor && !Application.isPlaying)
                    {
#if UNITY_EDITOR
                        thisPlacedTile.spawnedPrefabInstance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefabDefinition);
#endif
                    }

                    if (thisPlacedTile.spawnedPrefabInstance != null)
                    {
                        thisPlacedTile.spawnedPrefabInstance.transform.parent = thisSceneObject.transform;
                        thisPlacedTile.spawnedPrefabInstance.transform.position = thisPlacedTile.worldPosition + thisPlacedTile.meshOffset;
                        thisPlacedTile.spawnedPrefabInstance.transform.eulerAngles = thisPlacedTile.usedRuleRotation + thisPlacedTile.meshRotation + thisPlacedTile.customTileRotation;

                        thisPlacedTile.spawnedPrefabInstance.transform.localScale = Vector3.Scale(prefabDefinition.transform.localScale, thisPlacedTile.meshScale);

                        thisPlacedTile.spawnedPrefabInstance.name = prefabDefinition.name + " - Offset: " + thisPlacedTile.meshOffset;

                        thisPlacedTile.hadPrefabInstance = true;
                    }
                }
            }

            public bool TryRemoveOccludedTiles()
            {
                bool didRemoveTiles = false;

                List<Vector3Int> removeIndices = new List<Vector3Int>();
                MAPGrid_PlacedTile thisTile;
                for (int i = 0; i < placedTilesInChunk.Count; i++)
                {
                    thisTile = tileGrid[placedTilesInChunk[i].x, placedTilesInChunk[i].y, placedTilesInChunk[i].z];

                    if (thisTile != null && thisTile.isFull && thisTile.isOccluded)
                    {
                        thisTile.isFull = false;
                        thisTile.isOccluded = false;

                        thisTile.indexOfRuleSubTile = -1;
                        thisTile.indexOfRuleState = -1;

                        thisTile.meshRotation = Vector3.zero;
                        thisTile.customTileRotation = Vector3.zero;
                        thisTile.usedRuleRotation = Vector3.zero;

                        removeIndices.Add(placedTilesInChunk[i]);

                        didRemoveTiles = true;
                    }
                }

                for (int i = 0; i < removeIndices.Count; i++)
                {
                    placedTilesInChunk.Remove(removeIndices[i]);
                }

                return didRemoveTiles;
            }

            public void UpdateChunk(Transform tilemapTransform, MAPGrid_Tilemap theTilemap, MAPGrid_TilesetPalette_ScriptableObject thePalette)
            {
                cached_TilemapTransform = tilemapTransform;
                cached_Tilemap = theTilemap;
                cached_palette = thePalette;

                // Determine whether this chunk is full.
                isFull = placedTilesInChunk.Count > 0;

                if (!hasChanged || (isCulled && Application.isPlaying))
                {
                    return;
                }

                hasChanged = false;

                if (!isFull)
                {
                    if (thisSceneObject != null)
                    {
                        GameObject.DestroyImmediate(thisSceneObject);
                        indexOfSceneObject = -1;
                    }
                    return;
                }

                // Recombine the chunks meshes and colliders.
                RebuildChunk(theTilemap, thePalette);

                if (thisSceneObject == null)
                {
                    thisSceneObject = new GameObject();

                    thisSceneObject.transform.parent = tilemapTransform;
                }

                indexOfSceneObject = thisSceneObject.transform.GetSiblingIndex();

                thisSceneObject.name = "Tilemap Chunk - " + indexOfSceneObject;

                thisSceneObject.transform.position = worldPosition;

                for (int prefabTileIndex = 0; prefabTileIndex < prefabTilesToUpdate.Count; prefabTileIndex++)
                {
                    UpdatePrefabInstance(prefabTilesToUpdate[prefabTileIndex], thePalette);
                }

                prefabTilesToUpdate.Clear();

                // Create or modify the scene objects for this chunk.
                for (int layerIndex = 0; layerIndex < chunkLayers.Length; layerIndex++)
                {
                    // Mesh Collider for the world layer
                    MeshCollider meshCollider = null;
                    if (chunkLayers[layerIndex].sceneObject == null)
                    {
                        chunkLayers[layerIndex].sceneObject = new GameObject();

                        meshCollider = chunkLayers[layerIndex].sceneObject.AddComponent<MeshCollider>();
                    }
                    else
                    {
                        meshCollider = chunkLayers[layerIndex].sceneObject.GetComponent<MeshCollider>();
                    }

                    chunkLayers[layerIndex].sceneObject.transform.parent = thisSceneObject.transform;
                    chunkLayers[layerIndex].sceneObject.transform.localPosition = Vector3.zero;

                    chunkLayers[layerIndex].indexOfSceneObject = chunkLayers[layerIndex].sceneObject.transform.GetSiblingIndex();

                    chunkLayers[layerIndex].sceneObject.layer = chunkLayers[layerIndex].layer;

                    chunkLayers[layerIndex].sceneObject.name = "Tile Layer - " + LayerMask.LayerToName(chunkLayers[layerIndex].layer);

                    if (meshCollider.sharedMesh)
                    {
                        GameObject.DestroyImmediate(meshCollider.sharedMesh);
                    }

                    meshCollider.sharedMesh = chunkLayers[layerIndex].colliderMesh;
                    //

                    // The visible meshes
                    for (int meshIndex = 0; meshIndex < chunkLayers[layerIndex].meshes.Length; meshIndex++)
                    {
                        if (chunkLayers[layerIndex].meshes[meshIndex].combinedMesh == null || chunkLayers[layerIndex].meshes[meshIndex].material == null)
                        {
                            continue;
                        }

                        MeshFilter meshFilter = null;
                        MeshRenderer meshRenderer = null;

                        if (chunkLayers[layerIndex].meshes[meshIndex].sceneObject == null)
                        {
                            chunkLayers[layerIndex].meshes[meshIndex].sceneObject = new GameObject();

                            meshRenderer = chunkLayers[layerIndex].meshes[meshIndex].sceneObject.AddComponent<MeshRenderer>();
                            meshFilter = chunkLayers[layerIndex].meshes[meshIndex].sceneObject.AddComponent<MeshFilter>();
                        }
                        else
                        {
                            meshRenderer = chunkLayers[layerIndex].meshes[meshIndex].sceneObject.GetComponent<MeshRenderer>();
                            meshFilter = chunkLayers[layerIndex].meshes[meshIndex].sceneObject.GetComponent<MeshFilter>();
                        }

                        chunkLayers[layerIndex].meshes[meshIndex].sceneObject.transform.parent = chunkLayers[layerIndex].sceneObject.transform;
                        chunkLayers[layerIndex].meshes[meshIndex].sceneObject.transform.localPosition = Vector3.zero;
                        chunkLayers[layerIndex].meshes[meshIndex].indexOfSceneObject = chunkLayers[layerIndex].meshes[meshIndex].sceneObject.transform.GetSiblingIndex();

                        if (meshFilter.sharedMesh)
                        {
                            GameObject.DestroyImmediate(meshFilter.sharedMesh);
                        }

                        chunkLayers[layerIndex].meshes[meshIndex].sceneObject.layer = chunkLayers[layerIndex].layer;
                        meshFilter.sharedMesh = chunkLayers[layerIndex].meshes[meshIndex].combinedMesh;
                        meshRenderer.sharedMaterial = chunkLayers[layerIndex].meshes[meshIndex].material;

                        chunkLayers[layerIndex].meshes[meshIndex].sceneObject.name = "Combined Mesh - " + chunkLayers[layerIndex].meshes[meshIndex].material.name;
                        if (chunkLayers[layerIndex].meshes[meshIndex].smoothingAngle > 0)
                        {
                            chunkLayers[layerIndex].meshes[meshIndex].sceneObject.name += " (Smoothed " + chunkLayers[layerIndex].meshes[meshIndex].smoothingAngle + "°)";
                        }

#if UNITY_EDITOR
                        UnityEditor.GameObjectUtility.SetStaticEditorFlags(chunkLayers[layerIndex].meshes[meshIndex].sceneObject, chunkLayers[layerIndex].meshes[meshIndex].staticFlags);
                        if (chunkLayers[layerIndex].meshes[meshIndex].staticFlags != 0)
                        {
                            chunkLayers[layerIndex].meshes[meshIndex].sceneObject.name += " (has static flags)";
                        }
#endif
                        //meshFilter.ShrinkWrapOpenEdges();
                    }
                    //

                    if (chunkLayers[layerIndex].sceneObject.transform.childCount == 0)
                    {
                        GameObject.DestroyImmediate(chunkLayers[layerIndex].sceneObject);
                    }

                    chunkLayers[layerIndex].CleanUpTempArrays();
                }

                hasChanged = false;
            }

            private void RebuildChunk(MAPGrid_Tilemap theTilemap, MAPGrid_TilesetPalette_ScriptableObject tilesetPalette)
            {
                // Destroy our existing scene objects

                prefabTilesToUpdate.Clear();

                indexOfSceneObject = -1;

                for (int existingLayerIndex = 0; existingLayerIndex < chunkLayers.Length; existingLayerIndex++)
                {
                    GameObject.DestroyImmediate(chunkLayers[existingLayerIndex].sceneObject);
                }

                // Load the primitive collider mesh
                if (internal_PrimitiveMesh_Cube == null)
                {
                    GameObject primitiveCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    internal_PrimitiveMesh_Cube = primitiveCube.GetComponent<MeshFilter>().sharedMesh;

                    GameObject.DestroyImmediate(primitiveCube);
                }

                List<MAPGrid_ChunkLayer> tempChunkLayerList = new List<MAPGrid_ChunkLayer>();

                List<MAPGrid_ChunkMesh> meshList = new List<MAPGrid_ChunkMesh>();

                MAPGrid_PlacedTile thisTile;
                MAPGrid_TileDefinition thisTileDefinition;
                Material theMaterialToUse;
                Mesh thisTileMesh;

                for (int currentTileIndex = 0; currentTileIndex < placedTilesInChunk.Count; currentTileIndex++)
                {
                    thisTile = tileGrid[placedTilesInChunk[currentTileIndex].x, placedTilesInChunk[currentTileIndex].y, placedTilesInChunk[currentTileIndex].z];

                    if (thisTile == null || !thisTile.isFull || thisTile.isOccluded)
                    {
                        continue;
                    }

                    thisTileDefinition = thisTile.GetTileDefinition(tilesetPalette);

                    if (thisTileDefinition == null)
                    {
                        continue;
                    }

                    // Get the used properties.
                    theMaterialToUse = thisTile.GetUsedMaterial(tilesetPalette);
                    int usedLayer = thisTile.GetUsedRenderLayer(tilesetPalette);
                    int theSmoothingAngleToUse = thisTile.GetTileDefinition(tilesetPalette).smoothMeshSeams ? thisTile.GetTileDefinition(tilesetPalette).meshSmoothingAngle : 0;

                    // Checking and adding of each layer.
                    int indexOfThisLayer = -1;
                    for (int currentLayerIndex = 0; currentLayerIndex < tempChunkLayerList.Count; currentLayerIndex++)
                    {
                        if (usedLayer == tempChunkLayerList[currentLayerIndex].layer)
                        {
                            indexOfThisLayer = currentLayerIndex;
                            break;
                        }
                    }

                    if (indexOfThisLayer == -1)
                    {
                        MAPGrid_ChunkLayer newChunkLayer = new MAPGrid_ChunkLayer();

                        newChunkLayer.layer = usedLayer;

                        tempChunkLayerList.Add(newChunkLayer);
                        indexOfThisLayer = tempChunkLayerList.Count - 1;
                    }
                    //

                    // Mesh grouping by material, moothing angle, and static flags
                    int indexOfThisMeshGroup = -1;
                    for (int currentGroupIndex = 0; currentGroupIndex < tempChunkLayerList[indexOfThisLayer].tempMeshGroups.Count; currentGroupIndex++)
                    {
                        bool doStaticFlagsMatch = true;
#if UNITY_EDITOR
                        doStaticFlagsMatch = thisTile.GetTileDefinition(tilesetPalette).staticFlags == tempChunkLayerList[indexOfThisLayer].tempMeshGroups[currentGroupIndex].staticFlags;
#endif

                        if (theMaterialToUse == tempChunkLayerList[indexOfThisLayer].tempMeshGroups[currentGroupIndex].material
                            && theSmoothingAngleToUse == tempChunkLayerList[indexOfThisLayer].tempMeshGroups[currentGroupIndex].smoothingAngle
                            && doStaticFlagsMatch)
                        {
                            indexOfThisMeshGroup = currentGroupIndex;
                            break;
                        }
                    }

                    if (indexOfThisMeshGroup == -1)
                    {
                        MAPGrid_ChunkMesh newChunkMesh = new MAPGrid_ChunkMesh();

                        newChunkMesh.material = theMaterialToUse;
                        newChunkMesh.smoothingAngle = theSmoothingAngleToUse;
#if UNITY_EDITOR
                        newChunkMesh.staticFlags = thisTile.GetTileDefinition(tilesetPalette).staticFlags;
#endif

                        tempChunkLayerList[indexOfThisLayer].tempMeshGroups.Add(newChunkMesh);
                        indexOfThisMeshGroup = tempChunkLayerList[indexOfThisLayer].tempMeshGroups.Count - 1;
                    }

                    // Calculate the intersection of adjacent tiles.
                    MAPGrid_TileDefinition.RuleTileLayer thisTileIntersectionLayers = thisTile.GetTileIntersectionLayers(tilesetPalette);
                    MAPGrid_PlacedTile[] usedIntersectionTiles = null;
                    MAPGrid_PlacedTile[] neighborPositions = MAPGrid_TileDefinition.TileRelation.GetNeighboringTiles_0_Degrees_Y(theTilemap, thisTile);

                    if (thisTileIntersectionLayers != MAPGrid_TileDefinition.RuleTileLayer.None)
                    {
                        // start at 9 and end before 18, these are only the neighbors at the same height as the tile.
                        for (int currentNeighborIndex = 9; currentNeighborIndex < 18; currentNeighborIndex++)
                        {
                            // If the neighbor is diagonal from the tile and we should ignore diagonals, skip it.
                            if (!thisTileDefinition.allowDiagonalIntersection && (currentNeighborIndex == 9 || currentNeighborIndex == 11 || currentNeighborIndex == 15 || currentNeighborIndex == 17))
                            {
                                continue;
                            }

                            MAPGrid_PlacedTile currentNeighbor = neighborPositions[currentNeighborIndex];

                            if (currentNeighbor != null && currentNeighbor.worldPosition.y == thisTile.worldPosition.y && tilesetPalette.CheckTilesetsShouldInteract(thisTile.indexOfTileset, currentNeighbor.indexOfTileset))
                            {
                                if (currentNeighbor.isFull)
                                {
                                    if (MAPGrid_TileDefinition.DoesTileLayerShareFlag(currentNeighbor.GetRuleTileLayer(tilesetPalette), thisTileIntersectionLayers))
                                    {
                                        // Placement Mask Check
                                        bool intersectionPlacementMaskPasses = false;
                                        Vector3 downPos = currentNeighbor.worldPosition;
                                        downPos.y -= cellSize.y;

                                        bool isTileBelow = theTilemap.TryGetTileByPosition(downPos, out MAPGrid_PlacedTile placementCheckTile) && placementCheckTile.isFull;

                                        if (isTileBelow)
                                        {
                                            if (MAPGrid_TileDefinition.DoesTileLayerShareFlag(thisTileDefinition.tilePlacementMask, placementCheckTile.GetRuleTileLayer(tilesetPalette)) || thisTileDefinition.tilePlacementMask == MAPGrid_TileDefinition.RuleTileLayer.Any)
                                            {
                                                intersectionPlacementMaskPasses = true;
                                            }
                                        }
                                        else if (thisTileDefinition.tilePlacementMask == MAPGrid_TileDefinition.RuleTileLayer.None || thisTileDefinition.tilePlacementMask == MAPGrid_TileDefinition.RuleTileLayer.Any)
                                        {
                                            intersectionPlacementMaskPasses = true;
                                        }
                                        //

                                        if (!intersectionPlacementMaskPasses)
                                        {
                                            continue;
                                        }

                                        MAPGrid_PlacedTile tempTile = thisTile.CopySelf();
                                        tempTile.worldPosition = currentNeighbor.worldPosition;
                                        tempTile.indexInChunk = currentNeighbor.indexInChunk;
                                        tempTile.indexInChunkMap = currentNeighbor.indexInChunkMap;
                                        tempTile.CalculateNeighboringTiles(theTilemap);

                                        MAPGrid_PlacedTile[] virtualTiles = MAPGrid_TileDefinition.TileRelation.GetNeighboringTiles_0_Degrees_Y(theTilemap, tempTile);

                                        for (int virtTileIndex = 0; virtTileIndex < virtualTiles.Length; virtTileIndex++)
                                        {
                                            if (virtualTiles[virtTileIndex] == null || (virtualTiles[virtTileIndex] != null && virtualTiles[virtTileIndex].isFull && MAPGrid_TileDefinition.DoesTileLayerShareFlag(virtualTiles[virtTileIndex].GetRuleTileLayer(tilesetPalette), thisTileIntersectionLayers) && virtTileIndex > 8 && virtTileIndex < 18))
                                            {
                                                virtualTiles[virtTileIndex] = MAPGrid_PlacedTile.blankTile;
                                            }
                                        }

                                        theTilemap.SolveVirtualRuleTile(tempTile, tilesetPalette, virtualTiles);

                                        Vector3 intersectionMeshOffset = Vector3.zero;
                                        Vector3 intersectionMeshScale = thisTile.meshScale;

                                        float scaleMultiplier = 1f; // 0.95f;
                                        float offsetMultiplier = 1f - scaleMultiplier;

                                        if (currentNeighbor.worldPosition.x > thisTile.worldPosition.x)
                                        {
                                            float scaleFactor = intersectionMeshScale.x * scaleMultiplier;
                                            float offsetFactor = intersectionMeshScale.x * offsetMultiplier;
                                            intersectionMeshScale.x = scaleFactor;
                                            intersectionMeshOffset.x -= offsetFactor / 2f;
                                        }
                                        else if (currentNeighbor.worldPosition.x < thisTile.worldPosition.x)
                                        {
                                            float scaleFactor = intersectionMeshScale.x * scaleMultiplier;
                                            float offsetFactor = intersectionMeshScale.x * offsetMultiplier;
                                            intersectionMeshScale.x = scaleFactor;
                                            intersectionMeshOffset.x += offsetFactor / 2f;
                                        }
                                        else if (currentNeighbor.worldPosition.z > thisTile.worldPosition.z)
                                        {
                                            float scaleFactor = intersectionMeshScale.z * scaleMultiplier;
                                            float offsetFactor = intersectionMeshScale.z * offsetMultiplier;
                                            intersectionMeshScale.z = scaleFactor;
                                            intersectionMeshOffset.z -= offsetFactor / 2f;
                                        }
                                        else if (currentNeighbor.worldPosition.z < thisTile.worldPosition.z)
                                        {
                                            float scaleFactor = intersectionMeshScale.z * scaleMultiplier;
                                            float offsetFactor = intersectionMeshScale.z * offsetMultiplier;
                                            intersectionMeshScale.z = scaleFactor;
                                            intersectionMeshOffset.z += offsetFactor / 2f;
                                        }

                                        Mesh usedMesh = tempTile.GetUsedMesh(tilesetPalette);

                                        if (usedMesh != null)
                                        {
                                            tempChunkLayerList[indexOfThisLayer].tempMeshGroups[indexOfThisMeshGroup].tempMeshList.Add(usedMesh);
                                            tempChunkLayerList[indexOfThisLayer].tempMeshGroups[indexOfThisMeshGroup].tempMeshMatricesList.Add(Matrix4x4.TRS(-worldPosition + tempTile.worldPosition + intersectionMeshOffset + thisTile.meshOffset, Quaternion.Euler(tempTile.usedRuleRotation + tempTile.meshRotation + tempTile.customTileRotation), intersectionMeshScale));
                                        }

                                        if (CalculateIndividualTileCollider(tempTile, theTilemap, tilesetPalette, out Mesh tempColliderMesh, out Matrix4x4 tempColliderMatrix))
                                        {
                                            tempChunkLayerList[indexOfThisLayer].tempColliderMeshList.Add(tempColliderMesh);
                                            tempChunkLayerList[indexOfThisLayer].tempColliderMeshMatricesList.Add(tempColliderMatrix);
                                        }

                                        if (usedIntersectionTiles == null)
                                        {
                                            usedIntersectionTiles = new MAPGrid_PlacedTile[27];
                                        }

                                        usedIntersectionTiles[currentNeighborIndex] = tempTile;
                                    }
                                }
                            }
                        }
                    }

                    if (usedIntersectionTiles != null && usedIntersectionTiles.Length > 0)
                    {
                        for (int virtTileIndex = 0; virtTileIndex < usedIntersectionTiles.Length; virtTileIndex++)
                        {
                            if (usedIntersectionTiles[virtTileIndex] != null && usedIntersectionTiles[virtTileIndex].isFull)
                            {
                                if (MAPGrid_TileDefinition.DoesTileLayerShareFlag(usedIntersectionTiles[virtTileIndex].GetRuleTileLayer(tilesetPalette), thisTile.GetAffectedRuleTileLayers(tilesetPalette)))
                                {
                                    neighborPositions[virtTileIndex] = usedIntersectionTiles[virtTileIndex];
                                }
                            }
                        }

                        theTilemap.SolveVirtualRuleTile(thisTile, tilesetPalette, neighborPositions);
                    }
                    //

                    thisTileMesh = thisTile.GetUsedMesh(tilesetPalette);

                    if (thisTileMesh != null)
                    {
                        if (theMaterialToUse == null)
                        {
                            Debug.LogError("No Material was selected for the tile " + thisTileDefinition.name + ". No mesh will be generated.");
                        }

                        // Throw an error if the mesh isn't readable
                        if (!thisTileMesh.isReadable)
                        {
                            Debug.LogError("Failed to create combined mesh. Make sure " + thisTileMesh.name + " has 'Read/Write' enabled in the import settings.");
                        }
                        else
                        {
                            // Add this tile's mesh to the list of meshes for combination by the JOBS system
                            tempChunkLayerList[indexOfThisLayer].tempMeshGroups[indexOfThisMeshGroup].smoothMeshSeams = thisTileDefinition.smoothMeshSeams;
                            tempChunkLayerList[indexOfThisLayer].tempMeshGroups[indexOfThisMeshGroup].meshSmoothingAngle = thisTileDefinition.meshSmoothingAngle;
                            tempChunkLayerList[indexOfThisLayer].tempMeshGroups[indexOfThisMeshGroup].tempMeshList.Add(thisTileMesh);
                            tempChunkLayerList[indexOfThisLayer].tempMeshGroups[indexOfThisMeshGroup].tempMeshMatricesList.Add(Matrix4x4.TRS(-worldPosition + thisTile.worldPosition + thisTile.meshOffset, Quaternion.Euler(thisTile.usedRuleRotation + thisTile.meshRotation + thisTile.customTileRotation), thisTile.meshScale));
                        }
                    }

                    // Add this tile mesh to the list of combine instances for the collider of the current layer.
                    if (CalculateIndividualTileCollider(thisTile, theTilemap, tilesetPalette, out Mesh usingColliderMesh, out Matrix4x4 usedColliderMatrix))
                    {
                        tempChunkLayerList[indexOfThisLayer].tempColliderMeshList.Add(usingColliderMesh);
                        tempChunkLayerList[indexOfThisLayer].tempColliderMeshMatricesList.Add(usedColliderMatrix);
                    }

                    GameObject thisPrefab = thisTile.GetUsedPrefab(tilesetPalette);

                    if (thisPrefab != null)
                    {
                        prefabTilesToUpdate.Add(thisTile.indexInChunk);
                    }
                }

                // Combine the meshes for each layer collider.
                for (int currentLayerIndex = 0; currentLayerIndex < tempChunkLayerList.Count; currentLayerIndex++)
                {
                    MAPGrid_ChunkLayer currentLayer = tempChunkLayerList[currentLayerIndex];

                    // MESHES
                    for (int currentMeshGroupIndex = 0; currentMeshGroupIndex < currentLayer.tempMeshGroups.Count; currentMeshGroupIndex++)
                    {
                        if (currentLayer.tempMeshGroups[currentMeshGroupIndex].tempMeshList.Count > 0)
                        {
                            // JOBS START
                            var jobsMeshList = currentLayer.tempMeshGroups[currentMeshGroupIndex].tempMeshList;
                            var jobsMatricesList = currentLayer.tempMeshGroups[currentMeshGroupIndex].tempMeshMatricesList;

                            var visualMeshDataJob = new ProcessVisualMeshDataJob();
                            visualMeshDataJob.CreateInputArrays(jobsMeshList.Count);
                            var visual_inputMeshes = new List<Mesh>();

                            var visualMeshVertexStart = 0;
                            var visualMeshIndexStart = 0;
                            var visualMeshCount = 0;

                            List<Vector2> newUVs_1 = new List<Vector2>();
                            List<Vector2> newUVs_2 = new List<Vector2>();
                            List<Vector2> newUVs_3 = new List<Vector2>();

                            for (var i = 0; i < jobsMeshList.Count; i++)
                            {
                                var currentMesh = jobsMeshList[i];

                                if (currentMesh != null)
                                {
                                    visual_inputMeshes.Add(currentMesh);
                                    visualMeshDataJob.vertexStart[visualMeshCount] = visualMeshVertexStart;
                                    visualMeshDataJob.indexStart[visualMeshCount] = visualMeshIndexStart;
                                    visualMeshDataJob.xform[visualMeshCount] = jobsMatricesList[i];
                                    visualMeshVertexStart += currentMesh.vertexCount;

                                    newUVs_1.AddRange(currentMesh.uv);
                                    newUVs_2.AddRange(currentMesh.uv2);
                                    newUVs_3.AddRange(currentMesh.uv3);

                                    visualMeshIndexStart += (int)currentMesh.GetIndexCount(0);
                                    visualMeshDataJob.bounds[visualMeshCount] = new float3x2(new float3(Mathf.Infinity), new float3(Mathf.NegativeInfinity));
                                    visualMeshCount++;
                                }
                            }

                            // Acquire read-only data for input meshes
                            visualMeshDataJob.meshData = Mesh.AcquireReadOnlyMeshData(visual_inputMeshes);

                            // Create and initialize writable data for the output mesh
                            var outputVisualMeshData = Mesh.AllocateWritableMeshData(1);
                            visualMeshDataJob.outputMesh = outputVisualMeshData[0];
                            visualMeshDataJob.outputMesh.SetIndexBufferParams(visualMeshIndexStart, IndexFormat.UInt32);
                            visualMeshDataJob.outputMesh.SetVertexBufferParams(visualMeshVertexStart,
                                new VertexAttributeDescriptor(VertexAttribute.Position),
                                new VertexAttributeDescriptor(VertexAttribute.Normal, stream: 1));

                            // Launch mesh processing jobs
                            var visualMeshJobHandle = visualMeshDataJob.Schedule(visualMeshCount, 2);

                            // Create destination Mesh object
                            var newVisualMesh = new Mesh();

                            newVisualMesh.name = "Combined Visual Mesh";
                            var visualSMD = new SubMeshDescriptor(0, visualMeshIndexStart, visual_inputMeshes[0].GetTopology(0));
                            visualSMD.firstVertex = 0;
                            visualSMD.vertexCount = visualMeshVertexStart;

                            // Wait for jobs to finish, since we'll have to access the produced mesh/bounds data at this point
                            visualMeshJobHandle.Complete();

                            // Final bounding box of the whole mesh is union of the bounds of individual transformed meshes
                            var visualMeshBounds = new float3x2(new float3(Mathf.Infinity), new float3(Mathf.NegativeInfinity));
                            for (var i = 0; i < visualMeshCount; ++i)
                            {
                                var b = visualMeshDataJob.bounds[i];
                                visualMeshBounds.c0 = math.min(visualMeshBounds.c0, b.c0);
                                visualMeshBounds.c1 = math.max(visualMeshBounds.c1, b.c1);
                            }
                            visualSMD.bounds = new Bounds((visualMeshBounds.c0 + visualMeshBounds.c1) * 0.5f, visualMeshBounds.c1 - visualMeshBounds.c0);
                            visualMeshDataJob.outputMesh.subMeshCount = 1;
                            visualMeshDataJob.outputMesh.SetSubMesh(0, visualSMD, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
                            Mesh.ApplyAndDisposeWritableMeshData(outputVisualMeshData, new[] { newVisualMesh }, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
                            newVisualMesh.bounds = visualSMD.bounds;

                            newVisualMesh.uv = newUVs_1.ToArray();
                            newVisualMesh.uv2 = newUVs_2.ToArray();
                            newVisualMesh.uv3 = newUVs_3.ToArray();

                            //newVisualMesh.FillHoles(0.25f);

                            if (currentLayer.tempMeshGroups[currentMeshGroupIndex].smoothMeshSeams)
                            {
                                newVisualMesh.RecalculateNormalsDisconnected(currentLayer.tempMeshGroups[currentMeshGroupIndex].meshSmoothingAngle);
                            }

                            newVisualMesh.Optimize();
                            currentLayer.tempMeshGroups[currentMeshGroupIndex].combinedMesh = newVisualMesh;

                            // Dispose of the read-only mesh data and temporary bounds array
                            visualMeshDataJob.meshData.Dispose();
                            visualMeshDataJob.bounds.Dispose();
                            // JOBS END
                        }
                    }

                    currentLayer.meshes = currentLayer.tempMeshGroups.ToArray();


                    // COLLIDER
                    if (currentLayer.tempColliderMeshList.Count > 0)
                    {
                        // JOBS START
                        var jobsColliderMeshList = currentLayer.tempColliderMeshList;
                        var jobsColliderMatricesList = currentLayer.tempColliderMeshMatricesList;

                        var colliderMeshDataJobs = new ProcessVisualMeshDataJob();
                        colliderMeshDataJobs.CreateInputArrays(jobsColliderMeshList.Count);
                        var inputMeshes = new List<Mesh>();

                        var vertexStart = 0;
                        var indexStart = 0;
                        var meshCount = 0;

                        for (var i = 0; i < jobsColliderMeshList.Count; i++)
                        {
                            var currentMesh = jobsColliderMeshList[i];

                            if (currentMesh != null)
                            {
                                inputMeshes.Add(currentMesh);
                                colliderMeshDataJobs.vertexStart[meshCount] = vertexStart;
                                colliderMeshDataJobs.indexStart[meshCount] = indexStart;
                                colliderMeshDataJobs.xform[meshCount] = jobsColliderMatricesList[i];
                                vertexStart += currentMesh.vertexCount;

                                indexStart += (int)currentMesh.GetIndexCount(0);
                                colliderMeshDataJobs.bounds[meshCount] = new float3x2(new float3(Mathf.Infinity), new float3(Mathf.NegativeInfinity));
                                meshCount++;
                            }
                        }

                        // Acquire read-only data for input meshes
                        colliderMeshDataJobs.meshData = Mesh.AcquireReadOnlyMeshData(inputMeshes);

                        // Create and initialize writable data for the output mesh
                        var outputMeshData = Mesh.AllocateWritableMeshData(1);
                        colliderMeshDataJobs.outputMesh = outputMeshData[0];
                        colliderMeshDataJobs.outputMesh.SetIndexBufferParams(indexStart, IndexFormat.UInt32);
                        colliderMeshDataJobs.outputMesh.SetVertexBufferParams(vertexStart,
                            new VertexAttributeDescriptor(VertexAttribute.Position),
                            new VertexAttributeDescriptor(VertexAttribute.Normal, stream: 1));

                        // Launch mesh processing jobs
                        var handle = colliderMeshDataJobs.Schedule(meshCount, 2);

                        // Create destination Mesh object
                        var newMesh = new Mesh();

                        newMesh.name = "Combined Collider Mesh";
                        var sm = new SubMeshDescriptor(0, indexStart, inputMeshes[0].GetTopology(0));
                        sm.firstVertex = 0;
                        sm.vertexCount = vertexStart;

                        // Wait for jobs to finish, since we'll have to access the produced mesh/bounds data at this point
                        handle.Complete();

                        // Final bounding box of the whole mesh is union of the bounds of individual transformed meshes
                        var bounds = new float3x2(new float3(Mathf.Infinity), new float3(Mathf.NegativeInfinity));
                        for (var i = 0; i < meshCount; ++i)
                        {
                            var b = colliderMeshDataJobs.bounds[i];
                            bounds.c0 = math.min(bounds.c0, b.c0);
                            bounds.c1 = math.max(bounds.c1, b.c1);
                        }
                        sm.bounds = new Bounds((bounds.c0 + bounds.c1) * 0.5f, bounds.c1 - bounds.c0);
                        colliderMeshDataJobs.outputMesh.subMeshCount = 1;
                        colliderMeshDataJobs.outputMesh.SetSubMesh(0, sm, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
                        Mesh.ApplyAndDisposeWritableMeshData(outputMeshData, new[] { newMesh }, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
                        newMesh.bounds = sm.bounds;

                        newMesh.Weld(0.01f, 0.1f);

                        currentLayer.colliderMesh = newMesh;

                        // Dispose of the read-only mesh data and temporary bounds array
                        colliderMeshDataJobs.meshData.Dispose();
                        colliderMeshDataJobs.bounds.Dispose();
                    }
                    // JOBS END
                }

                chunkLayers = tempChunkLayerList.ToArray();
            }

            private bool CalculateIndividualTileCollider(MAPGrid_PlacedTile thisTile, MAPGrid_Tilemap thisTilemap, MAPGrid_TilesetPalette_ScriptableObject tilesetPalette, out Mesh usedColliderMesh, out Matrix4x4 usedColliderMatrix)
            {
                if (thisTile.GetHasCollider(tilesetPalette))
                {
                    usedColliderMesh = internal_PrimitiveMesh_Cube;
                    bool useTileMesh = false;
                    bool useCustomMesh = false;

                    MAPGrid_TileDefinition.ColliderMode usingColliderMode = thisTile.GetColliderMode(tilesetPalette);

                    if (usingColliderMode == MAPGrid_TileDefinition.ColliderMode.Primitive)
                    {
                        usedColliderMesh = internal_PrimitiveMesh_Cube;
                    }
                    else if (usingColliderMode == MAPGrid_TileDefinition.ColliderMode.CustomMesh)
                    {
                        usedColliderMesh = thisTile.GetColliderMesh(tilesetPalette);
                        useCustomMesh = true;
                    }
                    else if (usingColliderMode == MAPGrid_TileDefinition.ColliderMode.FromTileMesh)
                    {
                        usedColliderMesh = thisTile.GetUsedMesh(tilesetPalette);
                        useTileMesh = true;
                    }

                    if (usedColliderMesh != null)
                    {
                        if (!usedColliderMesh.isReadable)
                        {
                            Debug.LogError("Failed to create collider mesh. Make sure " + usedColliderMesh.name + " has 'Read/Write' enabled in the import settings.");
                        }

                        Vector3 tileColliderSize = thisTile.GetColliderSize(tilesetPalette);

                        Vector3 colliderScale = Vector3.Scale(thisTilemap.cellSize, tileColliderSize);
                        colliderScale = Vector3.Scale(colliderScale, usedColliderMesh.bounds.size);

                        Vector3 colliderOffset = Vector3.zero;
                        colliderOffset.y = -0.5f * thisTilemap.cellSize.y * (1f - tileColliderSize.y);

                        //tempChunkLayerList[indexOfThisLayer].tempColliderMeshList.Add(usedColliderMesh);

                        usedColliderMatrix = Matrix4x4.TRS(-worldPosition + thisTile.worldPosition + colliderOffset, Quaternion.identity, colliderScale);

                        if (useTileMesh)
                        {
                            usedColliderMatrix = Matrix4x4.TRS(-worldPosition + thisTile.worldPosition + thisTile.meshOffset, Quaternion.Euler(thisTile.usedRuleRotation + thisTile.meshRotation + thisTile.customTileRotation), thisTile.meshScale);
                        }
                        else if (useCustomMesh)
                        {
                            usedColliderMatrix = Matrix4x4.TRS(-worldPosition + thisTile.worldPosition + thisTile.meshOffset, Quaternion.Euler(thisTile.usedRuleRotation + thisTile.meshRotation + thisTile.customTileRotation), colliderScale);
                        }

                        //tempChunkLayerList[indexOfThisLayer].tempColliderMeshMatricesList.Add(colliderMatrix);

                        return usedColliderMesh != null;
                    }
                }

                usedColliderMesh = null;
                usedColliderMatrix = Matrix4x4.identity;

                return false;
            }


            [System.Serializable]
            public class MAPGrid_ChunkLayer
            {
                [SerializeField]
                public int layer;

                [NonSerialized] public MAPGrid_ChunkMesh[] meshes;
                [NonSerialized] public Mesh colliderMesh;

                [SerializeField] public GameObject sceneObject;
                [SerializeField] public int indexOfSceneObject = -1;

                // These are used ONLY when constructing a mesh.
                //public List<CombineInstance> tempColliderCombines = new List<CombineInstance>();
                public List<Mesh> tempColliderMeshList = new List<Mesh>();
                public List<Matrix4x4> tempColliderMeshMatricesList = new List<Matrix4x4>();
                public List<MAPGrid_ChunkMesh> tempMeshGroups = new List<MAPGrid_ChunkMesh>();

                public void CleanUpTempArrays()
                {
                    meshes = null;
                    colliderMesh = null;

                    tempColliderMeshList = null;
                    tempColliderMeshMatricesList = null;
                    tempMeshGroups = null;
                }
            }

            [System.Serializable]
            public class MAPGrid_ChunkMesh
            {
                [SerializeField]
                public Material material;
                [SerializeField]
                public Mesh combinedMesh;
                [SerializeField]
                public int smoothingAngle = 0;
#if UNITY_EDITOR
                [SerializeField]
                public UnityEditor.StaticEditorFlags staticFlags = 0;
#endif

                [SerializeField]
                public bool smoothMeshSeams;
                [SerializeField]
                public int meshSmoothingAngle;

                [SerializeField]
                public GameObject sceneObject;
                [SerializeField]
                public int indexOfSceneObject = -1;

                // These are used ONLY when constructing a mesh.
                public List<Mesh> tempMeshList = new List<Mesh>();
                public List<Matrix4x4> tempMeshMatricesList = new List<Matrix4x4>();
            }

            // UNITY JOBS SYSTEM
            public struct MAPGrid_ChunkBuildJob : IJobParallelFor
            {
                public void Execute(int index)
                {
                    throw new NotImplementedException();
                }
            }


            [BurstCompile]
            struct ProcessVisualMeshDataJob : IJobParallelFor
            {
                [ReadOnly] public Mesh.MeshDataArray meshData;
                public Mesh.MeshData outputMesh;
                [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<int> vertexStart;
                [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<int> indexStart;
                [DeallocateOnJobCompletion] [ReadOnly] public NativeArray<float4x4> xform;

                public NativeArray<float3x2> bounds;

                [NativeDisableContainerSafetyRestriction] NativeArray<float3> tempVertices;
                [NativeDisableContainerSafetyRestriction] NativeArray<float3> tempNormals;

                public void CreateInputArrays(int meshCount)
                {
                    vertexStart = new NativeArray<int>(meshCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                    indexStart = new NativeArray<int>(meshCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                    xform = new NativeArray<float4x4>(meshCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                    bounds = new NativeArray<float3x2>(meshCount, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                }
                public void Execute(int index)
                {
                    var data = meshData[index];
                    var vCount = data.vertexCount;
                    var mat = xform[index];
                    var vStart = vertexStart[index];
                    //var uStart = uvStart[index];

                    // Allocate temporary arrays for input mesh vertices/normals
                    if (!tempVertices.IsCreated || tempVertices.Length < vCount)
                    {
                        if (tempVertices.IsCreated) tempVertices.Dispose();
                        tempVertices = new NativeArray<float3>(vCount, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                    }

                    if (!tempNormals.IsCreated || tempNormals.Length < vCount)
                    {
                        if (tempNormals.IsCreated) tempNormals.Dispose();
                        tempNormals = new NativeArray<float3>(vCount, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                    }


                    // Read input mesh vertices/normals into temporary arrays -- this will
                    // do any necessary format conversions into float3 data
                    data.GetVertices(tempVertices.Reinterpret<Vector3>());
                    data.GetNormals(tempNormals.Reinterpret<Vector3>());

                    var outputVerts = outputMesh.GetVertexData<Vector3>();
                    var outputNormals = outputMesh.GetVertexData<Vector3>(stream: 1);

                    // Transform input mesh vertices/normals, write into destination mesh,
                    // compute transformed mesh bounds.
                    var b = bounds[index];
                    for (var i = 0; i < vCount; i++)
                    {
                        var pos = tempVertices[i];
                        pos = math.mul(mat, new float4(pos, 1)).xyz;
                        outputVerts[i + vStart] = pos;
                        var nor = tempNormals[i];
                        nor = math.normalize(math.mul(mat, new float4(nor, 0)).xyz);
                        outputNormals[i + vStart] = nor;
                        b.c0 = math.min(b.c0, pos);
                        b.c1 = math.max(b.c1, pos);
                    }

                    bounds[index] = b;

                    // Write input mesh indices into destination index buffer
                    var tStart = indexStart[index];
                    var tCount = data.GetSubMesh(0).indexCount;
                    var outputTris = outputMesh.GetIndexData<int>();
                    if (data.indexFormat == IndexFormat.UInt16)
                    {
                        var tris = data.GetIndexData<ushort>();
                        for (var i = 0; i < tCount; ++i)
                            outputTris[i + tStart] = vStart + tris[i];
                    }
                    else
                    {
                        var tris = data.GetIndexData<int>();
                        for (var i = 0; i < tCount; ++i)
                            outputTris[i + tStart] = vStart + tris[i];
                    }
                }
            }
        }
        #endregion
    }
}