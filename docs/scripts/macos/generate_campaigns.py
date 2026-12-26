#!/usr/bin/env python3
"""Generates the campaign, custom and special map mission JSON files deterministically.

Creates twelve campaign missions, nine custom-battle templates and three special
reward templates, each on its own larger, themed tile layout from docs/scripts/macos/map_layouts.py.
Usage: python3 docs/scripts/macos/generate_campaigns.py (from the repository root)
"""
import json
import os

import map_layouts

TOOLS = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.normpath(os.path.join(TOOLS, "..", "..", ".."))
SAMPLE_ROOT = os.path.join(REPO_ROOT, "2_Application", "Alis", "samples", "alis.sample.ancient.wars.sparta")
ROOT = os.path.join(SAMPLE_ROOT, "src")
DATA = os.path.join(ROOT, "Assets", "Data")

BUILDING_SIZES = {
    "acropolis": 4, "tachara": 4, "pharaohs_house": 4, "palace_of_the_pharaoh": 4,
    "barracks": 3, "persian_barracks": 3, "egyptian_barracks": 3,
    "persian_wood_storehouse": 2, "persian_food_storehouse": 2,
    "wood_storage": 2, "food_storage": 2, "storehouse": 2, "granary": 2,
}


def lt(en, es, fr):
    return {"en": en, "es": es, "fr": fr}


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




def map_strings(key):
    """Reads the localized name and briefing already used by the custom map catalogue."""
    name = {}
    briefing = {}
    for lang in ("en", "es", "fr"):
        path = os.path.join(DATA, "strings-" + lang + ".json")
        with open(path, encoding="utf-8") as fh:
            strings = json.load(fh)
        name[lang] = strings.get("map." + key + ".name", key)
        briefing[lang] = strings.get("map." + key + ".description", key)
    return name, briefing


def find_walkable(tiles, x, y, reserved=None):
    h, w = len(tiles), len(tiles[0])
    blocked = reserved or set()
    sx = max(0, min(w - 1, int(round(x))))
    sy = max(0, min(h - 1, int(round(y))))
    for radius in range(0, max(w, h)):
        best = None
        for dy in range(-radius, radius + 1):
            for dx in range(-radius, radius + 1):
                if max(abs(dx), abs(dy)) != radius:
                    continue
                nx, ny = sx + dx, sy + dy
                if 0 <= nx < w and 0 <= ny < h and tiles[ny][nx] in map_layouts.WALKABLE and (nx, ny) not in blocked:
                    dist = dx * dx + dy * dy
                    if best is None or dist < best[0]:
                        best = (dist, nx, ny)
        if best is not None:
            return best[1] + 0.5, best[2] + 0.5
    return sx + 0.5, sy + 0.5


def write_mission(file_name, mission):
    path = os.path.join(DATA, file_name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(mission, fh, ensure_ascii=False, indent=2)
        fh.write("\n")


def make_mission(mission_id, file_name, faction, enemy_faction, map_key, name, briefing,
                 difficulty="normal", optional="gold", weather="clear"):
    p = faction_data(faction)
    e = faction_data(enemy_faction)
    w, h, _ = map_layouts.LAYOUTS[map_key]()
    bases = map_layouts.base_coords(map_key, w, h)
    p_main, e_main = bases["p_main"], bases["e_main"]
    p_barracks, e_barracks = bases["p_barracks"], bases["e_barracks"]
    p_base, e_base = bases["p_base"], bases["e_base"]

    w, h, grid = map_layouts.layout_grid(map_key, bases)
    tiles = ["".join(row) for row in grid]

    avoided = set()
    for key, size in (("p_main", 4), ("e_main", 4), ("p_barracks", 3), ("e_barracks", 3)):
        bx, by = bases[key]
        for yy in range(by - 1, by + size + 1):
            for xx in range(bx - 1, bx + size + 1):
                avoided.add((xx, yy))

    initial_buildings = [
        {"def": p["main"], "owner": 0, "col": p_main[0], "row": p_main[1]},
        {"def": e["main"], "owner": 1, "col": e_main[0], "row": e_main[1]},
        {"def": e["barracks"], "owner": 1, "col": e_barracks[0], "row": e_barracks[1]},
        {"def": p["barracks"], "owner": 0, "col": p_barracks[0], "row": p_barracks[1]},
    ]
    fortify_base(initial_buildings, 1, enemy_faction, e_main[0], e_main[1], tiles, [], avoided)

    def free_pos(x, y):
        gx, gy = int(x), int(y)
        return 0 <= gx < w and 0 <= gy < h and tiles[gy][gx] in map_layouts.WALKABLE and (gx, gy) not in avoided

    initial_units = []

    def place_units(def_id, owner, cx, cy, count, offsets):
        for i in range(count):
            ox, oy = offsets[i % len(offsets)]
            x, y = cx + ox + 0.5, cy + oy + 0.5
            if free_pos(x, y):
                initial_units.append({"def": def_id, "owner": owner, "x": x, "y": y})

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
        ax, ay = find_walkable(tiles, w // 2, h // 2, avoided)
        objectives.append({"id": "hold_crossing", "primary": False, "kind": "CaptureArea", "owner": 0,
                           "col": int(ax), "row": int(ay), "radius": 2.5, "amount": 12,
                           "text": lt("Hold the crossing for 12 seconds (optional)", "Controla el cruce durante 12 segundos (opcional)", "Tenir le passage pendant 12 secondes (facultatif)"),
                           "reward": {"gold": 70, "wood": 70, "food": 120}})
    else:
        objectives.append({"id": "endure", "primary": False, "kind": "SurviveTime", "amount": 180,
                           "text": lt("Endure for three minutes (optional)", "Resiste durante tres minutos (opcional)", "Tenir trois minutes (facultatif)"),
                           "reward": {"gold": 50, "wood": 50, "food": 90}})

    sx, sy = find_walkable(tiles, p_base[0], p_base[1] + 5, avoided)
    triggers = [
        {"id": "opening_words", "once": True, "condition": "time", "time": 1.5, "action": "message",
         "message": lt(f"{name['en']}: secure the approaches and prepare the assault.",
                       f"{name['es']}: asegura los accesos y prepara el asalto.",
                       f"{name['fr']}: sécurisez les accès et préparez l’assaut.")},
        {"id": "reinforcements", "once": True, "condition": "time", "time": 100.0, "action": "spawnUnits",
         "spawnOwner": 0, "spawnX": sx, "spawnY": sy, "units": [p["army"][1], p["army"][0]], "count": 2},
    ]

    reserved = map_layouts.reserved_for_buildings(initial_buildings, initial_units, BUILDING_SIZES)
    reserved |= map_layouts.reserved_for_skirmish(w, h)
    if mission_id == "testing_grounds":
        for y in range(8, 31):
            for x in range(8, 37):
                reserved.add((x, y))
        for col, row in map_layouts.testing_anchor_cells(w, h):
            for y in range(row - 2, row + 7):
                for x in range(col - 2, col + 7):
                    reserved.add((x, y))
        # Keep resource nodes at least six tiles away from every map edge.
        for y in range(h):
            for x in range(w):
                if x < 6 or y < 6 or x >= w - 6 or y >= h - 6:
                    reserved.add((x, y))
    nodes = map_layouts.build_nodes(map_key, tiles, reserved=reserved, extra_reserved=avoided)

    rally_x, rally_y = find_walkable(tiles, e_base[0], e_base[1] + 4, avoided)
    mission = {
        "id": mission_id,
        "name": name,
        "briefing": briefing,
        "weather": weather,
        "map": {"width": w, "height": h, "tileSize": 32, "chunkSize": 8, "mapId": map_key, "tiles": tiles},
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
            "rallyX": rally_x, "rallyY": rally_y,
        },
    }
    write_mission(file_name, mission)
    return mission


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


CUSTOM_MAPS = [
    ("waterway", "mission_custom_waterway.json", "lacedaemonians", "persians", "custom_waterway", "rain", "area", "normal"),
    ("thirst", "mission_custom_thirst.json", "egyptians", "persians", "custom_thirst", "dust", "gold", "normal"),
    ("six_roads", "mission_custom_six_roads.json", "persians", "lacedaemonians", "custom_six_roads", "clear", "area", "normal"),
    ("oasis", "mission_custom_oasis.json", "egyptians", "persians", "custom_oasis", "clear", "area", "easy"),
    ("archipelago", "mission_custom_archipelago.json", "lacedaemonians", "persians", "custom_archipelago", "clear", "gold", "normal"),
    ("ancient_sign", "mission_custom_ancient_sign.json", "egyptians", "persians", "custom_ancient_sign", "dust", "area", "normal"),
    ("over_the_river", "mission_custom_over_the_river.json", "persians", "lacedaemonians", "custom_over_the_river", "clear", "gold", "easy"),
    ("lake_of_war", "mission_custom_lake_of_war.json", "lacedaemonians", "persians", "custom_lake_of_war", "clear", "gold", "normal"),
    ("eternal_enmity", "mission_custom_eternal_enmity.json", "egyptians", "persians", "custom_eternal_enmity", "dust", "area", "hard"),
]

SPECIAL_MAPS = [
    ("special_hot_gates", "mission_special_hot_gates.json", "lacedaemonians", "persians", "special_hot_gates", "clear", "area", "normal"),
    ("special_royal_road", "mission_special_royal_road.json", "persians", "lacedaemonians", "special_royal_road", "dust", "gold", "hard"),
    ("special_nile_delta", "mission_special_nile_delta.json", "egyptians", "persians", "special_nile_delta", "rain", "area", "normal"),
]

DEBUG_MAPS = [
    ("testing_grounds", "mission_testing_grounds.json", "lacedaemonians", "persians", "custom_testing_grounds", "clear", "area", "normal"),
]


def main():
    os.makedirs(DATA, exist_ok=True)
    for args in NEW_MISSIONS:
        mission_id, file_name, faction, enemy_faction, kind, name_en, name_es, name_fr,             brief_en, brief_es, brief_fr, difficulty, optional, weather = args
        make_mission(mission_id, file_name, faction, enemy_faction, mission_id,
                     lt(name_en, name_es, name_fr), lt(brief_en, brief_es, brief_fr),
                     difficulty, optional, weather)
    for key, file_name, faction, enemy_faction, map_key, weather, optional, difficulty in CUSTOM_MAPS:
        name, briefing = map_strings(key)
        make_mission(key, file_name, faction, enemy_faction, map_key, name, briefing,
                     difficulty, optional, weather)
    for key, file_name, faction, enemy_faction, map_key, weather, optional, difficulty in SPECIAL_MAPS:
        name, briefing = map_strings(key)
        make_mission(key, file_name, faction, enemy_faction, map_key, name, briefing,
                     difficulty, optional, weather)
    for key, file_name, faction, enemy_faction, map_key, weather, optional, difficulty in DEBUG_MAPS:
        name, briefing = map_strings(key)
        make_mission(key, file_name, faction, enemy_faction, map_key, name, briefing,
                     difficulty, optional, weather)
    print("missions generated:", len(NEW_MISSIONS) + len(CUSTOM_MAPS) + len(SPECIAL_MAPS) + len(DEBUG_MAPS))


if __name__ == "__main__":
    main()
