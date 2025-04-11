using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MightyAndPowerfulGames;

namespace MightyAndPowerfulGames
{
    namespace MAPGrid
    {
        [CreateAssetMenu(fileName = "New ProcGen Config (currenty unusable)", menuName = "MAPGrid/Procedural/ProcGen Config (currently unusable)")]
        public class MAPGrid_ProceduralGenerationConfig_ScriptableObject : ScriptableObject
        {
            [System.Serializable]
            public struct RandomizerGate
            {
                public bool isEnabled;

                public enum RandomType { None, PercentChance, Noise }
                public RandomType type;

                public int percentChance;
                public enum NoiseType { Perlin }

                public NoiseType noiseType;
                public Vector3 noiseScale;
                public Vector3 noiseOffset;
                public float noiseThreshold;

                public RandomizerGate(RandomType newRandomType, int newPercentChance, NoiseType newNoiseType, float newNoiseThreshold, Vector3 newNoiseScale, Vector3 newNoiseOffset)
                {
                    percentChance = newPercentChance;
                    noiseType = newNoiseType;
                    noiseScale = newNoiseScale;
                    noiseOffset = newNoiseOffset;
                    noiseThreshold = newNoiseThreshold;
                    type = newRandomType;
                    isEnabled = true;
                }

                public RandomizerGate(int newPercentChance)
                {
                    percentChance = newPercentChance;
                    noiseType = NoiseType.Perlin;
                    noiseScale = Vector3.zero;
                    noiseOffset = Vector3.zero;
                    noiseThreshold = 0f;
                    type = RandomType.PercentChance;
                    isEnabled = true;
                }

                public RandomizerGate(NoiseType newNoiseType, float newNoiseThreshold, Vector3 newNoiseScale, Vector3 newNoiseOffset)
                {
                    percentChance = 100;
                    noiseType = newNoiseType;
                    noiseScale = newNoiseScale;
                    noiseOffset = newNoiseOffset;
                    noiseThreshold = newNoiseThreshold;
                    type = RandomType.Noise;
                    isEnabled = true;
                }

                public bool DoesPass(Vector3 perlinPosition)
                {
                    if (type == RandomType.None || !isEnabled)
                    {
                        return true;
                    }
                    else if (type == RandomType.PercentChance)
                    {
                        return (UnityEngine.Random.value * 100f) <= percentChance;
                    }
                    else if (type == RandomType.Noise)
                    {
                        perlinPosition = Vector3.Scale(perlinPosition, noiseScale * 0.1f) + noiseOffset;
                        return RNGGods.GetPerlinNoise3D(perlinPosition.x, perlinPosition.y, perlinPosition.z) <= (noiseThreshold * 2f) - 1f;
                    }

                    return false;
                }
            }

            public RandomizerGate[] randomizerGates = new RandomizerGate[0];
        }
    }
}