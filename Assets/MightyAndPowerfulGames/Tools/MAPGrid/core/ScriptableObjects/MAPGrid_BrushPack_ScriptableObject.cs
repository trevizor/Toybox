using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CreateAssetMenu(fileName = "New Brush Pack", menuName = "MAPGrid/Brush/New Brush Pack")]
        public class MAPGrid_BrushPack_ScriptableObject : ScriptableObject
        {
#if UNITY_EDITOR
            public bool isFoldoutOpen = true;
#endif
            public MAPGrid_Brush_ScriptableObject[] brushes = new MAPGrid_Brush_ScriptableObject[1];

            public MAPGrid_Brush_ScriptableObject GetBrush(int index)
            {
                return brushes[index];
            }
        }
    }
}