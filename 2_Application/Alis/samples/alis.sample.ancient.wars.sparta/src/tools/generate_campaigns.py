#!/usr/bin/env python3
"""Generates the expanded campaign mission JSON files deterministically.

Creates four missions per playable faction (the original three plus nine new ones)
over five distinct 2D maps: pass, coast, desert, plain and islands.
Usage: python3 tools/generate_campaigns.py (from the sample directory)
"""
import json
import os

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
DATA = os.path.join(ROOT, "Assets", "Data")


def lt(en, es):
    return {"en": en, "es": es}


def grid(w, h, fill="."):
    return [[fill for _ in range(w)] for _ in range(h)]


def put(g, x, y, ch):
    if 0 <= y < len(g) and 0 <= x < len(g[0]):
        g[y][x] = ch


def fill_rect(g, x, y, w, h, ch):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            put(g, xx, yy, ch)


def fill_ellipse(g, cx, cy, rx, ry, ch):
    for yy in range(int(cy - ry), int(cy + ry) + 1):
        for xx in range(int(cx - rx), int(cx + rx) + 1):
            if ((xx - cx) / max(1e-3, rx)) ** 2 + ((yy - cy) / max(1e-3, ry)) ** 2 <= 1.0:
                put(g, xx, yy, ch)


def map_costa():
    w, h = 36, 28
    g = grid(w, h)
    fill_rect(g, 0, 22, w, 6, "~")
    fill_rect(g, 0, 21, w, 1, ",")
    fill_ellipse(g, 27, 20, 4, 3, "~")
    fill_ellipse(g, 5, 20, 3, 2, ",")
    fill_rect(g, 29, 0, 7, 4, "#")
    fill_ellipse(g, 6, 15, 3, 2, "f")
    fill_ellipse(g, 14, 7, 2, 2, "f")
    fill_ellipse(g, 30, 12, 2, 2, "f")
    return w, h, g


def map_desierto():
    w, h = 36, 28
    g = grid(w, h, ",")
    fill_rect(g, 31, 0, 5, h, "~")
    fill_rect(g, 30, 0, 1, h, ",")
    fill_ellipse(g, 8, 19, 2.5, 2, "~")
    fill_ellipse(g, 8, 17, 5, 3, "f")
    fill_rect(g, 0, 0, 6, 3, "#")
    fill_rect(g, 0, 24, 5, 4, "#")
    fill_ellipse(g, 18, 9, 2, 1.5, "#")
    fill_ellipse(g, 26, 20, 2.5, 1.5, "f")
    return w, h, g


def map_llanura():
    w, h = 32, 24
    g = grid(w, h)
    fill_ellipse(g, 1, 1, 4, 3, "#")
    fill_ellipse(g, 30, 1, 4, 3, "#")
    fill_ellipse(g, 2, 22, 4, 3, "#")
    fill_ellipse(g, 29, 22, 4, 3, "#")
    fill_ellipse(g, 15, 12, 3, 2, "f")
    fill_ellipse(g, 25, 14, 2, 2, "f")
    fill_ellipse(g, 9, 19, 2, 1.5, "~")
    return w, h, g


def map_islas():
    w, h = 36, 28
    g = grid(w, h, "~")
    fill_rect(g, 1, 2, 14, 24, ".")
    fill_rect(g, 21, 2, 14, 24, ".")
    fill_rect(g, 15, 20, 6, 2, ",")
    fill_ellipse(g, 5, 22, 3, 1.5, ",")
    fill_ellipse(g, 30, 22, 3, 1.5, ",")
    fill_ellipse(g, 7, 13, 2.5, 2, "f")
    fill_ellipse(g, 11, 6, 2, 1.5, "f")
    fill_ellipse(g, 26, 13, 2.5, 2, "f")
    fill_ellipse(g, 31, 8, 2, 1.5, "f")
    fill_ellipse(g, 4, 5, 2, 1.5, "#")
    fill_ellipse(g, 31, 5, 2, 1.5, "#")
    return w, h, g


MAPS = {"costa": map_costa, "desierto": map_desierto, "llanura": map_llanura, "islas": map_islas}


def build_map(kind, bases):
    w, h, g = MAPS[kind]()
    # nodes: deterministic placement away from bases and all main footprints
    blocked = set()
    for bx, by, bw, bh in bases:
        for yy in range(by - 3, by + bh + 3):
            for xx in range(bx - 3, bx + bw + 3):
                blocked.add((xx, yy))
    nodes = []
    def add(kind_name, cells, amount):
        for x, y in cells:
            if (x, y) in blocked:
                continue
            if not (0 <= x < w and 0 <= y < h) or g[y][x] not in ".,f":
                continue
            nodes.append({"kind": kind_name, "col": x, "row": y, "amount": amount})
            blocked.add((x, y))
    wood_cells = [(x, y) for y in range(2, h - 3, 2) for x in range(2, w - 3, 3) if g[y][x] == "f"]
    wood_cells += [(x, y) for y in range(4, h - 4, 3) for x in range(4, w - 4, 4) if g[y][x] in ".,"]
    add("wood", wood_cells[:14], 70)
    gold_candidates = [(7, 8), (8, 10), (w - 10, 12), (w - 12, 8), (w // 2, h - 6), (w // 2 - 3, 7)]
    add("gold", gold_candidates, 999999)
    hunt_candidates = [(9, 15), (w - 13, 16), (w // 2, h - 8), (11, 11), (w - 9, 18), (6, 18)]
    add("hunt", hunt_candidates, 60)
    return w, h, ["".join(row) for row in g], nodes


def faction_data(faction):
    if faction == "lacedemonios":
        return {
            "main": "acropolis", "barracks": "cuartel", "worker": "ilota",
            "army": ["psilo", "hoplita"], "hero": "leonidas",
            "composition": ["psilo", "hoplita", "perieco", "hoplita", "psilo", "hoplita"],
            "supportBuilding": "oraculo", "supportUnits": ["misterio"],
            "siegeBuilding": "taller_de_asedio", "siegeUnits": ["ariete"],
            "name": lt("Lacedaemonians", "Lacedemonios"),
        }
    if faction == "persas":
        return {
            "main": "tachara", "barracks": "cuartel_persa", "worker": "esclavo",
            "army": ["arquero_persa", "lancero_persa"], "hero": "jerjes",
            "composition": ["arquero_persa", "lancero_persa", "arquero_persa", "inmortal", "arquero_persa"],
            "supportBuilding": "salon_ritual", "supportUnits": ["acolito_de_fuego"],
            "siegeBuilding": "sala_de_trazado", "siegeUnits": ["ariete_persa"],
            "name": lt("Persians", "Persas"),
        }
    return {
        "main": "casa_del_faraon", "barracks": "cuartel_egipcio", "worker": "nubio",
        "army": ["arquero_egipcio", "guardia_del_faraon"], "hero": "inaros",
        "composition": ["guardia_del_faraon", "mighty_nadsez", "guardia_del_faraon", "mighty_nadsez"],
        "supportBuilding": "templo_egipcio", "supportUnits": ["sacerdote_de_horus"],
        "siegeBuilding": "taller_de_asedio_egipcio", "siegeUnits": ["ariete_egipcio"],
        "name": lt("Egyptians", "Egipcios"),
    }


def make_mission(mission_id, file_name, faction, enemy_faction, map_kind, name_en, name_es,
                 brief_en, brief_es, difficulty="normal", optional="gold", weather="clear"):
    p = faction_data(faction)
    e = faction_data(enemy_faction)
    kind = map_kind
    w, h, tiles, nodes = build_map(kind, [])
    if kind == "islas":
        p_main = (2, 4); e_main = (22, 4); p_barracks = (8, 15); e_barracks = (25, 14)
        p_base = (7, 10); e_base = (27, 10)
    else:
        p_main = (3, 4); e_main = (w - 8, 4); p_barracks = (10, 14); e_barracks = (w - 8, 9)
        p_base = (8, 8); e_base = (w - 11, 8)
    # Ensure main/building areas are flat walkable land and clear nodes there.
    for bx, by, bw, bh in [(p_main[0], p_main[1], 4, 4), (e_main[0], e_main[1], 4, 4),
                           (p_barracks[0], p_barracks[1], 3, 3), (e_barracks[0], e_barracks[1], 3, 3)]:
        for yy in range(by, by + bh):
            for xx in range(bx, bx + bw):
                if kind != "islas" or True:
                    if 0 <= xx < w and 0 <= yy < h and tiles[yy][xx] in "~#":
                        row = list(tiles[yy]); row[xx] = "."; tiles[yy] = "".join(row)
    avoided = set()
    for bx, by, bw, bh in [(p_main[0], p_main[1], 4, 4), (e_main[0], e_main[1], 4, 4),
                           (p_barracks[0], p_barracks[1], 3, 3), (e_barracks[0], e_barracks[1], 3, 3)]:
        for yy in range(by - 1, by + bh + 1):
            for xx in range(bx - 1, bx + bw + 1):
                avoided.add((xx, yy))
    nodes = [n for n in nodes if (n["col"], n["row"]) not in avoided and tiles[n["row"]][n["col"]] in ".,f"]

    def free_pos(x, y):
        gx, gy = int(x), int(y)
        return 0 <= gx < w and 0 <= gy < h and tiles[gy][gx] in ".,f" and (gx, gy) not in avoided

    initial_buildings = [
        {"def": p["main"], "owner": 0, "col": p_main[0], "row": p_main[1]},
        {"def": e["main"], "owner": 1, "col": e_main[0], "row": e_main[1]},
        {"def": e["barracks"], "owner": 1, "col": e_barracks[0], "row": e_barracks[1]},
    ]
    if kind != "islas":
        initial_buildings.append({"def": p["barracks"], "owner": 0, "col": p_barracks[0], "row": p_barracks[1]})

    initial_units = []
    def place_units(def_id, owner, cx, cy, count, offsets):
        made = 0
        for i in range(count):
            ox, oy = offsets[i % len(offsets)]
            x, y = cx + ox + 0.5, cy + oy + 0.5
            if free_pos(x, y):
                initial_units.append({"def": def_id, "owner": owner, "x": x, "y": y})
                made += 1
        return made

    worker_offsets = [(0, 0), (1, 0), (0, 1), (1, 1), (2, 0), (2, 1)]
    army_offsets = [(0, 3), (1, 3), (2, 3), (3, 3), (0, 4), (1, 4), (2, 4), (3, 4)]
    place_units(p["worker"], 0, p_base[0], p_base[1], 4, worker_offsets)
    place_units(p["army"][0], 0, p_base[0], p_base[1], 3, army_offsets)
    place_units(p["army"][1], 0, p_base[0], p_base[1], 3, army_offsets)
    place_units(e["worker"], 1, e_base[0], e_base[1], 3, worker_offsets)
    place_units(e["army"][0], 1, e_base[0], e_base[1], 3, army_offsets)
    place_units(e["army"][1], 1, e_base[0], e_base[1], 3, army_offsets)

    city = {"esparta": lt("Sparta", "Esparta"), "persia": lt("Persia", "Persia"), "egipto": lt("Egypt", "Egipto")}
    objectives = [
        {"id": "take_enemy_heart", "primary": True, "kind": "DestroyAll", "building": e["main"], "owner": 1,
         "text": lt(f"Destroy the enemy {e['main'].replace('_', ' ')}", f"Destruye el edificio principal enemigo ({e['main'].replace('_', ' ')})")},
        {"id": "hold_home", "primary": True, "kind": "ProtectBuilding", "building": p["main"], "owner": 0,
         "text": lt("Keep your main building standing", "Mantén en pie tu edificio principal")},
    ]
    if optional == "gold":
        objectives.append({"id": "war_chest", "primary": False, "kind": "CollectResource", "resource": "gold", "amount": 220,
                           "text": lt("Gather 220 gold (optional)", "Recauda 220 de oro (opcional)"),
                           "reward": {"gold": 60, "wood": 80, "food": 100}})
    elif optional == "area":
        ax, ay = (16, 10) if kind == "islas" else (w // 2, h // 2)
        objectives.append({"id": "hold_crossing", "primary": False, "kind": "CaptureArea", "owner": 0, "col": ax, "row": ay,
                           "radius": 2.5, "amount": 12,
                           "text": lt("Hold the crossing for 12 seconds (optional)", "Controla el cruce durante 12 segundos (opcional)"),
                           "reward": {"gold": 70, "wood": 70, "food": 120}})
    else:
        objectives.append({"id": "endure", "primary": False, "kind": "SurviveTime", "amount": 180,
                           "text": lt("Endure for three minutes (optional)", "Resiste durante tres minutos (opcional)"),
                           "reward": {"gold": 50, "wood": 50, "food": 90}})

    # Pick a valid node-free spawn location for triggers near player base.
    sx, sy = p_base[0] + 0.5, p_base[1] + 5.5
    triggers = [
        {"id": "opening_words", "once": True, "condition": "time", "time": 1.5, "action": "message",
         "message": lt(f"{name_en}: secure the approaches and prepare the assault.", f"{name_es}: asegura los accesos y prepara el asalto.")},
        {"id": "reinforcements", "once": True, "condition": "time", "time": 100.0, "action": "spawnUnits",
         "spawnOwner": 0, "spawnX": sx, "spawnY": sy, "units": [p["army"][1], p["army"][0]], "count": 2},
    ]
    mission = {
        "id": mission_id,
        "name": lt(name_en, name_es),
        "briefing": lt(brief_en, brief_es),
        "weather": weather,
        "map": {"width": w, "height": h, "tileSize": 32, "chunkSize": 8, "mapId": kind, "tiles": tiles},
        "nodes": nodes,
        "players": [
            {"id": 0, "name": p["name"], "faction": faction, "human": True, "gold": 170, "wood": 220, "food": 260},
            {"id": 1, "name": e["name"], "faction": enemy_faction, "human": False, "gold": 450, "wood": 450, "food": 2800},
        ],
        "initialBuildings": initial_buildings,
        "initialUnits": initial_units,
        "objectives": objectives,
        "triggers": triggers,
        "ai": {
            "owner": 1, "economicMode": True, "difficulty": difficulty,
            "incomePerSecond": {"gold": 1.2, "food": 2.4, "wood": 0.4},
            "barracks": e["barracks"], "composition": e["composition"],
            "supportBuilding": e["supportBuilding"], "supportUnits": e["supportUnits"],
            "siegeBuilding": e["siegeBuilding"], "siegeUnits": e["siegeUnits"],
            "maxUnits": 24, "garrison": 3, "waveFirstSeconds": 95, "waveIntervalSeconds": 60,
            "waveBaseSize": 3, "waveSizeGrowth": 2,
            "rallyX": e_base[0] + 0.5, "rallyY": e_base[1] + 4.5,
        },
    }
    with open(os.path.join(DATA, file_name), "w", encoding="utf-8") as fh:
        json.dump(mission, fh, ensure_ascii=False, indent=2)
        fh.write("\n")


NEW_MISSIONS = [
    # Sparta
    ("esparta_costa", "mission_esparta_costa.json", "lacedemonios", "persas", "costa",
     "The Iron Coast", "La costa de hierro",
     "Persian ships have landed on the iron coast. Hold the beachhead, gather timber, and throw their camp into the sea.",
     "Naves persas han desembarcado en la costa de hierro. Defiende la cabeza de playa, reúne madera y arroja su campamento al mar.",
     "normal", "area", "rain"),
    ("esparta_llanura", "mission_esparta_llanura.json", "lacedemonios", "persas", "llanura",
     "The Broken Phalanx", "La falange rota",
     "On the open plain discipline alone is not enough. Rebuild the line, drill new hoplites and break the Persian centre.",
     "En la llanura abierta la disciplina no basta. Recompón la línea, instruye nuevos hoplitas y rompe el centro persa.",
     "hard", "gold", "clear"),
    ("esparta_islas", "mission_esparta_islas.json", "lacedemonios", "persas", "islas",
     "The Sea Road", "El camino del mar",
     "Two islands and one narrow causeway stand between the fleets. Take the crossing and burn the Persian anchorage.",
     "Dos islas y un estrecho paso separan a las flotas. Toma el cruce y quema el fondeadero persa.",
     "normal", "area", "clear"),
    # Persia
    ("persia_desierto", "mission_persia_desierto.json", "persas", "egipcios", "desierto",
     "The Southern Satrapy", "La satrapía del sur",
     "The southern oasis has withheld its tribute. March across the dunes, take the crossing and bring the Nile valley to terms.",
     "El oasis del sur ha negado su tributo. Marcha por las dunas, toma el cruce y somete el valle del Nilo.",
     "normal", "gold", "dust"),
    ("persia_costa", "mission_persia_costa.json", "persas", "lacedemonios", "costa",
     "The Royal Fleet", "La flota real",
     "The Great King's ships need a safe harbour. Secure the shoreline, gather timber and break the enemy camp above the bay.",
     "Las naves del Gran Rey necesitan un puerto seguro. Asegura la orilla, reúne madera y rompe el campamento enemigo sobre la bahía.",
     "easy", "area", "rain"),
    ("persia_llanura", "mission_persia_llanura.json", "persas", "lacedemonios", "llanura",
     "The March of the Immortals", "La marcha de los Inmortales",
     "Open ground favours numbers and horse. Advance the Immortals, screen them with archers and crush the Greek camp before dusk.",
     "El terreno abierto favorece al número y al caballo. Avanza con los Inmortales, cubre la línea con arqueros y aplasta el campamento griego antes del anochecer.",
     "hard", "gold", "clear"),
    # Egypt
    ("egipto_desierto", "mission_egipto_desierto.json", "egipcios", "persas", "desierto",
     "The Oasis of Princes", "El oasis de los príncipes",
     "The oasis is the last well before the desert sea. Tend its fields, guard the temple and drive the Persian raiders from the dunes.",
     "El oasis es el último pozo antes del mar de arena. Cultiva sus campos, protege el templo y expulsa a los saqueadores persas de las dunas.",
     "normal", "area", "dust"),
    ("egipto_costa", "mission_egipto_costa.json", "egipcios", "persas", "costa",
     "The Mouths of the Nile", "Las bocas del Nilo",
     "Where the river meets the sea, every harbour is a prize. Fortify the delta, man the walls and break the Persian landing.",
     "Donde el río encuentra el mar, cada puerto es un premio. Fortifica el delta, tripula las murallas y rompe el desembarco persa.",
     "easy", "gold", "rain"),
    ("egipto_islas", "mission_egipto_islas.json", "egipcios", "persas", "islas",
     "The Great Green Sea", "El Gran Mar Verde",
     "Beyond the delta lies the Great Green Sea. Hold the island causeway, shelter the priests and destroy the invaders' citadel.",
     "Más allá del delta yace el Gran Mar Verde. Defiende el paso de las islas, protege a los sacerdotes y destruye la ciudadela invasora.",
     "hard", "area", "clear"),
]


def main():
    os.makedirs(DATA, exist_ok=True)
    for args in NEW_MISSIONS:
        make_mission(*args)
    print("campaign missions generated:", len(NEW_MISSIONS))


if __name__ == "__main__":
    main()
