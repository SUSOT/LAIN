using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Work.LCM._01_Scripts.Save
{
    public static class SaveSystem
    {
        private const string FileName = "savesystem.json";

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static void Save<T>(string key, T data)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("저장 키가 비어 있습니다.", nameof(key));

            Dictionary<string, JToken> saveData = LoadSaveFile();
            saveData[key] = data == null ? JValue.CreateNull() : JToken.FromObject(data);
            WriteSaveFile(saveData);
        }

        public static T Load<T>(string key, T defaultValue = default)
        {
            if (string.IsNullOrWhiteSpace(key))
                return defaultValue;

            Dictionary<string, JToken> saveData = LoadSaveFile();
            if (!saveData.TryGetValue(key, out JToken token) || token == null || token.Type == JTokenType.Null)
                return defaultValue;

            try
            {
                T data = token.ToObject<T>();
                return data == null ? defaultValue : data;
            }
            catch
            {
                return defaultValue;
            }
        }

        private static Dictionary<string, JToken> LoadSaveFile()
        {
            if (!File.Exists(FilePath))
                return new Dictionary<string, JToken>();

            try
            {
                string json = File.ReadAllText(FilePath);
                return JsonConvert.DeserializeObject<Dictionary<string, JToken>>(json)
                       ?? new Dictionary<string, JToken>();
            }
            catch
            {
                return new Dictionary<string, JToken>();
            }
        }

        private static void WriteSaveFile(Dictionary<string, JToken> saveData)
        {
            string directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            string json = JsonConvert.SerializeObject(saveData, Formatting.Indented);
            File.WriteAllText(FilePath, json);
        }
    }
}
