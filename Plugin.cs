using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace PointEditor
{
    [BepInPlugin("com.pointeditor.mod", "PointEditor", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;
        public static string SaveDir;

        // ── Горячие клавиши ──────────────────────────────────────────────────
        public static ConfigEntry<KeyboardShortcut> KeyToggle;
        public static ConfigEntry<KeyboardShortcut> KeyAdd;
        public static ConfigEntry<KeyboardShortcut> KeyDelete;
        public static ConfigEntry<KeyboardShortcut> KeyAddSub;
        public static ConfigEntry<KeyboardShortcut> KeySubMenu;
        public static ConfigEntry<KeyboardShortcut> KeyDeleteSub;

        private void Awake()
        {
            Log = Logger;

            string pluginsDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            SaveDir = Path.Combine(pluginsDir, "PointEditor");
            Directory.CreateDirectory(SaveDir);

            KeyToggle = Config.Bind("Hotkeys", "Toggle",
                new KeyboardShortcut(KeyCode.F6),
                "Показать / скрыть сферы точек и саб-точек");

            KeyAdd = Config.Bind("Hotkeys", "AddPoint",
                new KeyboardShortcut(KeyCode.F7),
                "Добавить ОСНОВНУЮ точку на позиции игрока");

            KeyDelete = Config.Bind("Hotkeys", "DeletePoint",
                new KeyboardShortcut(KeyCode.F8),
                "Удалить ближайшую ОСНОВНУЮ точку (< 5м) — удаляет и её саб-точки");

            KeyAddSub = Config.Bind("Hotkeys", "AddSubPoint",
                new KeyboardShortcut(KeyCode.F9),
                "Добавить САБ-ТОЧКУ (привязывается к ближайшей основной в 50м)");

            KeySubMenu = Config.Bind("Hotkeys", "SubPointMenu",
                new KeyboardShortcut(KeyCode.F10),
                "Открыть / закрыть меню саб-точек ближайшей основной точки");

            KeyDeleteSub = Config.Bind("Hotkeys", "DeleteSubPoint",
                new KeyboardShortcut(KeyCode.F11),
                "Удалить ближайшую САБ-ТОЧКУ (< 5м)");

            gameObject.AddComponent<PointEditorBehaviour>();

            // Harmony-патч: перехват WorldInteractiveObject.Interact() для записи объектов
            var harmony = new Harmony("com.pointeditor.mod");
            WIOPatch.TryPatch(harmony);

            Log.LogInfo($"[PointEditor] Loaded!");
            Log.LogInfo($"[PointEditor] F6=скрыть  F7=точка  F8=удалить точку  F9=саб  F10=меню саб  F11=удалить саб");
            Log.LogInfo($"[PointEditor] Данные: {SaveDir}");
        }
    }
}
