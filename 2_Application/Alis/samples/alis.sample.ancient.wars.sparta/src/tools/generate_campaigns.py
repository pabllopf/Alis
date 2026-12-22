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


def lt(en, es, fr):
    return {"en": en, "es": es, "fr": fr}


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


def map_coast():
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


def map_desert():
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


def map_plain():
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


def map_islands():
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


MAPS = {"coast": map_coast, "desert": map_desert, "plain": map_plain, "islands": map_islands}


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
    if faction == "lacedaemonians":
        return {
            "main": "acropolis", "barracks": "barracks", "worker": "helot",
            "army": ["psiloi", "hoplite"], "hero": "leonidas",
            "composition": ["psiloi", "hoplite", "spartiate", "hoplite", "psiloi", "hoplite"],
            "supportBuilding": "oracle", "supportUnits": ["mystery"],
            "siegeBuilding": "siege_workshop", "siegeUnits": ["battering_ram"],
            "name": lt("Lacedaemonians", "Lacedemonios", "Lacédémoniens"),
        }
    if faction == "persians":
        return {
            "main": "tachara", "barracks": "persian_barracks", "worker": "persian_slave",
            "army": ["persian_archer", "persian_spearman"], "hero": "xerxes",
            "composition": ["persian_archer", "persian_spearman", "persian_archer", "immortal", "persian_archer"],
            "supportBuilding": "ritual_hall", "supportUnits": ["fire_acolyte"],
            "siegeBuilding": "hall_of_records", "siegeUnits": ["persian_battering_ram"],
            "name": lt("Persians", "Persas", "Perses"),
        }
    return {
        "main": "pharaohs_house", "barracks": "egyptian_barracks", "worker": "nubian_mercenary",
        "army": ["egyptian_archer", "pharaohs_guard"], "hero": "inaros",
        "composition": ["pharaohs_guard", "mighty_nadsez", "pharaohs_guard", "mighty_nadsez"],
        "supportBuilding": "egyptian_temple", "supportUnits": ["priest_of_horus"],
        "siegeBuilding": "egyptian_siege_workshop", "siegeUnits": ["egyptian_battering_ram", "heavy_battle_chariot", "stone_thrower"],
        "name": lt("Egyptians", "Egipcios", "Égyptiens"),
    }


FACTION_FORT = {
    "lacedaemonians": ("stone_wall", "gate", "stake_trap", "stone_trap"),
    "persians": ("persian_stone_wall", "persian_gate", "persian_stake_trap", "persian_stone_trap"),
    "egyptians": ("egyptian_stone_wall", "egyptian_gate", "egyptian_stake_trap", "egyptian_stone_trap"),
}


def fortify_base(initial_buildings, owner, faction, main_col, main_row, tiles, nodes, avoided):
    """Adds a walled ring, gate and two gate traps around a 4x4 main building."""
    wall, gate, stake, stone = FACTION_FORT[faction]
    width, height = len(tiles[0]), len(tiles)
    min_col, max_col = main_col - 2, main_col + 5
    min_row, max_row = main_row - 2, main_row + 5

    node_cells = {(n["col"], n["row"]) for n in nodes}

    def cell_free(x, y):
        return 0 <= x < width and 0 <= y < height and tiles[y][x] in ".,f" and (x, y) not in avoided and (x, y) not in node_cells

    gate_col, gate_row = -1, max_row
    for candidate in (main_col + 2, main_col + 1, main_col + 3, main_col, main_col + 4, min_col, max_col, main_col - 1):
        if min_col <= candidate <= max_col and cell_free(candidate, max_row):
            gate_col, gate_row = candidate, max_row
            break
    if gate_col < 0:
        for row in range(min_row, max_row + 1):
            for col in range(min_col, max_col + 1):
                if (col in (min_col, max_col) or row in (min_row, max_row)) and cell_free(col, row):
                    gate_col, gate_row = col, row
                    break
            if gate_col >= 0:
                break
    if gate_col < 0:
        return

    nodes[:] = [n for n in nodes if not (min_col <= n["col"] <= max_col and min_row <= n["row"] <= max_row)]
    node_cells = {(n["col"], n["row"]) for n in nodes}
    wall_cells = []
    for row in range(min_row, max_row + 1):
        for col in range(min_col, max_col + 1):
            if col not in (min_col, max_col) and row not in (min_row, max_row):
                continue
            if (col, row) == (gate_col, gate_row) or not cell_free(col, row):
                continue
            wall_cells.append((col, row))
    if len(wall_cells) < 8:
        return

    initial_buildings.append({"def": gate, "owner": owner, "col": gate_col, "row": gate_row})
    for col, row in wall_cells:
        initial_buildings.append({"def": wall, "owner": owner, "col": col, "row": row})
    if gate_row == max_row:
        trap_row = max_row + 2
        if cell_free(gate_col, trap_row):
            initial_buildings.append({"def": stake, "owner": owner, "col": gate_col, "row": trap_row})
        if cell_free(gate_col - 1, trap_row):
            initial_buildings.append({"def": stone, "owner": owner, "col": gate_col - 1, "row": trap_row})
    for row in range(min_row, max_row + 1):
        for col in range(min_col, max_col + 1):
            avoided.add((col, row))


def make_mission(mission_id, file_name, faction, enemy_faction, map_kind, name_en, name_es, name_fr,
                 brief_en, brief_es, brief_fr, difficulty="normal", optional="gold", weather="clear"):
    p = faction_data(faction)
    e = faction_data(enemy_faction)
    kind = map_kind
    w, h, tiles, nodes = build_map(kind, [])
    if kind == "islands":
        p_main = (2, 4); e_main = (24, 4); p_barracks = (8, 15); e_barracks = (25, 14)
        p_base = (7, 10); e_base = (28, 11)
    else:
        p_main = (3, 4); e_main = (w - 12, 6); p_barracks = (10, 14); e_barracks = (w - 8, 13)
        p_base = (8, 8); e_base = (w - 14, 12)
    # Ensure main/building areas are flat walkable land and clear nodes there.
    for bx, by, bw, bh in [(p_main[0], p_main[1], 4, 4), (e_main[0], e_main[1], 4, 4),
                           (p_barracks[0], p_barracks[1], 3, 3), (e_barracks[0], e_barracks[1], 3, 3)]:
        for yy in range(by, by + bh):
            for xx in range(bx, bx + bw):
                if kind != "islands" or True:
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
    if kind != "islands":
        initial_buildings.append({"def": p["barracks"], "owner": 0, "col": p_barracks[0], "row": p_barracks[1]})
    fortify_base(initial_buildings, 1, enemy_faction, e_main[0], e_main[1], tiles, nodes, avoided)
    for node in nodes:
        avoided.add((node["col"], node["row"]))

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

    target_text = {
        "acropolis": lt("Destroy the Lacedaemonian Acropolis", "Destruye la Acrópolis lacedemonia", "Détruire l’Acropole lacédémonienne"),
        "tachara": lt("Destroy the Tachara palace", "Destruye el palacio Tachara", "Détruire le palais Tachara"),
        "pharaohs_house": lt("Destroy the palace of the Pharaoh", "Destruye el palacio del Faraón", "Détruire le palais du Pharaon"),
    }
    objectives = [
        {"id": "take_enemy_heart", "primary": True, "kind": "DestroyAll", "building": e["main"], "owner": 1,
         "text": target_text[e["main"]]},
        {"id": "hold_home", "primary": True, "kind": "ProtectBuilding", "building": p["main"], "owner": 0,
         "text": lt("Keep your main building standing", "Mantén en pie tu edificio principal", "Garder votre bâtiment principal debout")},
    ]
    if optional == "gold":
        objectives.append({"id": "war_chest", "primary": False, "kind": "CollectResource", "resource": "gold", "amount": 220,
                           "text": lt("Gather 220 gold (optional)", "Recauda 220 de oro (opcional)", "Récolter 220 d’or (facultatif)"),
                           "reward": {"gold": 60, "wood": 80, "food": 100}})
    elif optional == "area":
        ax, ay = (16, 10) if kind == "islands" else (w // 2, h // 2)
        objectives.append({"id": "hold_crossing", "primary": False, "kind": "CaptureArea", "owner": 0, "col": ax, "row": ay,
                           "radius": 2.5, "amount": 12,
                           "text": lt("Hold the crossing for 12 seconds (optional)", "Controla el cruce durante 12 segundos (opcional)", "Tenir le passage pendant 12 secondes (facultatif)"),
                           "reward": {"gold": 70, "wood": 70, "food": 120}})
    else:
        objectives.append({"id": "endure", "primary": False, "kind": "SurviveTime", "amount": 180,
                           "text": lt("Endure for three minutes (optional)", "Resiste durante tres minutos (opcional)", "Tenir trois minutes (facultatif)"),
                           "reward": {"gold": 50, "wood": 50, "food": 90}})

    # Pick a valid node-free spawn location for triggers near player base.
    sx, sy = p_base[0] + 0.5, p_base[1] + 5.5
    triggers = [
        {"id": "opening_words", "once": True, "condition": "time", "time": 1.5, "action": "message",
         "message": lt(f"{name_en}: secure the approaches and prepare the assault.", f"{name_es}: asegura los accesos y prepara el asalto.", f"{name_fr}: sécurisez les accès et préparez l’assaut.")},
        {"id": "reinforcements", "once": True, "condition": "time", "time": 100.0, "action": "spawnUnits",
         "spawnOwner": 0, "spawnX": sx, "spawnY": sy, "units": [p["army"][1], p["army"][0]], "count": 2},
    ]
    mission = {
        "id": mission_id,
        "name": lt(name_en, name_es, name_fr),
        "briefing": lt(brief_en, brief_es, brief_fr),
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
    ("sparta_coast", "mission_sparta_coast.json", "lacedaemonians", "persians", "coast",
     "The Iron Coast", "La costa de hierro", "La côte de fer",
     "Persian ships have landed on the iron coast. Hold the beachhead, gather timber, and throw their camp into the sea.",
     "Naves persas han desembarcado en la costa de hierro. Defiende la cabeza de playa, reúne madera y arroja su campamento al mar.",
     "Des navires perses ont débarqué sur la côte de fer. Tenez la tête de pont, récoltez du bois et jetez leur camp à la mer.",
     "normal", "area", "rain"),
    ("sparta_plain", "mission_sparta_plain.json", "lacedaemonians", "persians", "plain",
     "The Broken Phalanx", "La falange rota", "La phalange brisée",
     "On the open plain discipline alone is not enough. Rebuild the line, drill new hoplites and break the Persian centre.",
     "En la llanura abierta la disciplina no basta. Recompón la línea, instruye nuevos hoplitas y rompe el centro persa.",
     "Dans la plaine ouverte, la discipline seule ne suffit pas. Reformez la ligne, entraînez de nouveaux hoplites et brisez le centre perse.",
     "hard", "gold", "clear"),
    ("sparta_islands", "mission_sparta_islands.json", "lacedaemonians", "persians", "islands",
     "The Sea Road", "El camino del mar", "La route des mers",
     "Two islands and one narrow causeway stand between the fleets. Take the crossing and burn the Persian anchorage.",
     "Dos islas y un estrecho paso separan a las flotas. Toma el cruce y quema el fondeadero persa.",
     "Deux îles et une étroite chaussée séparent les flottes. Prenez le passage et brûlez le mouillage perse.",
     "normal", "area", "clear"),
    # Persia
    ("persia_desert", "mission_persia_desert.json", "persians", "egyptians", "desert",
     "The Southern Satrapy", "La satrapía del sur", "La satrapie du Sud",
     "The southern oasis has withheld its tribute. March across the dunes, take the crossing and bring the Nile valley to terms.",
     "El oasis del sur ha negado su tributo. Marcha por las dunas, toma el cruce y somete el valle del Nilo.",
     "L’oasis du sud a refusé son tribut. Marchez à travers les dunes, prenez le passage et soumettez la vallée du Nil.",
     "normal", "gold", "dust"),
    ("persia_coast", "mission_persia_coast.json", "persians", "lacedaemonians", "coast",
     "The Royal Fleet", "La flota real", "La flotte royale",
     "The Great King's ships need a safe harbour. Secure the shoreline, gather timber and break the enemy camp above the bay.",
     "Las naves del Gran Rey necesitan un puerto seguro. Asegura la orilla, reúne madera y rompe el campamento enemigo sobre la bahía.",
     "Les navires du Grand Roi ont besoin d’un port sûr. Sécurisez le rivage, récoltez du bois et brisez le camp ennemi au-dessus de la baie.",
     "easy", "area", "rain"),
    ("persia_plain", "mission_persia_plain.json", "persians", "lacedaemonians", "plain",
     "The March of the Immortals", "La marcha de los Inmortales", "La marche des Immortels",
     "Open ground favours numbers and horse. Advance the Immortals, screen them with archers and crush the Greek camp before dusk.",
     "El terreno abierto favorece al número y al caballo. Avanza con los Inmortales, cubre la línea con arqueros y aplasta el campamento griego antes del anochecer.",
     "Le terrain ouvert favorise le nombre et la cavalerie. Avancez les Immortels, couvrez-les avec des archers et écrasez le camp grec avant la nuit.",
     "hard", "gold", "clear"),
    # Egypt
    ("egypt_desert", "mission_egypt_desert.json", "egyptians", "persians", "desert",
     "The Oasis of Princes", "El oasis de los príncipes", "L’oasis des princes",
     "The oasis is the last well before the desert sea. Tend its fields, guard the temple and drive the Persian raiders from the dunes.",
     "El oasis es el último pozo antes del mar de arena. Cultiva sus campos, protege el templo y expulsa a los saqueadores persas de las dunas.",
     "L’oasis est le dernier puits avant la mer de sable. Cultivez ses champs, gardez le temple et chassez les pillards perses des dunes.",
     "normal", "area", "dust"),
    ("egypt_coast", "mission_egypt_coast.json", "egyptians", "persians", "coast",
     "The Mouths of the Nile", "Las bocas del Nilo", "Les bouches du Nil",
     "Where the river meets the sea, every harbour is a prize. Fortify the delta, man the walls and break the Persian landing.",
     "Donde el río encuentra el mar, cada puerto es un premio. Fortifica el delta, tripula las murallas y rompe el desembarco persa.",
     "Là où le fleuve rejoint la mer, chaque port est un prix. Fortifiez le delta, garnissez les murs et repoussez le débarquement perse.",
     "easy", "gold", "rain"),
    ("egypt_islands", "mission_egypt_islands.json", "egyptians", "persians", "islands",
     "The Great Green Sea", "El Gran Mar Verde", "La Grande Mer Verte",
     "Beyond the delta lies the Great Green Sea. Hold the island causeway, shelter the priests and destroy the invaders' citadel.",
     "Más allá del delta yace el Gran Mar Verde. Defiende el paso de las islas, protege a los sacerdotes y destruye la ciudadela invasora.",
     "Au-delà du delta s’étend la Grande Mer Verte. Tenez la chaussée des îles, abritez les prêtres et détruisez la citadelle des envahisseurs.",
     "hard", "area", "clear"),
]


def main():
    os.makedirs(DATA, exist_ok=True)
    for args in NEW_MISSIONS:
        make_mission(*args)
    print("campaign missions generated:", len(NEW_MISSIONS))


if __name__ == "__main__":
    main()
