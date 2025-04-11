using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using MightyAndPowerfulGames;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CreateAssetMenu(fileName = "New Tileset", menuName = "MAPGrid/Tileset/New Tileset")]
        public class MAPGrid_Tileset_ScriptableObject : ScriptableObject
        {
            public Color editorColor = Color.white;

            public static Color guiCollider_Color = new Color(0.75f, 1f, 0.75f, 1f);
            public static Color guiMesh_Color = new Color(0.65f, 0.95f, 1f, 1f);
            public static Color guiOcclusion_Color = new Color(1f, 0.6f, 1f, 1f);

            [SerializeField]
            public List<MAPGrid_TileDefinition> tiles = new List<MAPGrid_TileDefinition>(1);

            [SerializeField]
            public List<int> tileIndexList = new List<int>();

            [System.Serializable]
            public struct CustomAttributeStruct
            {
                [SerializeField]
                public bool customAttributeA;
                [SerializeField]
                public bool customAttributeB;

                public CustomAttributeStruct(bool newAttributeA, bool newAttributeB)
                {
                    customAttributeA = newAttributeA;
                    customAttributeB = newAttributeB;
                }
            }
        }

        [System.Serializable]
        public class MAPGrid_TileDefinition
        {
            // CLONE METHOD
            public MAPGrid_TileDefinition CopySelf()
            {
                MAPGrid_TileDefinition copyOfSelf = new MAPGrid_TileDefinition();

                copyOfSelf.editorColor = editorColor;

                copyOfSelf.tileDefinitionType = tileDefinitionType;
                copyOfSelf.tilePlacementMask = tilePlacementMask;

                copyOfSelf.name = name;

                copyOfSelf.meshConfig = meshConfig.CopySelf();
                copyOfSelf.smoothMeshSeams = smoothMeshSeams;
                copyOfSelf.meshSmoothingAngle = meshSmoothingAngle;
                copyOfSelf.material = material;

                copyOfSelf.scaleMesh_XAxis = scaleMesh_XAxis;
                copyOfSelf.scaleMesh_YAxis = scaleMesh_YAxis;
                copyOfSelf.scaleMesh_ZAxis = scaleMesh_ZAxis;

                copyOfSelf.customMeshScale = customMeshScale;

                copyOfSelf.layer = layer;
#if UNITY_EDITOR
                copyOfSelf.staticFlags = staticFlags;
#endif

                copyOfSelf.canIntersectTheseTileLayers = canIntersectTheseTileLayers;
                copyOfSelf.allowDiagonalIntersection = allowDiagonalIntersection;

                copyOfSelf.tileLayerPresets = new List<RuleTileLayerPresetStruct>();
                for (int i = 0; i < tileLayerPresets.Count; i++)
                {
                    copyOfSelf.tileLayerPresets.Add(tileLayerPresets[i]);
                }

                for (int i = 0; i < rules.Count; i++)
                {
                    copyOfSelf.rules.Add(rules[i].CopySelf());
                }

                for (int i = 0; i < ruleIndexList.Count; i++)
                {
                    copyOfSelf.ruleIndexList.Add(ruleIndexList[i]);
                }

                copyOfSelf.useCustomAttributes = useCustomAttributes;
                copyOfSelf.customAttributeName_A = customAttributeName_A;
                copyOfSelf.customAttributeName_B = customAttributeName_B;

#if UNITY_EDITOR
                copyOfSelf.isTileFoldoutOpen = isTileFoldoutOpen;
#endif
                return copyOfSelf;
            }

            public enum TileType { All, Mesh, Prefab }
            public TileType tileDefinitionType = TileType.All;

            public RuleTileLayer tilePlacementMask = RuleTileLayer.Any;

            [SerializeField]
            public string name = "New Tile";
            public Color editorColor = Color.white;

            [System.Serializable]
            public struct TileMeshConfig
            {
                [SerializeField] public Mesh mesh;

                [Tooltip("This offsets the mesh from the center of the tile relative to the rotation of the mesh. This is scaled by Cell Size.")]
                [SerializeField] public Vector3 meshOffset;
                [Tooltip("This adds additional rotation to the mesh AFTER the rules are evaluated and offset is applied.")]
                [SerializeField] public Vector3 additionalMeshRotation;

                [SerializeField] public bool overrideRuleTileLayer;
                [SerializeField] public RuleTileLayer tileLayer;

                [SerializeField] public bool overrideOcclusionSettings;
                [SerializeField] public bool canBeOccluded;
                [SerializeField] public bool canOccludeOtherTiles;

                [SerializeField] public bool overrideCollider;
                [SerializeField] public ColliderMode colliderMode;
                [SerializeField] public Mesh customColliderMesh;
                [SerializeField] public Vector3 colliderScale;

                // DON'T FORGET TO ADD ANY ADDITIONAL ATTRIBUTE TO THE "COPYSELF" METHOD

                public TileMeshConfig CopySelf()
                {
                    TileMeshConfig copyOfSelf = new TileMeshConfig();

                    copyOfSelf.mesh = mesh;
                    copyOfSelf.meshOffset = meshOffset;
                    copyOfSelf.additionalMeshRotation = additionalMeshRotation;
                    copyOfSelf.overrideRuleTileLayer = overrideRuleTileLayer;
                    copyOfSelf.tileLayer = tileLayer;
                    copyOfSelf.overrideOcclusionSettings = overrideOcclusionSettings;
                    copyOfSelf.canBeOccluded = canBeOccluded;
                    copyOfSelf.canOccludeOtherTiles = canOccludeOtherTiles;
                    copyOfSelf.overrideCollider = overrideCollider;
                    copyOfSelf.colliderMode = colliderMode;
                    copyOfSelf.customColliderMesh = customColliderMesh;
                    copyOfSelf.colliderScale = colliderScale;
                    return copyOfSelf;
                }

                public TileMeshConfig(bool newCanBeOccluded, bool newCanOcclude)
                {
                    mesh = null;
                    meshOffset = Vector3.zero;
                    additionalMeshRotation = Vector3.zero;
                    customColliderMesh = null;

                    tileLayer = RuleTileLayer.None;

                    overrideOcclusionSettings = false;
                    overrideCollider = false;
                    overrideRuleTileLayer = false;

                    canBeOccluded = newCanBeOccluded;
                    canOccludeOtherTiles = newCanOcclude;

                    colliderMode = ColliderMode.Primitive;

                    colliderScale = Vector3.one;
                }
            }

            [SerializeField]
            public TileMeshConfig meshConfig = new TileMeshConfig(true, true);

            [SerializeField]
            public bool smoothMeshSeams = true;
            [SerializeField]
            public int meshSmoothingAngle = 80;
            [SerializeField]
            public Material material;

            public bool scaleMesh_XAxis = true;
            public bool scaleMesh_YAxis = true;
            public bool scaleMesh_ZAxis = true;

            public Vector3 customMeshScale = Vector3.one;

            [SerializeField]
            public int layer;
#if UNITY_EDITOR
            [SerializeField]
            public StaticEditorFlags staticFlags = 0;
#endif
            [SerializeField]
            public RuleTileLayer canIntersectTheseTileLayers = RuleTileLayer.None;
            [SerializeField]
            public bool allowDiagonalIntersection = false;

            public enum ColliderMode
            {
                None,
                Primitive,
                FromTileMesh,
                CustomMesh
            }

            public bool isDiggable = false;
            public int requiredDigStrength = 1;

            [SerializeField]
            public List<RuleTileLayerPresetStruct> tileLayerPresets = new List<RuleTileLayerPresetStruct>(0) { new RuleTileLayerPresetStruct("Default Layers") };

            [System.Serializable]
            public struct RuleTileLayerPresetStruct
            {
                public RuleTileLayer tileLayer;
                public string name;

                public RuleTileLayerPresetStruct(string newName)
                {
                    name = newName;
                    tileLayer = RuleTileLayer.Any;
                }
            }

            public static T[] GetEnumValues<T>()
            {
                return Enum.GetValues(typeof(T)).Cast<T>().ToArray();
            }

            private static readonly RuleTileLayer[] allTileLayers = GetEnumValues<RuleTileLayer>();

            public static bool DoesTileLayerShareFlag(RuleTileLayer layers1, RuleTileLayer layers2)
            {
                if (layers1 == RuleTileLayer.None || layers2 == RuleTileLayer.None)
                {
                    return false;
                }

                // Early exit for Any flag (bitwise comparison is faster than HasFlag)
                bool doesShareFlag = ((layers1 & RuleTileLayer.Any) != 0 && (layers2 & RuleTileLayer.Any) == 0) ||
                                     ((layers2 & RuleTileLayer.Any) != 0 && (layers1 & RuleTileLayer.Any) == 0);

                if (!doesShareFlag)
                {
                    // Iterate over non-None, non-Any tile layers
                    for (int tileLayerIndex = 0; tileLayerIndex < allTileLayers.Length; tileLayerIndex++)
                    {
                        RuleTileLayer currentLayer = allTileLayers[tileLayerIndex];

                        if (currentLayer != RuleTileLayer.None && currentLayer != RuleTileLayer.Any &&
                            (layers1 & currentLayer) != 0 && (layers2 & currentLayer) != 0)
                        {
                            doesShareFlag = true;
                            break;
                        }
                    }
                }

                return doesShareFlag;
            }

            public enum RuleTileLayer
            {
                None = 0, // Custom name for "Nothing" option
                Ground_1 = 1 << 0,
                Ground_2 = 1 << 1,
                Water = 1 << 2,
                Layer3 = 1 << 3,
                Layer4 = 1 << 4,
                Layer5 = 1 << 5,
                Layer6 = 1 << 6,
                Layer7 = 1 << 7,
                Layer8 = 1 << 8,
                Layer9 = 1 << 9,
                Layer10 = 1 << 10,
                Layer11 = 1 << 11,
                Layer12 = 1 << 12,
                Layer13 = 1 << 13,
                Layer14 = 1 << 14,
                Layer15 = 1 << 15,
                Layer16 = 1 << 16,
                Layer17 = 1 << 17,
                Layer18 = 1 << 18,
                Layer19 = 1 << 19,
                Layer20 = 1 << 20,
                Layer21 = 1 << 21,
                Layer22 = 1 << 22,
                Layer23 = 1 << 23,
                Layer24 = 1 << 24,
                Layer25 = 1 << 25,
                Layer26 = 1 << 26,
                Layer27 = 1 << 27,
                Layer28 = 1 << 28,
                Layer29 = 1 << 29,
                Layer30 = 1 << 30,
                Any = ~0, // Custom name for "Everything" option
            }

            [SerializeField]
            public List<TileRuleConfig> rules = new List<TileRuleConfig>();
            [SerializeField]
            public List<int> ruleIndexList = new List<int>();

            [SerializeField]
            public bool useCustomAttributes = false;
            [SerializeField]
            public string customAttributeName_A = "Custom Tile Attribute 1";
            [SerializeField]
            public string customAttributeName_B = "Custom Tile Attribute 2";

#if UNITY_EDITOR
            // EDITOR FIELDS
            [HideInInspector]
            [SerializeField]
            public bool isTileFoldoutOpen = false;
            public bool isRulesFoldoutOpen = false;
            //end
#endif

            [System.Serializable]
            public class TileRuleConfig
            {
                public TileRuleConfig CopySelf()
                {
                    TileRuleConfig copyOfSelf = new TileRuleConfig();

                    copyOfSelf.name = name;
                    copyOfSelf.isEnabled = isEnabled;

                    copyOfSelf.meshConfig = meshConfig.CopySelf();

                    copyOfSelf.ignoreIfIntersecting = ignoreIfIntersecting;

                    copyOfSelf.compoundRules = new List<CompoundRule>();
                    for (int i = 0; i < compoundRules.Count; i++)
                    {
                        copyOfSelf.compoundRules.Add(compoundRules[i].CopySelf());
                    }

                    copyOfSelf.tileVariations = new List<CompoundRuleActionBlock>();
                    for (int i = 0; i < tileVariations.Count; i++)
                    {
                        copyOfSelf.tileVariations.Add(tileVariations[i].CopySelf());
                    }

                    copyOfSelf.anyRotationIsEnabledForAtLeastOneRule = anyRotationIsEnabledForAtLeastOneRule;

                    return copyOfSelf;
                }

                [SerializeField]
                public string name = "New Rule Configuration";

                [SerializeField]
                public bool isEnabled = true;

                [SerializeField]
                public TileMeshConfig meshConfig = new TileMeshConfig(true, false);

                [SerializeField]
                public List<CompoundRuleActionBlock> tileVariations = new List<CompoundRuleActionBlock>(1) { new CompoundRuleActionBlock(true) };

                [System.Serializable]
                public class CompoundRuleActionBlock
                {
                    public List<RuleCondition> conditions;
                    public List<RuleAction> actions;

                    public CompoundRuleActionBlock CopySelf()
                    {
                        CompoundRuleActionBlock copyOfSelf = new CompoundRuleActionBlock(false);

                        copyOfSelf.conditions = new List<RuleCondition>();
                        copyOfSelf.actions = new List<RuleAction>();

                        copyOfSelf.conditions = new List<RuleCondition>();
                        for (int i = 0; i < conditions.Count; i++)
                        {
                            copyOfSelf.conditions.Add(conditions[i].CopySelf());
                        }

                        copyOfSelf.actions = new List<RuleAction>();
                        for (int i = 0; i < actions.Count; i++)
                        {
                            copyOfSelf.actions.Add(actions[i].CopySelf());
                        }

#if UNITY_EDITOR
                        copyOfSelf.name = name;
                        copyOfSelf.isBaseFoldoutOpen = isBaseFoldoutOpen;
                        copyOfSelf.isConditionsFoldoutOpen = isConditionsFoldoutOpen;
                        copyOfSelf.isActionsFoldoutOpen = isActionsFoldoutOpen;
#endif
                        copyOfSelf.hasMesh = hasMesh;
                        copyOfSelf.hasPrefab = hasPrefab;
                        copyOfSelf.hasTileLayer = hasTileLayer;
                        copyOfSelf.hasCollider = hasCollider;
                        copyOfSelf.hasColliderMesh = hasColliderMesh;
                        copyOfSelf.hasOcclusionSetting = hasOcclusionSetting;
                        copyOfSelf.hasMeshOffset = hasMeshOffset;
                        copyOfSelf.shouldOverwriteMeshOffset = shouldOverwriteMeshOffset;
                        copyOfSelf.hasMeshRotation = hasMeshRotation;
                        copyOfSelf.hasMeshScale = hasMeshScale;
                        copyOfSelf.shouldOverwriteMeshScale = shouldOverwriteMeshScale;

                        copyOfSelf.hasStopState = hasStopState;

                        copyOfSelf.usedMesh = usedMesh;
                        copyOfSelf.usedPrefab = usedPrefab;
                        copyOfSelf.indexOfRotationSettings = indexOfRotationSettings;
                        copyOfSelf.indexOfOffsetSettings = indexOfOffsetSettings;
                        copyOfSelf.indexOfScaleSettings = indexOfScaleSettings;
                        copyOfSelf.usedTileLayer = usedTileLayer;
                        copyOfSelf.usedColliderMode = usedColliderMode;
                        copyOfSelf.usedCustomColliderMesh = usedCustomColliderMesh;
                        copyOfSelf.usedColliderScale = usedColliderScale;
                        copyOfSelf.usedCanBeOccluded = usedCanBeOccluded;
                        copyOfSelf.usedCanOccludeOtherTiles = usedCanOccludeOtherTiles;

                        return copyOfSelf;
                    }

                    public CompoundRuleActionBlock(bool useDefaultVariables)
                    {
#if UNITY_EDITOR
                        name = "New Tile State";
                        isBaseFoldoutOpen = false;
                        isConditionsFoldoutOpen = false;
                        isActionsFoldoutOpen = false;
#endif

                        conditions = new List<RuleCondition>();
                        actions = new List<RuleAction>();

                        if (useDefaultVariables)
                        {
                            RuleAction setMeshAction = new RuleAction(false);
                            RuleAction stopAction = new RuleAction(false);
                            setMeshAction.actionType = RuleAction.ActionType.SetMesh;
                            stopAction.actionType = RuleAction.ActionType.Stop;

                            actions.Add(setMeshAction);
                            actions.Add(stopAction);
                        }

                        hasMesh = false;
                        hasPrefab = false;
                        hasTileLayer = false;
                        hasCollider = false;
                        hasColliderMesh = false;
                        hasOcclusionSetting = false;
                        hasMeshOffset = false;
                        shouldOverwriteMeshOffset = false;
                        hasMeshRotation = false;
                        hasMeshScale = false;
                        shouldOverwriteMeshScale = false;

                        hasStopState = false;

                        usedMesh = null;
                        usedPrefab = null;
                        indexOfRotationSettings = -1;
                        indexOfOffsetSettings = -1;
                        indexOfScaleSettings = -1;
                        usedTileLayer = RuleTileLayer.None;
                        usedColliderMode = ColliderMode.None;
                        usedCustomColliderMesh = null;
                        usedColliderScale = Vector3.one;
                        usedCanBeOccluded = true;
                        usedCanOccludeOtherTiles = true;
                    }

                    public bool DoConditionsPass(MAPGrid_PlacedTile checkThisTile)
                    {
                        if (conditions.Count > 0)
                        {
                            for (int i = 0; i < conditions.Count; i++)
                            {
                                if (conditions[i].conditionType == RuleCondition.ConditionType.AttributeA)
                                {
                                    if (checkThisTile.customAttributes.customAttributeA == conditions[i].not)
                                    {
                                        return false;
                                    }
                                }
                                else if (conditions[i].conditionType == RuleCondition.ConditionType.AttributeB)
                                {
                                    if (checkThisTile.customAttributes.customAttributeB == conditions[i].not)
                                    {
                                        return false;
                                    }
                                }
                            }
                        }

                        return true;
                    }

                    [SerializeField] public bool hasMesh;[SerializeField] public Mesh usedMesh;
                    [SerializeField] public bool hasPrefab;[SerializeField] public GameObject usedPrefab;
                    [SerializeField] public bool hasTileLayer;[SerializeField] public RuleTileLayer usedTileLayer;
                    [SerializeField] public bool hasCollider;[SerializeField] public ColliderMode usedColliderMode;
                    [SerializeField] public bool hasColliderMesh;[SerializeField] public Mesh usedCustomColliderMesh;
                    [SerializeField] public Vector3 usedColliderScale;
                    [SerializeField] public bool hasOcclusionSetting;[SerializeField] public bool usedCanBeOccluded;
                    [SerializeField] public bool usedCanOccludeOtherTiles;
                    [SerializeField] public bool hasMeshOffset;[SerializeField] public bool shouldOverwriteMeshOffset;
                    [SerializeField] public bool hasMeshRotation;
                    [SerializeField] public bool hasMeshScale;[SerializeField] public bool shouldOverwriteMeshScale;

                    [SerializeField] public int indexOfRotationSettings;
                    [SerializeField] public int indexOfOffsetSettings;
                    [SerializeField] public int indexOfScaleSettings;

                    [SerializeField] public bool hasStopState;

                    private void ResetCachedValues()
                    {
                        hasMesh = false;
                        hasPrefab = false;
                        hasTileLayer = false;
                        hasCollider = false;
                        hasColliderMesh = false;
                        hasOcclusionSetting = false;
                        hasMeshOffset = false;
                        shouldOverwriteMeshOffset = false;
                        hasMeshRotation = false;
                        hasMeshScale = false;
                        shouldOverwriteMeshScale = false;

                        hasStopState = false;

                        usedMesh = null;
                        usedPrefab = null;
                        indexOfRotationSettings = -1;
                        indexOfOffsetSettings = -1;
                        indexOfScaleSettings = -1;
                        usedTileLayer = RuleTileLayer.None;
                        usedColliderMode = ColliderMode.None;
                        usedCustomColliderMesh = null;
                        usedColliderScale = Vector3.one;
                        usedCanBeOccluded = true;
                        usedCanOccludeOtherTiles = true;
                    }
                    public void SetCachedValues()
                    {
                        ResetCachedValues();

                        // Calculate the final results and cache them;
                        RuleAction currentAction;
                        for (int i = 0; i < actions.Count; i++)
                        {
                            currentAction = actions[i];

                            if (currentAction.actionType == RuleAction.ActionType.SetMesh)
                            {
                                usedMesh = currentAction.value_Mesh;
                                hasMesh = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.SetPrefab)
                            {
                                usedPrefab = currentAction.value_Prefab;
                                hasPrefab = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.SetCollider)
                            {
                                usedColliderMode = currentAction.value_ColliderMode;
                                usedColliderScale = currentAction.value_ColliderScale;
                                usedCustomColliderMesh = currentAction.value_CustomColliderMesh;
                                hasCollider = true;
                                hasColliderMesh = usedCustomColliderMesh != null;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.SetTileLayer)
                            {
                                usedTileLayer = currentAction.value_TileLayer;
                                hasTileLayer = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.SetOcclusion)
                            {
                                usedCanBeOccluded = currentAction.value_CanBeOccluded;
                                usedCanOccludeOtherTiles = currentAction.value_CanOccludeOtherTiles;
                                hasOcclusionSetting = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.AddOffset)
                            {
                                indexOfOffsetSettings = i;
                                shouldOverwriteMeshOffset = false;
                                hasMeshOffset = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.AddRotation)
                            {
                                indexOfRotationSettings = i;
                                hasMeshRotation = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.SetOffset)
                            {
                                indexOfOffsetSettings = i;
                                shouldOverwriteMeshOffset = true;
                                hasMeshOffset = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.SetScale)
                            {
                                indexOfScaleSettings = i;
                                shouldOverwriteMeshScale = true;
                                hasMeshScale = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.AddScale)
                            {
                                indexOfScaleSettings = i;
                                shouldOverwriteMeshScale = false;
                                hasMeshScale = true;
                            }
                            else if (currentAction.actionType == RuleAction.ActionType.Stop)
                            {
                                hasStopState = true;
                                break;
                            }
                        }
                    }

                    public Mesh GetUsedMesh()
                    {
                        return usedMesh;
                    }
                    public Vector3 GetOffset()
                    {
                        return CalculateVector3Value(indexOfOffsetSettings);
                    }
                    public Vector3 GetScale()
                    {
                        return CalculateVector3Value(indexOfScaleSettings);
                    }
                    public Vector3 GetRotation()
                    {
                        return CalculateVector3Value(indexOfRotationSettings);
                    }
                    public RuleTileLayer GetUsedTileLayer()
                    {
                        return usedTileLayer;
                    }
                    public ColliderMode GetUsedColliderMode()
                    {
                        return usedColliderMode;
                    }
                    public Vector3 GetUsedColliderScale()
                    {
                        return usedColliderScale;
                    }
                    public Mesh GetUsedColliderMesh()
                    {
                        return usedCustomColliderMesh;
                    }
                    public bool GetCanBeOccluded()
                    {
                        return usedCanBeOccluded;
                    }
                    public bool GetCanOccludeOtherTiles()
                    {
                        return usedCanOccludeOtherTiles;
                    }

                    private Vector3 CalculateVector3Value(int actionIndex)
                    {
                        Vector3 result = Vector3.zero;

                        if (actionIndex > -1)
                        {
                            if (actions[actionIndex].value_Vector3SettingType == RuleAction.Vector3SettingType.Range)
                            {
                                result.x = UnityEngine.Random.Range(actions[actionIndex].value_RandomizationX.x, actions[actionIndex].value_RandomizationX.y);
                                result.y = UnityEngine.Random.Range(actions[actionIndex].value_RandomizationY.x, actions[actionIndex].value_RandomizationY.y);
                                result.z = UnityEngine.Random.Range(actions[actionIndex].value_RandomizationZ.x, actions[actionIndex].value_RandomizationZ.y);
                            }
                            else if (actions[actionIndex].value_Vector3SettingType == RuleAction.Vector3SettingType.List)
                            {
                                result = actions[actionIndex].value_Vector3List[UnityEngine.Random.Range(0, actions[actionIndex].value_Vector3List.Count)];
                            }
                        }

                        return result;
                    }

#if UNITY_EDITOR
                    public string name;
                    public bool isBaseFoldoutOpen;
                    public bool isConditionsFoldoutOpen;
                    public bool isActionsFoldoutOpen;

                    public CompoundRuleActionBlock DrawGUI(string attributeAName, string attributeBName)
                    {
                        EditorGUI.BeginChangeCheck();

                        CompoundRuleActionBlock tempCompoundRuleActionBlock = this;

                        bool wasDeletePressed;
                        int indexToDelete = -1;

                        EditorGUILayout.BeginVertical();

                        EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);
                        EditorGUILayout.BeginHorizontal();
                        string conditionText = tempCompoundRuleActionBlock.conditions.Count == 0 || tempCompoundRuleActionBlock.conditions.Count > 1 ? " Conditions" : " Condition";
                        string foldoutContent = tempCompoundRuleActionBlock.conditions.Count > 0 ? " - " + tempCompoundRuleActionBlock.conditions.Count + conditionText : " - No " + conditionText;
                        tempCompoundRuleActionBlock.isConditionsFoldoutOpen = EditorGUILayout.Foldout(tempCompoundRuleActionBlock.isConditionsFoldoutOpen, foldoutContent, true);
                        GUILayout.Space(GUI.skin.label.CalcSize(new GUIContent(foldoutContent)).x);
                        GUILayout.FlexibleSpace();
                        GUI.color = new Color(0.6f, 1f, 0.6f, 1f);
                        if (GUILayout.Button("Add Condition"))
                        {
                            tempCompoundRuleActionBlock.conditions.Add(new RuleCondition());
                            tempCompoundRuleActionBlock.isConditionsFoldoutOpen = true;
                        }
                        GUI.color = Color.white;
                        GUILayout.Space(2);
                        EditorGUILayout.EndHorizontal();

                        if (tempCompoundRuleActionBlock.isConditionsFoldoutOpen)
                        {
                            if (tempCompoundRuleActionBlock.conditions.Count > 0)
                            {
                                MightyAndPowerfulGames.MAPGUI.DrawScaledLabel("IF:", 6);
                            }

                            GUILayout.Space(4);
                            for (int i = 0; i < tempCompoundRuleActionBlock.conditions.Count; i++)
                            {
                                tempCompoundRuleActionBlock.conditions[i] = tempCompoundRuleActionBlock.conditions[i].DrawGUI(attributeAName, attributeBName, out wasDeletePressed);
                                GUILayout.Space(2);
                                if (i + 1 < tempCompoundRuleActionBlock.conditions.Count)
                                {
                                    GUILayout.Label("AND");
                                }
                                GUILayout.Space(4);

                                if (wasDeletePressed)
                                {
                                    indexToDelete = i;
                                }
                            }
                        }

                        if (indexToDelete > -1)
                        {
                            tempCompoundRuleActionBlock.conditions.RemoveAt(indexToDelete);

                            if (tempCompoundRuleActionBlock.conditions.Count == 0)
                            {
                                tempCompoundRuleActionBlock.isConditionsFoldoutOpen = false;
                            }
                        }

                        EditorGUILayout.EndVertical();

                        GUILayout.Space(2);

                        if (tempCompoundRuleActionBlock.conditions.Count > 0)
                        {
                            GUILayout.Label("THEN:");
                            GUILayout.Space(2);
                        }

                        EditorGUILayout.BeginVertical(EditorStyles.objectFieldThumb);
                        EditorGUILayout.BeginHorizontal();
                        string actionText = tempCompoundRuleActionBlock.actions.Count == 0 || tempCompoundRuleActionBlock.actions.Count > 1 ? " Actions" : " Action";
                        foldoutContent = tempCompoundRuleActionBlock.actions.Count > 0 ? " - " + tempCompoundRuleActionBlock.actions.Count + actionText : " - No " + actionText;
                        tempCompoundRuleActionBlock.isActionsFoldoutOpen = EditorGUILayout.Foldout(tempCompoundRuleActionBlock.isActionsFoldoutOpen, foldoutContent, true);
                        GUILayout.Space(GUI.skin.label.CalcSize(new GUIContent(foldoutContent)).x);
                        GUILayout.FlexibleSpace();
                        GUI.color = new Color(0.6f, 1f, 0.6f, 1f);
                        if (GUILayout.Button("Add Action"))
                        {
                            tempCompoundRuleActionBlock.actions.Add(new RuleAction(false));
                            tempCompoundRuleActionBlock.isActionsFoldoutOpen = true;
                        }
                        GUI.color = Color.white;
                        GUILayout.Space(2);
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(4);

                        if (tempCompoundRuleActionBlock.isActionsFoldoutOpen)
                        {
                            bool hasStopAction = false;
                            wasDeletePressed = false;
                            indexToDelete = -1;
                            for (int i = 0; i < tempCompoundRuleActionBlock.actions.Count; i++)
                            {
                                if (tempCompoundRuleActionBlock.actions[i].actionType == RuleAction.ActionType.Stop)
                                {
                                    hasStopAction = true;
                                }

                                tempCompoundRuleActionBlock.actions[i] = tempCompoundRuleActionBlock.actions[i].DrawGUI(out wasDeletePressed);
                                GUILayout.Space(4);

                                if (wasDeletePressed)
                                {
                                    indexToDelete = i;
                                }
                            }

                            if (indexToDelete > -1)
                            {
                                tempCompoundRuleActionBlock.actions.RemoveAt(indexToDelete);

                                if (tempCompoundRuleActionBlock.actions.Count == 0)
                                {
                                    tempCompoundRuleActionBlock.isActionsFoldoutOpen = false;
                                }
                            }

                            if (!hasStopAction && tempCompoundRuleActionBlock.actions.Count > 0)
                            {
                                EditorGUILayout.HelpBox("No \"Stop\" Action was set. Subsequent States/Rule Configs will be evaluated.", MessageType.Info);
                                GUILayout.Space(2);
                            }
                        }

                        EditorGUILayout.EndVertical();

                        EditorGUILayout.EndVertical();

                        if (EditorGUI.EndChangeCheck())
                        {
                            SetCachedValues();
                        }

                        return tempCompoundRuleActionBlock;
                    }
#endif

                    [System.Serializable]
                    public struct RuleCondition
                    {
                        public bool not;
                        public ConditionType conditionType;

                        public enum ConditionType
                        {
                            AttributeA,
                            AttributeB
                        }

                        public RuleCondition CopySelf()
                        {
                            RuleCondition copyOfSelf = new RuleCondition();

                            copyOfSelf.not = not;
                            copyOfSelf.conditionType = conditionType;

                            return copyOfSelf;
                        }

#if UNITY_EDITOR
                        public RuleCondition DrawGUI(string attributeAName, string attributeBName, out bool wasDeletePressed)
                        {
                            wasDeletePressed = false;

                            RuleCondition tempCondition = this;

                            EditorGUILayout.BeginVertical();
                            EditorGUILayout.BeginHorizontal(EditorStyles.objectFieldThumb);
                            GUILayout.Space(2);
                            tempCondition.not = EditorGUILayout.Toggle(tempCondition.not, GUILayout.Width(16));
                            GUILayout.Space(2);
                            if (tempCondition.not)
                            {
                                MightyAndPowerfulGames.MAPGUI.DrawScaledLabel("Not", 6);
                            }
                            string[] conditionTypeNames = new string[Enum.GetValues(typeof(ConditionType)).Length];
                            conditionTypeNames[0] = attributeAName;
                            conditionTypeNames[1] = attributeBName;
                            tempCondition.conditionType = (ConditionType)EditorGUILayout.Popup((int)tempCondition.conditionType, conditionTypeNames);
                            GUILayout.FlexibleSpace();
                            GUI.color = new Color(1f, 0.3f, 0.3f, 1f);
                            if (GUILayout.Button("X", GUILayout.Width(16)))
                            {
                                wasDeletePressed = true;
                            }
                            GUI.color = Color.white;
                            GUILayout.Space(2);
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndVertical();

                            return tempCondition;
                        }
#endif
                    }

                    [System.Serializable]
                    public struct RuleAction
                    {
                        public ActionType actionType;

                        public Mesh value_Mesh;

                        public GameObject value_Prefab;

                        public RuleTileLayer value_TileLayer;

                        public ColliderMode value_ColliderMode;
                        public Mesh value_CustomColliderMesh;
                        public Vector3 value_ColliderScale;

                        public bool value_CanBeOccluded;
                        public bool value_CanOccludeOtherTiles;

                        public enum Vector3SettingType { Range, List }
                        public Vector3SettingType value_Vector3SettingType;
                        public List<Vector3> value_Vector3List;
                        public Vector2 value_RandomizationX;
                        public Vector2 value_RandomizationY;
                        public Vector2 value_RandomizationZ;

                        public enum ActionType
                        {
                            SetMesh = 0,
                            SetPrefab = 8,
                            SetCollider = 1,
                            SetTileLayer = 2,
                            SetOcclusion = 3,
                            AddOffset = 4,
                            AddRotation = 5,
                            AddScale = 9,
                            SetOffset = 6,
                            SetScale = 10,
                            Stop = 7,
                        }

                        public RuleAction CopySelf()
                        {
                            RuleAction copyOfSelf = new RuleAction();

                            copyOfSelf.actionType = actionType;

                            copyOfSelf.value_Mesh = value_Mesh;
                            copyOfSelf.value_Prefab = value_Prefab;

                            copyOfSelf.value_TileLayer = value_TileLayer;
                            copyOfSelf.value_ColliderMode = value_ColliderMode;
                            copyOfSelf.value_CustomColliderMesh = value_CustomColliderMesh;
                            copyOfSelf.value_ColliderScale = value_ColliderScale;
                            copyOfSelf.value_CanBeOccluded = value_CanBeOccluded;
                            copyOfSelf.value_CanOccludeOtherTiles = value_CanOccludeOtherTiles;

                            copyOfSelf.value_Vector3SettingType = value_Vector3SettingType;

                            copyOfSelf.value_Vector3List = new List<Vector3>();

                            for (int i = 0; i < value_Vector3List.Count; i++)
                            {
                                copyOfSelf.value_Vector3List.Add(value_Vector3List[i]);
                            }

                            copyOfSelf.value_RandomizationX = value_RandomizationX;
                            copyOfSelf.value_RandomizationY = value_RandomizationY;
                            copyOfSelf.value_RandomizationZ = value_RandomizationZ;

                            return copyOfSelf;
                        }

                        public RuleAction(bool pointlessBool)
                        {
                            actionType = ActionType.Stop;
                            value_Mesh = null;
                            value_Prefab = null;
                            value_TileLayer = RuleTileLayer.None;
                            value_ColliderMode = ColliderMode.None;
                            value_CustomColliderMesh = null;
                            value_ColliderScale = Vector3.one;
                            value_CanBeOccluded = true;
                            value_CanOccludeOtherTiles = false;

                            value_Vector3SettingType = Vector3SettingType.List;

                            value_RandomizationX = Vector2.zero;
                            value_RandomizationY = Vector2.zero;
                            value_RandomizationZ = Vector2.zero;

                            value_Vector3List = new List<Vector3>(1) { new Vector3(0, 0, 0) };
                        }

#if UNITY_EDITOR
                        public RuleAction DrawGUI(out bool wasDeletePressed)
                        {
                            wasDeletePressed = false;

                            RuleAction tempAction = this;

                            EditorGUILayout.BeginHorizontal(EditorStyles.objectFieldThumb);
                            GUILayout.Space(2);
                            tempAction.actionType = (ActionType)MightyAndPowerfulGames.MAPGUI.DrawScaledEnumPopup(tempAction.actionType, 28);
                            GUILayout.Space(2);

                            switch (tempAction.actionType)
                            {
                                case ActionType.SetMesh:
                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    GUI.color = MAPGrid_Tileset_ScriptableObject.guiMesh_Color;
                                    MightyAndPowerfulGames.MAPGUI.DrawScaledLabel("Mesh:", 6);
                                    GUI.color = Color.white;
                                    GUILayout.FlexibleSpace();
                                    tempAction.value_Mesh = (Mesh)EditorGUILayout.ObjectField(tempAction.value_Mesh, typeof(Mesh), false);
                                    GUILayout.FlexibleSpace();
                                    EditorGUILayout.EndHorizontal();
                                    break;
                                case ActionType.SetPrefab:
                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    MightyAndPowerfulGames.MAPGUI.DrawScaledLabel("Prefab:", 6);
                                    GUILayout.FlexibleSpace();
                                    tempAction.value_Prefab = (GameObject)EditorGUILayout.ObjectField(tempAction.value_Prefab, typeof(GameObject), false);
                                    GUILayout.FlexibleSpace();
                                    EditorGUILayout.EndHorizontal();
                                    break;
                                case ActionType.SetTileLayer:
                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    tempAction.value_TileLayer = MAPGrid_RuleTileLayerManager.DrawRuleTileLayerMaskField(new GUIContent("Tile Layer:"), tempAction.value_TileLayer);
                                    GUILayout.FlexibleSpace();
                                    EditorGUILayout.EndHorizontal();
                                    break;
                                case ActionType.SetCollider:
                                    EditorGUILayout.BeginVertical();
                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    GUI.color = MAPGrid_Tileset_ScriptableObject.guiCollider_Color;
                                    GUILayout.Label("Collider Mode:");
                                    GUI.color = Color.white;
                                    GUILayout.FlexibleSpace();
                                    tempAction.value_ColliderMode = (ColliderMode)MightyAndPowerfulGames.MAPGUI.DrawScaledEnumPopup(tempAction.value_ColliderMode, 112);
                                    GUILayout.FlexibleSpace();
                                    EditorGUILayout.EndHorizontal();

                                    if (tempAction.value_ColliderMode != ColliderMode.None)
                                    {
                                        if (tempAction.value_ColliderMode == ColliderMode.CustomMesh)
                                        {
                                            GUILayout.Space(2);
                                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                            GUI.color = MAPGrid_Tileset_ScriptableObject.guiCollider_Color;
                                            GUILayout.Label("Collider Mesh:");
                                            GUI.color = Color.white;
                                            GUILayout.FlexibleSpace();
                                            tempAction.value_CustomColliderMesh = (Mesh)EditorGUILayout.ObjectField(tempAction.value_CustomColliderMesh, typeof(Mesh), false);
                                            EditorGUILayout.EndHorizontal();
                                        }

                                        GUILayout.Space(2);
                                        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                        GUI.color = MAPGrid_Tileset_ScriptableObject.guiCollider_Color;
                                        GUILayout.Label("Collider Scale (multiplied by cell size):");
                                        GUI.color = Color.white;
                                        tempAction.value_ColliderScale = EditorGUILayout.Vector3Field("", tempAction.value_ColliderScale, GUILayout.Width(200));
                                        GUILayout.FlexibleSpace();
                                        EditorGUILayout.EndHorizontal();
                                    }
                                    EditorGUILayout.EndVertical();
                                    break;
                                case ActionType.AddOffset:
                                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    MightyAndPowerfulGames.MAPGUI.DrawScaledLabel(new GUIContent("Offset:", "This offsets the mesh from the center of the tile relative to the rotation of the rule that succeeded. This is scaled by Cell Size."), 6);
                                    EditorGUILayout.EndHorizontal();

                                    GUILayout.Space(2);

                                    tempAction = DrawVector3SettingsGUI(tempAction, "Offset", new Vector2(-1f, 1f));

                                    EditorGUILayout.EndVertical();
                                    break;
                                case ActionType.AddRotation:
                                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                                    EditorGUILayout.BeginHorizontal();
                                    MightyAndPowerfulGames.MAPGUI.DrawScaledLabel(new GUIContent("Additional Rotation:", "Adds rotation to the final mesh, this does not affect the offset direction."), 6);
                                    EditorGUILayout.EndHorizontal();

                                    GUILayout.Space(2);

                                    tempAction = DrawVector3SettingsGUI(tempAction, "Rotation", new Vector2(0f, 360f));

                                    EditorGUILayout.EndVertical();
                                    break;
                                case ActionType.AddScale:
                                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    MightyAndPowerfulGames.MAPGUI.DrawScaledLabel(new GUIContent("Scale:", "This adds to the Scale of the Tile Contents."), 6);
                                    EditorGUILayout.EndHorizontal();

                                    GUILayout.Space(2);

                                    tempAction = DrawVector3SettingsGUI(tempAction, "Scale", new Vector2(-1f, 1f));

                                    EditorGUILayout.EndVertical();
                                    break;
                                case ActionType.SetOcclusion:
                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    GUI.color = MAPGrid_Tileset_ScriptableObject.guiOcclusion_Color;
                                    GUILayout.Label("Can Occlude other tiles:");
                                    GUI.color = Color.white;
                                    GUILayout.FlexibleSpace();
                                    tempAction.value_CanOccludeOtherTiles = EditorGUILayout.Toggle(tempAction.value_CanOccludeOtherTiles);
                                    GUILayout.FlexibleSpace();
                                    EditorGUILayout.EndHorizontal();

                                    GUILayout.Space(2);

                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    GUI.color = MAPGrid_Tileset_ScriptableObject.guiOcclusion_Color;
                                    GUILayout.Label("Can be Occluded:");
                                    GUI.color = Color.white;
                                    GUILayout.FlexibleSpace();
                                    tempAction.value_CanBeOccluded = EditorGUILayout.Toggle(tempAction.value_CanBeOccluded);
                                    GUILayout.FlexibleSpace();
                                    EditorGUILayout.EndHorizontal();
                                    break;
                                case ActionType.SetOffset:
                                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    MightyAndPowerfulGames.MAPGUI.DrawScaledLabel(new GUIContent("Offset:", "This offsets the mesh from the center of the tile relative to the rotation of the rule that succeeded. This is scaled by Cell Size."), 6);
                                    EditorGUILayout.EndHorizontal();

                                    GUILayout.Space(2);

                                    tempAction = DrawVector3SettingsGUI(tempAction, "Offset", new Vector2(-1f, 1f));

                                    EditorGUILayout.EndVertical();
                                    break;
                                case ActionType.SetScale:
                                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    MightyAndPowerfulGames.MAPGUI.DrawScaledLabel(new GUIContent("Scale:", "This sets the Scale of the Tile Contents."), 6);
                                    EditorGUILayout.EndHorizontal();

                                    GUILayout.Space(2);

                                    tempAction = DrawVector3SettingsGUI(tempAction, "Scale", new Vector2(-1f, 1f));

                                    EditorGUILayout.EndVertical();
                                    break;
                                case ActionType.Stop:
                                    GUI.color = new Color(1f, 0.5f, 0.5f, 1f);
                                    GUILayout.Label("Evaluation will stop here.", EditorStyles.helpBox);
                                    GUI.color = Color.white;
                                    break;
                            }
                            GUILayout.FlexibleSpace();
                            GUI.color = new Color(1f, 0.3f, 0.3f, 1f);
                            if (GUILayout.Button("X", GUILayout.Width(16)))
                            {
                                wasDeletePressed = true;
                            }
                            GUI.color = Color.white;
                            EditorGUILayout.EndHorizontal();
                            return tempAction;
                        }

                        private RuleAction DrawVector3SettingsGUI(RuleAction ruleAction, string namePrefix, Vector2 sliderRange)
                        {
                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(15);
                            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                            GUILayout.Label(namePrefix + " Type:");
                            GUILayout.FlexibleSpace();
                            ruleAction.value_Vector3SettingType = (Vector3SettingType)EditorGUILayout.EnumPopup(ruleAction.value_Vector3SettingType);
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.EndHorizontal();

                            GUILayout.Space(6);

                            if (ruleAction.value_Vector3SettingType == Vector3SettingType.List)
                            {
                                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                                for (int rotIndex = 0; rotIndex < ruleAction.value_Vector3List.Count; rotIndex++)
                                {
                                    EditorGUILayout.BeginHorizontal();
                                    GUILayout.Space(8);
                                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                                    ruleAction.value_Vector3List[rotIndex] = EditorGUILayout.Vector3Field(namePrefix + " " + rotIndex, ruleAction.value_Vector3List[rotIndex], GUILayout.Width(400));
                                    EditorGUILayout.EndHorizontal();
                                    EditorGUILayout.EndHorizontal();

                                    GUILayout.Space(2);
                                }

                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(8);
                                GUILayout.FlexibleSpace();
                                if (GUILayout.Button("New Tile Variation", GUILayout.Width(EditorGUIUtility.singleLineHeight)))
                                {
                                    ruleAction.value_Vector3List.Add(Vector3.zero);
                                }
                                GUILayout.Space(4f);
                                if (GUILayout.Button("-", GUILayout.Width(EditorGUIUtility.singleLineHeight)) && ruleAction.value_Vector3List.Count > 1)
                                {
                                    ruleAction.value_Vector3List.RemoveAt(ruleAction.value_Vector3List.Count - 1);
                                }
                                EditorGUILayout.EndHorizontal();

                                EditorGUILayout.EndVertical();
                            }
                            else if (ruleAction.value_Vector3SettingType == Vector3SettingType.Range)
                            {
                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(15);
                                ruleAction.value_RandomizationX = MightyAndPowerfulGames.MAPGUI.DrawRangeSliderGUI(namePrefix + " X:", ruleAction.value_RandomizationX, sliderRange);
                                EditorGUILayout.EndHorizontal();

                                GUILayout.Space(2);

                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(15);
                                ruleAction.value_RandomizationY = MightyAndPowerfulGames.MAPGUI.DrawRangeSliderGUI(namePrefix + " Y:", ruleAction.value_RandomizationY, sliderRange);
                                EditorGUILayout.EndHorizontal();

                                GUILayout.Space(2);

                                EditorGUILayout.BeginHorizontal();
                                GUILayout.Space(15);
                                ruleAction.value_RandomizationZ = MightyAndPowerfulGames.MAPGUI.DrawRangeSliderGUI(namePrefix + " Z:", ruleAction.value_RandomizationZ, sliderRange);
                                EditorGUILayout.EndHorizontal();
                            }

                            return ruleAction;
                        }
#endif
                    }
                }

                [SerializeField]
                public bool ignoreIfIntersecting = false;

                [SerializeField]
                public List<CompoundRule> compoundRules = new List<CompoundRule>(1) { new CompoundRule(false) };
#if UNITY_EDITOR
                [HideInInspector]
                [SerializeField]
                public bool isCompoundRuleFoldoutOpen = false;
#endif

                [SerializeField]
                public bool anyRotationIsEnabledForAtLeastOneRule = false;

                [System.Serializable]
                public struct CompoundRule
                {
                    [SerializeField]
                    public bool anyRotation;

                    [SerializeField]
                    public bool useAdvancedRules;

                    [SerializeField]
                    public List<TileRelation> relationRules;

#if UNITY_EDITOR
                    [HideInInspector]
                    [SerializeField]
                    public TileEditorRuleGrid editorRuleGrid_TopLayer;
                    [HideInInspector]
                    [SerializeField]
                    public TileEditorRuleGrid editorRuleGrid_MiddleLayer;
                    [HideInInspector]
                    [SerializeField]
                    public TileEditorRuleGrid editorRuleGrid_BottomLayer;
#endif

                    public CompoundRule CopySelf()
                    {
                        CompoundRule copyOfSelf = new CompoundRule(false);

                        copyOfSelf.anyRotation = anyRotation;
                        copyOfSelf.useAdvancedRules = useAdvancedRules;

                        for (int i = 0; i < relationRules.Count; i++)
                        {
                            copyOfSelf.relationRules.Add(relationRules[i].CopySelf());
                        }

#if UNITY_EDITOR
                        copyOfSelf.editorRuleGrid_TopLayer = editorRuleGrid_TopLayer.CopySelf();
                        copyOfSelf.editorRuleGrid_MiddleLayer = editorRuleGrid_MiddleLayer.CopySelf();
                        copyOfSelf.editorRuleGrid_BottomLayer = editorRuleGrid_BottomLayer.CopySelf();
#endif

                        return copyOfSelf;
                    }

                    public CompoundRule(bool pointlessVariableForConstructor)
                    {
                        anyRotation = true;
                        useAdvancedRules = false;
                        relationRules = new List<TileRelation>();
#if UNITY_EDITOR
                        editorRuleGrid_TopLayer = new TileEditorRuleGrid();
                        editorRuleGrid_MiddleLayer = new TileEditorRuleGrid();
                        editorRuleGrid_BottomLayer = new TileEditorRuleGrid();
#endif
                    }
#if UNITY_EDITOR
                    public void DefineRulesFromRuleStateGrid()
                    {
                        TileEditorRuleGrid[] gridLayers = new TileEditorRuleGrid[3];

                        gridLayers[0] = editorRuleGrid_TopLayer;
                        gridLayers[1] = editorRuleGrid_MiddleLayer;
                        gridLayers[2] = editorRuleGrid_BottomLayer;

                        // CLEAR THE EXISTING RULES
                        relationRules.Clear();

                        for (int currentLayerIndex = 0; currentLayerIndex < gridLayers.Length; currentLayerIndex++)
                        {
                            TileEditorRuleGrid currentLayer = gridLayers[currentLayerIndex];

                            for (int gridRuleIndex = 0; gridRuleIndex < currentLayer.ruleStatesGrid.Length; gridRuleIndex++)
                            {
                                if (currentLayer.ruleStatesGrid[gridRuleIndex] != TileEditorRuleGrid.RuleState.None && gridRuleIndex != 13) // If a rule exists for this grid button
                                {
                                    TileRelation newRelationRule = new TileRelation();

                                    // Set the relation rules
                                    newRelationRule.neighbor = (TileRelation.Neighbor)(currentLayerIndex * 9) + gridRuleIndex;

                                    if (currentLayer.ruleStatesGrid[gridRuleIndex] == TileEditorRuleGrid.RuleState.Exists)
                                    {
                                        newRelationRule.requiredNeighborState = TileRelation.NeighborState.Exists;
                                    }
                                    else
                                    {
                                        newRelationRule.requiredNeighborState = TileRelation.NeighborState.Does_Not_Exist;
                                    }

                                    newRelationRule.checkTileLayers = useAdvancedRules && currentLayer.ruleStatesGrid[gridRuleIndex] != TileEditorRuleGrid.RuleState.None;
                                    newRelationRule.tileLayer = currentLayer.tileLayersGrid[gridRuleIndex];

                                    relationRules.Add(newRelationRule);
                                }
                            }
                        }
                    }
#endif
                }

#if UNITY_EDITOR

                [HideInInspector]
                [SerializeField]
                public bool isFoldoutOpen = false;

                [System.Serializable]
                public class TileEditorRuleGrid
                {
                    public TileEditorRuleGrid CopySelf()
                    {
                        TileEditorRuleGrid copyOfSelf = new TileEditorRuleGrid();

                        // Rule States
                        List<RuleState> newRuleStateList = new List<RuleState>();

                        for (int i = 0; i < ruleStatesGrid.Length; i++)
                        {
                            newRuleStateList.Add(ruleStatesGrid[i]);
                        }

                        copyOfSelf.ruleStatesGrid = newRuleStateList.ToArray();

                        // Layers
                        List<RuleTileLayer> newLayerList = new List<RuleTileLayer>();

                        for (int i = 0; i < tileLayersGrid.Length; i++)
                        {
                            newLayerList.Add(tileLayersGrid[i]);
                        }

                        copyOfSelf.tileLayersGrid = newLayerList.ToArray();


                        copyOfSelf.tileLayerPresets = new int[9];

                        for (int i = 0; i < tileLayersGrid.Length; i++)
                        {
                            copyOfSelf.tileLayerPresets[i] = tileLayerPresets[i];
                        }

                        return copyOfSelf;
                    }

                    public enum RuleState
                    {
                        None,
                        Exists,
                        Does_Not_Exist
                    }

                    public RuleState[] ruleStatesGrid = new RuleState[9];

                    //Advanced
                    public RuleTileLayer[] tileLayersGrid = new RuleTileLayer[9]
                        {
                        RuleTileLayer.Any,
                        RuleTileLayer.Any,
                        RuleTileLayer.Any,
                        RuleTileLayer.Any,
                        RuleTileLayer.Any,
                        RuleTileLayer.Any,
                        RuleTileLayer.Any,
                        RuleTileLayer.Any,
                        RuleTileLayer.Any
                        };

                    public int[] tileLayerPresets = new int[9]
                        {
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0
                        };
                }
#endif

                public bool DoRelationRulesPass(MAPGrid_PlacedTile[] neighborsAt0Degrees, MAPGrid_PlacedTile theTileToSolve, MAPGrid_TilesetPalette_ScriptableObject theTilesetPalette, Vector3 tileRotation, bool isIntersectionTile, out Vector3 rotationThatSucceeded)
                {
                    // Initialize the output rotation
                    rotationThatSucceeded = tileRotation;

                    // Stop now if the rule shouldn't be evaluated.
                    if (!isEnabled || (ignoreIfIntersecting && isIntersectionTile))
                    {
                        return false;
                    }

                    // Cache the rotation value
                    float rotationY = tileRotation.y;

                    // Arrays to hold neighboring tiles at various rotations
                    MAPGrid_PlacedTile[] neighbors_0_Degrees = neighborsAt0Degrees;
                    MAPGrid_PlacedTile[] neighbors_90_Degrees = null;
                    MAPGrid_PlacedTile[] neighbors_180_Degrees = null;
                    MAPGrid_PlacedTile[] neighbors_270_Degrees = null;


                    // TODO: IF ANY RULE HAS "anyRotation" ENABLED, ASSIGN THESE BEFORE ITERATING OVER THE COMPOUND RULE
                    // Only calculate rotated neighbors if anyRotation is enabled
                    if (anyRotationIsEnabledForAtLeastOneRule)
                    {
                        neighbors_90_Degrees = TileRelation.GetNeighboringTiles_90_Degrees_Y(neighborsAt0Degrees);
                        neighbors_180_Degrees = TileRelation.GetNeighboringTiles_180_Degrees_Y(neighborsAt0Degrees);
                        neighbors_270_Degrees = TileRelation.GetNeighboringTiles_270_Degrees_Y(neighborsAt0Degrees);
                    }
                    else
                    {
                        // If no rotation is allowed, adjust neighbors based on the current rotation
                        switch ((int)rotationY)
                        {
                            case 90:
                                neighbors_0_Degrees = TileRelation.GetNeighboringTiles_90_Degrees_Y(neighborsAt0Degrees);
                                break;
                            case 180:
                                neighbors_0_Degrees = TileRelation.GetNeighboringTiles_180_Degrees_Y(neighborsAt0Degrees);
                                break;
                            case 270:
                                neighbors_0_Degrees = TileRelation.GetNeighboringTiles_270_Degrees_Y(neighborsAt0Degrees);
                                break;
                        }
                    }

                    // Create a neighbor array to loop through rotations
                    MAPGrid_PlacedTile[][] neighborArrays;
                    if (anyRotationIsEnabledForAtLeastOneRule)
                    {
                        neighborArrays = new MAPGrid_PlacedTile[][] { neighbors_0_Degrees, neighbors_90_Degrees, neighbors_180_Degrees, neighbors_270_Degrees };
                    }
                    else
                    {
                        neighborArrays = new MAPGrid_PlacedTile[][] { neighbors_0_Degrees };
                    }

                    CompoundRule currentCompoundRule;
                    TileRelation currentRelationRule;
                    MAPGrid_PlacedTile currentNeighbor;
                    MAPGrid_TileDefinition currentNeighborDefinition;
                    RuleTileLayer thisTileAffectedByTheseLayers = theTileToSolve.GetAffectedRuleTileLayers(theTilesetPalette);

                    for (int currentNeighborArrayIndex = 0; currentNeighborArrayIndex < neighborArrays.Length; currentNeighborArrayIndex++)
                    {
                        // Iterate through the neighbor arrays (rotations)
                        for (int compoundRuleIndex = 0; compoundRuleIndex < compoundRules.Count; compoundRuleIndex++)
                        {
                            currentCompoundRule = compoundRules[compoundRuleIndex];

                            bool rulesPassed = true;

                            // For every rule this tile has
                            for (int currentRuleIndex = 0; currentRuleIndex < currentCompoundRule.relationRules.Count; currentRuleIndex++)
                            {
                                currentRelationRule = currentCompoundRule.relationRules[currentRuleIndex];

                                // Get the current neighbor based on the rule
                                currentNeighbor = neighborArrays[currentNeighborArrayIndex][(int)currentRelationRule.neighbor];
                                currentNeighborDefinition = currentNeighbor?.GetTileDefinition(theTilesetPalette);

                                // If neighbor is null, treat it as empty
                                if (currentNeighbor == null || !theTilesetPalette.CheckTilesetsShouldInteract(theTileToSolve.indexOfTileset, currentNeighbor.indexOfTileset))
                                {
                                    currentNeighbor = MAPGrid_PlacedTile.blankTile;
                                    currentNeighbor.isFull = false;
                                }


                                if (currentRelationRule.checkTileLayers) // Advanced rule check
                                {
                                    bool isNeighborInCorrectLayer = currentNeighbor.isFull && currentNeighborDefinition != null && DoesTileLayerShareFlag(currentRelationRule.tileLayer, currentNeighbor.GetRuleTileLayer(theTilesetPalette));

                                    if ((currentRelationRule.requiredNeighborState == TileRelation.NeighborState.Exists && isNeighborInCorrectLayer) || (currentRelationRule.requiredNeighborState == TileRelation.NeighborState.Does_Not_Exist && !isNeighborInCorrectLayer))
                                    {
                                        rulesPassed = true;
                                    }
                                    else
                                    {
                                        rulesPassed = false;
                                        break;
                                    }
                                }
                                else // Simple rule check
                                {
                                    bool isThisTileAffectedByCurrentNeighbor = currentNeighborDefinition != null && DoesTileLayerShareFlag(thisTileAffectedByTheseLayers, currentNeighbor.GetRuleTileLayer(theTilesetPalette));

                                    if (!isThisTileAffectedByCurrentNeighbor)
                                    {
                                        currentNeighbor = MAPGrid_PlacedTile.blankTile;
                                        currentNeighbor.isFull = false;
                                    }

                                    if (currentNeighbor.isFull.ToInt() != (int)currentRelationRule.requiredNeighborState)
                                    {
                                        rulesPassed = false;
                                        break;
                                    }
                                }
                            }

                            // If the rules passed for this rotation, set the rotationThatSucceeded and return true
                            if (rulesPassed)
                            {
                                switch (currentNeighborArrayIndex)
                                {
                                    case 1: rotationThatSucceeded.y = 90f; break;
                                    case 2: rotationThatSucceeded.y = 180f; break;
                                    case 3: rotationThatSucceeded.y = 270f; break;
                                }
                                return true;
                            }
                        }
                    }
                    // If no rotation passed, return false
                    return false;
                }
            }

            [System.Serializable]
            public class TileRelation
            {
                public enum Neighbor
                {
                    // Above the tile, starting at the top left corner (viewing top down)
                    Top_Zero,
                    Top_One,
                    Top_Two,
                    Top_Three,
                    Top_Four,
                    Top_Five,
                    Top_Six,
                    Top_Seven,
                    Top_Eight,

                    // Same level as the tile, same order.
                    Middle_Zero,
                    Middle_One,
                    Middle_Two,
                    Middle_Three,
                    Middle_Four, // - the tile itself. Keeping it for easier code consistency
                    Middle_Five,
                    Middle_Six,
                    Middle_Seven,
                    Middle_Eight,

                    // Below the tile, still same order.
                    Bottom_Zero,
                    Bottom_One,
                    Bottom_Two,
                    Bottom_Three,
                    Bottom_Four,
                    Bottom_Five,
                    Bottom_Six,
                    Bottom_Seven,
                    Bottom_Eight,
                }

                #region DEFINITION OF TILE NEIGHBORING POSITIONS
                public static MAPGrid_PlacedTile[] GetNeighboringTiles_0_Degrees_Y(MAPGrid_Tilemap thisTilemap, MAPGrid_PlacedTile centerTile)
                {
                    MAPGrid_PlacedTile[] reusableNeighborArray_0 = new MAPGrid_PlacedTile[27];

                    if (centerTile.neighboringTiles == null)
                    {
                        centerTile.CalculateNeighboringTiles(thisTilemap);
                    }

                    // Top Layer
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[0], out reusableNeighborArray_0[0]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[1], out reusableNeighborArray_0[1]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[2], out reusableNeighborArray_0[2]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[3], out reusableNeighborArray_0[3]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[4], out reusableNeighborArray_0[4]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[5], out reusableNeighborArray_0[5]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[6], out reusableNeighborArray_0[6]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[7], out reusableNeighborArray_0[7]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[8], out reusableNeighborArray_0[8]);

                    // Middle Layer
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[9], out reusableNeighborArray_0[9]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[10], out reusableNeighborArray_0[10]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[11], out reusableNeighborArray_0[11]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[12], out reusableNeighborArray_0[12]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[13], out reusableNeighborArray_0[13]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[14], out reusableNeighborArray_0[14]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[15], out reusableNeighborArray_0[15]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[16], out reusableNeighborArray_0[16]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[17], out reusableNeighborArray_0[17]);

                    // Bottom Layer
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[18], out reusableNeighborArray_0[18]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[19], out reusableNeighborArray_0[19]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[20], out reusableNeighborArray_0[20]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[21], out reusableNeighborArray_0[21]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[22], out reusableNeighborArray_0[22]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[23], out reusableNeighborArray_0[23]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[24], out reusableNeighborArray_0[24]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[25], out reusableNeighborArray_0[25]);
                    thisTilemap.TryGetTileByIndex(centerTile.neighboringTiles[26], out reusableNeighborArray_0[26]);

                    return reusableNeighborArray_0;
                }
                public static MAPGrid_PlacedTile[] GetNeighboringTiles_90_Degrees_Y(MAPGrid_PlacedTile[] neighborsAt0Degrees)
                {
                    MAPGrid_PlacedTile[] reusableNeighborArray_90 = new MAPGrid_PlacedTile[27];

                    // Top Layer
                    reusableNeighborArray_90[0] = neighborsAt0Degrees[2];
                    reusableNeighborArray_90[1] = neighborsAt0Degrees[5];
                    reusableNeighborArray_90[2] = neighborsAt0Degrees[8];
                    reusableNeighborArray_90[3] = neighborsAt0Degrees[1];
                    reusableNeighborArray_90[4] = neighborsAt0Degrees[4];
                    reusableNeighborArray_90[5] = neighborsAt0Degrees[7];
                    reusableNeighborArray_90[6] = neighborsAt0Degrees[0];
                    reusableNeighborArray_90[7] = neighborsAt0Degrees[3];
                    reusableNeighborArray_90[8] = neighborsAt0Degrees[6];

                    // Middle Layer
                    reusableNeighborArray_90[9] = neighborsAt0Degrees[11];
                    reusableNeighborArray_90[10] = neighborsAt0Degrees[14];
                    reusableNeighborArray_90[11] = neighborsAt0Degrees[17];
                    reusableNeighborArray_90[12] = neighborsAt0Degrees[10];
                    reusableNeighborArray_90[13] = neighborsAt0Degrees[13];
                    reusableNeighborArray_90[14] = neighborsAt0Degrees[16];
                    reusableNeighborArray_90[15] = neighborsAt0Degrees[9];
                    reusableNeighborArray_90[16] = neighborsAt0Degrees[12];
                    reusableNeighborArray_90[17] = neighborsAt0Degrees[15];

                    // Bottom Layer
                    reusableNeighborArray_90[18] = neighborsAt0Degrees[20];
                    reusableNeighborArray_90[19] = neighborsAt0Degrees[23];
                    reusableNeighborArray_90[20] = neighborsAt0Degrees[26];
                    reusableNeighborArray_90[21] = neighborsAt0Degrees[19];
                    reusableNeighborArray_90[22] = neighborsAt0Degrees[22];
                    reusableNeighborArray_90[23] = neighborsAt0Degrees[25];
                    reusableNeighborArray_90[24] = neighborsAt0Degrees[18];
                    reusableNeighborArray_90[25] = neighborsAt0Degrees[21];
                    reusableNeighborArray_90[26] = neighborsAt0Degrees[24];

                    return reusableNeighborArray_90;
                }
                public static MAPGrid_PlacedTile[] GetNeighboringTiles_180_Degrees_Y(MAPGrid_PlacedTile[] neighborsAt0Degrees)
                {
                    MAPGrid_PlacedTile[] reusableNeighborArray_180 = new MAPGrid_PlacedTile[27];

                    // Top Layer
                    reusableNeighborArray_180[0] = neighborsAt0Degrees[8];
                    reusableNeighborArray_180[1] = neighborsAt0Degrees[7];
                    reusableNeighborArray_180[2] = neighborsAt0Degrees[6];
                    reusableNeighborArray_180[3] = neighborsAt0Degrees[5];
                    reusableNeighborArray_180[4] = neighborsAt0Degrees[4];
                    reusableNeighborArray_180[5] = neighborsAt0Degrees[3];
                    reusableNeighborArray_180[6] = neighborsAt0Degrees[2];
                    reusableNeighborArray_180[7] = neighborsAt0Degrees[1];
                    reusableNeighborArray_180[8] = neighborsAt0Degrees[0];

                    // Middle Layer
                    reusableNeighborArray_180[9] = neighborsAt0Degrees[17];
                    reusableNeighborArray_180[10] = neighborsAt0Degrees[16];
                    reusableNeighborArray_180[11] = neighborsAt0Degrees[15];
                    reusableNeighborArray_180[12] = neighborsAt0Degrees[14];
                    reusableNeighborArray_180[13] = neighborsAt0Degrees[13];
                    reusableNeighborArray_180[14] = neighborsAt0Degrees[12];
                    reusableNeighborArray_180[15] = neighborsAt0Degrees[11];
                    reusableNeighborArray_180[16] = neighborsAt0Degrees[10];
                    reusableNeighborArray_180[17] = neighborsAt0Degrees[9];

                    // Bottom Layer
                    reusableNeighborArray_180[18] = neighborsAt0Degrees[26];
                    reusableNeighborArray_180[19] = neighborsAt0Degrees[25];
                    reusableNeighborArray_180[20] = neighborsAt0Degrees[24];
                    reusableNeighborArray_180[21] = neighborsAt0Degrees[23];
                    reusableNeighborArray_180[22] = neighborsAt0Degrees[22];
                    reusableNeighborArray_180[23] = neighborsAt0Degrees[21];
                    reusableNeighborArray_180[24] = neighborsAt0Degrees[20];
                    reusableNeighborArray_180[25] = neighborsAt0Degrees[19];
                    reusableNeighborArray_180[26] = neighborsAt0Degrees[18];

                    return reusableNeighborArray_180;
                }
                public static MAPGrid_PlacedTile[] GetNeighboringTiles_270_Degrees_Y(MAPGrid_PlacedTile[] neighborsAt0Degrees)
                {
                    MAPGrid_PlacedTile[] reusableNeighborArray_270 = new MAPGrid_PlacedTile[27];

                    // Top Layer
                    reusableNeighborArray_270[0] = neighborsAt0Degrees[6];
                    reusableNeighborArray_270[1] = neighborsAt0Degrees[3];
                    reusableNeighborArray_270[2] = neighborsAt0Degrees[0];
                    reusableNeighborArray_270[3] = neighborsAt0Degrees[7];
                    reusableNeighborArray_270[4] = neighborsAt0Degrees[4];
                    reusableNeighborArray_270[5] = neighborsAt0Degrees[1];
                    reusableNeighborArray_270[6] = neighborsAt0Degrees[8];
                    reusableNeighborArray_270[7] = neighborsAt0Degrees[5];
                    reusableNeighborArray_270[8] = neighborsAt0Degrees[2];

                    // Middle Layer
                    reusableNeighborArray_270[9] = neighborsAt0Degrees[15];
                    reusableNeighborArray_270[10] = neighborsAt0Degrees[12];
                    reusableNeighborArray_270[11] = neighborsAt0Degrees[9];
                    reusableNeighborArray_270[12] = neighborsAt0Degrees[16];
                    reusableNeighborArray_270[13] = neighborsAt0Degrees[13];
                    reusableNeighborArray_270[14] = neighborsAt0Degrees[10];
                    reusableNeighborArray_270[15] = neighborsAt0Degrees[17];
                    reusableNeighborArray_270[16] = neighborsAt0Degrees[14];
                    reusableNeighborArray_270[17] = neighborsAt0Degrees[11];

                    // Bottom Layer
                    reusableNeighborArray_270[18] = neighborsAt0Degrees[24];
                    reusableNeighborArray_270[19] = neighborsAt0Degrees[21];
                    reusableNeighborArray_270[20] = neighborsAt0Degrees[18];
                    reusableNeighborArray_270[21] = neighborsAt0Degrees[25];
                    reusableNeighborArray_270[22] = neighborsAt0Degrees[22];
                    reusableNeighborArray_270[23] = neighborsAt0Degrees[19];
                    reusableNeighborArray_270[24] = neighborsAt0Degrees[26];
                    reusableNeighborArray_270[25] = neighborsAt0Degrees[23];
                    reusableNeighborArray_270[26] = neighborsAt0Degrees[20];

                    return reusableNeighborArray_270;
                }
                #endregion

                public enum NeighborState
                {
                    Does_Not_Exist,
                    Exists
                }

                public TileRelation CopySelf()
                {
                    TileRelation copySelf = new TileRelation();

                    copySelf.neighbor = neighbor;
                    copySelf.requiredNeighborState = requiredNeighborState;
                    copySelf.checkTileLayers = checkTileLayers;
                    copySelf.tileLayer = tileLayer;

                    return copySelf;
                }

                [SerializeField]
                public Neighbor neighbor;
                [SerializeField]
                public NeighborState requiredNeighborState;

                //Advanced
                [SerializeField]
                public bool checkTileLayers = false;
                [SerializeField]
                public RuleTileLayer tileLayer;
            }
        }
    }
}