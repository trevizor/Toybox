using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        public class MAPGrid_ChunkSavedDataHolder : MonoBehaviour
        {
            [SerializeReference] public MAPGrid_TilemapChunk serializableChunk;

            public void ClearData()
            {
                serializableChunk = null;
            }

            public void SetData(MAPGrid_TilemapChunk theChunk)
            {
                serializableChunk = theChunk;
            }

            public MAPGrid_TilemapChunk GetData()
            {
                return serializableChunk;
            }
        }
    }
}