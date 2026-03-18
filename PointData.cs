using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace PointEditor
{
    /// <summary>
    /// Одна точка — JSON-формат совместим с LifePMC QuestPoint (те же lowercase ключи).
    /// </summary>
    public class PointData
    {
        [JsonProperty("id")]        public string Id       { get; set; }
        [JsonProperty("map")]       public string Map      { get; set; }
        [JsonProperty("quest_name")] public string QuestName { get; set; } = "Custom";
        [JsonProperty("zone_name")]  public string ZoneName  { get; set; } = "Custom";
        [JsonProperty("x")]         public float  X        { get; set; }
        [JsonProperty("y")]         public float  Y        { get; set; }
        [JsonProperty("z")]         public float  Z        { get; set; }

        /// <summary>Время ожидания в секундах. 0 = глобальный конфиг LifePMC.</summary>
        [JsonProperty("wait_time")] public float  WaitTime { get; set; } = 0f;

        [JsonIgnore] public Vector3 Position => new Vector3(X, Y, Z);
        [JsonIgnore] public bool    OnNavMesh { get; set; }
        [JsonIgnore] public GameObject Sphere { get; set; }
        [JsonIgnore] public BillboardLabel Label { get; set; }
    }

    public static class PointDatabase
    {
        private const float NavCheckRadius = 3f;

        public static List<PointData> Load(string mapId)
        {
            string path = FilePath(mapId);
            if (!File.Exists(path))
                return new List<PointData>();

            try
            {
                var list = JsonConvert.DeserializeObject<List<PointData>>(File.ReadAllText(path))
                           ?? new List<PointData>();

                foreach (var p in list)
                    p.OnNavMesh = IsOnNavMesh(p.Position);

                Plugin.Log.LogInfo($"[PointEditor] Загружено {list.Count} точек для '{mapId}'");
                return list;
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка загрузки {path}: {ex.Message}");
                return new List<PointData>();
            }
        }

        public static void Save(string mapId, List<PointData> points)
        {
            string path = FilePath(mapId);
            try
            {
                File.WriteAllText(path, JsonConvert.SerializeObject(points, Formatting.Indented));
                Plugin.Log.LogInfo($"[PointEditor] Сохранено {points.Count} точек → {path}");
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка сохранения: {ex.Message}");
            }
        }

        public static string FilePath(string mapId) =>
            Path.Combine(Plugin.SaveDir, mapId + ".json");

        public static bool IsOnNavMesh(Vector3 pos)
        {
            NavMeshHit hit;
            return NavMesh.SamplePosition(pos, out hit, NavCheckRadius, NavMesh.AllAreas);
        }
    }
}
