using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.LowLevel;

namespace MightyAndPowerfulGames
{

    public static class SpecialCoroutines
    {
        public class Coroutine
        {
            public IEnumerator enumerator;
            public System.Action<bool> OnUpdate;
            public List<IEnumerator> history = new List<IEnumerator>();
        }

        public static class PlayerCoroutines
        {
            static readonly List<Coroutine> coroutines = new List<Coroutine>();

            public static void Execute(IEnumerator enumerator, System.Action<bool> OnUpdate = null)
            {
                if (coroutines.Count == 0)
                {
                    PlayerLoopSystem loop = PlayerLoop.GetDefaultPlayerLoop();
                    loop.updateDelegate += Update;
                    PlayerLoop.SetPlayerLoop(loop);
                }
                var coroutine = new Coroutine { enumerator = enumerator, OnUpdate = OnUpdate };
                coroutines.Add(coroutine);
            }

            static void Update()
            {
                for (int i = 0; i < coroutines.Count; i++)
                {
                    
                    var coroutine = coroutines[i];
                    bool done = !coroutine.enumerator.MoveNext();
                    if (done)
                    {
                        if (coroutine.history.Count == 0)
                        {
                            coroutines.RemoveAt(i);
                            i--;
                        }
                        else
                        {
                            done = false;
                            coroutine.enumerator = coroutine.history[coroutine.history.Count - 1];
                            coroutine.history.RemoveAt(coroutine.history.Count - 1);
                        }
                    }
                    else
                    {
                        if (coroutine.enumerator.Current is IEnumerator)
                        {
                            coroutine.history.Add(coroutine.enumerator);
                            coroutine.enumerator = (IEnumerator)coroutine.enumerator.Current;
                        }
                    }
                    if (coroutine.OnUpdate != null) coroutine.OnUpdate(done);
                }

                if (coroutines.Count == 0)
                {
                    PlayerLoopSystem loop = PlayerLoop.GetDefaultPlayerLoop();
                    loop.updateDelegate -= Update;
                    PlayerLoop.SetPlayerLoop(loop);
                }
            }

            internal static void StopAll()
            {
                coroutines.Clear();

                PlayerLoopSystem loop = PlayerLoop.GetDefaultPlayerLoop();
                loop.updateDelegate -= Update;
                PlayerLoop.SetPlayerLoop(loop);
            }
        }


        public static class EditorCoroutines
        {
            static readonly List<Coroutine> coroutines = new List<Coroutine>();

            public static void Execute(IEnumerator enumerator, System.Action<bool> OnUpdate = null)
            {
#if UNITY_EDITOR
                if (coroutines.Count == 0)
                {
                    EditorApplication.update += Update;
                }
                var coroutine = new Coroutine { enumerator = enumerator, OnUpdate = OnUpdate };
                coroutines.Add(coroutine);
#endif
            }

            public static void CancelCoroutine(IEnumerator enumerator)
            {
#if UNITY_EDITOR
                for (int i = 0; i < coroutines.Count; i++)
                {
                    if (coroutines[i].enumerator == enumerator)
                    {
                        coroutines.RemoveAt(i);
                        break;
                    }
                }
#endif
            }

            static void Update()
            {
#if UNITY_EDITOR
                for (int i = 0; i < coroutines.Count; i++)
                {
                    var coroutine = coroutines[i];
                    bool done = !coroutine.enumerator.MoveNext();
                    if (done)
                    {
                        if (coroutine.history.Count == 0)
                        {
                            coroutines.RemoveAt(i);
                            i--;
                        }
                        else
                        {
                            done = false;
                            coroutine.enumerator = coroutine.history[coroutine.history.Count - 1];
                            coroutine.history.RemoveAt(coroutine.history.Count - 1);
                        }
                    }
                    else
                    {
                        if (coroutine.enumerator.Current is IEnumerator)
                        {
                            coroutine.history.Add(coroutine.enumerator);
                            coroutine.enumerator = (IEnumerator)coroutine.enumerator.Current;
                        }
                    }
                    if (coroutine.OnUpdate != null) coroutine.OnUpdate(done);
                }

                if (coroutines.Count == 0)
                {
                    EditorApplication.update -= Update;
                }
#endif
            }

            internal static void StopAll()
            {
#if UNITY_EDITOR
                coroutines.Clear();
                EditorApplication.update -= Update;
#endif
            }
        }
    }
}