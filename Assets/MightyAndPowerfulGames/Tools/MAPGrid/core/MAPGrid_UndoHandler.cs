using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        public class MAPGrid_UndoHandler : MonoBehaviour
        {
            // WARNING: ALL VARIABLES IN THS SCRIPT WILL BE TRACKED BY THE UNDO SYSTEM FOR THE TILEMAP EDITOR.
            [HideInInspector]
            public int currentUndoStackIndex = 0;

            [HideInInspector]
            public Vector3 lastCursorDrawPosition;
        }
    }
}