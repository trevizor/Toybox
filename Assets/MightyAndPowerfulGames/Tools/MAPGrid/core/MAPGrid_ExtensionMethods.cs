using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        public static class MAPGrid_ExtensionMethods
        {
            #region FLOATs
            public static float Abs(this float thisFloat)
            {
                return Mathf.Abs(thisFloat);
            }

            public static float SignOf(this float thisFloat)
            {
                return thisFloat >= 0 ? 1 : -1;
            }
            #endregion

            #region INTs
            public static int RoundToNearestOddInt(this int f)
            {
                int roundTowardZero = (int)f;
                if (roundTowardZero % 2 == 0)
                {
                    return roundTowardZero + (int)Mathf.Sign(f);
                }

                return roundTowardZero;
            }

            public static int Wrap(this int thisInt, int wrapAroundIndex)
            {
                return thisInt % wrapAroundIndex;
            }
            #endregion

            #region BOOLs
            public static int ToInt(this bool thisBool)
            {
                return thisBool ? 1 : 0;
            }
            #endregion

            #region MESH
            public static void Weld(this Mesh mesh, float threshold, float bucketStep)
            {
                Vector3[] oldVertices = mesh.vertices;
                Vector3[] newVertices = new Vector3[oldVertices.Length];
                int[] old2new = new int[oldVertices.Length];
                int newSize = 0;

                // Find AABB
                Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                for (int i = 0; i < oldVertices.Length; i++)
                {
                    min = Vector3.Min(min, oldVertices[i]);
                    max = Vector3.Max(max, oldVertices[i]);
                }
                min -= Vector3.one * 0.111111f;
                max += Vector3.one * 0.899999f;

                // Use a dictionary to avoid allocating a large 3D array
                Dictionary<(int, int, int), List<int>> buckets = new Dictionary<(int, int, int), List<int>>();

                // Make new vertices
                for (int i = 0; i < oldVertices.Length; i++)
                {
                    int x = Mathf.FloorToInt((oldVertices[i].x - min.x) / bucketStep);
                    int y = Mathf.FloorToInt((oldVertices[i].y - min.y) / bucketStep);
                    int z = Mathf.FloorToInt((oldVertices[i].z - min.z) / bucketStep);

                    var bucketKey = (x, y, z);
                    if (!buckets.ContainsKey(bucketKey))
                        buckets[bucketKey] = new List<int>();

                    bool found = false;
                    foreach (int j in buckets[bucketKey])
                    {
                        Vector3 to = newVertices[j] - oldVertices[i];
                        if (Vector3.SqrMagnitude(to) < threshold * threshold)
                        {
                            old2new[i] = j;
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        newVertices[newSize] = oldVertices[i];
                        buckets[bucketKey].Add(newSize);
                        old2new[i] = newSize;
                        newSize++;
                    }
                }

                // Make new triangles
                int[] oldTris = mesh.triangles;
                int[] newTris = new int[oldTris.Length];
                for (int i = 0; i < oldTris.Length; i++)
                {
                    newTris[i] = old2new[oldTris[i]];
                }

                Vector3[] finalVertices = new Vector3[newSize];
                Array.Copy(newVertices, finalVertices, newSize);

                mesh.Clear();
                mesh.vertices = finalVertices;
                mesh.triangles = newTris;

                mesh.name += " - Welded";
            }
            #endregion

            #region MAPGrid
            public static bool IsIndexValid(this MAPGrid_PlacedTile[,,] theTileGrid, Vector3Int index)
            {
                if (index.x >= 0 && index.x < theTileGrid.GetLength(0) && index.y >= 0 && index.y < theTileGrid.GetLength(1) && index.z >= 0 && index.z < theTileGrid.GetLength(2))
                {
                    return true;
                }
                return false;
            }

            public static bool IsIndexValid(this MAPGrid_TilemapChunk[,,] theTileGrid, Vector3Int index)
            {
                return index.x >= 0 && index.x < theTileGrid.GetLength(0) && index.y >= 0 && index.y < theTileGrid.GetLength(1) && index.z >= 0 && index.z < theTileGrid.GetLength(2);
            }
            #endregion

            #region LAYERMASKs
            public static bool Contains(this LayerMask mask, int layer)
            {
                return mask == (mask | (1 << layer));
            }

            public static string[] MaskToNames(this LayerMask original)
            {
                var output = new List<string>();

                for (int i = 0; i < 32; ++i)
                {
                    int shifted = 1 << i;
                    if ((original & shifted) == shifted)
                    {
                        string layerName = LayerMask.LayerToName(i);
                        if (!string.IsNullOrEmpty(layerName))
                        {
                            output.Add(layerName);
                        }
                    }
                }
                return output.ToArray();
            }

            #endregion

            #region VECTOR3
            public static Vector3 Abs(this Vector3 thisVector)
            {
                thisVector.x = thisVector.x.Abs();
                thisVector.y = thisVector.y.Abs();
                thisVector.z = thisVector.z.Abs();
                return thisVector;
            }

            public static Vector3 ToVector3(this Vector3Int thisVector)
            {
                return (Vector3)thisVector;
            }

            public static Vector3Int ToVector3Int(this Vector3 thisVector3)
            {
                return new Vector3Int(Mathf.RoundToInt(thisVector3.x), Mathf.RoundToInt(thisVector3.y), Mathf.RoundToInt(thisVector3.z));
            }

            public static bool IsNear(this Vector3 thisVector3, Vector3 compareVector, float threshold)
            {
                return thisVector3.x <= compareVector.x + threshold && thisVector3.x >= compareVector.x - threshold &&
                    thisVector3.y <= compareVector.y + threshold && thisVector3.y >= compareVector.y - threshold &&
                    thisVector3.z <= compareVector.z + threshold && thisVector3.z >= compareVector.z - threshold;
            }
            #endregion

            #region SCRIPTABLEOBJECTs
            public static ScriptableObject CreateNewInstanceOfSelf(this ScriptableObject thisScriptableObject)
            {
                return GameObject.Instantiate(thisScriptableObject);
            }
            #endregion

            #region STRINGs
            public static Vector3 ParseVector3(this string input)
            {
                if (input != null)
                {
                    input = input.Replace("(", "");
                    input = input.Replace(")", "");

                    var vals = input.Split(',').Select(s => s.Trim()).ToArray();
                    if (vals.Length == 3)
                    {
                        Single v1, v2, v3;
                        if (Single.TryParse(vals[0], out v1) &&
                            Single.TryParse(vals[1], out v2) &&
                            Single.TryParse(vals[2], out v3))
                            return new Vector3(v1, v2, v3);
                        else
                            throw new ArgumentException();
                    }
                    else
                        throw new ArgumentException();
                }
                else
                    throw new ArgumentException();
            }
            #endregion
        }
    }
}