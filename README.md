# PointEditor

> **SPT 4.0 BepInEx plugin** — in-game editor for creating and managing navigation points used by [LifePMC](https://github.com/).

---

## What it does

**PointEditor** is a companion tool for **LifePMC**. It lets you place, preview, and manage navigation points directly in-game without touching any JSON files manually. All data is saved automatically and picked up by LifePMC on the next raid.

There are two kinds of points:

| Type | Purpose |
|---|---|
| **Main point** | The objective destination — bots sprint to this location |
| **Sub-point** | Exploration waypoint within a main point's area — bots walk between these after arriving |

Sub-points come in two flavours:

| Sub-type | Behaviour |
|---|---|
| `pass` | Bot walks near the spot, triggers a loot scan, immediately moves on |
| `stay` | Bot walks up close, triggers a loot scan, waits for the configured duration |

---

## Requirements

| Dependency | Required | Notes |
|---|---|---|
| [SPT](https://www.sp-tarkov.com/) | ✅ | Version **4.0** |
| [BepInEx](https://github.com/BepInEx/BepInEx) | ✅ | Included with SPT |
| [LifePMC](https://github.com/) | ✅ | Points are useless without it |

---

## Installation

1. Download the latest release
2. Drop `PointEditor.dll` into `BepInEx/plugins/`
3. Launch SPT, load any map, and press **F7** to open the editor

---

## Hotkeys

| Key | Action |
|---|---|
| **F7** | Toggle main point panel (add / delete main points) |
| **F8** | Place a new **sub-point** at your current position |
| **F9** | Toggle sub-point type: `pass` ↔ `stay` |
| **F10** | Open **Sub-point Menu** (manage, reassign, view by parent) |
| **F11** | Delete the nearest sub-point |

> All hotkeys can be rebound in the BepInEx Configuration Manager or by editing `BepInEx/config/com.pointeditor.mod.cfg`.

---

## Main Point Panel (F7)

Open with **F7**. Shows a list of all main points on the current map.

- **Add point** — places a main point at your current position; you can set a name and `wait_time` (how long bots explore this area)
- **Delete** — removes the selected main point and all its linked sub-points
- Point spheres are rendered in the world as **green** (normal) or **yellow** (you are within ~15 m)

---

## Sub-points (F8 + F10 + F11)

### Placing a sub-point

Stand at the desired location and press **F8**. A new sub-point is created and automatically linked to the **nearest main point**.

The sub-point panel appears — choose the type before moving on:

| Button | Effect |
|---|---|
| `> Пройти` (Pass) | Bot walks near, scans, moves on — shown as a **cyan** sphere |
| `| Стоять` (Stay) | Bot walks close, scans, waits — shown as a **pink** sphere |

You can also set `wait_time` (seconds) for `stay`-type sub-points here. Setting it to `0` uses the default from LifePMC's config.

### Deleting a sub-point

Press **F11** to delete the sub-point closest to you.

### Sub-point Menu (F10)

The menu has three sections:

**1. Point switcher** — buttons across the top, one per main point. Click a point to view its sub-points in the list below. The current parent of the selected sub-point is highlighted in **blue**. Points you are near show **`[*]`** in yellow. The point your crosshair is aimed at shows **`[>]`** in green.

**2. Sub-point list** — all sub-points belonging to the selected main point. Click a sub-point to select it. The sub-point your crosshair is aimed at is highlighted in green with a `[>]` prefix.

**3. Reassign section** — appears only when a sub-point is selected and more than one main point exists. Click any point button in this section to reassign the selected sub-point to that parent.

---

## Visual feedback

Spheres are rendered in the world at each point's position:

| Colour | Meaning |
|---|---|
| Green | Main point (normal) |
| Yellow | Main point (you are within ~15 m) |
| Cyan | `pass`-type sub-point |
| Bright cyan | `pass`-type sub-point (you are within ~5 m) |
| Pink | `stay`-type sub-point |
| Bright pink | `stay`-type sub-point (you are within ~5 m) |
| White | Any sphere your crosshair is currently aimed at |

---

## Saved files

PointEditor writes to `BepInEx/plugins/PointEditor/`:

| File | Contents |
|---|---|
| `<mapId>.json` | Main points for this map |
| `<mapId>_subpoints.json` | Sub-points for this map |

LifePMC reads from the same folder automatically on raid start.

### Main point format

```json
[
  {
    "id": "custom_bigmap_1",
    "map": "bigmap",
    "quest_name": "Custom",
    "zone_name": "ZoneSnipeTower",
    "x": 276.8,
    "y": 1.5,
    "z": -63.1,
    "wait_time": 120
  }
]
```

### Sub-point format

```json
[
  {
    "id": "sub_bigmap_1",
    "parent_id": "custom_bigmap_1",
    "map": "bigmap",
    "type": "pass",
    "x": 274.8,
    "y": 1.2,
    "z": -58.0,
    "wait_time": 0
  },
  {
    "id": "sub_bigmap_2",
    "parent_id": "custom_bigmap_1",
    "map": "bigmap",
    "type": "stay",
    "x": 260.9,
    "y": 2.1,
    "z": -75.3,
    "wait_time": 15
  }
]
```

| Field | Description |
|---|---|
| `id` | Unique identifier for this point |
| `parent_id` | ID of the main point this sub-point belongs to |
| `type` | `"pass"` or `"stay"` |
| `wait_time` | Seconds to wait (stay-type only; `0` = use LifePMC config default) |

You can also edit these files manually if needed — just make sure all `id` values are unique.

---

## Tips

- Place **4–8 sub-points** around each main point to give bots a realistic exploration pattern
- Mix `pass` and `stay` types: use `stay` near loot-dense spots (shelves, crates), `pass` for open areas and corridors
- Use the aimed-at highlighting (`[>]` in the menu) to quickly identify which sphere you are looking at before reassigning
- If a main point has **no sub-points at all**, LifePMC will make bots auto-wander randomly within 50 m — adding sub-points gives you precise control over the path
- All changes save immediately — no manual save needed

---

## Supported maps

PointEditor works on every map that has a NavMesh (all SPT maps). There are no map-specific restrictions. Just load the map, open the editor, and start placing points.

LifePMC currently ships with a pre-made point set for **Customs**. For all other maps you need to create points yourself using this tool.

---

## License

MIT
