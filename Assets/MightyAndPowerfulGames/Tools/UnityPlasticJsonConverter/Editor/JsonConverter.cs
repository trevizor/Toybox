using UnityEngine;
using System;
using UnityEditor;
using Unity.Plastic.Newtonsoft.Json;
using Unity.Plastic.Newtonsoft.Json.Linq;

namespace MightyAndPowerfulGames
{
    public class PlasticNSJsonConverter_Color : JsonConverter<Color>
    {
        public override void WriteJson(JsonWriter writer, Color value, JsonSerializer serializer)
        {
            JObject obj = new JObject() { ["r"] = value.r, ["g"] = value.g, ["b"] = value.b, ["a"] = value.a };
            obj.WriteTo(writer);
        }
        public override Color ReadJson(JsonReader reader, Type objectType, Color existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            JObject obj = JObject.Load(reader);
            return new Color((float)obj.GetValue("r"), (float)obj.GetValue("g"), (float)obj.GetValue("b"), (float)obj.GetValue("a"));
        }
    }

    public class PlasticNSJsonConverter_Vector3 : JsonConverter<Vector3>
    {
        public override void WriteJson(JsonWriter writer, Vector3 value, JsonSerializer serializer)
        {
            JObject obj = new JObject()
            {
                ["x"] = value.x,
                ["y"] = value.y,
                ["z"] = value.z
            };
            obj.WriteTo(writer);
        }
        public override Vector3 ReadJson(JsonReader reader, Type objectType, Vector3 existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            JObject obj = JObject.Load(reader);
            return new Vector3((float)obj.GetValue("x"), (float)obj.GetValue("y"), (float)obj.GetValue("z"));
        }
    }

    public class PlasticNSJsonConverter_Vector3Int : JsonConverter<Vector3Int>
    {
        public override void WriteJson(JsonWriter writer, Vector3Int value, JsonSerializer serializer)
        {
            JObject obj = new JObject()
            {
                ["x"] = value.x,
                ["y"] = value.y,
                ["z"] = value.z
            };
            obj.WriteTo(writer);
        }
        public override Vector3Int ReadJson(JsonReader reader, Type objectType, Vector3Int existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            JObject obj = JObject.Load(reader);
            return new Vector3Int((int)obj.GetValue("x"), (int)obj.GetValue("y"), (int)obj.GetValue("z"));
        }
    }

    public static class PlasticNSJsonCustomSettings
    {
        public static void ConfigureJsonInternal()
        {
            JsonConvert.DefaultSettings = () =>
            {
                var settings = new JsonSerializerSettings();
            // Insert new converters here
            settings.Converters.Add(new PlasticNSJsonConverter_Color());
                settings.Converters.Add(new PlasticNSJsonConverter_Vector3());
                settings.Converters.Add(new PlasticNSJsonConverter_Vector3Int());

            //settings.Converters.Add(new JsonConverter_MAPGrid_PlacedTile());
            return settings;
            };
        }
    }
    // this must be inside an Editor/ folder
    public static class EditorPlasticNSJsonSettings
    {
        [InitializeOnLoadMethod]
        public static void ApplyCustomConverters()
        {
            PlasticNSJsonCustomSettings.ConfigureJsonInternal();
        }
    }
    public static class RuntimePlasticNSJsonSettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ApplyCustomConverters()
        {
            PlasticNSJsonCustomSettings.ConfigureJsonInternal();
        }
    }
}