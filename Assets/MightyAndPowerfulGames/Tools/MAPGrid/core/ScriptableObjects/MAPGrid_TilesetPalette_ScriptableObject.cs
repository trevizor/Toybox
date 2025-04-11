using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CreateAssetMenu(fileName = "New Tileset Palette", menuName = "MAPGrid/Tileset/New Tileset Palette")]
        public class MAPGrid_TilesetPalette_ScriptableObject : ScriptableObject
        {
#if UNITY_EDITOR
            public bool isFoldoutOpen = false;
#endif

            public MAPGrid_Tileset_ScriptableObject[] tilesets = new MAPGrid_Tileset_ScriptableObject[1];

            public MAPGrid_TileDefinition TryGetTileDefinition(int tilesetIndex, int tileIndex)
            {
                if (tilesetIndex >= 0 && tilesetIndex < tilesets.Length && tileIndex >= 0 && tileIndex < tilesets[tilesetIndex].tiles.Count)
                {
                    return tilesets[tilesetIndex].tiles[tileIndex];
                }
                return null;
            }

            [SerializeField]
            public List<SerializableBoolList> serializableTilesetInteractionMatrix = new List<SerializableBoolList>();

            [System.Serializable]
            public struct SerializableBoolList
            {
                public List<bool> list;
                public SerializableBoolList(int count)
                {
                    list = new List<bool>();

                    for (int i = 0; i < count; i++)
                    {
                        list.Add(true);
                    }
                }

                public void TryResizeList(int newCount)
                {
                    int extraSlots = newCount - list.Count;

                    if (extraSlots > 0)
                    {
                        for (int i = 0; i < extraSlots; i++)
                        {
                            list.Add(true);
                        }
                    }
                    else if (extraSlots < 0)
                    {
                        extraSlots = Mathf.Abs(extraSlots);

                        for (int i = 0; i < extraSlots; i++)
                        {
                            list.RemoveAt(list.Count - 1);
                        }
                    }
                }
            }

            public void ResizeTilesetInteractionMatrix()
            {
                int extraSlotCount = tilesets.Length - serializableTilesetInteractionMatrix.Count;

                if (extraSlotCount > 0)
                {
                    for (int i = 0; i < extraSlotCount; i++)
                    {
                        SerializableBoolList newSlot = new SerializableBoolList(tilesets.Length);
                        serializableTilesetInteractionMatrix.Add(newSlot);
                    }
                }
                else if (extraSlotCount < 0)
                {
                    extraSlotCount = Mathf.Abs(extraSlotCount);

                    for (int i = 0; i < extraSlotCount; i++)
                    {
                        serializableTilesetInteractionMatrix.RemoveAt(serializableTilesetInteractionMatrix.Count - 1);
                    }
                }

                for (int i = 0; i < serializableTilesetInteractionMatrix.Count; i++)
                {
                    if (serializableTilesetInteractionMatrix[i].list.Count != tilesets.Length)
                    {
                        serializableTilesetInteractionMatrix[i].TryResizeList(tilesets.Length);
                    }
                }
            }

            public bool CheckTilesetsShouldInteract(int indexA, int indexB)
            {
                return serializableTilesetInteractionMatrix[indexA].list[indexB];
            }
        }
    }
}