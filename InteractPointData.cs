using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace PointEditor
{
    /// <summary>
    /// Точка взаимодействия — место в мире где бот должен подойти и
    /// взаимодействовать с объектом (рубильник, дверь, кнопка и т.п.)
    /// Сохраняется в {mapId}_interact.json
    /// </summary>
    public class InteractPointData
    {
        [JsonProperty("id")]            public string Id           { get; set; }
        [JsonProperty("map")]           public string Map          { get; set; }
        /// <summary>Название объекта взаимодействия (для лога/отображения).</summary>
        [JsonProperty("description")]   public string Description  { get; set; } = "";
        [JsonProperty("x")]             public float  X            { get; set; }
        [JsonProperty("y")]             public float  Y            { get; set; }
        [JsonProperty("z")]             public float  Z            { get; set; }
        /// <summary>Радиус поиска WorldInteractiveObject от позиции точки (в метрах).</summary>
        [JsonProperty("search_radius")] public float  SearchRadius { get; set; } = 3f;
        /// <summary>
        /// true  = только первый бот взаимодействует за рейд (рубильник, кнопка).
        /// false = каждый проходящий бот взаимодействует заново.
        /// </summary>
        [JsonProperty("one_shot")]      public bool   OneShot      { get; set; } = true;
        /// <summary>
        /// Имя GameObject-а целевого объекта (записывается через WIOPatch когда
        /// игрок сам взаимодействует с объектом и нажимает «Привязать»).
        /// Если задано — боты ищут объект по имени (точно), иначе — по сфере.
        /// </summary>
        [JsonProperty("target_name")]   public string TargetName   { get; set; } = "";

        [JsonIgnore] public Vector3    Position  => new Vector3(X, Y, Z);
        [JsonIgnore] public bool       OnNavMesh { get; set; }
        [JsonIgnore] public GameObject Sphere    { get; set; }
        [JsonIgnore] public BillboardLabel Label { get; set; }
    }

    public static class InteractPointDatabase
    {
        public static string FilePath(string mapId) =>
            Path.Combine(Plugin.SaveDir, mapId + "_interact.json");

        public static List<InteractPointData> Load(string mapId)
        {
            string path = FilePath(mapId);
            if (!File.Exists(path)) return new List<InteractPointData>();
            try
            {
                var list = JsonConvert.DeserializeObject<List<InteractPointData>>(File.ReadAllText(path))
                           ?? new List<InteractPointData>();
                foreach (var p in list)
                {
                    NavMeshHit hit;
                    p.OnNavMesh = NavMesh.SamplePosition(p.Position, out hit, 3f, NavMesh.AllAreas);
                }
                Plugin.Log.LogInfo($"[PointEditor] Взаимодействия: загружено {list.Count} для '{mapId}'");
                return list;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка загрузки взаимодействий: {ex.Message}");
                return new List<InteractPointData>();
            }
        }

        public static void Save(string mapId, List<InteractPointData> points)
        {
            string path = FilePath(mapId);
            try
            {
                File.WriteAllText(path, JsonConvert.SerializeObject(points, Formatting.Indented));
                Plugin.Log.LogInfo($"[PointEditor] Взаимодействия: сохранено {points.Count} → {path}");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[PointEditor] Ошибка сохранения взаимодействий: {ex.Message}");
            }
        }
    }
}
