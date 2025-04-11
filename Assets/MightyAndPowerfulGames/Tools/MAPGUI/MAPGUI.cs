using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;

namespace MightyAndPowerfulGames
{
#if UNITY_EDITOR
    public static class MAPGUI
    {
        #region TEXTURE LOADER
        public static string GetRootPath()
        {
            var paths = AssetDatabase.FindAssets($"t:Script {nameof(MAPGUI)}");
            return AssetDatabase.GUIDToAssetPath(paths[0]).Replace(nameof(MAPGUI) + ".cs", "Icons/");
        }

        public static Texture2D LoadTexture(string pathRelativeToTextureLoader)
        {
            return (Texture2D)AssetDatabase.LoadAssetAtPath(GetRootPath() + pathRelativeToTextureLoader, typeof(Texture2D));
        }
        #endregion

        public static Vector2 DrawRangeSliderGUI(string label, Vector2 theRange, Vector2 sliderMinMaxClamp)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label(label);
            GUILayout.Space(6);
            theRange.x = EditorGUILayout.FloatField(theRange.x, GUILayout.Width(EditorGUIUtility.singleLineHeight * 2f));
            EditorGUILayout.MinMaxSlider(ref theRange.x, ref theRange.y, sliderMinMaxClamp.x, sliderMinMaxClamp.y);
            theRange.x = Mathf.Clamp(theRange.x, sliderMinMaxClamp.x, sliderMinMaxClamp.y);
            theRange.y = Mathf.Clamp(theRange.y, sliderMinMaxClamp.x, sliderMinMaxClamp.y);
            theRange.y = EditorGUILayout.FloatField(theRange.y, GUILayout.Width(EditorGUIUtility.singleLineHeight * 2f));
            EditorGUILayout.EndHorizontal();

            return theRange;
        }

        public static Enum DrawScaledEnumPopup(Enum theEnum, int extraWidth = 28)
        {
            return EditorGUILayout.EnumPopup(theEnum, GUILayout.Width(EditorStyles.label.CalcSize(new GUIContent(theEnum.ToString())).x + extraWidth));
        }

        public static void DrawScaledLabel(string content)
        {
            DrawScaledLabel(content, EditorStyles.label, 0);
        }

        public static void DrawScaledLabel(string content, int additionalLength)
        {
            DrawScaledLabel(content, EditorStyles.label, additionalLength);
        }

        public static void DrawScaledLabel(GUIContent content, int additionalLength)
        {
            GUILayout.Label(content, GUILayout.Width(EditorStyles.label.CalcSize(new GUIContent(content)).x + additionalLength));
        }

        public static void DrawScaledLabel(string content, GUIStyle style, int additionalLength)
        {
            GUILayout.Label(content, GUILayout.Width(style.CalcSize(new GUIContent(content)).x + additionalLength));
        }

        public static GUILayoutOption GetLabelWidth(string content, GUIStyle style, int additionalLength)
        {
            return GUILayout.Width(style.CalcSize(new GUIContent(content)).x + additionalLength);
        }

        public static GUILayoutOption GetLabelWidth(string content, int additionalLength)
        {
            return GetLabelWidth(content, EditorStyles.label, additionalLength);
        }

        #region REORDERABLE LIST HANDLE
        private static Texture2D reorderableHandleTex;

        public enum ReorderableEventType
        {
            None,
            ItemGrabbed,
            ItemSwapped
        }

        private static bool isDragging = false;

        /// <summary>
        /// Draws and handles a draggable gui element. Takes the list you want to be reorderable, the index of the current item we are drawing GUI for, and an identifier unique to only THIS list. Returns whether two items were swapped.
        /// </summary>
        public static ReorderableEventType ReorderableListHandle<T>(float width, float height, ref List<T> theList, int thisItemIndex, string dragID)
        {
            if (reorderableHandleTex == null)
            {
                reorderableHandleTex = LoadTexture("reorderable.png");
            }

            return ReorderableListHandle<T>(reorderableHandleTex, width, height, theList, thisItemIndex, dragID);
        }

        /// <summary>
        /// Draws and handles a draggable gui element. Takes the list you want to be reorderable, the index of the current item we are drawing GUI for, and an identifier unique to only THIS list. Returns whether two items were swapped.
        /// </summary>
        public static ReorderableEventType ReorderableListHandle<T>(Texture optionalHandleTexture, float width, float height, IList<T> theList, int thisItemIndex, string dragID)
        {
            // Get and parse the data stored in the DragAndDrop handler
            object genericDragData = DragAndDrop.GetGenericData(dragID);
            string dragDataString = (string)genericDragData;
            bool hasDragData = false;
            int parsedDragData = -1;

            if (isDragging)
            {
                hasDragData = Int32.TryParse(dragDataString, out parsedDragData);
            }

            ReorderableEventType returnedEventType = ReorderableEventType.None;

            Event evt = Event.current;

            Rect dragHandleRect = Rect.zero;

            bool isThisItemBeingDragged = false;

            if (hasDragData)
            {
                if (thisItemIndex == parsedDragData)
                {
                    // This item is being dragged
                    dragHandleRect = EditorGUILayout.BeginHorizontal(EditorStyles.numberField);
                    isThisItemBeingDragged = true;
                }
                else
                {
                    // This item is not being dragged but one of them is
                    dragHandleRect = EditorGUILayout.BeginHorizontal(EditorStyles.toolbarButton);
                }
            }
            else
            {
                // No items are being dragged
                dragHandleRect = EditorGUILayout.BeginHorizontal(EditorStyles.toolbarButton);
            }

            if (!hasDragData)
            {
                if (isDragging)
                {
                    GUI.contentColor = new Color(1f, 0f, 0f, 0.3f);
                }

                GUILayout.Label(new GUIContent(optionalHandleTexture, "Drag to change order"), GUILayout.Width(width), GUILayout.Height(height));
            }
            else
            {
                if (isThisItemBeingDragged)
                {
                    GUI.contentColor = new Color(0.1f, 0.1f, 0.1f, 1f);
                }
                else
                {
                    GUI.contentColor = new Color(0.5f, 1f, 0.4f, 1f);
                }

                GUILayout.Label(new GUIContent(optionalHandleTexture, "Drag to change order"), GUILayout.Width(width), GUILayout.Height(height));

                
            }

            GUI.contentColor = Color.white;

            EditorGUILayout.EndHorizontal();

            bool isMouseOver = dragHandleRect.Contains(Event.current.mousePosition);

            switch (evt.type)
            {
                case EventType.MouseDown:
                    if (!isMouseOver)
                    {
                        break;
                    }

                    DragAndDrop.PrepareStartDrag();
                    DragAndDrop.SetGenericData(dragID, thisItemIndex.ToString());
                    DragAndDrop.StartDrag(dragID);

                    isDragging = true;

                    evt.Use();

                    returnedEventType = ReorderableEventType.ItemGrabbed;
                    break;
                case EventType.MouseUp:
                    isDragging = false;
                    break;
                case EventType.DragUpdated:
                case EventType.DragPerform:
                    if (!isMouseOver)
                    {
                        break;
                    }

                    if (hasDragData)
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Move;

                        if (evt.type == EventType.DragPerform)
                        {
                            DragAndDrop.AcceptDrag();

                            theList.Move(parsedDragData, thisItemIndex);

                            returnedEventType = ReorderableEventType.ItemSwapped;

                            isDragging = false;
                        }
                    }
                    break;
            }

            return returnedEventType;
        }
        #endregion

        public struct MAPGUIContent
        {
            public GUIContent content;

            public Color color;

            public MAPGUIContent(Texture newTexture, string newText, string newTooltip, Color newColor)
            {
                content = new GUIContent(newText, newTexture, newTooltip);

                color = newColor;
            }

            public MAPGUIContent(Texture newTexture, string newText, Color newColor)
            {
                content = new GUIContent(newText, newTexture);

                color = newColor;
            }

            public MAPGUIContent(Texture newTexture, Color newColor)
            {
                content = new GUIContent(newTexture);

                color = newColor;
            }

            public MAPGUIContent(string newText, Color newColor)
            {
                content = new GUIContent(newText);

                color = newColor;
            }
        }

        #region RADIAL_MENU
        private static Vector2 radialMenuPosition;
        private static float radialMenuOpenLengthInSeconds = 0.2f;
        private static float radialMenuLerpElapsedTime = 0f;
        private static int radialMenuCurrentIndex;

        private static float radialMenu_DistanceToCenterButton;

        //Texture
        private static Texture2D radialButtonNormalTexture;
        private static Texture2D radialButtonHighlightTexture;
        private static Texture2D circleNormalTexture;
        private static Texture2D circleHighlightTexture;
        private static Texture2D rectangleNormalTexture;
        private static Texture2D rectangleHighlightTexture;

        public static int DrawRadialMenu(KeyCode key, Vector2 radialButtonSize, bool useRectangleButtons, float buttonDistanceFromCenter, MAPGUIContent[] buttons, ref bool isOpen, bool centerContentIsAButton, GUIContent centerContent = null, float centerContentWidth = 0, float centerContentHeight = 0)
        {
            if (radialButtonNormalTexture == null)
            {
                radialButtonNormalTexture = LoadTexture("radial_button.png");
                radialButtonHighlightTexture = LoadTexture("radial_button_highlight.png");
                circleNormalTexture = LoadTexture("circle.png");
                circleHighlightTexture = LoadTexture("circle_highlight.png");
                rectangleNormalTexture = LoadTexture("rectangle.png");
                rectangleHighlightTexture = LoadTexture("rectangle_highlight.png");
            }

            int result = -2;

            float usingCenterButtonDistance = MathF.Max(centerContentWidth, centerContentHeight) / 2f;

            radialMenuLerpElapsedTime += Time.deltaTime;


            //Input
            if (Event.current.keyCode == key)
            {
                if (Event.current.type == EventType.KeyDown && !isOpen)
                {
                    isOpen = true;
                    radialMenuPosition = Event.current.mousePosition;

                    radialMenuLerpElapsedTime = 0f;
                }
                else if (Event.current.type == EventType.KeyUp && isOpen)
                {
                    isOpen = false;

                    if (radialMenu_DistanceToCenterButton > usingCenterButtonDistance)
                    {
                        result = radialMenuCurrentIndex;
                    }
                    isOpen = false;
                    return result;
                }
            }
            //

            if (isOpen)
            {
                Vector2 currentMousePos = Event.current.mousePosition;

                float currentAngleRaw = Vector2.SignedAngle(Vector2.up, (radialMenuPosition - currentMousePos).normalized);

                float angleIncrement = 360 / buttons.Length;

                if (angleIncrement < radialButtonSize.x)
                {
                    //buttonSize.x -= buttonSize.x - angleIncrement;
                }

                float currentUsingAngle = currentAngleRaw;
                currentUsingAngle += angleIncrement / 2f;

                if (currentUsingAngle < 0)
                {
                    currentUsingAngle += 360f;
                }

                float selectedButtonIndex = (int)(currentUsingAngle / angleIncrement);

                Vector2 halfButtonSize = radialButtonSize / 2f;

                float buttonAngleInRadians = (currentAngleRaw - 90) * Mathf.Deg2Rad;
                Vector2 angleFromCenter = new Vector2((float)Math.Cos(buttonAngleInRadians), (float)Math.Sin(buttonAngleInRadians));

                Vector2 buttonPos = radialMenuPosition - halfButtonSize;
                //buttonPos += angleFromCenter * 64;

                // Save the current gui matrix, so we can restore it after rotating the buttons
                Matrix4x4 guiMatrixBackup = GUI.matrix; 

                Handles.BeginGUI();

                radialMenu_DistanceToCenterButton = Vector2.Distance(radialMenuPosition, currentMousePos);

                GUIStyle circleButtonStyle = new GUIStyle(GUI.skin.button);
                circleButtonStyle.normal.textColor = Color.black;
                circleButtonStyle.fontStyle = FontStyle.Bold;

                if (centerContentIsAButton)
                {
                    circleButtonStyle.normal.background = circleNormalTexture;

                    if (radialMenu_DistanceToCenterButton <= usingCenterButtonDistance)
                    {
                        circleButtonStyle.normal.background = circleHighlightTexture;
                    }

                    if (GUI.Button(new Rect(radialMenuPosition.x - (centerContentWidth / 2f), radialMenuPosition.y - (centerContentHeight / 2f), centerContentWidth, centerContentHeight), centerContent, circleButtonStyle))
                    {
                        radialMenuLerpElapsedTime = 0f;

                        result = -1;
                        return result;
                    }
                }
                else if (centerContent != null)
                {
                    circleButtonStyle.normal.background = rectangleNormalTexture;

                    GUI.Label(new Rect(radialMenuPosition.x - (centerContentWidth / 2f), radialMenuPosition.y - (centerContentHeight / 2f), centerContentWidth, centerContentHeight), centerContent, circleButtonStyle);
                }

                for (int i = 0; i < buttons.Length; i++)
                {
                    Vector2 centerPos = radialMenuPosition - halfButtonSize;
                    Vector2 thisButtonPosition = centerPos;

                    Vector2 thisButtonSize = radialButtonSize;

                    float thisButtonAngle = ((i * angleIncrement) -90f);
                    Vector2 thisButtonOffset = new Vector2((float)Math.Cos(thisButtonAngle * Mathf.Deg2Rad), (float)Math.Sin(thisButtonAngle * Mathf.Deg2Rad));

                    if (useRectangleButtons)
                    {
                        thisButtonPosition += thisButtonOffset * buttonDistanceFromCenter;
                    }
                    else
                    {
                        thisButtonPosition += Vector2.up * buttonDistanceFromCenter;
                    }

                    MAPGUIContent buttonContent = buttons[i];

                    GUIStyle radialButtonStyle = new GUIStyle(GUI.skin.label);
                    radialButtonStyle.normal.background = useRectangleButtons ? rectangleNormalTexture : radialButtonNormalTexture;

                    radialButtonStyle.alignment = TextAnchor.MiddleCenter;


                    bool isButtonSelected = i == selectedButtonIndex && radialMenu_DistanceToCenterButton > usingCenterButtonDistance;

                    if (isButtonSelected)
                    {
                        // Mouse over

                        // Rectangle vs Non rectangle buttons
                        if (useRectangleButtons)
                        {
                            thisButtonPosition += thisButtonOffset * (buttonDistanceFromCenter * 0.05f);
                        }
                        else
                        {
                            thisButtonPosition += Vector2.up * (buttonDistanceFromCenter * 0.05f);
                        }

                        radialButtonStyle.normal.background = useRectangleButtons ? rectangleHighlightTexture : radialButtonHighlightTexture;
                        radialMenuCurrentIndex = i;
                    }

                    if (!useRectangleButtons)
                    {
                        GUIUtility.RotateAroundPivot((i * angleIncrement) + 180f, radialMenuPosition);
                    }

                    float lerpValue = (radialMenuOpenLengthInSeconds - (radialMenuOpenLengthInSeconds / (i + 2)));

                    thisButtonPosition = Vector2.Lerp(centerPos, thisButtonPosition, radialMenuLerpElapsedTime / lerpValue);

                    // Set the new color
                    GUI.color = buttonContent.color;
                    if (GUI.Button(new Rect(thisButtonPosition.x, thisButtonPosition.y, thisButtonSize.x, thisButtonSize.y), "", radialButtonStyle))
                    {
                        radialMenuLerpElapsedTime = 0f;

                        result = radialMenuCurrentIndex;
                        return result;
                    }
                    // Restore the previous color
                    GUI.color = buttonContent.color;

                    // Restore the previous gui matrix;
                    GUI.matrix = guiMatrixBackup;

                    GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
                    labelStyle.normal.textColor = Color.black;
                    labelStyle.alignment = TextAnchor.MiddleCenter;

                    thisButtonPosition = radialMenuPosition - halfButtonSize;
                    thisButtonPosition += thisButtonOffset * buttonDistanceFromCenter;

                    if (isButtonSelected)
                    {
                        thisButtonPosition += thisButtonOffset * (buttonDistanceFromCenter * 0.05f);
                    }

                    thisButtonPosition = Vector2.Lerp(centerPos, thisButtonPosition, radialMenuLerpElapsedTime / lerpValue);

                    GUI.Button(new Rect(thisButtonPosition.x, thisButtonPosition.y, thisButtonSize.x, thisButtonSize.y), buttonContent.content, labelStyle);
                }

                Handles.EndGUI();
            }

            return result;
        }

        #endregion
    }
#endif
}