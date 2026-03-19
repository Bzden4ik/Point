using Comfort.Common;
using EFT;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace PointEditor
{
    /// <summary>
    /// Harmony-патч на Interact() всех подклассов WorldInteractiveObject.
    /// Когда ИГРОК (не бот) взаимодействует с объектом — записывает имя
    /// GameObject-а в <see cref="LastCapture"/>. Эти данные привязываются
    /// к точке взаимодействия, чтобы боты находили объект точно.
    /// </summary>
    public static class WIOPatch
    {
        // ── Данные последнего взаимодействия ─────────────────────────────────
        public class CaptureInfo
        {
            public string  GoName   { get; set; }   // GameObject.name — используется ботами
            public string  CompName { get; set; }   // тип компонента (для информации)
            public Vector3 Position { get; set; }   // позиция объекта
            public float   Time     { get; set; }   // UnityEngine.Time.time
        }

        public static CaptureInfo LastCapture { get; private set; }

        private static bool _patched = false;

        // ── Применить патч ───────────────────────────────────────────────────
        public static void TryPatch(Harmony harmony)
        {
            if (_patched) return;
            try
            {
                var asm = typeof(GameWorld).Assembly;

                // Находим базовый класс WorldInteractiveObject
                Type wioType = asm.GetTypes()
                                  .FirstOrDefault(t => t.Name == "WorldInteractiveObject");

                if (wioType == null)
                {
                    Plugin.Log.LogWarning("[WIOPatch] WorldInteractiveObject не найден");
                    return;
                }

                var postfix = typeof(WIOPatch).GetMethod(
                    nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic);

                int patchCount = 0;

                // Патчим КАЖДЫЙ тип который наследует WIO и переопределяет Interact().
                // Switch.Interact() — override, поэтому базовый класс не поможет!
                foreach (var type in asm.GetTypes())
                {
                    if (!wioType.IsAssignableFrom(type)) continue;

                    // DeclaredOnly = только собственный override, не унаследованный
                    var overrideMethod = type.GetMethod("Interact",
                        BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                    if (overrideMethod == null) continue;

                    try
                    {
                        harmony.Patch(overrideMethod, postfix: new HarmonyMethod(postfix));
                        Plugin.Log.LogInfo($"[WIOPatch] Патч: {type.Name}.Interact");
                        patchCount++;
                    }
                    catch (Exception ex)
                    {
                        Plugin.Log.LogWarning($"[WIOPatch] Не удалось {type.Name}.Interact: {ex.Message}");
                    }
                }

                if (patchCount == 0)
                {
                    Plugin.Log.LogWarning("[WIOPatch] Ни один override Interact не найден!");
                }
                else
                {
                    Plugin.Log.LogInfo($"[WIOPatch] Итого патчей: {patchCount}");
                    _patched = true;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[WIOPatch] Ошибка: {ex.Message}");
            }
        }

        // ── Постфикс: вызывается после КАЖДОГО вызова Interact() любого WIO-объекта ─
        private static void Postfix(object __instance)
        {
            try
            {
                // Диагностика — всегда
                string typeName = __instance?.GetType()?.Name ?? "null";
                string goName   = (__instance is MonoBehaviour mbD)
                    ? mbD.gameObject.name : "?";
                Plugin.Log.LogInfo($"[WIOPatch] Postfix: type={typeName}  go={goName}");

                if (!(__instance is MonoBehaviour mb)) return;

                // Фильтр: только взаимодействие игрока (MainPlayer в 20м)
                var gw = Singleton<GameWorld>.Instance;
                if (gw?.MainPlayer == null) return;

                Vector3 wioPos = mb.transform.position;
                float   dist   = Vector3.Distance(gw.MainPlayer.Position, wioPos);
                Plugin.Log.LogInfo($"[WIOPatch]   dist={dist:F1}м  pos={wioPos}");
                if (dist > 20f) return;

                LastCapture = new CaptureInfo
                {
                    GoName   = mb.gameObject.name,
                    CompName = mb.GetType().Name,
                    Position = wioPos,
                    Time     = UnityEngine.Time.time,
                };

                Plugin.Log.LogInfo($"[WIOPatch] ✓ Записано: GO=[{LastCapture.GoName}]  " +
                                   $"comp={LastCapture.CompName}  pos={wioPos}");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"[WIOPatch] Postfix ошибка: {ex.Message}");
            }
        }
    }
}
