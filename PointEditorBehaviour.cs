using Comfort.Common;
using EFT;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PointEditor
{
    /// <summary>
    /// Редактор точек прямо в игре.
    ///
    ///   F6   — показать/скрыть сферы (основные + саб)
    ///   F7   — добавить ОСНОВНУЮ точку на позиции игрока
    ///   F8   — удалить ближайшую основную точку (&lt; 5м)
    ///   F9   — добавить САБ-ТОЧКУ (привязывается к ближайшей основной, &lt; 50м)
    ///   F10  — открыть/закрыть меню саб-точек
    ///   F11  — удалить ближайшую саб-точку (&lt; 5м)
    ///
    /// Tab / Shift+Tab — переключение полей во всех панелях ввода
    /// Enter            — подтвердить
    /// Escape           — отмена / закрыть меню
    /// </summary>
    public class PointEditorBehaviour : MonoBehaviour
    {
        // ── Состояние карты ──────────────────────────────────────────────────
        private bool   _visible      = true;
        private string _currentMapId = null;

        // ── Основные точки ───────────────────────────────────────────────────
        private List<PointData> _points    = new List<PointData>();
        private int             _nextIndex = 1;
        private PointData       _nearestPoint;
        private float           _nearestDist = float.MaxValue;

        // ── Саб-точки ────────────────────────────────────────────────────────
        private List<SubPointData> _subPoints    = new List<SubPointData>();
        private int                _nextSubIndex = 1;
        private SubPointData       _nearestSub;
        private float              _nearestSubDist = float.MaxValue;

        private const string SUB_PASS = "pass";
        private const string SUB_STAY = "stay";

        // ── Точки взаимодействия ─────────────────────────────────────────────
        private List<InteractPointData> _interactPoints     = new List<InteractPointData>();
        private int                     _nextInteractIndex  = 1;
        private InteractPointData       _nearestInteract;
        private float                   _nearestInteractDist = float.MaxValue;
        private int                     _menuInteractSelIdx  = -1;
        private Vector2                 _menuInteractScroll  = Vector2.zero;

        // ── Панель ввода: точка взаимодействия ──────────────────────────────
        private bool   _interactInputMode    = false;
        private string _interactInputDesc    = "";
        private string _interactInputRadius  = "3";
        private bool   _interactInputOneShot = true;

        // ── Ожидающая позиция (общая для обоих типов) ────────────────────────
        private Vector3 _pendingPos;
        private bool    _pendingOnNav;

        // ── Панель ввода: основная точка ─────────────────────────────────────
        private bool   _inputMode    = false;
        private string _inputName    = "";
        private string _inputWait    = "120";
        private int    _focusField   = 0;
        private bool   _focusRequest = false;

        // ── Панель ввода: саб-точка ──────────────────────────────────────────
        private bool      _subInputMode    = false;
        private string    _subInputType    = SUB_PASS;   // "pass" или "stay"
        private string    _subInputWait    = "0";
        private bool      _subInputFocus   = false;
        private PointData _subPendingParent = null;

        // ── Меню саб-точек / взаимодействий ─────────────────────────────────
        private bool               _menuMode        = false;
        private PointData          _menuParent      = null;
        private List<SubPointData> _menuSubs        = new List<SubPointData>();
        private int                _menuSelectedIdx = -1;
        private Vector2            _menuScroll      = Vector2.zero;

        private enum MenuTab { SubPoints, Interact }
        private MenuTab _menuTab = MenuTab.SubPoints;

        // ── GUI ──────────────────────────────────────────────────────────────
        private GUIStyle _labelStyle;
        private GUIStyle _helpStyle;
        private GUIStyle _inputStyle;
        private GUIStyle _inputLabel;
        private GUIStyle _btnStyle;
        private GUIStyle _btnSolidStyle;   // кнопки с окрашенным фоном (через GUI.backgroundColor)
        private GUIStyle _btnRedStyle;
        private GUIStyle _listItemStyle;
        private GUIStyle _listItemSelStyle;
        private GUIStyle _listItemLookedStyle;  // саб-точка под прицелом
        private bool     _stylesReady = false;

        private string _statusMsg   = "";
        private float  _statusUntil = -1f;

        // ── Прицел / взгляд ──────────────────────────────────────────────────
        private PointData    _lookedAtPoint;
        private SubPointData _lookedAtSub;
        private const float  LOOKAT_DOT  = 0.985f;   // ~10 градусов
        private const float  LOOKAT_DIST = 120f;

        // ── Материалы ────────────────────────────────────────────────────────
        private Material _matGreen;
        private Material _matRed;
        private Material _matYellow;
        private Material _matWhite;     // под прицелом (looked at)
        private Material _matCyan;         // sub "pass"
        private Material _matCyanNear;    // sub "pass" nearest / selected
        private Material _matPink;        // sub "stay"
        private Material _matPinkNear;    // sub "stay" nearest / selected
        private Material _matOrange;      // interact point
        private Material _matOrangeNear;  // interact point nearest / selected

        // ── Прицел: взаимодействие ───────────────────────────────────────────
        private InteractPointData _lookedAtInteract;

        private const float SPHERE_SCALE     = 0.5f;
        private const float SUB_SPHERE_SCALE = 0.32f;
        private const float DELETE_DIST      = 5f;
        private const float SUB_PARENT_DIST  = 50f;
        private const float LABEL_DIST       = 80f;

        // ═══════════════════════════════════════════════════════════════════════
        void Awake()
        {
            _matGreen    = MakeMat(new Color(0.1f, 1f,    0.2f,  0.9f));
            _matRed      = MakeMat(new Color(1f,   0.2f,  0.1f,  0.9f));
            _matYellow   = MakeMat(new Color(1f,   0.92f, 0.0f,  1f));
            _matWhite    = MakeMat(new Color(1f,   1f,    1f,    1f));
            _matCyan     = MakeMat(new Color(0.0f, 0.85f, 1f,    0.85f));
            _matCyanNear = MakeMat(new Color(1f,   0.7f,  0.0f,  1f));
            _matPink        = MakeMat(new Color(1f,   0.2f,  0.85f, 0.9f));
            _matPinkNear    = MakeMat(new Color(1f,   0.7f,  0.0f,  1f));
            _matOrange      = MakeMat(new Color(1f,   0.55f, 0.0f,  0.9f));
            _matOrangeNear  = MakeMat(new Color(1f,   0.82f, 0.2f,  1f));
        }

        // ═══════════════════════════════════════════════════════════════════════
        void Update()
        {
            var gw = Singleton<GameWorld>.Instance;
            if (gw == null || gw.MainPlayer == null)
            {
                if (_currentMapId != null) UnloadMap();
                return;
            }

            string mapId = gw.LocationId?.ToLower() ?? "";
            if (mapId != _currentMapId) LoadMap(mapId);

            bool anyPanel = _inputMode || _subInputMode || _menuMode || _interactInputMode;
            if (!anyPanel)
            {
                if (Plugin.KeyToggle.Value.IsDown())        Toggle();
                if (Plugin.KeyAdd.Value.IsDown())           StartAddPoint(gw.MainPlayer);
                if (Plugin.KeyDelete.Value.IsDown())        DeleteNearestPoint();
                if (Plugin.KeyAddSub.Value.IsDown())        StartAddSubPoint(gw.MainPlayer);
                if (Plugin.KeySubMenu.Value.IsDown())       ToggleSubMenu();
                if (Plugin.KeyDeleteSub.Value.IsDown())     DeleteNearestSub();
            }

            if (!_visible) return;

            Vector3 playerPos = gw.MainPlayer.Position;
            UpdateLookAt();

            // ── Ближайшая основная точка ─────────────────────────────────────
            _nearestPoint = null;
            _nearestDist  = float.MaxValue;
            foreach (var p in _points)
            {
                float d = Vector3.Distance(playerPos, p.Position);
                if (d < _nearestDist) { _nearestDist = d; _nearestPoint = p; }
            }

            // ── Ближайшая саб-точка ──────────────────────────────────────────
            _nearestSub     = null;
            _nearestSubDist = float.MaxValue;
            foreach (var s in _subPoints)
            {
                float d = Vector3.Distance(playerPos, s.Position);
                if (d < _nearestSubDist) { _nearestSubDist = d; _nearestSub = s; }
            }

            // ── Ближайшая точка взаимодействия ───────────────────────────────
            _nearestInteract     = null;
            _nearestInteractDist = float.MaxValue;
            foreach (var ip in _interactPoints)
            {
                float d = Vector3.Distance(playerPos, ip.Position);
                if (d < _nearestInteractDist) { _nearestInteractDist = d; _nearestInteract = ip; }
            }

            // ── Подсветка сфер основных точек ────────────────────────────────
            foreach (var p in _points)
            {
                if (p.Sphere == null) continue;
                var rend = p.Sphere.GetComponent<Renderer>();
                if (rend == null) continue;
                bool isLooked     = (p == _lookedAtPoint);
                bool isNearDelete = (p == _nearestPoint && _nearestDist < DELETE_DIST);
                bool isMenuParent = (_menuMode && _menuParent == p);
                rend.material = isLooked
                    ? _matWhite
                    : (isNearDelete || isMenuParent)
                        ? _matYellow
                        : (p.OnNavMesh ? _matGreen : _matRed);
            }

            // ── Подсветка сфер саб-точек ─────────────────────────────────────
            foreach (var s in _subPoints)
            {
                if (s.Sphere == null) continue;
                var rend = s.Sphere.GetComponent<Renderer>();
                if (rend == null) continue;
                bool isLooked  = (s == _lookedAtSub);
                bool isNearest = (s == _nearestSub && _nearestSubDist < DELETE_DIST);
                bool isMenuSel = (_menuMode && _menuSubs.Contains(s) &&
                                  _menuSelectedIdx >= 0 &&
                                  _menuSelectedIdx < _menuSubs.Count &&
                                  _menuSubs[_menuSelectedIdx] == s);
                bool isStay    = string.Equals(s.Type, SUB_STAY, StringComparison.OrdinalIgnoreCase);
                if (isLooked)
                    rend.material = _matWhite;
                else if (isMenuSel || isNearest)
                    rend.material = isStay ? _matPinkNear : _matCyanNear;
                else
                    rend.material = isStay ? _matPink : _matCyan;
            }

            // ── Подсветка сфер точек взаимодействия ─────────────────────────
            foreach (var ip in _interactPoints)
            {
                if (ip.Sphere == null) continue;
                var rend = ip.Sphere.GetComponent<Renderer>();
                if (rend == null) continue;
                bool isLooked  = (ip == _lookedAtInteract);
                bool isNearest = (ip == _nearestInteract && _nearestInteractDist < DELETE_DIST);
                rend.material = (isLooked || isNearest) ? _matOrangeNear : _matOrange;
            }

            // ── Лейблы основных точек ────────────────────────────────────────
            foreach (var p in _points)
            {
                if (p.Label == null) continue;
                float dist   = Vector3.Distance(playerPos, p.Position);
                bool inRange = dist <= LABEL_DIST;
                p.Label.Visible = inRange && _visible;
                if (inRange)
                {
                    int subCount = _subPoints.FindAll(s =>
                        string.Equals(s.ParentId, p.Id, StringComparison.OrdinalIgnoreCase)).Count;
                    string line1 = p.ZoneName;
                    string line2 = $"{dist:F1}м"
                                 + (p.WaitTime > 0 ? $"  {p.WaitTime:F0}s" : "")
                                 + (subCount > 0 ? $"  [{subCount} sub]" : "");
                    p.Label.SetText(line1 + "\n" + line2 + (p.OnNavMesh ? "" : "\n! NavMesh"));
                }
            }

            // ── Лейблы саб-точек ─────────────────────────────────────────────
            foreach (var s in _subPoints)
            {
                if (s.Label == null) continue;
                float dist   = Vector3.Distance(playerPos, s.Position);
                bool inRange = dist <= LABEL_DIST;
                s.Label.Visible = inRange && _visible;
                if (inRange)
                {
                    string parentName = FindParentName(s.ParentId);
                    bool   isStay     = string.Equals(s.Type, SUB_STAY, StringComparison.OrdinalIgnoreCase);
                    string typeIcon   = isStay ? "⏸" : "▶";
                    string waitStr    = (isStay && s.WaitTime > 0) ? $"  {s.WaitTime:F0}s" : "";
                    s.Label.SetText($"{typeIcon} ↳ {parentName}\n{dist:F1}м{waitStr}"
                                   + (s.OnNavMesh ? "" : "\n! NavMesh"));
                }
            }

            // ── Лейблы точек взаимодействия ──────────────────────────────────
            foreach (var ip in _interactPoints)
            {
                if (ip.Label == null) continue;
                float dist   = Vector3.Distance(playerPos, ip.Position);
                bool inRange = dist <= LABEL_DIST;
                ip.Label.Visible = inRange && _visible;
                if (inRange)
                {
                    string oneShotStr = ip.OneShot ? "  [1x]" : "  [N]";
                    string targetStr  = !string.IsNullOrEmpty(ip.TargetName)
                        ? $"\n⚡ {ip.TargetName}"
                        : "\n? не привязано";
                    ip.Label.SetText($"[!] {ip.Description}\n{dist:F1}м  r={ip.SearchRadius:F1}м{oneShotStr}{targetStr}"
                                   + (ip.OnNavMesh ? "" : "\n! NavMesh"));
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════════
        void OnGUI()
        {
            InitStyles();

            if (_inputMode)         { DrawPointInputPanel();   return; }
            if (_subInputMode)      { DrawSubInputPanel();     return; }
            if (_menuMode)          { DrawSubMenu();           return; }
            if (_interactInputMode) { DrawInteractInputPanel(); return; }

            if (!_visible) return;
            var gw = Singleton<GameWorld>.Instance;
            if (gw?.MainPlayer == null) return;

            // ── Панель подсказок (левый нижний угол) ─────────────────────────
            float bx = 10f, by = Screen.height - 180f;
            GUI.Box(new Rect(bx - 4, by - 4, 360f, 178f), "");

            string mapLine = _currentMapId != null
                ? $"Карта: {_currentMapId}  |  Точек: {_points.Count}  |  Саб: {_subPoints.Count}  |  Взаим: {_interactPoints.Count}"
                : "Вне рейда";
            GUI.Label(new Rect(bx, by,       340f, 20f), mapLine, _helpStyle);

            Vector3 pos = gw.MainPlayer.Position;
            string  nav = PointDatabase.IsOnNavMesh(pos) ? "NavMesh OK" : "вне NavMesh";
            GUI.Label(new Rect(bx, by + 20f, 340f, 20f),
                $"Поз: {pos.x:F1}, {pos.y:F1}, {pos.z:F1}  {nav}", _helpStyle);

            GUI.Label(new Rect(bx, by + 40f, 340f, 20f), "[F6] показать / скрыть", _helpStyle);
            GUI.Label(new Rect(bx, by + 58f, 340f, 20f), "[F7] добавить ОСНОВНУЮ точку", _helpStyle);

            if (_nearestPoint != null && _nearestDist < DELETE_DIST)
                GUI.Label(new Rect(bx, by + 76f, 340f, 20f),
                    $"[F8] удалить «{_nearestPoint.ZoneName}» ({_nearestDist:F1}м)", _helpStyle);
            else
                GUI.Label(new Rect(bx, by + 76f, 340f, 20f),
                    "[F8] удалить ближайшую точку (< 5м)", _helpStyle);

            // F9 — добавить саб
            PointData nearParent = FindNearestPointInRadius(gw.MainPlayer.Position, SUB_PARENT_DIST);
            if (nearParent != null)
                GUI.Label(new Rect(bx, by + 94f, 340f, 20f),
                    $"[F9] добавить САБ к «{nearParent.ZoneName}» ({Vector3.Distance(pos, nearParent.Position):F1}м)", _helpStyle);
            else
                GUI.Label(new Rect(bx, by + 94f, 340f, 20f),
                    $"[F9] добавить САБ-точку (нужна точка < {SUB_PARENT_DIST:F0}м)", _helpStyle);

            // F10 — меню саб-точек (приоритет: под прицелом > ближайшая)
            PointData menuHint = _lookedAtPoint ?? _nearestPoint;
            if (menuHint != null)
            {
                int subCnt = _subPoints.FindAll(s =>
                    string.Equals(s.ParentId, menuHint.Id, StringComparison.OrdinalIgnoreCase)).Count;
                string pfx = (_lookedAtPoint != null && _lookedAtPoint == menuHint) ? "[>] " : "";
                GUI.Label(new Rect(bx, by + 112f, 340f, 20f),
                    $"[F10] меню саб-точек {pfx}«{menuHint.ZoneName}» ({subCnt} шт.)", _helpStyle);
            }
            else
                GUI.Label(new Rect(bx, by + 112f, 340f, 20f), "[F10] меню саб-точек", _helpStyle);

            // F11 — удалить саб
            if (_nearestSub != null && _nearestSubDist < DELETE_DIST)
                GUI.Label(new Rect(bx, by + 130f, 340f, 20f),
                    $"[F11] удалить саб «↳{FindParentName(_nearestSub.ParentId)}» ({_nearestSubDist:F1}м)", _helpStyle);
            else
                GUI.Label(new Rect(bx, by + 130f, 340f, 20f),
                    "[F11] удалить ближайшую саб-точку (< 5м)", _helpStyle);

            // F10 — взаимодействия (подсказка)
            if (_interactPoints.Count > 0)
                GUI.Label(new Rect(bx, by + 148f, 340f, 20f),
                    $"[F10] → вкладка Взаимодействия ({_interactPoints.Count} шт.)", _helpStyle);
            else
                GUI.Label(new Rect(bx, by + 148f, 340f, 20f),
                    "[F10] → вкладка Взаимодействия (добавить рубильник и т.п.)", _helpStyle);

            if (Time.time < _statusUntil)
                GUI.Label(new Rect(bx, by - 26f, 420f, 22f), _statusMsg, _helpStyle);
        }

        // ── Меню саб-точек ────────────────────────────────────────────────────
        private void ToggleSubMenu()
        {
            _menuMode = !_menuMode;
            if (_menuMode) RefreshMenu();
        }

        private void RefreshMenu()
        {
            // Если нет выбранного родителя, берём ближайшую точку
            if (_menuParent == null) _menuParent = _nearestPoint;
            _menuSelectedIdx = -1;
            _menuScroll      = Vector2.zero;
            _menuSubs        = _menuParent != null
                ? _subPoints.FindAll(s =>
                    string.Equals(s.ParentId, _menuParent.Id, StringComparison.OrdinalIgnoreCase))
                : new List<SubPointData>();
        }

        private void DrawSubMenu()
        {
            const float PAD          = 10f;
            const float ITEM_H       = 24f;
            const float MAX_LIST_H   = 180f;
            const float PT_BTN_H     = 26f;
            const float NEAR_DIST    = 25f;   // считается "рядом"

            // ── Быстрый хак: если нажат Esc — закрыть ────────────────────────
            // (обработка ниже дублирует, но нужна до расчёта layout)

            if (_menuTab == MenuTab.Interact)
            {
                DrawInteractTab(PAD, ITEM_H, MAX_LIST_H, PT_BTN_H);
                return;
            }

            var    gw        = Singleton<GameWorld>.Instance;
            Vector3 playerPos = gw?.MainPlayer?.Position ?? Vector3.zero;

            // ── Расчёт высоты: секции ─────────────────────────────────────────
            float listH     = _menuSubs.Count > 0
                ? Mathf.Min(_menuSubs.Count * ITEM_H + 4f, MAX_LIST_H)
                : 28f;
            bool canReassign = _menuSelectedIdx >= 0 && _menuSelectedIdx < _menuSubs.Count
                               && _points.Count > 1;
            float reassignH  = canReassign ? (20f + PT_BTN_H + 6f) : 0f;

            float mw = 540f;
            float mh = PAD                      // top gap
                     + 22f + 4f                 // title
                     + 22f + 6f                 // point-switcher label
                     + PT_BTN_H + 8f            // point buttons row
                     + listH + 6f               // list
                     + reassignH                // reassign section (conditional)
                     + 32f + PAD;               // footer

            float mx = (Screen.width  - mw) * 0.5f;
            float my = (Screen.height - mh) * 0.5f;

            GUI.Box(new Rect(mx - 4, my - 4, mw + 8, mh + 8), "");
            GUI.Box(new Rect(mx, my, mw, mh), "");

            float fy = my + PAD;

            // ── Заголовок + вкладки ──────────────────────────────────────────
            string parentName = _menuParent != null ? $"«{_menuParent.ZoneName}»" : "—";
            GUI.Label(new Rect(mx + PAD, fy, mw - PAD * 4 - 280f, 22f),
                $"Меню — {parentName}", _helpStyle);

            // Вкладки: [Саб-точки] [Взаимодействия]
            Color prevBGTab = GUI.backgroundColor;
            _btnSolidStyle.normal.textColor = _btnSolidStyle.hover.textColor =
            _btnSolidStyle.active.textColor = _btnSolidStyle.focused.textColor = Color.black;

            GUI.backgroundColor = (_menuTab == MenuTab.SubPoints)
                ? new Color(0f, 0.7f, 1f) : new Color(0.45f, 0.45f, 0.45f);
            if (GUI.Button(new Rect(mx + mw - PAD - 280f, fy, 136f, 22f), "Саб-точки", _btnSolidStyle))
                _menuTab = MenuTab.SubPoints;

            GUI.backgroundColor = (_menuTab == MenuTab.Interact)
                ? new Color(1f, 0.55f, 0f) : new Color(0.45f, 0.45f, 0.45f);
            if (GUI.Button(new Rect(mx + mw - PAD - 140f, fy, 140f, 22f), "Взаимодействия", _btnSolidStyle))
                _menuTab = MenuTab.Interact;

            GUI.backgroundColor = prevBGTab;
            fy += 26f;

            // ── Переключатель родительской точки ─────────────────────────────
            GUI.Label(new Rect(mx + PAD, fy, mw - PAD * 2, 20f),
                "Смотреть / выбрать:   [*]=рядом   [>]=под прицелом   синяя=текущая", _helpStyle);
            fy += 22f;

            DrawPointButtonsRow(mx, fy, mw, PT_BTN_H, PAD, playerPos, NEAR_DIST,
                clickAction: pt =>
                {
                    _menuParent = pt;
                    RefreshMenu();
                });
            fy += PT_BTN_H + 8f;

            // ── Список саб-точек ──────────────────────────────────────────────
            if (_menuSubs.Count == 0)
            {
                string noSub = _menuParent == null
                    ? "Нет основных точек."
                    : "Саб-точек нет. Добавьте через [F9].";
                GUI.Label(new Rect(mx + PAD, fy, mw - PAD * 2, 22f), noSub, _helpStyle);
            }
            else
            {
                float innerW      = mw - PAD * 2 - 16f;
                Rect  scrollRect  = new Rect(mx + PAD, fy, mw - PAD * 2, listH);
                Rect  contentRect = new Rect(0f, 0f, innerW, _menuSubs.Count * ITEM_H);
                _menuScroll = GUI.BeginScrollView(scrollRect, _menuScroll, contentRect);

                for (int i = 0; i < _menuSubs.Count; i++)
                {
                    var    s        = _menuSubs[i];
                    bool   sel      = (i == _menuSelectedIdx);
                    bool   isLooked = (s == _lookedAtSub);
                    var    itemRect = new Rect(0f, i * ITEM_H, innerW, ITEM_H - 2f);
                    bool   isStay   = string.Equals(s.Type, SUB_STAY, StringComparison.OrdinalIgnoreCase);
                    string typeIcon = isStay ? "| " : "> ";
                    string waitStr  = (isStay && s.WaitTime > 0f) ? $"  {s.WaitTime:F0}s" : "";
                    string navStr   = s.OnNavMesh ? "" : "  !Nav";
                    string lookMark = isLooked ? "[>] " : "";
                    string label    = $"  {i + 1}. {lookMark}{typeIcon}({s.X:F1}, {s.Y:F1}, {s.Z:F1}){waitStr}{navStr}";

                    GUIStyle rowStyle = sel      ? _listItemSelStyle
                                      : isLooked ? _listItemLookedStyle
                                                 : _listItemStyle;

                    if (GUI.Toggle(itemRect, sel, label, rowStyle) != sel)
                        _menuSelectedIdx = sel ? -1 : i;
                }
                GUI.EndScrollView();
            }
            fy += listH + 6f;

            // ── Переназначение (только когда саб выбран и есть другие точки) ──
            if (canReassign)
            {
                var sub = _menuSubs[_menuSelectedIdx];
                GUI.Label(new Rect(mx + PAD, fy, mw - PAD * 2, 20f),
                    $"↦ Привязать саб №{_menuSelectedIdx + 1} к другой точке:", _helpStyle);
                fy += 22f;

                DrawPointButtonsRow(mx, fy, mw, PT_BTN_H, PAD, playerPos, NEAR_DIST,
                    clickAction: pt =>
                    {
                        if (pt == _menuParent) return;   // уже привязано сюда
                        // Обновляем ParentId в основном списке и в меню
                        var master = _subPoints.Find(x => x.Id == sub.Id);
                        if (master != null) master.ParentId = pt.Id;
                        sub.ParentId = pt.Id;
                        SubPointDatabase.Save(_currentMapId, _subPoints);
                        Status($"Саб №{_menuSelectedIdx + 1} → «{pt.ZoneName}»");
                        _menuParent = pt;
                        RefreshMenu();
                    },
                    disabledPt: _menuParent);
                fy += PT_BTN_H + 6f;
            }

            // ── Кнопки внизу ─────────────────────────────────────────────────
            float btnY = my + mh - 32f - PAD * 0.5f;

            bool canDel = _menuSelectedIdx >= 0 && _menuSelectedIdx < _menuSubs.Count;
            GUI.enabled = canDel;
            if (GUI.Button(new Rect(mx + PAD, btnY, 190f, 28f), "✕  Удалить выделенную", _btnRedStyle))
            {
                var s = _menuSubs[_menuSelectedIdx];
                DestroySubSphere(s);
                _subPoints.Remove(s);
                SubPointDatabase.Save(_currentMapId, _subPoints);
                Status($"Удалена саб-точка → «{FindParentName(s.ParentId)}»");
                RefreshMenu();
            }
            GUI.enabled = true;

            if (GUI.Button(new Rect(mx + mw - PAD - 120f, btnY, 120f, 28f), "Закрыть  [F10]", _btnStyle))
                _menuMode = false;

            Event ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
            { _menuMode = false; ev.Use(); }
        }

        /// <summary>
        /// Рисует ряд кнопок — по одной на каждую основную точку.
        /// Жёлтая = рядом с игроком, синяя = текущий родитель/активная.
        /// clickAction = что делать при нажатии. disabledPt = неактивная кнопка.
        /// </summary>
        private void DrawPointButtonsRow(float mx, float fy, float mw, float btnH, float pad,
            Vector3 playerPos, float nearDist,
            Action<PointData> clickAction,
            PointData disabledPt = null)
        {
            if (_points.Count == 0)
            {
                GUI.Label(new Rect(mx + pad, fy, mw - pad * 2, btnH), "Нет основных точек.", _helpStyle);
                return;
            }

            float totalW = mw - pad * 2;
            float gap    = 4f;
            float btnW   = (totalW - gap * (_points.Count - 1)) / _points.Count;
            btnW = Mathf.Clamp(btnW, 60f, 200f);
            float bx = mx + pad;

            for (int i = 0; i < _points.Count; i++)
            {
                var   pt       = _points[i];
                float dist     = Vector3.Distance(playerPos, pt.Position);
                bool  isNear   = dist <= nearDist;
                bool  isActive = (pt == _menuParent);
                bool  isLooked = (pt == _lookedAtPoint);
                bool  isDis    = (pt == disabledPt);

                string distStr = dist < 10000f ? $" ({dist:F0}m)" : "";
                string prefix  = isLooked ? "[>] " : (isNear ? "[*] " : "");
                string lbl     = $"{prefix}{pt.ZoneName}{distStr}";

                // Цвет: active=голубой, looked=зелёный, near=жёлтый, disabled=серый, default=белый
                Color bgColor, txtColor;
                if (isDis)
                { bgColor = new Color(0.35f, 0.35f, 0.35f); txtColor = new Color(0.7f, 0.7f, 0.7f); }
                else if (isActive && isLooked)
                { bgColor = new Color(0.0f, 0.85f, 0.5f); txtColor = Color.black; }
                else if (isActive)
                { bgColor = new Color(0.0f, 0.7f, 1f);   txtColor = Color.black; }
                else if (isLooked)
                { bgColor = new Color(0.2f, 1f,   0.3f); txtColor = Color.black; }
                else if (isNear)
                { bgColor = new Color(1f,   0.85f, 0.0f); txtColor = Color.black; }
                else
                { bgColor = new Color(0.55f, 0.55f, 0.55f); txtColor = Color.white; }

                _btnSolidStyle.normal.textColor  = txtColor;
                _btnSolidStyle.hover.textColor   = txtColor;
                _btnSolidStyle.active.textColor  = txtColor;
                _btnSolidStyle.focused.textColor = txtColor;

                GUI.enabled = !isDis;
                Color prevBG2 = GUI.backgroundColor;
                GUI.backgroundColor = bgColor;
                if (GUI.Button(new Rect(bx, fy, btnW, btnH - 2f), lbl, _btnSolidStyle))
                    clickAction(pt);
                GUI.backgroundColor = prevBG2;
                GUI.enabled = true;

                bx += btnW + gap;
            }

        }

        // ── Панель: добавить основную точку ──────────────────────────────────
        private void DrawPointInputPanel()
        {
            float pw = 380f, ph = 162f;
            float px = (Screen.width  - pw) / 2f;
            float py = (Screen.height - ph) / 2f;

            GUI.Box(new Rect(px - 4, py - 4, pw + 8, ph + 8), "");
            GUI.Box(new Rect(px, py, pw, ph), "");

            float lh = 24f, pad = 12f, fy = py + pad;

            string navStr = _pendingOnNav ? "NavMesh OK" : "вне NavMesh";
            GUI.Label(new Rect(px + pad, fy, pw - pad * 2, lh),
                $"Новая ОСНОВНАЯ точка  {navStr}  ({_pendingPos.x:F1}, {_pendingPos.y:F1}, {_pendingPos.z:F1})",
                _helpStyle);
            fy += lh + 4f;

            GUI.Label(new Rect(px + pad, fy, 108f, lh), "Название:", _inputLabel);
            string nameCtrl = "pe_name";
            if (_focusRequest && _focusField == 0) { GUI.FocusControl(nameCtrl); _focusRequest = false; }
            GUI.SetNextControlName(nameCtrl);
            _inputName = GUI.TextField(new Rect(px + pad + 112f, fy, pw - pad * 2 - 112f, lh),
                _inputName, 60, _inputStyle);
            fy += lh + 8f;

            GUI.Label(new Rect(px + pad, fy, 108f, lh), "Время (сек):", _inputLabel);
            string waitCtrl = "pe_wait";
            if (_focusRequest && _focusField == 1) { GUI.FocusControl(waitCtrl); _focusRequest = false; }
            GUI.SetNextControlName(waitCtrl);
            _inputWait = GUI.TextField(new Rect(px + pad + 112f, fy, 80f, lh), _inputWait, 6, _inputStyle);
            GUI.Label(new Rect(px + pad + 200f, fy, 160f, lh), "(0 = конфиг LifePMC)", _helpStyle);
            fy += lh + 12f;

            if (GUI.Button(new Rect(px + pad, fy, 150f, 28f), "Добавить  [Enter]", _btnStyle))
                ConfirmAddPoint();
            if (GUI.Button(new Rect(px + pad + 160f, fy, 110f, 28f), "Отмена  [Esc]", _btnStyle))
                CancelAdd();

            HandlePanelKeys(onEnter: ConfirmAddPoint, onEscape: CancelAdd, tabFields: 2);
        }

        // ── Панель: добавить саб-точку ────────────────────────────────────────
        private void DrawSubInputPanel()
        {
            bool isStay = string.Equals(_subInputType, SUB_STAY, StringComparison.OrdinalIgnoreCase);
            float pw = 460f, ph = isStay ? 156f : 132f;
            float px = (Screen.width  - pw) / 2f;
            float py = (Screen.height - ph) / 2f;

            GUI.Box(new Rect(px - 4, py - 4, pw + 8, ph + 8), "");
            GUI.Box(new Rect(px, py, pw, ph), "");

            float lh = 24f, pad = 12f, fy = py + pad;

            // ── Заголовок ────────────────────────────────────────────────────
            string parentName = _subPendingParent != null ? $"«{_subPendingParent.ZoneName}»" : "???";
            string navStr = _pendingOnNav ? "NavMesh OK" : "вне NavMesh";
            GUI.Label(new Rect(px + pad, fy, pw - pad * 2, lh),
                $"Новая САБ-ТОЧКА → {parentName}  {navStr}",
                _helpStyle);
            fy += lh + 6f;

            // ── Тип: Пройти / Стоять ─────────────────────────────────────────
            GUI.Label(new Rect(px + pad, fy, 60f, lh), "Тип:", _inputLabel);

            var passRect = new Rect(px + pad + 64f, fy, 130f, lh);
            var stayRect = new Rect(px + pad + 202f, fy, 130f, lh);

            // Кнопка Пройти
            _btnSolidStyle.normal.textColor  =
            _btnSolidStyle.hover.textColor   =
            _btnSolidStyle.active.textColor  =
            _btnSolidStyle.focused.textColor = isStay ? Color.white : Color.black;
            Color prevBG2 = GUI.backgroundColor;
            GUI.backgroundColor = isStay ? new Color(0.5f, 0.5f, 0.5f) : new Color(0f, 0.75f, 1f);
            if (GUI.Button(passRect, "> Пройти", _btnSolidStyle)) { _subInputType = SUB_PASS; _subInputFocus = isStay; }

            // Кнопка Стоять
            _btnSolidStyle.normal.textColor  =
            _btnSolidStyle.hover.textColor   =
            _btnSolidStyle.active.textColor  =
            _btnSolidStyle.focused.textColor = !isStay ? Color.white : Color.black;
            GUI.backgroundColor = !isStay ? new Color(0.5f, 0.5f, 0.5f) : new Color(0f, 0.75f, 1f);
            if (GUI.Button(stayRect, "| Стоять", _btnSolidStyle)) { _subInputType = SUB_STAY; _subInputFocus = !isStay; }

            GUI.backgroundColor = prevBG2;

            fy += lh + 8f;

            // ── Поле wait_time только для "stay" ─────────────────────────────
            if (isStay)
            {
                GUI.Label(new Rect(px + pad, fy, 130f, lh), "Постоять (сек):", _inputLabel);
                string ctrl = "pe_sub_wait";
                if (_subInputFocus) { GUI.FocusControl(ctrl); _subInputFocus = false; }
                GUI.SetNextControlName(ctrl);
                _subInputWait = GUI.TextField(new Rect(px + pad + 134f, fy, 80f, lh), _subInputWait, 6, _inputStyle);
                GUI.Label(new Rect(px + pad + 222f, fy, 200f, lh), "(0 = конфиг LifePMC)", _helpStyle);
                fy += lh + 10f;
            }

            // ── Описание текущего типа ────────────────────────────────────────
            string desc = isStay
                ? "Бот подходит вплотную и стоит указанное время."
                : "Бот проходит рядом, делает лут-скан и идёт дальше.";
            GUI.Label(new Rect(px + pad, fy, pw - pad * 2, lh), desc, _helpStyle);
            fy += lh + 10f;

            if (GUI.Button(new Rect(px + pad, fy, 150f, 28f), "Добавить  [Enter]", _btnStyle))
                ConfirmAddSub();
            if (GUI.Button(new Rect(px + pad + 160f, fy, 110f, 28f), "Отмена  [Esc]", _btnStyle))
                CancelAddSub();

            HandlePanelKeys(onEnter: ConfirmAddSub, onEscape: CancelAddSub, tabFields: isStay ? 1 : 0);
        }

        // ── Логика: основная точка ────────────────────────────────────────────
        private void StartAddPoint(Player player)
        {
            if (_currentMapId == null) { Status("Вы не в рейде!"); return; }
            Vector3 pos = player.Position;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            { pos = hit.position; _pendingOnNav = true; }
            else { _pendingOnNav = false; }

            _pendingPos   = pos;
            _inputName    = GetNearestZoneName(pos) ?? $"Point_{_nextIndex}";
            _inputWait    = "120";
            _focusField   = 0;
            _focusRequest = true;
            _inputMode    = true;
        }

        private void ConfirmAddPoint()
        {
            _inputMode = false;
            string name = _inputName.Trim();
            if (name.Length == 0) name = $"Point_{_nextIndex}";

            float waitSec = 0f;
            float.TryParse(_inputWait.Replace(",", "."),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out waitSec);

            var p = new PointData
            {
                Id        = $"custom_{_currentMapId}_{_nextIndex}",
                Map       = _currentMapId,
                QuestName = "Custom",
                ZoneName  = name,
                WaitTime  = waitSec,
                X = _pendingPos.x, Y = _pendingPos.y, Z = _pendingPos.z,
                OnNavMesh = _pendingOnNav,
            };
            _nextIndex++;

            p.Sphere = CreateSphere(p.Position, SPHERE_SCALE, $"PE_{p.Id}");
            p.Label  = BillboardLabel.Create(p.Position, p.Sphere.transform);
            _points.Add(p);
            PointDatabase.Save(_currentMapId, _points);
            Status($"+ Точка «{name}»  {(_pendingOnNav ? "NavMesh OK" : "вне NavMesh")}" +
                   (waitSec > 0 ? $"  время={waitSec:F0}s" : ""));
        }

        private void CancelAdd() { _inputMode = false; Status("Отменено"); }

        // ── Логика: саб-точка ─────────────────────────────────────────────────
        private void StartAddSubPoint(Player player)
        {
            if (_currentMapId == null) { Status("Вы не в рейде!"); return; }

            PointData parent = FindNearestPointInRadius(player.Position, SUB_PARENT_DIST);
            if (parent == null)
            {
                Status($"Нет основной точки ближе {SUB_PARENT_DIST:F0}м — добавь через [F7]");
                return;
            }

            Vector3 pos = player.Position;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            { pos = hit.position; _pendingOnNav = true; }
            else { _pendingOnNav = false; }

            _pendingPos       = pos;
            _subPendingParent = parent;
            _subInputType     = SUB_PASS;
            _subInputWait     = "30";
            _subInputFocus    = false;
            _subInputMode     = true;
        }

        private void ConfirmAddSub()
        {
            _subInputMode = false;
            if (_subPendingParent == null) return;

            bool  isStay  = string.Equals(_subInputType, SUB_STAY, StringComparison.OrdinalIgnoreCase);
            float waitSec = 0f;
            if (isStay)
                float.TryParse(_subInputWait.Replace(",", "."),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out waitSec);

            var s = new SubPointData
            {
                Id        = $"sub_{_currentMapId}_{_nextSubIndex}",
                ParentId  = _subPendingParent.Id,
                Map       = _currentMapId,
                Type      = _subInputType,
                WaitTime  = waitSec,
                X = _pendingPos.x, Y = _pendingPos.y, Z = _pendingPos.z,
                OnNavMesh = _pendingOnNav,
            };
            _nextSubIndex++;

            s.Sphere = CreateSphere(s.Position, SUB_SPHERE_SCALE, $"PES_{s.Id}");
            s.Label  = BillboardLabel.Create(s.Position, s.Sphere.transform);
            _subPoints.Add(s);
            SubPointDatabase.Save(_currentMapId, _subPoints);

            string typeStr = isStay
                ? $"⏸ стоять{(waitSec > 0 ? $" {waitSec:F0}s" : "")}"
                : "▶ пройти";
            Status($"+ Саб [{typeStr}] → «{_subPendingParent.ZoneName}»  " +
                   $"{(_pendingOnNav ? "NavMesh OK" : "вне NavMesh")}");
        }

        private void CancelAddSub() { _subInputMode = false; Status("Отменено"); }

        // ── Удаление ─────────────────────────────────────────────────────────
        private void DeleteNearestPoint()
        {
            if (_nearestPoint == null || _nearestDist > DELETE_DIST)
            { Status("Нет основной точки ближе 5м"); return; }

            var p = _nearestPoint;
            var orphans = _subPoints.FindAll(s =>
                string.Equals(s.ParentId, p.Id, StringComparison.OrdinalIgnoreCase));
            foreach (var s in orphans) DestroySubSphere(s);
            _subPoints.RemoveAll(s =>
                string.Equals(s.ParentId, p.Id, StringComparison.OrdinalIgnoreCase));
            SubPointDatabase.Save(_currentMapId, _subPoints);

            DestroySphere(p);
            _points.Remove(p);
            PointDatabase.Save(_currentMapId, _points);
            Status($"Удалена «{p.ZoneName}» + {orphans.Count} саб-точек");

            if (_menuMode && _menuParent == p) RefreshMenu();
        }

        private void DeleteNearestSub()
        {
            if (_nearestSub == null || _nearestSubDist > DELETE_DIST)
            { Status("Нет саб-точки ближе 5м"); return; }

            var s = _nearestSub;
            DestroySubSphere(s);
            _subPoints.Remove(s);
            SubPointDatabase.Save(_currentMapId, _subPoints);
            Status($"Удалена саб-точка → «{FindParentName(s.ParentId)}»");

            if (_menuMode) RefreshMenu();
        }

        // ── Карта: загрузка / выгрузка ────────────────────────────────────────
        private void LoadMap(string mapId)
        {
            UnloadMap();
            _currentMapId = mapId;

            _points = PointDatabase.Load(mapId);
            // Вычисляем _nextIndex из MAX существующего индекса в ID-шниках,
            // а не из Count — иначе после удалений получаются дубликаты ID.
            _nextIndex = 1;
            foreach (var p in _points)
            {
                if (ParseTrailingInt(p.Id, out int n) && n >= _nextIndex) _nextIndex = n + 1;
                p.Sphere = CreateSphere(p.Position, SPHERE_SCALE, $"PE_{p.Id}");
                p.Label  = BillboardLabel.Create(p.Position, p.Sphere.transform);
            }

            _subPoints    = SubPointDatabase.Load(mapId);
            _nextSubIndex = 1;
            foreach (var s in _subPoints)
            {
                if (ParseTrailingInt(s.Id, out int n) && n >= _nextSubIndex) _nextSubIndex = n + 1;
                s.Sphere = CreateSphere(s.Position, SUB_SPHERE_SCALE, $"PES_{s.Id}");
                s.Label  = BillboardLabel.Create(s.Position, s.Sphere.transform);
            }

            _interactPoints    = InteractPointDatabase.Load(mapId);
            _nextInteractIndex = 1;
            foreach (var ip in _interactPoints)
            {
                if (ParseTrailingInt(ip.Id, out int n) && n >= _nextInteractIndex) _nextInteractIndex = n + 1;
                ip.Sphere = CreateSphere(ip.Position, SPHERE_SCALE * 0.85f, $"PEI_{ip.Id}");
                ip.Label  = BillboardLabel.Create(ip.Position, ip.Sphere.transform);
            }
        }

        /// <summary>
        /// Обновляет _lookedAtPoint / _lookedAtSub — сфера под прицелом камеры.
        /// Алгоритм: dot-product между направлением камеры и вектором к сфере.
        /// </summary>
        private void UpdateLookAt()
        {
            _lookedAtPoint = null;
            _lookedAtSub   = null;

            // В EFT Camera.main может быть null — пробуем несколько вариантов
            Vector3 camPos, camFwd;
            var cam = Camera.main;
            if (cam != null)
            {
                camPos = cam.transform.position;
                camFwd = cam.transform.forward;
            }
            else
            {
                // Fallback: ищем любую активную камеру с FOV > 20
                cam = null;
                foreach (var c in Camera.allCameras)
                    if (c.enabled && c.gameObject.activeInHierarchy && c.fieldOfView > 20f)
                    { cam = c; break; }

                if (cam != null)
                {
                    camPos = cam.transform.position;
                    camFwd = cam.transform.forward;
                }
                else
                {
                    // Последний fallback: позиция головы игрока
                    var gw2 = Singleton<GameWorld>.Instance;
                    if (gw2?.MainPlayer == null) return;
                    camPos = gw2.MainPlayer.Position + Vector3.up * 1.6f;
                    camFwd = gw2.MainPlayer.Transform.forward;
                }
            }

            float bestDot = LOOKAT_DOT;
            foreach (var p in _points)
            {
                if (p.Sphere == null) continue;
                Vector3 toP = (p.Position + Vector3.up * (SPHERE_SCALE * 0.5f)) - camPos;
                if (toP.magnitude > LOOKAT_DIST) continue;
                float dot = Vector3.Dot(toP.normalized, camFwd);
                if (dot > bestDot) { bestDot = dot; _lookedAtPoint = p; }
            }

            float bestSubDot = LOOKAT_DOT;
            foreach (var s in _subPoints)
            {
                if (s.Sphere == null) continue;
                Vector3 toS = (s.Position + Vector3.up * (SUB_SPHERE_SCALE * 0.5f)) - camPos;
                if (toS.magnitude > LOOKAT_DIST) continue;
                float dot = Vector3.Dot(toS.normalized, camFwd);
                if (dot > bestSubDot) { bestSubDot = dot; _lookedAtSub = s; }
            }

            _lookedAtInteract = null;
            float bestInteractDot = LOOKAT_DOT;
            foreach (var ip in _interactPoints)
            {
                if (ip.Sphere == null) continue;
                Vector3 toI = (ip.Position + Vector3.up * (SPHERE_SCALE * 0.43f)) - camPos;
                if (toI.magnitude > LOOKAT_DIST) continue;
                float dot = Vector3.Dot(toI.normalized, camFwd);
                if (dot > bestInteractDot) { bestInteractDot = dot; _lookedAtInteract = ip; }
            }
        }

        /// <summary>Парсит последнее число из строки вида "custom_bigmap_7" → 7.</summary>
        private static bool ParseTrailingInt(string id, out int result)
        {
            result = 0;
            if (string.IsNullOrEmpty(id)) return false;
            int i = id.LastIndexOf('_');
            return i >= 0 && int.TryParse(id.Substring(i + 1), out result);
        }

        private void UnloadMap()
        {
            foreach (var p  in _points)        DestroySphere(p);
            foreach (var s  in _subPoints)     DestroySubSphere(s);
            foreach (var ip in _interactPoints) DestroyInteractSphere(ip);
            _points.Clear();
            _subPoints.Clear();
            _interactPoints.Clear();
            _inputMode         = false;
            _subInputMode      = false;
            _menuMode          = false;
            _interactInputMode = false;
            _currentMapId      = null;
        }

        // ── Переключение видимости ────────────────────────────────────────────
        private void Toggle()
        {
            _visible = !_visible;
            foreach (var p  in _points)
                if (p.Sphere  != null) p.Sphere.SetActive(_visible);
            foreach (var s  in _subPoints)
                if (s.Sphere  != null) s.Sphere.SetActive(_visible);
            foreach (var ip in _interactPoints)
                if (ip.Sphere != null) ip.Sphere.SetActive(_visible);
            Status(_visible ? "Сферы показаны" : "Сферы скрыты");
        }

        // ── Сферы ────────────────────────────────────────────────────────────
        private GameObject CreateSphere(Vector3 pos, float scale, string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position   = pos + Vector3.up * (scale / 2f);
            go.transform.localScale = Vector3.one * scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.SetActive(_visible);
            return go;
        }

        private void DestroySphere(PointData p)
        {
            if (p.Sphere != null) { Destroy(p.Sphere); p.Sphere = null; }
            p.Label = null;
        }

        private void DestroySubSphere(SubPointData s)
        {
            if (s.Sphere != null) { Destroy(s.Sphere); s.Sphere = null; }
            s.Label = null;
        }

        // ── Вспомогательное ──────────────────────────────────────────────────
        private PointData FindNearestPointInRadius(Vector3 pos, float radius)
        {
            PointData best = null;
            float bestD = float.MaxValue;
            foreach (var p in _points)
            {
                float d = Vector3.Distance(pos, p.Position);
                if (d < bestD && d <= radius) { bestD = d; best = p; }
            }
            return best;
        }

        private string FindParentName(string parentId)
        {
            if (string.IsNullOrEmpty(parentId)) return "???";
            var p = _points.Find(x => string.Equals(x.Id, parentId, StringComparison.OrdinalIgnoreCase));
            return p != null ? p.ZoneName : parentId;
        }

        private string GetNearestZoneName(Vector3 pos)
        {
            try
            {
                var zones = UnityEngine.Object.FindObjectsOfType<BotZone>();
                if (zones == null || zones.Length == 0) return null;
                BotZone best = null; float bestD = float.MaxValue;
                foreach (var z in zones)
                {
                    if (z == null) continue;
                    float d = Vector3.Distance(pos, z.transform.position);
                    if (d < bestD) { bestD = d; best = z; }
                }
                return best?.NameZone;
            }
            catch { return null; }
        }

        private void HandlePanelKeys(Action onEnter, Action onEscape, int tabFields)
        {
            Event ev = Event.current;
            if (ev.type != EventType.KeyDown) return;

            if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter)
            { onEnter(); ev.Use(); }
            else if (ev.keyCode == KeyCode.Escape)
            { onEscape(); ev.Use(); }
            else if (ev.keyCode == KeyCode.Tab && tabFields > 1)
            {
                _focusField   = (_focusField + (ev.shift ? -1 : 1) + tabFields) % tabFields;
                _focusRequest = true;
                ev.Use();
            }
        }

        private void Status(string msg) { _statusMsg = msg; _statusUntil = Time.time + 4f; }

        // ── Стили ────────────────────────────────────────────────────────────
        private void InitStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _helpStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal   = { textColor = new Color(0.9f, 0.9f, 0.9f) },
            };
            _inputStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 13,
                normal   = { textColor = Color.white,
                             background = MakeTex(1, 1, new Color(0.15f, 0.15f, 0.15f)) },
                padding  = new RectOffset(6, 6, 4, 4),
            };
            _inputLabel = new GUIStyle(GUI.skin.label)
            {
                fontSize  = 12, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal    = { textColor = new Color(0.85f, 0.85f, 0.85f) },
            };
            _btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12, fontStyle = FontStyle.Bold,
                normal   = { textColor = Color.white },
            };

            // Кнопка с Texture2D.whiteTexture — GUI.backgroundColor окрашивает её в нужный цвет
            _btnSolidStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
            var wt = Texture2D.whiteTexture;
            _btnSolidStyle.normal.background    = wt;
            _btnSolidStyle.hover.background     = wt;
            _btnSolidStyle.active.background    = wt;
            _btnSolidStyle.focused.background   = wt;
            _btnSolidStyle.onNormal.background  = wt;
            _btnSolidStyle.onHover.background   = wt;
            _btnSolidStyle.onActive.background  = wt;
            _btnSolidStyle.onFocused.background = wt;
            _btnRedStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12, fontStyle = FontStyle.Bold,
                normal   = { textColor = new Color(1f, 0.4f, 0.4f) },
            };
            _listItemStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize  = 12,
                alignment = TextAnchor.MiddleLeft,
                normal    = { textColor = new Color(0.85f, 0.85f, 0.85f) },
            };
            _listItemSelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize   = 12,
                alignment  = TextAnchor.MiddleLeft,
                fontStyle  = FontStyle.Bold,
                normal     = { textColor = new Color(1f, 0.9f, 0.3f) },
            };
            _listItemLookedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize   = 12,
                alignment  = TextAnchor.MiddleLeft,
                fontStyle  = FontStyle.Bold,
                normal     = { textColor = new Color(0.3f, 1f, 0.4f) },  // зелёный — под прицелом
            };
            _labelStyle = _helpStyle;
        }

        // ── Вкладка "Взаимодействия" в меню ──────────────────────────────────
        private void DrawInteractTab(float pad, float itemH, float maxListH, float ptBtnH)
        {
            float listH = _interactPoints.Count > 0
                ? Mathf.Min(_interactPoints.Count * itemH + 4f, maxListH)
                : 28f;

            const float CAPTURE_H = 62f;   // лейбл (24) + кнопка (30) + отступы (8)
            float mw = 540f;
            float mh = pad
                     + 22f + 4f          // title + tabs
                     + listH + 8f        // list
                     + CAPTURE_H         // секция записанного взаимодействия
                     + 32f + pad;        // footer buttons

            float mx = (Screen.width  - mw) * 0.5f;
            float my = (Screen.height - mh) * 0.5f;

            GUI.Box(new Rect(mx - 4, my - 4, mw + 8, mh + 8), "");
            GUI.Box(new Rect(mx, my, mw, mh), "");

            float fy = my + pad;

            // Заголовок + вкладки
            GUI.Label(new Rect(mx + pad, fy, mw - pad * 4 - 280f, 22f),
                $"Меню — Взаимодействия ({_interactPoints.Count} шт.)", _helpStyle);

            Color prevBGTab = GUI.backgroundColor;
            _btnSolidStyle.normal.textColor = _btnSolidStyle.hover.textColor =
            _btnSolidStyle.active.textColor = _btnSolidStyle.focused.textColor = Color.black;

            GUI.backgroundColor = new Color(0.45f, 0.45f, 0.45f);
            if (GUI.Button(new Rect(mx + mw - pad - 280f, fy, 136f, 22f), "Саб-точки", _btnSolidStyle))
                _menuTab = MenuTab.SubPoints;

            GUI.backgroundColor = new Color(1f, 0.55f, 0f);
            if (GUI.Button(new Rect(mx + mw - pad - 140f, fy, 140f, 22f), "Взаимодействия", _btnSolidStyle))
            { /* уже на этой вкладке */ }

            GUI.backgroundColor = prevBGTab;
            fy += 26f;

            // Список
            if (_interactPoints.Count == 0)
            {
                GUI.Label(new Rect(mx + pad, fy, mw - pad * 2, 22f),
                    "Нет точек взаимодействия. Нажми «Добавить здесь» рядом с объектом.", _helpStyle);
            }
            else
            {
                float innerW      = mw - pad * 2 - 16f;
                Rect  scrollRect  = new Rect(mx + pad, fy, mw - pad * 2, listH);
                Rect  contentRect = new Rect(0f, 0f, innerW, _interactPoints.Count * itemH);
                _menuInteractScroll = GUI.BeginScrollView(scrollRect, _menuInteractScroll, contentRect);

                for (int i = 0; i < _interactPoints.Count; i++)
                {
                    var    ip      = _interactPoints[i];
                    bool   sel     = (i == _menuInteractSelIdx);
                    bool   isLook  = (ip == _lookedAtInteract);
                    var    itemRect = new Rect(0f, i * itemH, innerW, itemH - 2f);
                    string oneShotMark = ip.OneShot ? " [1x]" : " [N]";
                    string lookMark    = isLook ? "[>] " : "";
                    string targetMark  = !string.IsNullOrEmpty(ip.TargetName) ? "⚡" : "?";
                    string lbl         = $"  {i + 1}. {lookMark}[!{targetMark}] {ip.Description}  " +
                                         $"r={ip.SearchRadius:F1}м{oneShotMark}  ({ip.X:F1},{ip.Z:F1})"
                                       + (!string.IsNullOrEmpty(ip.TargetName)
                                           ? $"  → [{ip.TargetName}]" : "");

                    GUIStyle rowStyle = sel     ? _listItemSelStyle
                                      : isLook  ? _listItemLookedStyle
                                                : _listItemStyle;

                    if (GUI.Toggle(itemRect, sel, lbl, rowStyle) != sel)
                        _menuInteractSelIdx = sel ? -1 : i;
                }
                GUI.EndScrollView();
            }
            fy += listH + 8f;

            // ── Секция: записанное взаимодействие игрока ─────────────────────────
            {
                var capture = WIOPatch.LastCapture;

                // Фон секции
                GUI.Box(new Rect(mx + pad - 4f, fy, mw - pad * 2 + 8f, CAPTURE_H - 4f), "");

                string capLabel;
                if (capture != null)
                {
                    float age  = UnityEngine.Time.time - capture.Time;
                    capLabel   = $"⚡ Записано: [{capture.GoName}]  ({capture.CompName})" +
                                 $"  {age:F0}с назад  pos=({capture.Position.x:F1},{capture.Position.z:F1})";
                }
                else
                {
                    capLabel = "⚡ Записано: нет  — подойди к объекту и взаимодействуй с ним (F), " +
                               "он появится здесь";
                }
                GUI.Label(new Rect(mx + pad, fy + 4f, mw - pad * 2, 22f), capLabel, _helpStyle);

                bool canBind = capture != null
                            && _menuInteractSelIdx >= 0
                            && _menuInteractSelIdx < _interactPoints.Count;

                // Кнопка "Привязать"
                Color prevBG2 = GUI.backgroundColor;
                _btnSolidStyle.normal.textColor  = _btnSolidStyle.hover.textColor  =
                _btnSolidStyle.active.textColor  = _btnSolidStyle.focused.textColor = Color.black;
                GUI.backgroundColor = canBind
                    ? new Color(1f, 0.68f, 0f)     // оранжевая — активна
                    : new Color(0.38f, 0.38f, 0.38f); // серая — недоступна
                GUI.enabled = canBind;
                if (GUI.Button(new Rect(mx + pad, fy + 30f, 280f, 26f),
                               "⚡ Привязать к выбранной точке", _btnSolidStyle))
                {
                    var ip = _interactPoints[_menuInteractSelIdx];
                    ip.TargetName = capture.GoName;
                    InteractPointDatabase.Save(_currentMapId, _interactPoints);
                    Status($"Привязано: [{ip.Description}] → [{capture.GoName}]");
                }
                GUI.enabled = true;
                GUI.backgroundColor = prevBG2;

                // Кнопка "Сбросить привязку" у выбранной точки
                bool canClear = _menuInteractSelIdx >= 0
                             && _menuInteractSelIdx < _interactPoints.Count
                             && !string.IsNullOrEmpty(_interactPoints[_menuInteractSelIdx].TargetName);
                GUI.enabled = canClear;
                if (GUI.Button(new Rect(mx + pad + 290f, fy + 30f, 160f, 26f),
                               "✕ Сбросить привязку", _btnStyle))
                {
                    var ip = _interactPoints[_menuInteractSelIdx];
                    ip.TargetName = "";
                    InteractPointDatabase.Save(_currentMapId, _interactPoints);
                    Status($"Привязка сброшена: [{ip.Description}]");
                }
                GUI.enabled = true;
            }
            fy += CAPTURE_H;

            // Кнопки внизу
            float btnY = my + mh - 32f - pad * 0.5f;
            var   gw2  = Singleton<GameWorld>.Instance;
            bool  inRaid = gw2?.MainPlayer != null && _currentMapId != null;

            if (GUI.Button(new Rect(mx + pad, btnY, 180f, 28f), "+ Добавить здесь", _btnStyle))
            {
                if (inRaid)
                {
                    _menuMode = false;
                    StartAddInteract(gw2.MainPlayer);
                }
                else Status("Вы не в рейде!");
            }

            bool canDel = _menuInteractSelIdx >= 0 && _menuInteractSelIdx < _interactPoints.Count;
            GUI.enabled = canDel;
            if (GUI.Button(new Rect(mx + pad + 190f, btnY, 190f, 28f), "✕  Удалить выбранную", _btnRedStyle))
            {
                var ip = _interactPoints[_menuInteractSelIdx];
                DestroyInteractSphere(ip);
                _interactPoints.Remove(ip);
                InteractPointDatabase.Save(_currentMapId, _interactPoints);
                Status($"Удалена точка взаимодействия «{ip.Description}»");
                _menuInteractSelIdx = -1;
            }
            GUI.enabled = true;

            if (GUI.Button(new Rect(mx + mw - pad - 120f, btnY, 120f, 28f), "Закрыть  [F10]", _btnStyle))
                _menuMode = false;

            Event ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
            { _menuMode = false; ev.Use(); }
        }

        // ── Панель ввода: новая точка взаимодействия ─────────────────────────
        private void DrawInteractInputPanel()
        {
            float pw = 480f, ph = 188f;
            float px = (Screen.width  - pw) / 2f;
            float py = (Screen.height - ph) / 2f;

            GUI.Box(new Rect(px - 4, py - 4, pw + 8, ph + 8), "");
            GUI.Box(new Rect(px, py, pw, ph), "");

            float lh = 24f, pad = 12f, fy = py + pad;

            string navStr = _pendingOnNav ? "NavMesh OK" : "вне NavMesh";
            GUI.Label(new Rect(px + pad, fy, pw - pad * 2, lh),
                $"Новая точка ВЗАИМОДЕЙСТВИЯ  {navStr}  ({_pendingPos.x:F1}, {_pendingPos.y:F1}, {_pendingPos.z:F1})",
                _helpStyle);
            fy += lh + 4f;

            // Поле: описание
            GUI.Label(new Rect(px + pad, fy, 130f, lh), "Описание:", _inputLabel);
            string descCtrl = "pi_desc";
            if (_focusRequest && _focusField == 0) { GUI.FocusControl(descCtrl); _focusRequest = false; }
            GUI.SetNextControlName(descCtrl);
            _interactInputDesc = GUI.TextField(new Rect(px + pad + 134f, fy, pw - pad * 2 - 134f, lh),
                _interactInputDesc, 80, _inputStyle);
            fy += lh + 8f;

            // Поле: радиус поиска
            GUI.Label(new Rect(px + pad, fy, 130f, lh), "Радиус поиска (м):", _inputLabel);
            string radCtrl = "pi_radius";
            if (_focusRequest && _focusField == 1) { GUI.FocusControl(radCtrl); _focusRequest = false; }
            GUI.SetNextControlName(radCtrl);
            _interactInputRadius = GUI.TextField(new Rect(px + pad + 134f, fy, 80f, lh),
                _interactInputRadius, 5, _inputStyle);
            GUI.Label(new Rect(px + pad + 222f, fy, 200f, lh), "(как далеко искать объект)", _helpStyle);
            fy += lh + 8f;

            // Кнопка: one_shot
            GUI.Label(new Rect(px + pad, fy, 130f, lh), "Однократно:", _inputLabel);
            Color prevBG = GUI.backgroundColor;
            _btnSolidStyle.normal.textColor = _btnSolidStyle.hover.textColor =
            _btnSolidStyle.active.textColor = _btnSolidStyle.focused.textColor = Color.black;
            GUI.backgroundColor = _interactInputOneShot
                ? new Color(0f, 0.75f, 1f) : new Color(0.5f, 0.5f, 0.5f);
            if (GUI.Button(new Rect(px + pad + 134f, fy, 80f, lh), "Да", _btnSolidStyle))
                _interactInputOneShot = true;
            GUI.backgroundColor = !_interactInputOneShot
                ? new Color(0f, 0.75f, 1f) : new Color(0.5f, 0.5f, 0.5f);
            if (GUI.Button(new Rect(px + pad + 220f, fy, 80f, lh), "Нет", _btnSolidStyle))
                _interactInputOneShot = false;
            GUI.backgroundColor = prevBG;
            GUI.Label(new Rect(px + pad + 310f, fy, 170f, lh),
                _interactInputOneShot ? "(1 бот за рейд)" : "(каждый бот)", _helpStyle);
            fy += lh + 12f;

            if (GUI.Button(new Rect(px + pad, fy, 150f, 28f), "Добавить  [Enter]", _btnStyle))
                ConfirmAddInteract();
            if (GUI.Button(new Rect(px + pad + 160f, fy, 110f, 28f), "Отмена  [Esc]", _btnStyle))
                CancelAddInteract();

            HandlePanelKeys(onEnter: ConfirmAddInteract, onEscape: CancelAddInteract, tabFields: 2);
        }

        // ── Логика: точка взаимодействия ─────────────────────────────────────
        private void StartAddInteract(Player player)
        {
            if (_currentMapId == null) { Status("Вы не в рейде!"); return; }
            Vector3 pos = player.Position;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            { pos = hit.position; _pendingOnNav = true; }
            else { _pendingOnNav = false; }

            _pendingPos           = pos;
            _interactInputDesc    = "";
            _interactInputRadius  = "3";
            _interactInputOneShot = true;
            _focusField           = 0;
            _focusRequest         = true;
            _interactInputMode    = true;
        }

        private void ConfirmAddInteract()
        {
            _interactInputMode = false;
            string desc = _interactInputDesc.Trim();
            if (desc.Length == 0) desc = $"Объект_{_nextInteractIndex}";

            float radius = 3f;
            float.TryParse(_interactInputRadius.Replace(",", "."),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out radius);
            if (radius < 0.5f) radius = 0.5f;

            var ip = new InteractPointData
            {
                Id          = $"interact_{_currentMapId}_{_nextInteractIndex}",
                Map         = _currentMapId,
                Description = desc,
                SearchRadius = radius,
                OneShot     = _interactInputOneShot,
                X = _pendingPos.x, Y = _pendingPos.y, Z = _pendingPos.z,
                OnNavMesh   = _pendingOnNav,
            };
            _nextInteractIndex++;

            ip.Sphere = CreateSphere(ip.Position, SPHERE_SCALE * 0.85f, $"PEI_{ip.Id}");
            ip.Label  = BillboardLabel.Create(ip.Position, ip.Sphere.transform);
            _interactPoints.Add(ip);
            InteractPointDatabase.Save(_currentMapId, _interactPoints);
            Status($"+ Взаимодействие «{desc}»  r={radius:F1}м  " +
                   (_interactInputOneShot ? "1x" : "Nx") +
                   (_pendingOnNav ? "  NavMesh OK" : "  вне NavMesh"));
        }

        private void CancelAddInteract() { _interactInputMode = false; Status("Отменено"); }

        private void DestroyInteractSphere(InteractPointData ip)
        {
            if (ip.Sphere != null) { Destroy(ip.Sphere); ip.Sphere = null; }
            ip.Label = null;
        }

        private static Material MakeMat(Color color)
        {
            var mat = new Material(Shader.Find("Sprites/Default")
                   ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard"));
            mat.color = color;
            return mat;
        }

        private static Texture2D MakeTex(int w, int h, Color col)
        {
            var t = new Texture2D(w, h);
            var p = new Color[w * h];
            for (int i = 0; i < p.Length; i++) p[i] = col;
            t.SetPixels(p); t.Apply();
            return t;
        }
    }
}
