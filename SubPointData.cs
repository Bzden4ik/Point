using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace PointEditor
{
    /// <summary>
    /// Саб-точка навигации — прикреплена к родительской QuestPoint.
    /// Боты используют саб-точки для блуждания и лутания после прибытия на основную точку.
    /// Сохраняется в {mapId}_subpoints.json
    /// </summary>
    public class SubPointData
    {
        [JsonProperty("id")]         public string Id       { get; set; }
        /// <summary>Id родительской QuestPoint (custom_bigmap_1 и т.п.)</summary>
        [JsonProperty("parent_id")]  public string ParentId { get; set; }
        [JsonProperty("map")]        public string Map      { get; set; }
        [JsonProperty("x")]          public float  X        { get; set; }
        [JsonProperty("y")]          public float  Y        { get; set; }
        [JsonProperty("z")]          public float  Z        { get; set; }
        /// <summary>"pass" = просто пройти (лут-скан без остановки), "stay" = постоять wait_time секунд.</summary>
        [JsonProperty("type")]       public string Type     { get; set; } = "pass";
        /// <summary>Секунд ожидания. Актуально только для type="stay". 0 = конфиг LifePMC.</summary>
        [JsonProperty("wait_time")]  public float  WaitTime { get; set; } = 0f;

        [JsonIgnore] public Vector3    Position  => new Vector3(X, Y, Z);
        [JsonIgnore] public bool       OnNavMesh { get; set; }
        [JsonIgnore] public GameObject Sphere    { get; set; }
        [JsonIgnore] public BillboardLabel Label { get; set; }
    }

    public static class SubPointDatabase
    {
        public static string FilePath(string mapId) =>
            Path.Combine(Plugin.SaveDir, mapId + "_subpoints.json");

        public static List<SubPointData> Load(string mapId)
        {
            string path = FilePath(mapId);
            if (!File.Exists(path)) return new List<SubPointData>();
            try
            {
                var list = JsonConvert.DeserializeObject<List<SubPointData>>(File.ReadAllText(path))
                           ?? new List<SubPointData>();
                foreach (var s in list)
                {
                    NavMeshHit hit;
                    s.OnNavMesh = NavMesh.SamplePosition(s.Position, out hit, 3f, NavMesh.AllAreas);
                }
                Plugin.Log.LogInfo($"[PointEditor] Саб-точки: загружено {list.Count} для '{mapId}'");
                return list;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка загрузки саб-точек: {ex.Message}");
                return new List<SubPointData>();
            }
        }

        public static void Save(string mapId, List<SubPointData> subs)
        {
            string path = FilePath(mapId);
            try
            {
                File.WriteAllText(path, JsonConvert.SerializeObject(subs, Formatting.Indented));
                Plugin.Log.LogInfo($"[PointEditor] Саб-точки: сохранено {subs.Count} → {path}");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка сохранения саб-точек: {ex.Message}");
            }
        }
    }
}
