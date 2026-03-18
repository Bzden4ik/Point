using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PointEditor
{
    public class RouteWaypoint
    {
        [JsonProperty("x")]         public float X        { get; set; }
        [JsonProperty("y")]         public float Y        { get; set; }
        [JsonProperty("z")]         public float Z        { get; set; }
        /// <summary>Секунды ожидания на этом waypoint-е. 0 = без паузы.</summary>
        [JsonProperty("wait_time")] public float WaitTime { get; set; } = 0f;
        [JsonIgnore] public Vector3 Position => new Vector3(X, Y, Z);
    }

    public class DoorAction
    {
        [JsonProperty("x")]      public float  X      { get; set; }
        [JsonProperty("y")]      public float  Y      { get; set; }
        [JsonProperty("z")]      public float  Z      { get; set; }
        /// <summary>"open" — дверь была открыта в этой точке маршрута.</summary>
        [JsonProperty("action")] public string Action { get; set; }
        [JsonIgnore] public Vector3 Position => new Vector3(X, Y, Z);
    }

    public class RouteData
    {
        [JsonProperty("id")]           public string Id          { get; set; }
        [JsonProperty("point_id")]     public string PointId     { get; set; }
        [JsonProperty("map")]          public string Map         { get; set; }
        [JsonProperty("name")]         public string Name        { get; set; }
        [JsonProperty("waypoints")]    public List<RouteWaypoint> Waypoints   { get; set; } = new List<RouteWaypoint>();
        [JsonProperty("door_actions")] public List<DoorAction>   DoorActions  { get; set; } = new List<DoorAction>();
    }

    public static class RouteDatabase
    {
        private static string FilePath(string mapId) =>
            Path.Combine(Plugin.SaveDir, mapId + "_routes.json");

        public static List<RouteData> Load(string mapId)
        {
            string path = FilePath(mapId);
            if (!File.Exists(path)) return new List<RouteData>();
            try
            {
                var list = JsonConvert.DeserializeObject<List<RouteData>>(File.ReadAllText(path));
                Plugin.Log.LogInfo($"[PointEditor] Маршруты: загружено {list?.Count ?? 0} для '{mapId}'");
                return list ?? new List<RouteData>();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка загрузки маршрутов {path}: {ex.Message}");
                return new List<RouteData>();
            }
        }

        public static void Save(string mapId, List<RouteData> routes)
        {
            string path = FilePath(mapId);
            try
            {
                File.WriteAllText(path, JsonConvert.SerializeObject(routes, Formatting.Indented));
                Plugin.Log.LogInfo($"[PointEditor] Маршруты: сохранено {routes.Count} → {path}");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка сохранения маршрутов: {ex.Message}");
            }
        }

        public static List<RouteData> GetRoutesForPoint(string mapId, string pointId)
        {
            var all = Load(mapId);
            return all.FindAll(r =>
                string.Equals(r.PointId, pointId, StringComparison.OrdinalIgnoreCase));
        }
    }
}
