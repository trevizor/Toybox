using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CreateAssetMenu(fileName = "New Custom Brush", menuName = "MAPGrid/Brush/New Brush")]
        public class MAPGrid_Brush_ScriptableObject : ScriptableObject
        {
#if UNITY_EDITOR
            [HideInInspector] public Color editorColor = Color.white;
#endif
            public Texture2D texture;
        }
    }
}