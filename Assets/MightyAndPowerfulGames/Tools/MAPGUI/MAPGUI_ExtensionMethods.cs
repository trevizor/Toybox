using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    public static class MAPGUI_ExtensionMethods
    {
        #region LIST
        public static IList<T> Move<T>(this IList<T> list, int moveFrom, int moveTo)
        {
            T tmp = list[moveFrom];
            list.RemoveAt(moveFrom);
            list.Insert(moveTo, tmp);
            return list;
        }
        #endregion
    }
}