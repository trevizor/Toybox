using System;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using System.Collections.Generic;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CustomEditor(typeof(MAPGrid_Master))]
        public class MAPGrid_Master_Editor : Editor
        {
            [MenuItem("GameObject/MAPGrid/New Tilemap", false, -20)]
            public static void CreateNewTilemapMenuItem(MenuCommand menuCommand)
            {
                GameObject go = new GameObject("Tilemap");
                MAPGrid_Master newTilemap = go.AddComponent<MAPGrid_Master>();
                Undo.ClearUndo(newTilemap);

                newTilemap.ResetGrid();
                newTilemap.ResetUndoStack();
                // Ensure it gets reparented if this was a context click (otherwise does nothing)
                GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
                // Register the creation in the undo system
                Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
                Selection.activeObject = go;
            }

            private static GUIContent[] mainEditorTabs = { new GUIContent("Tilemap") };
            private static int mainEditorSelectedTab = 0;

            private static GUIContent[] tilemapEditorTabs = { new GUIContent("Tilemap Editor"), new GUIContent("Tile Attribute Editor"), new GUIContent("Chunk Rebuilder") };
            private static int tilemapEditorSelectedTab = 0;


            // TOOLBAR ATTRIBUTES
            public static bool isActive = false;
            public static MAPGrid_Master_Editor currentActiveEditor;

            private bool hasAutoFocusedSceneView = false;

            public static Vector2 currentScrollViewValue = Vector2.zero;

            public static string currentLayermaskPresetName = "None";
            //

            private bool isBrushWidthModifierHeld = false;
            private bool isBrushHeightModifierHeld = false;
            private bool isBrushManualHeightModifierHeld = false;
            private bool isTileRotationModifierHeld = false;

            private float tileRotationModifierLastPressedTime = 0f;
            private bool tileRotationModifierDoubleTap = false;

            private int tileRotationAxis = 1;
            private float tileRotationAxisChangedTime = 0f;

            private float cursorInfoDisplayLengthInSeconds = 5f;
            private float cursorInfoDisplayElapsedTime = 999f;
            private string cursorInfoDisplayText = "";


            private bool isShiftHeld = false;

            private static Vector3 currentGridCursorRotation;

            private static Vector2 lastMousePosition;

            private static MAPGrid_Master editorTarget;
            private static MAPGrid_Tilemap currentTilemap;

            private static Vector3 currentGridCursorPosition;
            private static Vector3 currentGridCursorStartPosition;

            private static Vector3 gridCursorPlaneStartPos;
            private static Vector3 cursorInwardsOffset;

            private static Vector3 removeChunkStartPosition;

            private static Vector3 cached_CurrentGridCursorPosition_BecauseUnitySucksAtConsistencyBetweenVersions;

            private Vector2 paintingMouseStartPosition;

            private bool isPainting = false;
            private bool wasPainting = false;

            private bool didClickOutsideChunkBounds = false;

            bool shouldPlaceTile = false;
            private static bool shouldRemoveTile = false;

            private static Vector3 allowedCursorMovementNormal = Vector3.one;
            private static Vector3 allowedCursorHitNormal = Vector3.one;

            private static int lastUndoStackIndex = 0;

            private static Texture2D onTex;

            private static GameObject cursorTransform;

            private void OnEnable()
            {
                EditorApplication.playModeStateChanged += OnPlaymodeStateChanged;

                if (cursorTransform == null)
                {
                    cursorTransform = GameObject.Find("MAPGridCursor");

                    if (cursorTransform == null)
                    {
                        cursorTransform = new GameObject("MAPGridCursor");

                        cursorTransform.hideFlags = HideFlags.HideAndDontSave;
                    }
                }

                isActive = true;
                currentActiveEditor = this;

                GetEditorTargets();

                editorTarget.isSelectedInEditor = true;

                editorTarget.numActiveEditors++;

                if (editorTarget.undoHandler == null)
                {
                    editorTarget.undoHandler = editorTarget.GetComponent<MAPGrid_UndoHandler>();
                }

                Undo.undoRedoPerformed += OnUndoRedoPerformed;

                SceneView.beforeSceneGui += BeforeSceneGUI;

                // Load Assets
                string currentPath = GetTargetAssetPath();
                onTex = (Texture2D)AssetDatabase.LoadAssetAtPath(currentPath + "Editor/icons/tile_on.png", typeof(Texture2D));

                currentTilemap.LoadTilemap("Loading Tilemap For Editing...");

                if (editorTarget.GetCurrentUndoStackCount() == 0)
                {
                    editorTarget.undoHandler.currentUndoStackIndex = 0;
                }

                editorTarget.RecalculateRenderingData();
            }

            private string GetTargetAssetPath()
            {
                return AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(editorTarget)).Replace(nameof(MAPGrid_Master) + ".cs", "");
            }

            private void OnDisable()
            {
                hasAutoFocusedSceneView = false;

                if (cursorTransform != null)
                {
                    DestroyImmediate(cursorTransform);
                }

                isActive = false;
                currentActiveEditor = null;

                editorTarget.numActiveEditors = Mathf.Clamp(editorTarget.numActiveEditors - 1, 0, 999);

                if (editorTarget.numActiveEditors <= 0)
                {
                    editorTarget.isSelectedInEditor = false;
                    editorTarget.TryClearRenderingData();
                    currentTilemap.UnloadTilemapFromMemory();
                }

                Undo.undoRedoPerformed -= OnUndoRedoPerformed;

                SceneView.beforeSceneGui -= BeforeSceneGUI;

                EditorApplication.playModeStateChanged -= OnPlaymodeStateChanged;
            }

            private void OnPlaymodeStateChanged(UnityEditor.PlayModeStateChange stateChange)
            {
                if (cursorTransform != null)
                {
                    DestroyImmediate(cursorTransform);
                }
            }

            private static bool shouldUseMeshRaycaster = false;
            private static GameObject mouseOverObject;
            private static List<GameObject> ignoreObjectsList = new List<GameObject>();
            private void BeforeSceneGUI(SceneView sceneView)
            {
                shouldUseMeshRaycaster = MAPGrid_GlobalSettings_ScriptableObject.GetShouldUseHybridRaycaster();

                if (shouldUseMeshRaycaster && Event.current.type == EventType.MouseMove && editorTarget != null)
                {
                    ignoreObjectsList.Clear();

                    for (int i = 0; i < 16; i++)
                    {
                        GameObject tempObject = HandleUtility.PickGameObject(Event.current.mousePosition, false, ignoreObjectsList.ToArray());

                        if (tempObject != null)
                        {
                            if (!editorTarget.GetCurrentRaycastLayermask().Contains(tempObject.layer))
                            {
                                ignoreObjectsList.Add(tempObject);
                            }
                            else
                            {
                                mouseOverObject = tempObject;
                                break;
                            }
                        }
                        else
                        {
                            mouseOverObject = null;
                            break;
                        }
                    }
                }
            }

            private void GetEditorTargets()
            {
                editorTarget = (MAPGrid_Master)target;
                currentTilemap = editorTarget.thisTilemap;
            }

            public void CheckHotkeys()
            {
                isShiftHeld = Event.current.shift;

                if (Event.current.isKey)
                {
                    if (Event.current.keyCode == MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_BrushWidth())
                    {
                        if (Event.current.type == EventType.KeyDown)
                        {
                            isBrushWidthModifierHeld = true;
                        }
                        else if (Event.current.type == EventType.KeyUp)
                        {
                            isBrushWidthModifierHeld = false;
                        }
                    }

                    if (Event.current.keyCode == MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_BrushHeight())
                    {
                        if (Event.current.type == EventType.KeyDown)
                        {
                            isBrushHeightModifierHeld = true;
                        }
                        else if (Event.current.type == EventType.KeyUp)
                        {
                            isBrushHeightModifierHeld = false;
                        }
                    }

                    if (Event.current.keyCode == MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_BrushPosY())
                    {
                        if (Event.current.type == EventType.KeyDown)
                        {
                            isBrushManualHeightModifierHeld = true;
                        }
                        else if (Event.current.type == EventType.KeyUp)
                        {
                            isBrushManualHeightModifierHeld = false;
                        }
                    }

                    if (Event.current.keyCode == MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_ChangeRotationAxis())
                    {
                        if (Event.current.type == EventType.KeyDown)
                        {
                            Event.current.Use();
                        }
                        else if (Event.current.type == EventType.KeyUp)
                        {
                            tileRotationAxis++;
                            tileRotationAxis %= 3;

                            tileRotationAxisChangedTime = Time.time;
                            Event.current.Use();
                        }
                    }

                    if (Event.current.keyCode == MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RotateTile())
                    {
                        if (Event.current.type == EventType.KeyDown)
                        {
                            if (!isTileRotationModifierHeld)
                            {
                                if (Time.time <= tileRotationModifierLastPressedTime + 0.25f)
                                {
                                    if (tileRotationModifierDoubleTap)
                                    {
                                        currentGridCursorRotation = Vector3.zero;
                                        tileRotationModifierDoubleTap = false;
                                    }
                                    else
                                    {
                                        tileRotationModifierDoubleTap = true;
                                        currentGridCursorRotation.y = Mathf.RoundToInt(currentGridCursorRotation.y / 45f) * 45f;
                                    }
                                }

                                tileRotationModifierLastPressedTime = Time.time;
                            }

                            isTileRotationModifierHeld = true;
                        }
                        else if (Event.current.type == EventType.KeyUp)
                        {
                            isTileRotationModifierHeld = false;
                        }
                    }

                    if (Time.time >= tileRotationModifierLastPressedTime + 0.5f)
                    {
                        tileRotationModifierDoubleTap = false;
                    }
                }
            }
            public void ApplyHotKeys()
            {
                for (int layerMaskIndex = 0; layerMaskIndex < editorTarget.raycastLayermaskPresets.Length; layerMaskIndex++)
                {
                    KeyCode checkKeycode = MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask1();

                    if (layerMaskIndex == 1)
                    {
                        checkKeycode = MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask2();
                    }
                    else if (layerMaskIndex == 2)
                    {
                        checkKeycode = MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask3();
                    }
                    else if (layerMaskIndex == 3)
                    {
                        checkKeycode = MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask4();
                    }

                    if (Event.current.type == EventType.KeyDown && Event.current.keyCode == checkKeycode)
                    {
                        editorTarget.currentRaycastLayermaskIndex = layerMaskIndex;
                        Event.current.Use();

                        string[] layermaskNames = editorTarget.raycastLayermaskPresets[layerMaskIndex].MaskToNames();
                        string layermaskName = "";

                        for (int nameIndex = 0; nameIndex < layermaskNames.Length; nameIndex++)
                        {
                            layermaskName += layermaskNames[nameIndex] + ", ";
                        }

                        if (layermaskName.Length - 2 >= 0)
                        {
                            layermaskName.Remove(layermaskName.Length - 2);
                        }

                        if (layermaskName.Length == 0)
                        {
                            layermaskName = "No Layers selected!";
                        }

                        ShowCursorInfoDisplay("Layermask: " + layermaskName);
                    }
                }

                if (Event.current.isKey)
                {
                    if (editorTarget.thisTilesetPalette != null && editorTarget.indexOfTileset < editorTarget.thisTilesetPalette.tilesets.Length && editorTarget.indexOfTileInTileset < editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles.Count)
                    {
                        if (editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.indexOfTileInTileset].useCustomAttributes || tilemapEditorSelectedTab == 1)
                        {
                            MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct currentEditorTileAttributes = editorTarget.GetCurrentEditorTileAttributes();

                            if (Event.current.keyCode == MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_UseCustomAttribute_A())
                            {
                                if (Event.current.type == EventType.KeyDown)
                                {
                                    currentEditorTileAttributes.customAttributeA = !currentEditorTileAttributes.customAttributeA;
                                    ShowCursorInfoDisplay(editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.indexOfTileInTileset].customAttributeName_A +
                                        ": " + (currentEditorTileAttributes.customAttributeA ? "ON" : "OFF"));
                                    editorTarget.SetCurrentEditorTileAttributes(currentEditorTileAttributes);
                                }
                            }

                            if (Event.current.keyCode == MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_UseCustomAttribute_B())
                            {
                                if (Event.current.type == EventType.KeyDown)
                                {
                                    currentEditorTileAttributes.customAttributeB = !currentEditorTileAttributes.customAttributeB;
                                    ShowCursorInfoDisplay(editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.indexOfTileInTileset].customAttributeName_B +
                                        ": " + (currentEditorTileAttributes.customAttributeB ? "ON" : "OFF"));
                                    editorTarget.SetCurrentEditorTileAttributes(currentEditorTileAttributes);
                                }
                            }
                        }
                    }
                }

                // Cursor Info Display
                if (isBrushWidthModifierHeld)
                {
                    ShowCursorInfoDisplay("Width: " + editorTarget.brushWidth);
                }

                if (isBrushHeightModifierHeld)
                {
                    ShowCursorInfoDisplay("Height: " + editorTarget.brushHeight);
                }

                if (isBrushManualHeightModifierHeld)
                {
                    ShowCursorInfoDisplay("Brush Y: " + (int)(editorTarget.manualBrushPositionY / currentTilemap.cellSize.y));
                }

                if (Event.current.type == EventType.ScrollWheel)
                {
                    if (Event.current.delta.y < 0)
                    {
                        if (isBrushWidthModifierHeld)
                        {
                            editorTarget.SetBrushSize(editorTarget.brushWidth + 2, editorTarget.brushHeight);

                            Event.current.Use();
                        }
                        else if (isBrushHeightModifierHeld)
                        {
                            editorTarget.SetBrushSize(editorTarget.brushWidth, editorTarget.brushHeight + 1);

                            Event.current.Use();
                        }
                        else if (isBrushManualHeightModifierHeld)
                        {
                            editorTarget.manualBrushPositionY += currentTilemap.cellSize.y;

                            Event.current.Use();
                        }
                        else if (isTileRotationModifierHeld)
                        {
                            if (tileRotationAxis == 0)
                            {
                                currentGridCursorRotation.x -= 5f;

                                if (currentGridCursorRotation.x < 0)
                                {
                                    currentGridCursorRotation.x = 360f + currentGridCursorRotation.x;
                                }
                            }
                            else if (tileRotationAxis == 1)
                            {
                                currentGridCursorRotation.y -= 5f;

                                if (currentGridCursorRotation.y < 0)
                                {
                                    currentGridCursorRotation.y = 360f + currentGridCursorRotation.y;
                                }
                            }
                            else if (tileRotationAxis == 2)
                            {
                                currentGridCursorRotation.z -= 5f;

                                if (currentGridCursorRotation.z < 0)
                                {
                                    currentGridCursorRotation.z = 360f + currentGridCursorRotation.z;
                                }
                            }

                            currentGridCursorRotation.x %= 360;
                            currentGridCursorRotation.y %= 360;
                            currentGridCursorRotation.z %= 360;

                            tileRotationModifierDoubleTap = false;

                            Event.current.Use();
                        }
                    }
                    else if (Event.current.delta.y > 0)
                    {
                        if (isBrushWidthModifierHeld)
                        {
                            editorTarget.SetBrushSize(editorTarget.brushWidth - 2, editorTarget.brushHeight);

                            Event.current.Use();
                        }
                        else if (isBrushHeightModifierHeld)
                        {
                            editorTarget.SetBrushSize(editorTarget.brushWidth, editorTarget.brushHeight - 1);

                            Event.current.Use();
                        }
                        else if (isBrushManualHeightModifierHeld)
                        {
                            editorTarget.manualBrushPositionY -= currentTilemap.cellSize.y;

                            Event.current.Use();
                        }
                        else if (isTileRotationModifierHeld)
                        {
                            if (tileRotationAxis == 0)
                            {
                                currentGridCursorRotation.x += 5f;
                            }
                            else if (tileRotationAxis == 1)
                            {
                                currentGridCursorRotation.y += 5f;
                            }
                            else if (tileRotationAxis == 2)
                            {
                                currentGridCursorRotation.z += 5f;
                            }

                            currentGridCursorRotation.x %= 360;
                            currentGridCursorRotation.y %= 360;
                            currentGridCursorRotation.z %= 360;

                            tileRotationModifierDoubleTap = false;

                            Event.current.Use();
                        }
                    }
                }
            }

            private void ShowCursorInfoDisplay(string infoToDisplay, float lengthInSeconds = 5f)
            {
                cursorInfoDisplayElapsedTime = 0f;
                cursorInfoDisplayLengthInSeconds = lengthInSeconds;

                cursorInfoDisplayText = infoToDisplay;
            }

            // SCENE
            public void OnSceneGUI()
            {
                if (!hasAutoFocusedSceneView && EditorWindow.mouseOverWindow == SceneView.currentDrawingSceneView)
                {
                    SceneView.currentDrawingSceneView.Focus();
                    hasAutoFocusedSceneView = true;
                }

                bool shouldRepaintSceneView = false;

                GetEditorTargets();

                // Input
                CheckHotkeys();

                // Disable editing of other scene-view elements
                int controlID = GUIUtility.GetControlID(FocusType.Passive);
                HandleUtility.AddDefaultControl(controlID);

                editorTarget.DrawEditorGraphics();

                if (mainEditorSelectedTab == 0)
                {
                    if (tilemapEditorSelectedTab == 0 || tilemapEditorSelectedTab == 1 || tilemapEditorSelectedTab == 2) // Tilemap Tool or Attribute Editor
                    {
                        if (editorTarget.thisTilesetPalette == null)
                        {
                            ShowCursorInfoDisplay("Please select a Tileset Palette in the inspector");
                            DrawFloatingCursorLabel();
                            return;
                        }

                        if (editorTarget.brushPack == null)
                        {
                            ShowCursorInfoDisplay("Please select a Brush Pack in the inspector");
                            DrawFloatingCursorLabel();
                            return;
                        }

                        if (currentTilemap == null || !currentTilemap.isInitialized)
                        {
                            ShowCursorInfoDisplay("You must initialize your tilemap before it can be edited!");
                            return;
                        }

                        DrawTileSelectionMenu();
                        DrawBrushSelectionMenu();

                        if (isTileMenuOpen || isBrushMenuOpen)
                        {
                            return;
                        }

                        Camera sceneViewCamera = Camera.current;
                        Ray mouseRay = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);

                        // Input
                        ApplyHotKeys();

                        string[] layerMaskNames = editorTarget.GetCurrentRaycastLayermask().MaskToNames();

                        string layerPresetName = "Layermask: ";

                        for (int layerNameIndex = 0; layerNameIndex < layerMaskNames.Length; layerNameIndex++)
                        {
                            layerPresetName += layerMaskNames[layerNameIndex];

                            if (layerNameIndex < layerMaskNames.Length - 1)
                            {
                                layerPresetName += ", ";
                            }
                        }

                        if (layerMaskNames.Length == 0)
                        {
                            layerPresetName += "No Layers Selected";
                        }

                        currentLayermaskPresetName = layerPresetName;


                        bool isLeftMouseButton = Event.current.button == 0;
                        bool isControlHeld = Event.current.control;
                        bool mouseDown = Event.current.type == EventType.MouseDown;
                        bool mouseUp = Event.current.type == EventType.MouseUp;
                        bool mouseDragged = Event.current.type == EventType.MouseDrag;

                        bool justStartedPainting = false;

                        if (isLeftMouseButton && (mouseDown || mouseDragged))
                        {
                            isPainting = true;

                            if (mouseDown)
                            {
                                shouldPlaceTile = !isControlHeld;
                                shouldRemoveTile = isControlHeld || tilemapEditorSelectedTab == 1 || tilemapEditorSelectedTab == 2;

                                justStartedPainting = true;
                            }
                        }

                        if (isLeftMouseButton && mouseUp)
                        {
                            isPainting = false;
                        }

                        if (!isPainting)
                        {
                            editorTarget.isErasing = isControlHeld;
                        }
                        else
                        {
                            editorTarget.isErasing = shouldRemoveTile;
                        }
                        //

                        Vector3 newCursorPos = Vector3.zero;

                        Vector3 tempCursorPos = Vector3.zero;
                        Vector3 tempCursorMovementNormal = Vector3.up;
                        Vector3 tempCursorHitNormal = Vector3.zero;

                        float gridBasePosition = currentTilemap.baseYPosition;
                        gridBasePosition -= currentTilemap.cellSize.y / 2f;

                        Vector2 mouseDelta = Event.current.mousePosition - lastMousePosition;
                        lastMousePosition = Event.current.mousePosition;

                        // Calculate which plane of movement painting should be limited to.
                        float xDot = Vector3.Dot(sceneViewCamera.transform.forward.Abs(), Vector3.right);
                        float yDot = Vector3.Dot(sceneViewCamera.transform.forward.Abs(), Vector3.up);
                        float zDot = Vector3.Dot(sceneViewCamera.transform.forward.Abs(), Vector3.forward);

                        if (xDot > 0.9f)
                        {
                            tempCursorMovementNormal = new Vector3(1f, 0f, 0f);
                        }
                        else if (zDot > 0.9f)
                        {
                            tempCursorMovementNormal = new Vector3(0f, 0f, 1f);
                        }
                        else
                        {
                            tempCursorMovementNormal = new Vector3(0f, 1f, 0f);
                        }

                        Vector3 inwardsTilePos = Vector3.zero;
                        Vector3 cursorMovementPlaneOffset = Vector3.zero;

                        if (editorTarget.brushPositionMode == MAPGrid_Master.BrushPositionMode.Raycast)
                        {
                            // Raycast
                            GameObject mouseHitObject = null;
                            bool didRaycastSucceed = Physics.Raycast(mouseRay.origin, mouseRay.direction, out RaycastHit mouseHit, 2000f, editorTarget.GetCurrentRaycastLayermask());

                            if (didRaycastSucceed)
                            {
                                mouseHitObject = mouseHit.collider.gameObject;
                            }

                            if (mouseOverObject != null && shouldUseMeshRaycaster)
                            {
                                MeshFilter meshFilter = mouseOverObject.transform.GetComponent<MeshFilter>();

                                if (meshFilter != null && MeshRaycaster.RayCastMesh(mouseRay.origin, mouseRay.direction, meshFilter, out MeshRaycaster.MeshRaycastHit meshRayHit, 10000f))
                                {
                                    if ((didRaycastSucceed && mouseHit.distance > meshRayHit.distance) || !didRaycastSucceed)
                                    {
                                        didRaycastSucceed = true;

                                        mouseHit.point = meshRayHit.point;
                                        mouseHit.normal = meshRayHit.normal;
                                        mouseHit.distance = meshRayHit.distance;

                                        mouseHitObject = meshFilter.transform.gameObject;

                                        Handles.color = new Color(0f, 1f, 1f, 1f);
                                        Handles.DrawSolidDisc(meshRayHit.point, meshRayHit.normal, Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.175f);
                                    }
                                }
                            }

                            if (didRaycastSucceed && mouseHitObject != null)
                            {
                                MAPGrid_Tilemap raycastTilemap = null;
                                MAPGrid_Master tm = mouseHitObject.GetComponentInParent<MAPGrid_Master>(false);
                                if (tm != null)
                                {
                                    raycastTilemap = tm.thisTilemap;
                                }

                                if (raycastTilemap == null || !raycastTilemap.isInitialized)
                                {
                                    raycastTilemap = currentTilemap;
                                }

                                Vector3 hitNormal = MAPGrid_HelperFunctions.GetNearestWorldAxisFromDirection(mouseHit.normal);

                                Vector3 singleTileOffset = Vector3.Scale(currentTilemap.cellSize, hitNormal);
                                Vector3 scaledOffset = Vector3.Scale(currentTilemap.cellSize, hitNormal);

                                if (hitNormal.Abs() == Vector3.up)
                                {
                                    scaledOffset *= editorTarget.brushHeight;
                                }
                                else if (hitNormal.Abs() == Vector3.right || hitNormal.Abs() == Vector3.forward)
                                {
                                    scaledOffset *= (editorTarget.brushWidth / 2f) + 0.5f;
                                }

                                Vector3 inwardsOffset = Vector3.Scale(hitNormal, currentTilemap.cellSize) * -0.05f;

                                if (raycastTilemap.TryGetTileByPosition(currentTilemap.SnapToGrid(mouseHit.point + inwardsOffset), out MAPGrid_PlacedTile thePlacedTile) && thePlacedTile.isFull)
                                {
                                    tempCursorPos = currentTilemap.SnapToGrid(thePlacedTile.worldPosition + singleTileOffset);
                                }
                                else
                                {
                                    tempCursorPos = currentTilemap.SnapToGrid(mouseHit.point);
                                }

                                if (isControlHeld || tilemapEditorSelectedTab == 1 || tilemapEditorSelectedTab == 2 || editorTarget.debugShowUsedTileNames)
                                {
                                    GameObject prefabInstance = PrefabUtility.GetNearestPrefabInstanceRoot(mouseHitObject);

                                    Vector3 prefabPos = Vector3.zero;

                                    if (prefabInstance != null)
                                    {
                                        string[] parsedName = prefabInstance.name.Split("Offset:");

                                        if (parsedName.Length >= 2)
                                        {
                                            prefabPos = currentTilemap.SnapToGrid(prefabInstance.transform.position - parsedName[1].ParseVector3());
                                        }
                                    }

                                    if (prefabInstance != null && currentTilemap.TryGetTileByPosition(prefabPos, out MAPGrid_PlacedTile mouseTile))
                                    {
                                        if (mouseTile.spawnedPrefabInstance != null)
                                        {
                                            ShowCursorInfoDisplay("Erase " + mouseTile.GetTileDefinition(editorTarget.thisTilesetPalette).name, 0.1f);
                                        }
                                    }

                                    if (prefabInstance != null && !mouseHitObject.gameObject.name.Contains("Tile Layer") && !mouseHitObject.name.Contains("Combined Mesh") && !mouseHitObject.name.Contains("Combined Collider Mesh"))
                                    {
                                        // Probably Hit Prefab
                                        inwardsTilePos = prefabPos;
                                    }
                                    else
                                    {
                                        // Hit Tile
                                        inwardsTilePos = currentTilemap.SnapToGrid(tempCursorPos - scaledOffset);

                                        if (justStartedPainting)
                                        {
                                            cursorInwardsOffset = scaledOffset;
                                        }
                                    }

                                    currentTilemap.TryGetTileByPosition(tempCursorPos, out mouseTile);

                                    // If Erasing or using the attribute editor
                                    if ((isControlHeld && !(mouseTile != null && mouseTile.isFull)) || tilemapEditorSelectedTab == 1 || tilemapEditorSelectedTab == 2)
                                    {
                                        //cursorMovementPlaneOffset = -scaledOffset;
                                        tempCursorPos = inwardsTilePos;
                                    }
                                }

                                tempCursorHitNormal = hitNormal;
                            }
                            else // If the Raycast failed, use the base of the grid.
                            {
                                Vector3 planePos = editorTarget.transform.position;
                                planePos.y = currentTilemap.baseYPosition;

                                Plane groundPlane = new Plane(Vector3.up, planePos);

                                if (groundPlane.Raycast(mouseRay, out float entryPoint))
                                {
                                    tempCursorPos = currentTilemap.SnapToGrid(mouseRay.GetPoint(entryPoint));
                                    tempCursorHitNormal = Vector3.up;
                                }
                            }
                        }
                        else if (editorTarget.brushPositionMode == MAPGrid_Master.BrushPositionMode.Manual)
                        {
                            // MANUAL BRUSH MODE
                            Vector3 planePos = editorTarget.transform.position;
                            planePos.y = currentTilemap.baseYPosition;

                            Plane groundPlane = new Plane(Vector3.up, planePos);

                            if (groundPlane.Raycast(mouseRay, out float entryPoint))
                            {
                                tempCursorPos = currentTilemap.SnapToGrid(mouseRay.GetPoint(entryPoint) + (Vector3.up * editorTarget.manualBrushPositionY));
                                tempCursorHitNormal = Vector3.up;
                            }
                            inwardsTilePos = tempCursorPos;
                        }

                        if (editorTarget.debugShowUsedTileNames && currentTilemap.TryGetTileByPosition(inwardsTilePos, out MAPGrid_PlacedTile tileWithName) && tileWithName.isFull)
                        {
                            MAPGrid_TileDefinition tileDef = tileWithName.GetTileDefinition(editorTarget.thisTilesetPalette);
                            if (tileDef != null)
                            {
                                string meshName = "None";

                                if (tileWithName.GetUsedMesh(editorTarget.thisTilesetPalette) != null)
                                {
                                    meshName = tileWithName.GetUsedMesh(editorTarget.thisTilesetPalette).name;
                                }

                                List<string> tileLayerNames = MAPGrid_RuleTileLayerManager.GetTileLayerNames();

                                string displayedTileLayer = "";

                                MAPGrid_TileDefinition.RuleTileLayer tileLayer = tileWithName.GetRuleTileLayer(editorTarget.thisTilesetPalette);

                                foreach (MAPGrid_TileDefinition.RuleTileLayer flag in Enum.GetValues(typeof(MAPGrid_TileDefinition.RuleTileLayer)))
                                {
                                    // Check if the flag is set in the provided flags instance
                                    if (flag != MAPGrid_TileDefinition.RuleTileLayer.None && tileLayer.HasFlag(flag))
                                    {
                                        // Get the name corresponding to the enum value
                                        int index = (int)Math.Log((int)flag, 2) + 1; // Map bit position to array index
                                        if (index < tileLayerNames.Count)
                                        {
                                            if (displayedTileLayer != "")
                                            {
                                                displayedTileLayer += ", ";
                                            }

                                            displayedTileLayer += tileLayerNames[index - 1];
                                        }
                                    }
                                }

                                string tileDisplayName = "Tile: " + tileDef.name + " | Rule: " + tileWithName.GetUsedName(editorTarget.thisTilesetPalette) + " | Mesh: " + meshName + " | Layer: " + displayedTileLayer;
                                ShowCursorInfoDisplay(tileDisplayName, 0.1f);
                            }
                        }

                        if (isPainting)
                        {
                            if (justStartedPainting)
                            {
                                newCursorPos = tempCursorPos;
                                currentGridCursorStartPosition = newCursorPos;

                                gridCursorPlaneStartPos = currentGridCursorStartPosition;

                                if (isControlHeld)
                                {
                                    gridCursorPlaneStartPos.y += editorTarget.brushHeight * currentTilemap.cellSize.y;
                                }

                                paintingMouseStartPosition = Event.current.mousePosition;

                                allowedCursorMovementNormal = tempCursorMovementNormal;
                                allowedCursorHitNormal = tempCursorHitNormal;
                            }
                            else if (Vector2.Distance(Event.current.mousePosition, paintingMouseStartPosition) > 10f)
                            {
                                if (editorTarget.brushPositionMode == MAPGrid_Master.BrushPositionMode.Raycast)
                                {
                                    Plane checkingPlane = new Plane(allowedCursorMovementNormal, allowedCursorHitNormal.y != 1f ? currentGridCursorStartPosition : gridCursorPlaneStartPos);

                                    if (checkingPlane.Raycast(mouseRay, out float entryPoint))
                                    {
                                        newCursorPos = currentTilemap.SnapToGrid(mouseRay.GetPoint(entryPoint) - cursorMovementPlaneOffset);

                                        if (isControlHeld && allowedCursorHitNormal.y == 1f)
                                        {
                                            newCursorPos -= cursorInwardsOffset;
                                        }
                                    }
                                }
                                else if (editorTarget.brushPositionMode == MAPGrid_Master.BrushPositionMode.Manual)
                                {
                                    // MANUAL BRUSH MODE
                                    Vector3 planePos = editorTarget.transform.position;
                                    planePos.y = currentTilemap.baseYPosition;

                                    Plane groundPlane = new Plane(Vector3.up, planePos);

                                    if (groundPlane.Raycast(mouseRay, out float entryPoint))
                                    {
                                        tempCursorPos = currentTilemap.SnapToGrid(mouseRay.GetPoint(entryPoint) + (Vector3.up * editorTarget.manualBrushPositionY));
                                        newCursorPos = tempCursorPos;
                                        allowedCursorHitNormal = Vector3.up;
                                    }
                                }
                            }
                            else
                            {
                                newCursorPos = currentGridCursorPosition;
                            }

                            // If we're editing the tilemap, set the hot control to our ID so we don't edit anything else in the scene.
                            GUIUtility.hotControl = controlID;
                        }
                        else
                        {
                            newCursorPos = tempCursorPos;
                            allowedCursorMovementNormal = tempCursorMovementNormal;
                            allowedCursorHitNormal = tempCursorHitNormal;
                        }

                        bool isCursorOnGrid = currentTilemap.TryGetChunkByPosition(newCursorPos, out MAPGrid_TilemapChunk mouseOverChunk, out _);
                        currentTilemap.TryGetTileByPosition(newCursorPos, out MAPGrid_PlacedTile mouseOverTile, mouseOverChunk);

                        if (!isControlHeld)
                        {
                            bool isAdjacent = currentTilemap.IsPositionAdjacentToTilemap(newCursorPos, out Vector3 adjacentChunkPos, out Vector3 offsetFromTilemap) && !isCursorOnGrid;

                            if (isAdjacent && offsetFromTilemap.y < 0f)
                            {
                                isAdjacent = Vector3.Dot(offsetFromTilemap, sceneViewCamera.transform.forward) < 0f;
                            }

                            if (isPainting && didClickOutsideChunkBounds)
                            {
                                Handles.color = new Color(1f, 0f, 0f, 1f);

                                if (isAdjacent)
                                {
                                    ShowCursorInfoDisplay("Drag towards Chunk to Remove", 0.01f);

                                    removeChunkStartPosition = adjacentChunkPos + offsetFromTilemap;
                                }
                                else if (isCursorOnGrid)
                                {
                                    Handles.DrawWireCube(removeChunkStartPosition, currentTilemap.scaledChunkSize);

                                    if (Vector3.Distance(currentGridCursorStartPosition, currentGridCursorPosition) > 0.5f)
                                    {
                                        RenderParams rebeccaParam = new RenderParams(editorTarget.editorArrowMaterial);
                                        Vector3 snappedDragDirection = MAPGrid_HelperFunctions.GetNearestWorldAxisFromDirection(currentGridCursorPosition - currentGridCursorStartPosition);
                                        Quaternion arrowRotation = Quaternion.identity;
                                        if (snappedDragDirection == Vector3.right)
                                        {
                                            arrowRotation = Quaternion.Euler(0, 270f, 0);
                                        }
                                        else if (snappedDragDirection == Vector3.back)
                                        {
                                            arrowRotation = Quaternion.Euler(0, 0f, 0);
                                        }
                                        else if (snappedDragDirection == Vector3.left)
                                        {
                                            arrowRotation = Quaternion.Euler(0, 90f, 0);
                                        }
                                        else if (snappedDragDirection == Vector3.forward)
                                        {
                                            arrowRotation = Quaternion.Euler(0, 180f, 0);
                                        }
                                        Graphics.RenderMesh(rebeccaParam, editorTarget.editorGraphicsMesh, 0, Matrix4x4.TRS(removeChunkStartPosition - ((Vector3.up * currentTilemap.scaledChunkSize.y / 2f)), arrowRotation, currentTilemap.scaledChunkSize));
                                    }
                                }
                            }
                            else if (isAdjacent)
                            {
                                ShowCursorInfoDisplay("Click (add chunk) | Drag (remove chunk)", 0.01f);

                                Handles.color = new Color(0f, 1f, 0f, 0.85f);
                            }

                            if (isAdjacent && !(isPainting && !didClickOutsideChunkBounds))
                            {
                                Handles.DrawWireCube(adjacentChunkPos + offsetFromTilemap, currentTilemap.scaledChunkSize);
                            }
                        }
                        else if (isCursorOnGrid && mouseOverTile != null && tilemapEditorSelectedTab == 2 && currentTilemap.TryGetChunkByIndex(mouseOverTile.indexInChunkMap, out MAPGrid_TilemapChunk thisChunk))
                        {
                            if (thisChunk.isFull)
                            {
                                ShowCursorInfoDisplay("Click to Rebuild Chunk", 0.01f);

                                Handles.color = new Color(1f, 1f, 1f, 0.3f);
                                Handles.DrawWireCube(thisChunk.worldPosition, currentTilemap.scaledChunkSize);
                            }
                            else
                            {
                                ShowCursorInfoDisplay("Can't Rebuild an Empty Chunk", 0.01f);
                            }
                        }

                        // Draw the grid cursor
                        if (editorTarget.showCursorAxes)
                        {
                            float lineDist = 3f;

                            Handles.color = new Color(1f, 0f, 0f, 0.4f);
                            Handles.DrawLine(tempCursorPos - (Vector3.right * lineDist), tempCursorPos + (Vector3.right * lineDist));
                            if (Physics.Raycast(tempCursorPos, Vector3.right, out RaycastHit rayHit, 100f, editorTarget.GetCurrentRaycastLayermask()))
                            {
                                if (rayHit.distance > editorTarget.cellSize.x)
                                {
                                    Handles.DrawSolidDisc(rayHit.point + (rayHit.normal * 0.1f), -Vector3.right, Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.5f);
                                }
                            }
                            if (Physics.Raycast(tempCursorPos, -Vector3.right, out rayHit, 100f, editorTarget.GetCurrentRaycastLayermask()))
                            {
                                if (rayHit.distance > editorTarget.cellSize.x)
                                {
                                    Handles.DrawSolidDisc(rayHit.point + (rayHit.normal * 0.1f), Vector3.right, Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.5f);
                                }
                            }

                            Handles.color = new Color(0f, 1f, 0f, 0.4f);
                            Handles.DrawLine(tempCursorPos - (Vector3.up * lineDist), tempCursorPos + (Vector3.up * lineDist));
                            if (Physics.Raycast(tempCursorPos, Vector3.up, out rayHit, 100f, editorTarget.GetCurrentRaycastLayermask()))
                            {
                                if (rayHit.distance > editorTarget.cellSize.y)
                                {
                                    Handles.DrawSolidDisc(rayHit.point + (rayHit.normal * 0.1f), -Vector3.up, Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.5f);
                                }
                            }
                            if (Physics.Raycast(tempCursorPos, -Vector3.up, out rayHit, 100f, editorTarget.GetCurrentRaycastLayermask()))
                            {
                                if (rayHit.distance > editorTarget.cellSize.y)
                                {
                                    Handles.DrawSolidDisc(rayHit.point + (rayHit.normal * 0.1f), Vector3.up, Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.5f);
                                }
                            }

                            Handles.color = new Color(0f, 0f, 1f, 0.4f);
                            Handles.DrawLine(tempCursorPos - (Vector3.forward * lineDist), tempCursorPos + (Vector3.forward * lineDist));
                            if (Physics.Raycast(tempCursorPos, Vector3.forward, out rayHit, 100f, editorTarget.GetCurrentRaycastLayermask()))
                            {
                                if (rayHit.distance > editorTarget.cellSize.z)
                                {
                                    Handles.DrawSolidDisc(rayHit.point + (rayHit.normal * 0.1f), -Vector3.forward, Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.5f);
                                }
                            }
                            if (Physics.Raycast(tempCursorPos, -Vector3.forward, out rayHit, 100f, editorTarget.GetCurrentRaycastLayermask()))
                            {
                                if (rayHit.distance > editorTarget.cellSize.z)
                                {
                                    Handles.DrawSolidDisc(rayHit.point + (rayHit.normal * 0.1f), Vector3.forward, Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.5f);
                                }
                            }
                        }

                        Vector3 cursorScale = Vector3.one;

                        cursorScale.x *= editorTarget.brushWidth;
                        cursorScale.y *= editorTarget.brushHeight;
                        cursorScale.z *= editorTarget.brushWidth;

                        Handles.color = Color.green;

                        if (mouseOverTile != null && mouseOverTile.isFull)
                        {
                            Handles.color = Color.red;
                        }

                        if (tilemapEditorSelectedTab == 1)
                        {
                            Handles.color = Color.cyan;
                        }
                        else if (tilemapEditorSelectedTab == 2)
                        {
                            Handles.color = Color.white;
                        }

                        cursorScale = Vector3.Scale(cursorScale, currentTilemap.cellSize);

                        Vector3 cursorOffset = Vector3.up * ((cursorScale.y / 2f) - currentTilemap.cellSize.y / 2f);

                        Vector3 usingCursorPos = currentTilemap.SnapToGrid(newCursorPos);

                        if (allowedCursorHitNormal == -Vector3.up)
                        {
                            usingCursorPos -= Vector3.up * currentTilemap.cellSize.y * (editorTarget.brushHeight - 1f);
                        }

                        if (isCursorOnGrid)
                        {
                            Vector3[] rectangleVerts = new Vector3[4];
                            Vector3 halfCursorSize = cursorScale / 2f;

                            Vector3 rectangleOffset = Vector3.Scale(allowedCursorHitNormal, halfCursorSize);

                            Vector3 rectanglePostiion = usingCursorPos + cursorOffset;

                            Color normalColor = Color.white;

                            if (allowedCursorHitNormal.Abs() == Vector3.right)
                            {
                                if (!isControlHeld)
                                {
                                    rectangleOffset.x = -rectangleOffset.x;
                                }

                                rectangleVerts[0] = rectanglePostiion + new Vector3(0f, halfCursorSize.y, -halfCursorSize.z) + rectangleOffset;
                                rectangleVerts[1] = rectanglePostiion + new Vector3(0f, halfCursorSize.y, halfCursorSize.z) + rectangleOffset;
                                rectangleVerts[2] = rectanglePostiion + new Vector3(0f, -halfCursorSize.y, halfCursorSize.z) + rectangleOffset;
                                rectangleVerts[3] = rectanglePostiion + new Vector3(0f, -halfCursorSize.y, -halfCursorSize.z) + rectangleOffset;

                                normalColor = new Color(1f, 1f, 1f, 0.45f);
                            }
                            else if (allowedCursorHitNormal.Abs() == Vector3.up)
                            {
                                if (!isControlHeld)
                                {
                                    rectangleOffset.y = -rectangleOffset.y;
                                }

                                rectangleVerts[0] = rectanglePostiion + new Vector3(-halfCursorSize.x, 0f, halfCursorSize.z) + rectangleOffset;
                                rectangleVerts[1] = rectanglePostiion + new Vector3(halfCursorSize.x, 0f, halfCursorSize.z) + rectangleOffset;
                                rectangleVerts[2] = rectanglePostiion + new Vector3(halfCursorSize.x, 0f, -halfCursorSize.z) + rectangleOffset;
                                rectangleVerts[3] = rectanglePostiion + new Vector3(-halfCursorSize.x, 0f, -halfCursorSize.z) + rectangleOffset;

                                normalColor = new Color(1f, 1f, 1f, 0.45f);
                            }
                            else if (allowedCursorHitNormal.Abs() == Vector3.forward)
                            {
                                if (!isControlHeld)
                                {
                                    rectangleOffset.z = -rectangleOffset.z;
                                }

                                rectangleVerts[0] = rectanglePostiion + new Vector3(-halfCursorSize.x, halfCursorSize.y, 0f) + rectangleOffset;
                                rectangleVerts[1] = rectanglePostiion + new Vector3(halfCursorSize.x, halfCursorSize.y, 0f) + rectangleOffset;
                                rectangleVerts[2] = rectanglePostiion + new Vector3(halfCursorSize.x, -halfCursorSize.y, 0f) + rectangleOffset;
                                rectangleVerts[3] = rectanglePostiion + new Vector3(-halfCursorSize.x, -halfCursorSize.y, 0f) + rectangleOffset;

                                normalColor = new Color(1f, 1f, 1f, 0.45f);
                            }

                            Handles.DrawSolidRectangleWithOutline(rectangleVerts, normalColor, normalColor);

                            Handles.DrawWireCube(usingCursorPos + cursorOffset, cursorScale);
                        }

                        if (isShiftHeld)
                        {
                            Handles.color = Color.blue;
                            Handles.DrawDottedLine(editorTarget.undoHandler.lastCursorDrawPosition + (isControlHeld ? cursorInwardsOffset : Vector3.zero), currentGridCursorPosition, 5f);
                        }
                        //

                        bool hasGridCursorMoved = currentGridCursorPosition != newCursorPos;
                        shouldRepaintSceneView = hasGridCursorMoved || currentBrushCoroutineCount > 0;

                        currentGridCursorPosition = newCursorPos;
                        editorTarget.currentGridCursorPosition = currentGridCursorPosition;

                        // Tile placing
                        if (isPainting)
                        {
                            if (isShiftHeld)
                            {
                                didClickOutsideChunkBounds = false;
                            }
                            else
                            {
                                if (justStartedPainting && !shouldRemoveTile)
                                {
                                    didClickOutsideChunkBounds = false;

                                    if (!currentTilemap.TryGetChunkByPosition(currentGridCursorPosition, out _, out _))
                                    {
                                        didClickOutsideChunkBounds = true;
                                    }
                                }
                            }

                            if (!didClickOutsideChunkBounds)
                            {
                                cached_CurrentGridCursorPosition_BecauseUnitySucksAtConsistencyBetweenVersions = currentGridCursorPosition;

                                StartBrushCoroutine(usingCursorPos, wasPainting, justStartedPainting, didClickOutsideChunkBounds);
                            }

                            wasPainting = true;
                        }
                        else if (wasPainting)
                        {
                            wasPainting = false;

                            if (didClickOutsideChunkBounds)
                            {
                                if (!currentTilemap.TryGetChunkByPosition(currentGridCursorPosition, out MAPGrid_TilemapChunk chunk, out _))
                                {
                                    bool isAdjacent = currentTilemap.IsPositionAdjacentToTilemap(currentGridCursorPosition, out _, out Vector3 offsetFromTilemap);

                                    if (isAdjacent && offsetFromTilemap.y < 0f)
                                    {
                                        isAdjacent = Vector3.Dot(offsetFromTilemap, sceneViewCamera.transform.forward) < 0f;
                                    }

                                    if (isAdjacent)
                                    {
                                        currentTilemap.TryAddChunkAtPosition(currentGridCursorPosition, editorTarget);
                                    }
                                }
                                else
                                {
                                    currentTilemap.TryRemoveChunkAtPosition(currentGridCursorPosition, editorTarget, MAPGrid_HelperFunctions.GetNearestWorldAxisFromDirection(currentGridCursorPosition - currentGridCursorStartPosition));
                                    editorTarget.RebuildPendingChunks(editorTarget.useAsynchronousChunkBuilding);
                                    Handles.color = new Color(1f, 0f, 0f, 1f);
                                    Handles.DrawWireCube(chunk.worldPosition, currentTilemap.scaledChunkSize);
                                }

                                didClickOutsideChunkBounds = false;
                            }
                        }
                        else if (editorTarget.paintingPositions.Count > 0 && currentBrushCoroutineCount <= 0)
                        {
                            float progressBarValue = 0f;
                            float progressBarIncrement = 1f / editorTarget.paintingPositions.Count;

                            string progressBarDescriptionPrefix;

                            if (tilemapEditorSelectedTab == 0)
                            {
                                Undo.IncrementCurrentGroup();
                                Undo.RecordObject(editorTarget.undoHandler, "Edit Tilemap");

                                editorTarget.IncrementUndoStack(editorTarget.undoHandler.currentUndoStackIndex);

                                progressBarDescriptionPrefix = shouldRemoveTile && !shouldPlaceTile ? "Removing " : "Placing ";
                                string progressBarDescriptionSuffix = "";

                                if (!shouldRemoveTile && shouldPlaceTile)
                                {
                                    progressBarDescriptionSuffix = editorTarget.paintingPositions.Count > 100 ? " This Little Maneuver's Gonna Cost Us 51 Years" : " Bruh, how did you have enough time to read this!?";
                                }
                                else if (shouldRemoveTile && !shouldPlaceTile)
                                {
                                    progressBarDescriptionSuffix = editorTarget.paintingPositions.Count > 100 ? " Aren't you getting Tiled of this?" : " Bruh, how did you have enough time to read this!?";
                                }

                                List<MAPGrid_PlacedTile> solveTheseRuleTiles = new List<MAPGrid_PlacedTile>();
                                MAPGrid_PlacedTile theTile;
                                bool wereTilesRemoved;

                                Vector3 removedCustomTileRotation = Vector3.zero;

                                for (int i = 0; i < editorTarget.paintingPositions.Count; i++) // Tilemap Editor
                                {
                                    EditorUtility.DisplayProgressBar("Generating Terrain", progressBarDescriptionPrefix + editorTarget.paintingPositions.Count + " Tiles." + progressBarDescriptionSuffix, progressBarValue);
                                    progressBarValue += progressBarIncrement;

                                    theTile = null;
                                    wereTilesRemoved = false;

                                    removedCustomTileRotation = Vector3.zero;

                                    if (shouldPlaceTile)
                                    {
                                        if (editorTarget.thisTilesetPalette == null)
                                        {
                                            Debug.LogWarning("There is no Tileset Palette assigned to this Tilemap! Make sure you create one from the asset create menu and populate it with Tilesets.");
                                            return;
                                        }
                                        else if (editorTarget.thisTilesetPalette.tilesets.Length == 0)
                                        {
                                            Debug.LogWarning("You totally forgot to populate your Tileset Palette with Tilesets!");
                                            return;
                                        }

                                        editorTarget.TryPlaceTile(editorTarget.paintingPositions[i], currentGridCursorRotation, out theTile, false, false);
                                    }
                                    else if (shouldRemoveTile)
                                    {
                                        currentTilemap.TryGetTileByPosition(editorTarget.paintingPositions[i], out theTile);
                                        if (theTile != null)
                                        {
                                            removedCustomTileRotation = theTile.customTileRotation;
                                        }
                                        editorTarget.TryRemoveTileByWorldPosition(editorTarget.paintingPositions[i], out theTile, false);
                                        wereTilesRemoved = true;
                                    }

                                    if (theTile != null)
                                    {
                                        solveTheseRuleTiles.Add(theTile);
                                        editorTarget.AddToExistingStack(editorTarget.undoHandler.currentUndoStackIndex, theTile.worldPosition, shouldRemoveTile ? removedCustomTileRotation : currentGridCursorRotation, theTile, wereTilesRemoved);
                                    }
                                }

                                progressBarDescriptionPrefix = "Solving ";
                                progressBarValue = 0f;
                                progressBarIncrement = 1f / solveTheseRuleTiles.Count;

                                for (int i = 0; i < solveTheseRuleTiles.Count; i++)
                                {
                                    EditorUtility.DisplayProgressBar("Generating Terrain", progressBarDescriptionPrefix + editorTarget.paintingPositions.Count + " Tiles." + progressBarDescriptionSuffix, progressBarValue);
                                    progressBarValue += progressBarIncrement;

                                    currentTilemap.SolveRuleTileGroup(solveTheseRuleTiles[i], editorTarget.thisTilesetPalette, false, editorTarget.transform);
                                }

                                EditorUtility.ClearProgressBar();

                                editorTarget.undoHandler.currentUndoStackIndex++;
                                lastUndoStackIndex = editorTarget.undoHandler.currentUndoStackIndex;

                                editorTarget.undoHandler.lastCursorDrawPosition = cached_CurrentGridCursorPosition_BecauseUnitySucksAtConsistencyBetweenVersions;
                            }
                            else if (tilemapEditorSelectedTab == 1) // Tile Attribute Editor
                            {
                                progressBarDescriptionPrefix = "Editing ";
                                string progressBarDescriptionSuffix = "";

                                for (int i = 0; i < editorTarget.paintingPositions.Count; i++)
                                {
                                    EditorUtility.DisplayProgressBar("Editing Attributes", progressBarDescriptionPrefix + editorTarget.paintingPositions.Count + " Tiles." + progressBarDescriptionSuffix, progressBarValue);
                                    progressBarValue += progressBarIncrement;

                                    editorTarget.TrySetTileAttributes(editorTarget.paintingPositions[i], editorTarget.GetCurrentEditorTileAttributes(), out _, false);
                                }

                                EditorUtility.ClearProgressBar();
                            }
                            else if (tilemapEditorSelectedTab == 2) // Chunk Rebuilder
                            {
                                for (int i = 0; i < editorTarget.paintingPositions.Count; i++)
                                {
                                    if (currentTilemap.TryGetChunkByPosition(editorTarget.paintingPositions[i], out MAPGrid_TilemapChunk theChunk, out Vector3Int usedChunkIndex) && theChunk.isFull)
                                    {
                                        theChunk.hasChanged = true;
                                        currentTilemap.RebuildSingleChunk(usedChunkIndex, editorTarget.thisTilesetPalette);
                                    }
                                }
                            }

                            editorTarget.paintingPositions.Clear();
                            editorTarget.RebuildPendingChunks(editorTarget.useAsynchronousChunkBuilding);
                        }
                    }
                    else if (tilemapEditorSelectedTab == 3) // Other Tilemap Tool
                    {

                    }
                }

                DrawCursorRotationWidget();

                DrawFloatingCursorLabel();

                if (shouldRepaintSceneView)
                {
                    SceneView.RepaintAll();
                }
            }

            private void DrawCursorRotationWidget()
            {
                if (cursorTransform != null)
                {
                    cursorTransform.transform.rotation = Quaternion.Euler(currentGridCursorRotation);

                    bool shouldFlashAxis = Time.time <= tileRotationAxisChangedTime + 1f;

                    if (currentGridCursorRotation.magnitude > 0f || shouldFlashAxis)
                    {
                        if (isTileRotationModifierHeld)
                        {
                            Handles.color = new Color(1f, 1f, 0f, 1f);
                        }
                        else
                        {
                            Handles.color = new Color(1f, 1f, 0f, 0.5f);
                        }
                        if (tileRotationModifierDoubleTap)
                        {
                            Handles.color = new Color(1f, 0f, 0f, 1f);
                        }
                        /*
                        if (tileRotationAxis == 0) 
                        {
                            Vector3 rotationWidgetCenterPosition = currentGridCursorPosition - (Vector3.right * editorTarget.cellSize.x / 2f);
                            float rotationWidgetScale = Mathf.Max(editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.8f;

                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.right, cursorTransform.transform.up, currentGridCursorRotation.x, rotationWidgetScale);
                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.right, cursorTransform.transform.up, currentGridCursorRotation.x, rotationWidgetScale * 0.98f);
                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.right, cursorTransform.transform.up, currentGridCursorRotation.x, rotationWidgetScale * 0.96f);

                            Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.forward * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + cursorTransform.transform.forward * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.forward * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.forward * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.up * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + cursorTransform.transform.up * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.up * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.up * rotationWidgetScale, 2f);
                        }
                        else if (tileRotationAxis == 1)
                        {
                            Vector3 rotationWidgetCenterPosition = currentGridCursorPosition - (Vector3.up * editorTarget.cellSize.y / 2f);
                            float rotationWidgetScale = Mathf.Max(editorTarget.cellSize.x, editorTarget.cellSize.z) * 0.8f;

                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.up, cursorTransform.transform.forward, currentGridCursorRotation.y, rotationWidgetScale);
                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.up, cursorTransform.transform.forward, currentGridCursorRotation.y, rotationWidgetScale * 0.98f);
                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.up, cursorTransform.transform.forward, currentGridCursorRotation.y, rotationWidgetScale * 0.96f);

                            Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.forward * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + cursorTransform.transform.forward * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.forward * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.forward * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.right * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + cursorTransform.transform.right * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.right * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.right * rotationWidgetScale, 2f);
                        }
                        else if (tileRotationAxis == 2)
                        {
                            Vector3 rotationWidgetCenterPosition = currentGridCursorPosition - (Vector3.forward * editorTarget.cellSize.z / 2f);
                            float rotationWidgetScale = Mathf.Max(editorTarget.cellSize.x, editorTarget.cellSize.y) * 0.8f;

                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.forward, cursorTransform.transform.up, currentGridCursorRotation.z, rotationWidgetScale);
                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.forward, cursorTransform.transform.up, currentGridCursorRotation.z, rotationWidgetScale * 0.98f);
                            Handles.DrawWireArc(rotationWidgetCenterPosition, Vector3.forward, cursorTransform.transform.up, currentGridCursorRotation.z, rotationWidgetScale * 0.96f);

                            Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.right * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.right * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.right * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + cursorTransform.transform.right * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.up * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + cursorTransform.transform.up * rotationWidgetScale, 2f);
                            Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.up * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.up * rotationWidgetScale, 2f);
                        }
                        */

                        Handles.color = shouldFlashAxis && tileRotationAxis == 1 ? Color.white : new Color(1f, 1f, 0f, 1f);

                        Vector3 rotationCircleCenterPosition = currentGridCursorPosition - (Vector3.up * editorTarget.cellSize.y / 2f);
                        float rotationCircleScale = Mathf.Max(editorTarget.cellSize.x, editorTarget.cellSize.z) * 0.8f;

                        Handles.DrawWireArc(rotationCircleCenterPosition, Vector3.up, Vector3.forward, currentGridCursorRotation.y, rotationCircleScale);
                        Handles.DrawWireArc(rotationCircleCenterPosition, Vector3.up, Vector3.forward, currentGridCursorRotation.y, rotationCircleScale * 0.98f);
                        Handles.DrawWireArc(rotationCircleCenterPosition, Vector3.up, Vector3.forward, currentGridCursorRotation.y, rotationCircleScale * 0.96f);

                        Handles.DrawLine(rotationCircleCenterPosition + (Vector3.forward * rotationCircleScale * 0.5f), rotationCircleCenterPosition + Vector3.forward * rotationCircleScale, 2f);
                        Handles.DrawLine(rotationCircleCenterPosition + (Vector3.back * rotationCircleScale * 0.5f), rotationCircleCenterPosition + Vector3.back * rotationCircleScale, 2f);
                        Handles.DrawLine(rotationCircleCenterPosition + (Vector3.right * rotationCircleScale * 0.5f), rotationCircleCenterPosition + Vector3.right * rotationCircleScale, 2f);
                        Handles.DrawLine(rotationCircleCenterPosition + (Vector3.left * rotationCircleScale * 0.5f), rotationCircleCenterPosition + Vector3.left * rotationCircleScale, 2f);


                        Vector3 rotationWidgetCenterPosition = currentGridCursorPosition;
                        float rotationWidgetScale = Mathf.Max(Mathf.Max(editorTarget.cellSize.x, editorTarget.cellSize.y), editorTarget.cellSize.z) * 1f;

                        Handles.color = shouldFlashAxis && tileRotationAxis == 2 ? Color.white : new Color(0f, 0f, 1f, 1f);
                        Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.forward * rotationWidgetScale * 0.1f), rotationWidgetCenterPosition + cursorTransform.transform.forward * rotationWidgetScale, 3f);
                        //Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.forward * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.forward * rotationWidgetScale, 5f);
                        Handles.color = shouldFlashAxis && tileRotationAxis == 0 ? Color.white : new Color(1f, 0f, 0f, 1f);
                        Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.right * rotationWidgetScale * 0.1f), rotationWidgetCenterPosition + cursorTransform.transform.right * rotationWidgetScale, 3f);
                        //Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.right * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.right * rotationWidgetScale, 5f);
                        Handles.color = shouldFlashAxis && tileRotationAxis == 1 ? Color.white : new Color(0f, 1f, 0f, 1f);
                        Handles.DrawLine(rotationWidgetCenterPosition + (cursorTransform.transform.up * rotationWidgetScale * 0.1f), rotationWidgetCenterPosition + cursorTransform.transform.up * rotationWidgetScale, 3f);
                        //Handles.DrawLine(rotationWidgetCenterPosition + (-cursorTransform.transform.up * rotationWidgetScale * 0.5f), rotationWidgetCenterPosition + -cursorTransform.transform.up * rotationWidgetScale, 5f);



                        string degreesLabelText = "";

                        if (currentGridCursorRotation.x != 0)
                        {
                            degreesLabelText += "X:" + currentGridCursorRotation.x.ToString();
                        }

                        if (currentGridCursorRotation.y != 0)
                        {
                            if (degreesLabelText.Length > 0)
                            {
                                degreesLabelText += " ";
                            }

                            degreesLabelText += "Y:" + currentGridCursorRotation.y.ToString();
                        }

                        if (currentGridCursorRotation.z != 0)
                        {
                            if (degreesLabelText.Length > 0)
                            {
                                degreesLabelText += " ";
                            }

                            degreesLabelText += "Z:" + currentGridCursorRotation.z.ToString();
                        }

                        if (degreesLabelText.Length > 0)
                        {
                            degreesLabelText += "°";
                        }

                        Handles.color = Color.black;
                        Handles.Label(currentGridCursorPosition + new Vector3(editorTarget.cellSize.x, editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.75f, new GUIContent(degreesLabelText));
                        Handles.color = Color.white;
                        Handles.Label(currentGridCursorPosition + new Vector3(editorTarget.cellSize.x, editorTarget.cellSize.y, editorTarget.cellSize.z) * 0.75f, new GUIContent(degreesLabelText));
                    }
                }
            }

            private static bool isTileMenuInTilesetSelection = true;
            private static bool isTileMenuOpen = false;
            private void DrawTileSelectionMenu()
            {
                if (editorTarget.indexOfTileset >= editorTarget.thisTilesetPalette.tilesets.Length)
                {
                    editorTarget.indexOfTileset = editorTarget.thisTilesetPalette.tilesets.Length - 1;
                }

                if (editorTarget.indexOfTileInTileset >= editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles.Count)
                {
                    editorTarget.indexOfTileInTileset = editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles.Count - 1;
                }

                if (editorTarget.thisTilesetPalette != null && editorTarget.thisTilesetPalette.tilesets.Length > 0)
                {
                    if (isTileMenuInTilesetSelection)
                    {
                        // TILE SELECTION
                        MAPGUI.MAPGUIContent[] radialButtons = new MAPGUI.MAPGUIContent[editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tileIndexList.Count];

                        for (int stringI = 0; stringI < radialButtons.Length; stringI++)
                        {
                            radialButtons[stringI] = new MAPGUI.MAPGUIContent(editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tileIndexList[stringI]].name,
                            editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tileIndexList[stringI]].editorColor);
                        }

                        int radialButtonIndex = MAPGUI.DrawRadialMenu(MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RadialMenu(), new Vector2(110, 45), true, 130f, radialButtons, ref isTileMenuOpen, true, new GUIContent("Back to Tilesets"), 120f, 120f);

                        if (radialButtonIndex >= 0)
                        {
                            editorTarget.indexOfTileInTileset = editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tileIndexList[radialButtonIndex];
                            ShowCursorInfoDisplay(editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.indexOfTileInTileset].name);
                        }

                        // Go to tileset selection
                        if (radialButtonIndex == -1)
                        {
                            isTileMenuInTilesetSelection = false;
                        }
                    }
                    else
                    {
                        // TILESET SELECTION
                        MAPGUI.MAPGUIContent[] radialButtons = new MAPGUI.MAPGUIContent[editorTarget.thisTilesetPalette.tilesets.Length];

                        for (int stringI = 0; stringI < radialButtons.Length; stringI++)
                        {
                            radialButtons[stringI] = new MAPGUI.MAPGUIContent(editorTarget.thisTilesetPalette.tilesets[stringI] != null ? editorTarget.thisTilesetPalette.tilesets[stringI].name : "Missing Tileset", editorTarget.thisTilesetPalette.tilesets[stringI] != null ? editorTarget.thisTilesetPalette.tilesets[stringI].editorColor : Color.white);
                        }

                        int radialButtonIndex = MAPGUI.DrawRadialMenu(MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RadialMenu(), new Vector2(110, 45), true, 150f, radialButtons, ref isTileMenuOpen, false, new GUIContent("Select A Tileset"), 120f, 70f);

                        if (radialButtonIndex >= 0)
                        {
                            editorTarget.indexOfTileset = radialButtonIndex;
                            isTileMenuInTilesetSelection = true;
                        }
                    }
                }
            }

            private static bool isBrushMenuOpen = false;
            private void DrawBrushSelectionMenu()
            {
                if (isTileMenuOpen)
                {
                    isBrushMenuOpen = false;
                }

                if (editorTarget.brushPack == null)
                {
                    return;
                }

                if (editorTarget.currentBrushIndex >= editorTarget.brushPack.brushes.Length)
                {
                    editorTarget.currentBrushIndex = editorTarget.brushPack.brushes.Length;
                }

                if (editorTarget.brushPack != null && editorTarget.brushPack.brushes.Length > 0)
                {
                    // TILE SELECTION
                    MAPGUI.MAPGUIContent[] radialButtons = new MAPGUI.MAPGUIContent[editorTarget.brushPack.brushes.Length];

                    for (int stringI = 0; stringI < radialButtons.Length; stringI++)
                    {
                        radialButtons[stringI] = new MAPGUI.MAPGUIContent(editorTarget.brushPack.brushes[stringI].name,
                        editorTarget.brushPack.brushes[stringI].editorColor);
                    }

                    int radialButtonIndex = MAPGUI.DrawRadialMenu(MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_BrushMenu(), new Vector2(110, 45), true, 130f, radialButtons, ref isBrushMenuOpen, false, new GUIContent("Brushes"), 120f, 70f);

                    if (radialButtonIndex >= 0)
                    {
                        editorTarget.currentBrushIndex = radialButtonIndex;
                        ShowCursorInfoDisplay(editorTarget.brushPack.GetBrush(radialButtonIndex).name);
                    }
                }
            }

            private void DrawFloatingCursorLabel()
            {
                // Display Floating name
                if (cursorInfoDisplayElapsedTime < cursorInfoDisplayLengthInSeconds)
                {
                    cursorInfoDisplayElapsedTime += Time.deltaTime;

                    Vector2 displayPos = Event.current.mousePosition + new Vector2(-16f, 32f);

                    GUIContent labelContent = new GUIContent(cursorInfoDisplayText);


                    Handles.BeginGUI();

                    GUIStyle labelStyle = new GUIStyle(GUI.skin.box);

                    labelStyle.normal.textColor = Color.white;
                    labelStyle.alignment = TextAnchor.MiddleCenter;

                    Vector2 rectSize = labelStyle.CalcSize(labelContent);



                    GUI.Label(new Rect(displayPos.x, displayPos.y, rectSize.x, 32f), labelContent, labelStyle);

                    Handles.EndGUI();
                }
            }

            private static int currentBrushCoroutineCount = 0;
            private static List<Vector3> currentBrushCoroutinePositions = new List<Vector3>();
            private void StartBrushCoroutine(Vector3 cursorPos, bool wasPainting, bool justStartedPainting, bool didClickOutsideChunkBounds)
            {
                if (currentBrushCoroutineCount < 0)
                {
                    currentBrushCoroutineCount = 0;
                    currentBrushCoroutinePositions.Clear();
                }

                if (!currentBrushCoroutinePositions.Contains(cursorPos))
                {
                    currentBrushCoroutineCount++;

                    currentBrushCoroutinePositions.Add(cursorPos);

                    SpecialCoroutines.EditorCoroutines.Execute(CalculateBrushPositions(cursorPos, wasPainting, justStartedPainting, didClickOutsideChunkBounds));
                }
            }

            private System.Collections.IEnumerator CalculateBrushPositions(Vector3 cursorPos, bool wasPainting, bool justStartedPainting, bool didClickOutsideChunkBounds)
            {
                Vector3[] placePositions = GetTilesWithinBrush(cursorPos, editorTarget.brushWidth, editorTarget.brushHeight, editorTarget.useFillBrush && !isShiftHeld && !shouldRemoveTile);

                int iterationCount = 0;
                //int iterationsPerFrame = 100000000 / (editorTarget.brushWidth * editorTarget.brushWidth * editorTarget.brushHeight);
                int iterationsPerFrame = 750;

                if (isShiftHeld)
                {
                    if (!wasPainting)
                    {
                        Vector3[] lastCursorPositions = GetTilesWithinBrush(editorTarget.undoHandler.lastCursorDrawPosition, editorTarget.brushWidth, editorTarget.brushHeight, false);

                        float progressBarValue = 0f;
                        float progressBarIncrement = 1f / placePositions.Length;

                        for (int placeIndex = 0; placeIndex < placePositions.Length; placeIndex++)
                        {
                            EditorUtility.DisplayProgressBar("Placing Tiles...", "Calculating positions", progressBarIncrement);
                            progressBarValue += progressBarIncrement;

                            Vector3 startPoint = currentTilemap.SnapToGrid(lastCursorPositions[placeIndex]);
                            Vector3 endPoint = currentTilemap.SnapToGrid(placePositions[placeIndex]);

                            List<Vector3> bresenhamPoints = MAPGrid_HelperFunctions.BresenhamLine3D(startPoint, endPoint, currentTilemap.cellSize);

                            for (int bresenhamIndex = 0; bresenhamIndex < bresenhamPoints.Count; bresenhamIndex++)
                            {
                                Vector3 bresenhamTilePosition = currentTilemap.SnapToGrid(bresenhamPoints[bresenhamIndex]);

                                bool isOnGrid = currentTilemap.TryGetChunkByPosition(bresenhamTilePosition, out MAPGrid_TilemapChunk bresenhamChunk, out _) && bresenhamChunk != null;

                                if (!editorTarget.paintingPositions.Contains(bresenhamTilePosition) && isOnGrid)
                                {
                                    currentTilemap.TryGetTileByPosition(bresenhamTilePosition, out MAPGrid_PlacedTile theTile);

                                    if (shouldPlaceTile && (theTile == null || !theTile.isFull))
                                    {
                                        editorTarget.paintingPositions.Add(bresenhamTilePosition);
                                    }
                                    else if (shouldRemoveTile && theTile != null && theTile.isFull)
                                    {
                                        if (!editorTarget.onlyEraseCurrentTileType || (theTile.indexOfTileset == editorTarget.indexOfTileset && theTile.indexOfTileInTileset == editorTarget.indexOfTileInTileset))
                                        {
                                            editorTarget.paintingPositions.Add(theTile.worldPosition);
                                        }
                                    }
                                }
                            }

                            iterationCount++;

                            if (iterationCount % iterationsPerFrame == 0)
                            {
                                yield return new WaitForEndOfFrame();
                            }
                        }

                        EditorUtility.ClearProgressBar();
                    }
                }
                else
                {
                    if (justStartedPainting && !shouldRemoveTile)
                    {
                        didClickOutsideChunkBounds = false;

                        if (!currentTilemap.TryGetChunkByPosition(currentGridCursorPosition, out _, out _))
                        {
                            didClickOutsideChunkBounds = true;
                        }
                    }

                    if (!didClickOutsideChunkBounds)
                    {
                        Vector3 placePosition;
                        bool isOnGrid;
                        MAPGrid_TilemapChunk placementChunk;
                        MAPGrid_PlacedTile theTile;

                        for (int placeIndex = 0; placeIndex < placePositions.Length; placeIndex++)
                        {
                            placePosition = placePositions[placeIndex];
                            isOnGrid = currentTilemap.TryGetChunkByPosition(placePosition, out placementChunk, out _) && placementChunk != null;

                            if (!editorTarget.paintingPositions.Contains(placePosition) && isOnGrid)
                            {
                                currentTilemap.TryGetTileByPosition(placePosition, out theTile, placementChunk);

                                if (shouldPlaceTile && (theTile == null || !theTile.isFull))
                                {
                                    editorTarget.paintingPositions.Add(placePosition);
                                }
                                else if (shouldRemoveTile && theTile != null && theTile.isFull)
                                {
                                    if (!editorTarget.onlyEraseCurrentTileType || (theTile.indexOfTileset == editorTarget.indexOfTileset && theTile.indexOfTileInTileset == editorTarget.indexOfTileInTileset))
                                    {
                                        editorTarget.paintingPositions.Add(placePosition);
                                    }
                                }
                            }

                            iterationCount++;

                            if (iterationCount % iterationsPerFrame == 0)
                            {
                                yield return new WaitForEndOfFrame();
                            }
                        }
                    }
                }

                currentBrushCoroutineCount--;
                currentBrushCoroutinePositions.Remove(cursorPos);
            }

            private Vector3[] GetTilesWithinBrush(Vector3 centerPosition, float brushWidth, float brushHeight, bool useBoundsRaycaster)
            {
                List<Vector3> allPositions = new List<Vector3>();

                Vector3 startOffset = Vector2.zero;

                float progressBarValue = 0f;
                float progressBarIncrement = 1f / (brushWidth * brushWidth * brushHeight);

                Vector3 placePosition = centerPosition;
                float brushPixelValue;
                Texture2D brushTexture = editorTarget.brushPack.GetBrush(editorTarget.currentBrushIndex).texture;
                if (!brushTexture.isReadable)
                {
                    Debug.LogError("Brush textures must have Read/Write enabled in the import settings!");
                    return allPositions.ToArray();
                }
                Color[] brushPixels = brushTexture.GetPixels();
                Vector2Int pixelCoordinates = Vector2Int.zero;
                int placeX;
                int placeZ;
                int placeY;
                for (placeX = 0; placeX < brushWidth; placeX++)
                {
                    for (placeZ = 0; placeZ < brushWidth; placeZ++)
                    {
                        pixelCoordinates.Set(Mathf.FloorToInt(((placeX + 0.5f) / brushWidth) * brushTexture.width), Mathf.FloorToInt(((placeZ + 0.5f) / brushWidth) * brushTexture.height));
                        brushPixelValue = brushPixels[pixelCoordinates.x + brushTexture.width * pixelCoordinates.y].a;

                        if (brushPixelValue > 0.005f)
                        {
                            for (placeY = 0; placeY < brushHeight; placeY++)
                            {
                                EditorUtility.DisplayProgressBar("Placing Tiles...", "Getting Tiles within Brush", progressBarValue);
                                progressBarValue += progressBarIncrement;

                                startOffset.x = -((brushWidth - 1f) / 2f) * currentTilemap.cellSize.x;
                                startOffset.z = -((brushWidth - 1f) / 2f) * currentTilemap.cellSize.z;

                                placePosition.Set(centerPosition.x + (placeX * currentTilemap.cellSize.x) + startOffset.x, centerPosition.y + ((placeY * brushPixelValue) * currentTilemap.cellSize.y), centerPosition.z + (placeZ * currentTilemap.cellSize.z) + startOffset.z);

                                allPositions.Add(placePosition);
                            }
                        }
                    }
                }

                if (useBoundsRaycaster)
                {
                    List<int> deleteThese = new List<int>();
                    for (int i = allPositions.Count - 1; i > -1; i--)
                    {
                        if (Physics.Linecast(centerPosition, allPositions[i], editorTarget.GetCurrentRaycastLayermask()))
                        {
                            deleteThese.Add(i);
                        }
                    }

                    for (int i = 0; i < deleteThese.Count; i++)
                    {
                        allPositions.RemoveAt(deleteThese[i]);
                    }
                }

                EditorUtility.ClearProgressBar();

                return allPositions.ToArray();
            }

            private void OnUndoRedoPerformed()
            {
                GetEditorTargets();

                bool isRedo = lastUndoStackIndex <= editorTarget.undoHandler.currentUndoStackIndex;
                lastUndoStackIndex = editorTarget.undoHandler.currentUndoStackIndex;

                editorTarget.TryPerformUndoRedo(isRedo);

                editorTarget.RebuildPendingChunks(editorTarget.useAsynchronousChunkBuilding);
            }

            #region INSPECTOR_GUI
            // GUI
            public static GUIStyle windowGUIStyle;
            public static GUIStyle windowTitleGUIStyle;
            public static GUIStyle foldoutTitleGUIStyle;

            public static GUIStyle GetWindowGUIStyle()
            {
                windowGUIStyle = GUI.skin.window;
                windowGUIStyle.padding.top = windowGUIStyle.padding.bottom;
                windowGUIStyle.stretchWidth = true;

                return windowGUIStyle;
            }
            public static GUIStyle GetWindowTitleGUIStyle()
            {
                windowTitleGUIStyle = EditorStyles.boldLabel;
                windowTitleGUIStyle.alignment = TextAnchor.MiddleCenter;
                windowTitleGUIStyle.padding.top = 3;
                windowTitleGUIStyle.padding.bottom = 10;

                return windowTitleGUIStyle;
            }
            public static GUIStyle GetFoldoutTitleGUIStyle()
            {
                foldoutTitleGUIStyle = new GUIStyle(GetWindowTitleGUIStyle());
                foldoutTitleGUIStyle.contentOffset = new Vector2(0, -EditorGUIUtility.singleLineHeight);
                foldoutTitleGUIStyle.padding.bottom = -10;

                return foldoutTitleGUIStyle;
            }

            public override void OnInspectorGUI()
            {
                GetEditorTargets();

                // DEFINE GUI STYLES
                GetWindowGUIStyle();
                GetWindowTitleGUIStyle();
                GetFoldoutTitleGUIStyle();
                //

                EditorGUI.BeginChangeCheck();

                GUILayout.Space(16);

                mainEditorSelectedTab = GUILayout.Toolbar(mainEditorSelectedTab, mainEditorTabs);

                GUILayout.Space(12);

                if (mainEditorSelectedTab == 0)
                {
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(12);
                    tilemapEditorSelectedTab = GUILayout.Toolbar(tilemapEditorSelectedTab, tilemapEditorTabs);
                    GUILayout.Space(12);
                    EditorGUILayout.EndHorizontal();

                    GUILayout.Space(20);

                    if (tilemapEditorSelectedTab == 0) // Tilemap Tool
                    {
                        GUILayout.Space(32);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(12);
                        EditorGUILayout.BeginVertical(windowGUIStyle);

                        editorTarget.isFoldoutOpen_Tilemap = EditorGUILayout.Foldout(editorTarget.isFoldoutOpen_Tilemap, "          ", true);

                        GUILayout.Label("Tilemap", foldoutTitleGUIStyle);

                        if (editorTarget.isFoldoutOpen_Tilemap)
                        {
                            if (editorTarget.thisTilemap != null)
                            {
                                GUILayout.Space(8);

                                editorTarget.cellSize = EditorGUILayout.Vector3Field("Cell Size:", editorTarget.cellSize);

                                GUILayout.Space(8);

                                editorTarget.chunkSize = EditorGUILayout.Vector3IntField("Chunk Size (in tiles):", editorTarget.chunkSize);

                                GUILayout.Space(8);

                                //editorTarget.gridSizeInChunks = EditorGUILayout.Vector3IntField("Tilemap Size (in chunks):", editorTarget.gridSizeInChunks);

                                //GUILayout.Space(20);

                                GUILayout.Label("Cell Size will only change when resizing the tilemap");

                                GUILayout.Space(20);

                                if (GUILayout.Button(new GUIContent("Reinitialize Tilemap", "Destroy the Tilemap and reinitialize it using the current settings")))
                                {
                                    if (EditorUtility.DisplayDialog("Brutally murder your existing tilemap?", "You may recover your tilemap ONLY by reloading the scene WITHOUT saving. Once you save the scene, it will be overwritten.", "Destroy Tilemap", "Spare it's life"))
                                    {
                                        Undo.ClearUndo(editorTarget.undoHandler);
                                        editorTarget.ResetGrid();
                                        editorTarget.ResetUndoStack();
                                    }
                                }

                                GUILayout.Space(16);

                                if (GUILayout.Button(new GUIContent("Rebuild Mesh", "Recalculate and Rebuild all Tilemap Chunks")))
                                {
                                    editorTarget.RebuildTilemap();
                                }

                                GUILayout.Space(16);

                                if (GUILayout.Button(new GUIContent("Destroy Occluded Tiles", "Remove all occluded tiles using their respective occlusion settings.")))
                                {
                                    editorTarget.RemoveOccludedTiles();
                                }

                                GUILayout.Space(6);
                            }
                        }

                        EditorGUILayout.EndVertical();
                        GUILayout.Space(12);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(32);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(12);
                        EditorGUILayout.BeginVertical(windowGUIStyle);

                        editorTarget.isFoldoutOpen_EditorSettings = EditorGUILayout.Foldout(editorTarget.isFoldoutOpen_EditorSettings, "          ", true);

                        GUILayout.Label("Editor Settings", foldoutTitleGUIStyle);

                        if (editorTarget.isFoldoutOpen_EditorSettings)
                        {
                            /*
                            GUILayout.Space(4);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Auto Open/Close Overlay:");
                            GUILayout.FlexibleSpace();
                            editorTarget.useAutoOverlay = EditorGUILayout.Toggle(editorTarget.useAutoOverlay);
                            EditorGUILayout.EndHorizontal();
                            */

                            GUILayout.Space(10);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Show Grid When Selected:");
                            GUILayout.FlexibleSpace();
                            editorTarget.showGridWhenSelected = EditorGUILayout.Toggle(editorTarget.showGridWhenSelected);
                            EditorGUILayout.EndHorizontal();
                            GUILayout.Space(4);

                            /*
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Always Show Grid:");
                            GUILayout.FlexibleSpace();
                            editorTarget.alwaysShowGrid = EditorGUILayout.Toggle(editorTarget.alwaysShowGrid);
                            EditorGUILayout.EndHorizontal();
                            GUILayout.Space(4);
                            */

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Show Chunks:");
                            GUILayout.FlexibleSpace();
                            editorTarget.showChunkBoxes = EditorGUILayout.Toggle(editorTarget.showChunkBoxes);
                            EditorGUILayout.EndHorizontal();
                            GUILayout.Space(4);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Show Grid Bounds:");
                            GUILayout.FlexibleSpace();
                            editorTarget.showGridBounds = EditorGUILayout.Toggle(editorTarget.showGridBounds);
                            EditorGUILayout.EndHorizontal();
                            GUILayout.Space(6);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Debug Show Tile Names:");
                            GUILayout.FlexibleSpace();
                            editorTarget.debugShowUsedTileNames = EditorGUILayout.Toggle(editorTarget.debugShowUsedTileNames);
                            EditorGUILayout.EndHorizontal();
                            GUILayout.Space(6);

                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            GUILayout.Label("Raycast Layers", windowTitleGUIStyle);

                            for (int layerMaskIndex = 0; layerMaskIndex < editorTarget.raycastLayermaskPresets.Length; layerMaskIndex++)
                            {
                                EditorGUILayout.BeginHorizontal();

                                GUIContent buttonContent = new GUIContent("");

                                if (editorTarget.currentRaycastLayermaskIndex == layerMaskIndex)
                                {
                                    buttonContent = new GUIContent(onTex);
                                }

                                if (GUILayout.Button(buttonContent, GUILayout.Width(16), GUILayout.Height(16)))
                                {
                                    editorTarget.currentRaycastLayermaskIndex = layerMaskIndex;
                                }

                                if (editorTarget.currentRaycastLayermaskIndex == layerMaskIndex && editorTarget.raycastLayermaskPresets[layerMaskIndex].value == 0)
                                {
                                    GUI.color = new Color(1f, 0.45f, 0.45f, 1f);
                                }

                                LayerMask tempMask = EditorGUILayout.MaskField(InternalEditorUtility.LayerMaskToConcatenatedLayersMask(editorTarget.raycastLayermaskPresets[layerMaskIndex]), InternalEditorUtility.layers);
                                editorTarget.raycastLayermaskPresets[layerMaskIndex] = InternalEditorUtility.ConcatenatedLayersMaskToLayerMask(tempMask);

                                GUI.color = Color.white;

                                //editorTarget.raycastLayermaskKeycodes[layerMaskIndex] = (KeyCode)EditorGUILayout.EnumPopup(editorTarget.raycastLayermaskKeycodes[layerMaskIndex], GUILayout.Width(100));

                                if (layerMaskIndex == 0)
                                {
                                    GUIContent keycodeContent = new GUIContent(MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask1().ToString());
                                    GUILayout.Label(keycodeContent, GUILayout.Width(EditorStyles.label.CalcSize(keycodeContent).x + 4));
                                }
                                else if (layerMaskIndex == 1)
                                {
                                    GUIContent keycodeContent = new GUIContent(MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask2().ToString());
                                    GUILayout.Label(keycodeContent, GUILayout.Width(EditorStyles.label.CalcSize(keycodeContent).x + 4));
                                }
                                else if (layerMaskIndex == 2)
                                {
                                    GUIContent keycodeContent = new GUIContent(MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask3().ToString());
                                    GUILayout.Label(keycodeContent, GUILayout.Width(EditorStyles.label.CalcSize(keycodeContent).x + 4));
                                }
                                else if (layerMaskIndex == 3)
                                {
                                    GUIContent keycodeContent = new GUIContent(MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_RaycastLayermask4().ToString());
                                    GUILayout.Label(keycodeContent, GUILayout.Width(EditorStyles.label.CalcSize(keycodeContent).x + 4));
                                }

                                EditorGUILayout.EndHorizontal();


                                GUILayout.Space(4);
                            }

                            GUILayout.Space(2);

                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUILayout.Label("Note: Raycasting may have innacurate results \nif a tile's collider/mesh is much bigger than one grid cell.");
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(4);
                            EditorGUILayout.EndVertical();

                            GUILayout.Space(8);

                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            GUILayout.Space(1);
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Use Asynchronous Chunk Building (incomplete):");
                            GUILayout.FlexibleSpace();
                            editorTarget.useAsynchronousChunkBuilding = EditorGUILayout.Toggle(editorTarget.useAsynchronousChunkBuilding);
                            EditorGUILayout.EndHorizontal();

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("(async chunk building is best used when painting large areas)");
                            EditorGUILayout.EndHorizontal();
                            GUILayout.Space(1);
                            EditorGUILayout.EndVertical();

                            GUILayout.Space(8);
                        }

                        EditorGUILayout.EndVertical();
                        GUILayout.Space(12);
                        EditorGUILayout.EndHorizontal();


                        GUILayout.Space(32);

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(12);
                        GUILayout.BeginVertical(windowGUIStyle);

                        editorTarget.isFoldoutOpen_BrushSettings = EditorGUILayout.Foldout(editorTarget.isFoldoutOpen_BrushSettings, "          ", true);

                        GUILayout.Label("Brush Settings", foldoutTitleGUIStyle);

                        if (editorTarget.isFoldoutOpen_BrushSettings)
                        {
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Brush Position Mode:");
                            GUILayout.FlexibleSpace();
                            editorTarget.brushPositionMode = (MAPGrid_Master.BrushPositionMode)EditorGUILayout.EnumPopup(editorTarget.brushPositionMode, GUILayout.Width(128));
                            GUILayout.FlexibleSpace();
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(4);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Brush Pack:");
                            GUILayout.FlexibleSpace();
                            if (editorTarget.brushPack == null)
                            {
                                GUI.color = new Color(1f, 0.5f, 0.5f, 1f);
                            }
                            editorTarget.brushPack = EditorGUILayout.ObjectField(editorTarget.brushPack, typeof(MAPGrid_BrushPack_ScriptableObject), false, GUILayout.Height(EditorGUIUtility.singleLineHeight)) as MAPGrid_BrushPack_ScriptableObject;
                            GUI.color = Color.white;
                            GUILayout.FlexibleSpace();
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(4);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Show Axes:");
                            GUILayout.FlexibleSpace();
                            editorTarget.showCursorAxes = EditorGUILayout.Toggle(editorTarget.showCursorAxes);
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(6);

                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Brush Width:", GUILayout.Width(74));
                            editorTarget.brushWidth = (int)GUILayout.HorizontalSlider(editorTarget.brushWidth, 1, editorTarget.maxBrushWidth);
                            editorTarget.brushWidth = EditorGUILayout.IntField(editorTarget.brushWidth, GUILayout.Width(EditorGUIUtility.fieldWidth));
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndVertical();

                            GUILayout.Space(4);

                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Brush Height:", GUILayout.Width(80));
                            editorTarget.brushHeight = (int)GUILayout.HorizontalSlider(editorTarget.brushHeight, 1, editorTarget.maxBrushHeight);
                            editorTarget.brushHeight = EditorGUILayout.IntField(editorTarget.brushHeight, GUILayout.Width(EditorGUIUtility.fieldWidth));
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndVertical();

                            editorTarget.SetBrushSize(editorTarget.brushWidth, editorTarget.brushHeight);

                            GUILayout.Space(6);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Use Fill Brush (can be slow, only use when needed):");
                            GUILayout.FlexibleSpace();
                            editorTarget.useFillBrush = EditorGUILayout.Toggle(editorTarget.useFillBrush);
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(6);

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Label("Only Erase Selected Tile Type:");
                            GUILayout.FlexibleSpace();
                            editorTarget.onlyEraseCurrentTileType = EditorGUILayout.Toggle(editorTarget.onlyEraseCurrentTileType);
                            EditorGUILayout.EndHorizontal();

                            if (editorTarget.thisTilesetPalette != null)
                            {
                                if (editorTarget.indexOfTileset < editorTarget.thisTilesetPalette.tilesets.Length && editorTarget.indexOfTileInTileset < editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles.Count)
                                {
                                    DrawTileAttributeGUI();
                                }
                            }

                            GUILayout.Space(8);
                        }

                        EditorGUILayout.EndVertical();
                        GUILayout.Space(12);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(32);


                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(12);
                        GUILayout.BeginVertical(windowGUIStyle);

                        editorTarget.isFoldoutOpen_TilesetPalette = EditorGUILayout.Foldout(editorTarget.isFoldoutOpen_TilesetPalette, "          ", true);

                        GUILayout.Label("Tileset Palette", foldoutTitleGUIStyle);

                        if (editorTarget.isFoldoutOpen_TilesetPalette)
                        {
                            if (editorTarget.thisTilesetPalette == null)
                            {
                                GUI.color = new Color(1f, 0.5f, 0.5f, 1f);
                            }
                            editorTarget.thisTilesetPalette = EditorGUILayout.ObjectField(editorTarget.thisTilesetPalette, typeof(MAPGrid_TilesetPalette_ScriptableObject), false, GUILayout.Height(EditorGUIUtility.singleLineHeight)) as MAPGrid_TilesetPalette_ScriptableObject;
                            GUI.color = Color.white;

                            GUILayout.Space(8);

                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            GUILayout.Space(32);

                            if (editorTarget.thisTilesetPalette != null)
                            {
                                for (int tilesetIndex = 0; tilesetIndex < editorTarget.thisTilesetPalette.tilesets.Length; tilesetIndex++)
                                {
                                    MAPGrid_Tileset_ScriptableObject currentTileset = editorTarget.thisTilesetPalette.tilesets[tilesetIndex];

                                    if (currentTileset == null)
                                    {
                                        Debug.LogError("THE CURRENT TILESET PALETTE HAS MISSING TILESETS, DO NOT DELETE TILESETS THAT ARE BEING USED BY TILEMAPS, THIS CAN BREAK EVERYTHING AND THE WORLD COULD IMPLODE!");
                                        continue;
                                    }

                                    GUI.color = currentTileset.editorColor;
                                    EditorGUILayout.BeginHorizontal();
                                    GUILayout.Space(12);
                                    GUILayout.BeginVertical(windowGUIStyle);


                                    string newTilesetName = EditorGUILayout.DelayedTextField(currentTileset.name, windowTitleGUIStyle, GUILayout.Height(26));

                                    if (currentTileset.name != newTilesetName && newTilesetName.Length > 0 && !newTilesetName.Contains("\n"))
                                    {
                                        AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(currentTileset), newTilesetName);
                                    }

                                    GUI.color = currentTileset.editorColor;

                                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                                    GUILayout.Space(4);
                                    EditorGUILayout.BeginHorizontal();

                                    float currentWidth = 0;

                                    EditorGUILayout.BeginVertical();
                                    GUILayout.Space(4);
                                    EditorGUILayout.BeginHorizontal();
                                    GUILayout.Space(4);
                                    float maxSize = 0f;
                                    for (int tileIndex = 0; tileIndex < currentTileset.tileIndexList.Count; tileIndex++)
                                    {
                                        float sizeX = GUI.skin.button.CalcSize(new GUIContent(currentTileset.tiles[currentTileset.tileIndexList[tileIndex]].name)).x + 16;

                                        if (sizeX > maxSize)
                                        {
                                            maxSize = sizeX;
                                        }
                                    }
                                    for (int tileIndex = 0; tileIndex < currentTileset.tileIndexList.Count; tileIndex++)
                                    {
                                        MAPGrid_TileDefinition currentTile = currentTileset.tiles[currentTileset.tileIndexList[tileIndex]];

                                        float sizeX = GUI.skin.button.CalcSize(new GUIContent(currentTile.name)).x + 16;

                                        Color oldColor = GUI.color;
                                        GUI.color = GUI.color = Color.Lerp(currentTile.editorColor, Color.white, 0.4f);
                                        if (GUILayout.Button(currentTileset.tiles[currentTileset.tileIndexList[tileIndex]].name, GUILayout.Width(sizeX)))
                                        {
                                            editorTarget.indexOfTileset = tilesetIndex;
                                            editorTarget.indexOfTileInTileset = currentTileset.tiles.IndexOf(currentTile);

                                            editorTarget.indexOfTileset = Mathf.Clamp(editorTarget.indexOfTileset, 0, editorTarget.thisTilesetPalette.tilesets.Length - 1);
                                            editorTarget.indexOfTileInTileset = Mathf.Clamp(editorTarget.indexOfTileInTileset, 0, currentTileset.tiles.Count - 1);
                                        }
                                        GUI.color = oldColor;

                                        currentWidth += sizeX;

                                        if (currentWidth >= Screen.width - (maxSize * 2f))
                                        {
                                            EditorGUILayout.EndHorizontal();
                                            GUILayout.Space(16);
                                            EditorGUILayout.BeginHorizontal();
                                            currentWidth = 0f;
                                        }
                                        GUILayout.Space(4);
                                    }
                                    GUILayout.Space(4);
                                    EditorGUILayout.EndHorizontal();
                                    GUILayout.Space(4);
                                    EditorGUILayout.EndVertical();

                                    EditorGUILayout.EndHorizontal();
                                    GUILayout.Space(4);
                                    EditorGUILayout.EndVertical();

                                    EditorGUILayout.EndVertical();
                                    GUILayout.Space(12);
                                    EditorGUILayout.EndHorizontal();
                                    GUI.color = Color.white;

                                    GUILayout.Space(16);
                                }
                            }

                            EditorGUILayout.EndVertical();
                        }

                        EditorGUILayout.EndVertical();
                        GUILayout.Space(12);
                        EditorGUILayout.EndHorizontal();
                    }
                    else if (tilemapEditorSelectedTab == 1) // Tile Attribute Editor
                    {
                        DrawTileAttributeGUI();
                    }
                    else if (tilemapEditorSelectedTab == 2)
                    {
                        GUILayout.Label("Click on a Chunk to Rebuild it");
                    }
                }

                if (EditorGUI.EndChangeCheck())
                {
                    EditorUtility.SetDirty(editorTarget);
                }

                GUILayout.Space(32);
            }

            private void DrawTileAttributeGUI()
            {
                MAPGrid_Tileset_ScriptableObject.CustomAttributeStruct currentAttributes = editorTarget.GetCurrentEditorTileAttributes();

                GUILayout.Space(6);

                EditorGUILayout.BeginVertical(windowGUIStyle);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Custom Tile Attributes", windowTitleGUIStyle);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.indexOfTileInTileset].customAttributeName_A +
                    " " + "[" + MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_UseCustomAttribute_A().ToString() + "]" + ":");
                GUILayout.FlexibleSpace();
                currentAttributes.customAttributeA = EditorGUILayout.Toggle(currentAttributes.customAttributeA);
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(2);

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(editorTarget.thisTilesetPalette.tilesets[editorTarget.indexOfTileset].tiles[editorTarget.indexOfTileInTileset].customAttributeName_B +
                    " " + "[" + MAPGrid_GlobalSettings_ScriptableObject.GetHotKey_UseCustomAttribute_B().ToString() + "]" + ":");
                GUILayout.FlexibleSpace();
                currentAttributes.customAttributeB = EditorGUILayout.Toggle(currentAttributes.customAttributeB);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();

                editorTarget.SetCurrentEditorTileAttributes(currentAttributes);
            }
            #endregion
        }
    }
}