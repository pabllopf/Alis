//  --------------------------------------------------------------------------
//  File:WikiCatalog.cs
//  Alis: Aegean Wars — data-driven in-game encyclopedia (units, buildings, techs, equipment, factions, missions, guide)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Wiki
{
    /// <summary>Categories shown as tabs in the in-game encyclopedia.</summary>
    public enum WikiCategory
    {
        /// <summary>
        /// The units wiki category
        /// </summary>
        Units = 0,
        /// <summary>
        /// The buildings wiki category
        /// </summary>
        Buildings = 1,
        /// <summary>
        /// The technologies wiki category
        /// </summary>
        Technologies = 2,
        /// <summary>
        /// The equipment wiki category
        /// </summary>
        Equipment = 3,
        /// <summary>
        /// The factions wiki category
        /// </summary>
        Factions = 4,
        /// <summary>
        /// The missions wiki category
        /// </summary>
        Missions = 5,
        /// <summary>
        /// The guide wiki category
        /// </summary>
        Guide = 6
    }

    /// <summary>Visual role of one line in the wiki detail pane.</summary>
    public enum WikiLineKind
    {
        /// <summary>
        /// The normal wiki line kind
        /// </summary>
        Normal = 0,
        /// <summary>
        /// The heading wiki line kind
        /// </summary>
        Heading = 1,
        /// <summary>
        /// The accent wiki line kind
        /// </summary>
        Accent = 2,
        /// <summary>
        /// The muted wiki line kind
        /// </summary>
        Muted = 3
    }

    /// <summary>Clickable cross-reference inside one wiki line, pointing to another entry.</summary>
    public sealed class WikiLink
    {
        /// <summary>Target category index (<see cref="WikiCategory" />).</summary>
        public int Category { get; set; }
        /// <summary>Target entry id inside the category.</summary>
        public string EntryId { get; set; } = string.Empty;
        /// <summary>Localized name of the target entry, used for tooltips.</summary>
        public string TargetName { get; set; } = string.Empty;
        /// <summary>Zero-based character offset of the link inside the line text.</summary>
        public int Start { get; set; }
        /// <summary>Number of characters covered by the link.</summary>
        public int Length { get; set; }
    }

    /// <summary>One formatted line of an encyclopedia article.</summary>
    public sealed class WikiLine
    {
        /// <summary>
        /// Gets or sets the value of the text
        /// </summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public WikiLineKind Kind { get; set; }
        /// <summary>Clickable references mentioned in this line, ordered by position.</summary>
        public List<WikiLink> Links { get; } = new List<WikiLink>();
    }

    /// <summary>One encyclopedia entry inside a category.</summary>
    public sealed class WikiEntry
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the subtitle
        /// </summary>
        public string Subtitle { get; set; } = string.Empty;
        /// <summary>Sprite file used for the portrait card (u_*.bmp / b_*.bmp), or empty.</summary>
        public string PortraitSprite { get; set; } = string.Empty;
        /// <summary>Icon name (ui_i_&lt;name&gt;.bmp) used when no portrait is available.</summary>
        public string Icon { get; set; } = string.Empty;
        /// <summary>
        /// Gets the value of the lines
        /// </summary>
        public List<WikiLine> Lines { get; } = new List<WikiLine>();
    }

    /// <summary>Builds localized encyclopedia entries directly from game JSON data.</summary>
    public static class WikiCatalog
    {
        /// <summary>Number of tabs/categories in the encyclopedia.</summary>
        public const int CategoryCount = 7;

        /// <summary>Number of list rows visible in the wiki list panel.</summary>
        public const int ListVisibleRows = 19;

        /// <summary>Localization keys of category tab labels in enum order.</summary>
        public static readonly string[] CategoryLabelKeys =
        {
            "wiki.tab.units", "wiki.tab.buildings", "wiki.tab.technologies", "wiki.tab.equipment",
            "wiki.tab.factions", "wiki.tab.missions", "wiki.tab.guide"
        };

        /// <summary>Icon names of category tabs in enum order.</summary>
        public static readonly string[] CategoryIcons =
        {
            "soldier", "building", "tech", "weapon", "faction", "missions", "guide"
        };

        /// <summary>
        /// The guide ids
        /// </summary>
        private static readonly string[] GuideIds =
        {
            "economy", "combat", "siege", "defenses", "mounts", "naval", "support", "ai", "saving", "controls", "climate"
        };

        /// <summary>Builds all entries of a category for the current language.</summary>
        /// <param name="db">Game database.</param>
        /// <param name="category">Category index (0-6).</param>
        /// <returns>Entries in deterministic data order.</returns>
        public static List<WikiEntry> Build(GameDatabase db, int category)
        {
            List<WikiEntry> entries = new List<WikiEntry>();
            if (db == null)
            {
                return entries;
            }

            switch ((WikiCategory) category)
            {
                case WikiCategory.Units:
                    foreach (UnitDef unit in db.Units) entries.Add(BuildUnit(db, unit));
                    break;
                case WikiCategory.Buildings:
                    foreach (BuildingDef building in db.Buildings) entries.Add(BuildBuilding(db, building));
                    break;
                case WikiCategory.Technologies:
                    foreach (TechDef tech in db.Techs) entries.Add(BuildTech(db, tech));
                    break;
                case WikiCategory.Equipment:
                    foreach (EquipmentDef equipment in db.Equipment) entries.Add(BuildEquipment(db, equipment));
                    break;
                case WikiCategory.Factions:
                    foreach (FactionDef faction in db.Factions) entries.Add(BuildFaction(db, faction));
                    break;
                case WikiCategory.Missions:
                    for (int i = 0; i < MissionCatalog.Missions.Count; i++) entries.Add(BuildMission(db, MissionCatalog.Missions[i]));
                    break;
                case WikiCategory.Guide:
                    for (int i = 0; i < GuideIds.Length; i++) entries.Add(BuildGuide(GuideIds[i]));
                    break;
            }

            LinkEntries(db, category, entries);
            return entries;
        }

        /// <summary>
        /// The wiki link target class
        /// </summary>
        private sealed class WikiLinkTarget
        {
            /// <summary>
            /// The category
            /// </summary>
            public int Category;
            /// <summary>
            /// The empty
            /// </summary>
            public string EntryId = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Name = string.Empty;
            /// <summary>
            /// The list
            /// </summary>
            public List<string> Variants = new List<string>();
        }

        /// <summary>
        /// Builds the link targets using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <returns>The targets</returns>
        private static List<WikiLinkTarget> BuildLinkTargets(GameDatabase db)
        {
            List<WikiLinkTarget> targets = new List<WikiLinkTarget>();
            foreach (UnitDef unit in db.Units)
            {
                AddLinkTarget(targets, (int) WikiCategory.Units, unit.Id, Loc.T(unit.Name));
            }

            foreach (BuildingDef building in db.Buildings)
            {
                AddLinkTarget(targets, (int) WikiCategory.Buildings, building.Id, Loc.T(building.Name));
            }

            foreach (TechDef tech in db.Techs)
            {
                AddLinkTarget(targets, (int) WikiCategory.Technologies, tech.Id, Loc.T(tech.Name));
            }

            foreach (EquipmentDef equipment in db.Equipment)
            {
                AddLinkTarget(targets, (int) WikiCategory.Equipment, equipment.Id, Loc.T(equipment.Name));
            }

            foreach (FactionDef faction in db.Factions)
            {
                AddLinkTarget(targets, (int) WikiCategory.Factions, faction.Id, Loc.T(faction.Name), FactionAliases(faction.Id));
            }

            foreach (MissionInfo mission in MissionCatalog.Missions)
            {
                AddLinkTarget(targets, (int) WikiCategory.Missions, mission.Id, Loc.T(mission.Name));
            }

            for (int i = 0; i < GuideIds.Length; i++)
            {
                string id = GuideIds[i];
                AddLinkTarget(targets, (int) WikiCategory.Guide, id, Loc.T("wiki.guide." + id + ".title"));
            }

            return targets;
        }

        /// <summary>
        /// Factions the aliases using the specified faction id
        /// </summary>
        /// <param name="factionId">The faction id</param>
        /// <returns>The string array</returns>
        private static string[] FactionAliases(string factionId)
        {
            string code = Loc.CurrentCode;
            switch (factionId)
            {
                case "lacedaemonians":
                    if (code == "es") return new[] { "Esparta", "Espartano", "Espartanos" };
                    if (code == "fr") return new[] { "Sparte", "Spartiate", "Spartiates" };
                    return new[] { "Sparta", "Spartan", "Spartans" };
                case "persians":
                    if (code == "es") return new[] { "Persia", "Persa", "Persas" };
                    if (code == "fr") return new[] { "Perse", "Persan", "Persans" };
                    return new[] { "Persia", "Persian", "Persians" };
                case "egyptians":
                    if (code == "es") return new[] { "Egipto", "Egipcio", "Egipcios" };
                    if (code == "fr") return new[] { "Égypte", "Égyptien", "Égyptiens" };
                    return new[] { "Egypt", "Egyptian", "Egyptians" };
                default:
                    return null;
            }
        }

        /// <summary>
        /// Adds the link target using the specified targets
        /// </summary>
        /// <param name="targets">The targets</param>
        /// <param name="category">The category</param>
        /// <param name="entryId">The entry id</param>
        /// <param name="name">The name</param>
        /// <param name="aliases">The aliases</param>
        private static void AddLinkTarget(List<WikiLinkTarget> targets, int category, string entryId, string name, string[] aliases = null)
        {
            if (string.IsNullOrWhiteSpace(entryId) || string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            WikiLinkTarget target = new WikiLinkTarget
            {
                Category = category,
                EntryId = entryId,
                Name = name
            };
            AddVariant(target, name);
            int paren = name.IndexOf('(');
            if (paren > 2)
            {
                AddVariant(target, name.Substring(0, paren).Trim());
            }

            if (aliases != null)
            {
                for (int i = 0; i < aliases.Length; i++)
                {
                    AddVariant(target, aliases[i]);
                }
            }

            targets.Add(target);
        }

        /// <summary>
        /// Adds the variant using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="text">The text</param>
        private static void AddVariant(WikiLinkTarget target, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            text = text.Trim();
            if (text.Length < 2 || target.Variants.Exists(v => string.Equals(v, text, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            target.Variants.Add(text);
            // Common plural forms for English, Spanish and French mentions.
            AddPlainVariant(target, text + "s");
            AddPlainVariant(target, text + "es");
            if (text.EndsWith("y", StringComparison.OrdinalIgnoreCase))
            {
                AddPlainVariant(target, text.Substring(0, text.Length - 1) + "ies");
            }
        }

        /// <summary>
        /// Adds the plain variant using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="text">The text</param>
        private static void AddPlainVariant(WikiLinkTarget target, string text)
        {
            if (text.Length >= 2 && !target.Variants.Exists(v => string.Equals(v, text, StringComparison.OrdinalIgnoreCase)))
            {
                target.Variants.Add(text);
            }
        }

        /// <summary>
        /// Links the entries using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="category">The category</param>
        /// <param name="entries">The entries</param>
        private static void LinkEntries(GameDatabase db, int category, List<WikiEntry> entries)
        {
            if (entries == null || entries.Count == 0)
            {
                return;
            }

            List<WikiLinkTarget> targets = BuildLinkTargets(db);
            List<KeyValuePair<string, WikiLinkTarget>> variants = new List<KeyValuePair<string, WikiLinkTarget>>();
            for (int t = 0; t < targets.Count; t++)
            {
                for (int v = 0; v < targets[t].Variants.Count; v++)
                {
                    variants.Add(new KeyValuePair<string, WikiLinkTarget>(targets[t].Variants[v], targets[t]));
                }
            }

            variants.Sort((a, b) =>
            {
                int cmp = b.Key.Length.CompareTo(a.Key.Length);
                if (cmp != 0) return cmp;
                cmp = a.Value.Category.CompareTo(b.Value.Category);
                if (cmp != 0) return cmp;
                cmp = string.CompareOrdinal(a.Value.EntryId, b.Value.EntryId);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Key, b.Key);
            });

            for (int e = 0; e < entries.Count; e++)
            {
                WikiEntry entry = entries[e];
                for (int i = 0; i < entry.Lines.Count; i++)
                {
                    LinkLine(entry, category, entry.Lines[i], variants);
                }
            }
        }

        /// <summary>
        /// Links the line using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="category">The category</param>
        /// <param name="line">The line</param>
        /// <param name="variants">The variants</param>
        private static void LinkLine(WikiEntry entry, int category, WikiLine line, List<KeyValuePair<string, WikiLinkTarget>> variants)
        {
            if (line == null || string.IsNullOrEmpty(line.Text))
            {
                return;
            }

            string text = line.Text;

            bool[] used = new bool[text.Length];
            List<WikiLink> found = new List<WikiLink>();
            for (int v = 0; v < variants.Count; v++)
            {
                string variant = variants[v].Key;
                WikiLinkTarget target = variants[v].Value;
                if (target.Category == category && target.EntryId == entry.Id)
                {
                    continue;
                }

                int search = 0;
                while (search < text.Length)
                {
                    int index = text.IndexOf(variant, search, StringComparison.OrdinalIgnoreCase);
                    if (index < 0)
                    {
                        break;
                    }

                    int end = index + variant.Length;
                    search = index + 1;
                    if (!IsWordBoundary(text, index - 1) || !IsWordBoundary(text, end) || HasUsed(used, index, end))
                    {
                        continue;
                    }

                    for (int i = index; i < end; i++)
                    {
                        used[i] = true;
                    }

                    found.Add(new WikiLink
                    {
                        Category = target.Category,
                        EntryId = target.EntryId,
                        TargetName = target.Name,
                        Start = index,
                        Length = variant.Length
                    });
                }
            }

            found.Sort((a, b) => a.Start.CompareTo(b.Start));
            line.Links.AddRange(found);
        }

        /// <summary>
        /// Ises the word boundary using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        private static bool IsWordBoundary(string text, int index)
        {
            if (index < 0 || index >= text.Length)
            {
                return true;
            }

            char c = text[index];
            return !char.IsLetterOrDigit(c) && c != '_';
        }

        /// <summary>
        /// Hases the used using the specified used
        /// </summary>
        /// <param name="used">The used</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <returns>The bool</returns>
        private static bool HasUsed(bool[] used, int start, int end)
        {
            for (int i = start; i < end && i < used.Length; i++)
            {
                if (used[i])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Normals the entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="text">The text</param>
        private static void Normal(WikiEntry entry, string text)
        {
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = text });
        }

        /// <summary>
        /// Headings the entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="key">The key</param>
        /// <param name="args">The args</param>
        private static void Heading(WikiEntry entry, string key, params object[] args)
        {
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Heading, Text = Loc.T(key, args) });
        }

        /// <summary>
        /// Texts the entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="key">The key</param>
        /// <param name="args">The args</param>
        private static void Text(WikiEntry entry, string key, params object[] args)
        {
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T(key, args) });
        }

        /// <summary>
        /// Accents the entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="key">The key</param>
        /// <param name="args">The args</param>
        private static void Accent(WikiEntry entry, string key, params object[] args)
        {
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Accent, Text = Loc.T(key, args) });
        }

        /// <summary>
        /// Muteds the entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="key">The key</param>
        /// <param name="args">The args</param>
        private static void Muted(WikiEntry entry, string key, params object[] args)
        {
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Muted, Text = Loc.T(key, args) });
        }

        /// <summary>
        /// Factions the name using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        private static string FactionName(GameDatabase db, string id)
            => db.TryFaction(id, out FactionDef faction) ? Loc.T(faction.Name) : id;

        /// <summary>
        /// Buildings the name using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        private static string BuildingName(GameDatabase db, string id)
            => db.TryBuilding(id, out BuildingDef building) ? Loc.T(building.Name) : id;

        /// <summary>
        /// Units the name using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        private static string UnitName(GameDatabase db, string id)
            => db.TryUnit(id, out UnitDef unit) ? Loc.T(unit.Name) : id;

        /// <summary>
        /// Teches the name using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        private static string TechName(GameDatabase db, string id)
            => db.TryTech(id, out TechDef tech) ? Loc.T(tech.Name) : id;

        /// <summary>
        /// Equipments the name using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        private static string EquipmentName(GameDatabase db, string id)
            => db.TryEquipment(id, out EquipmentDef item) ? Loc.T(item.Name) : id;

        /// <summary>
        /// Players the name using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="owner">The owner</param>
        /// <returns>The string</returns>
        private static string PlayerName(MissionDef mission, int owner)
            => mission != null && mission.Players != null && owner >= 0 && owner < mission.Players.Count
                ? Loc.T(mission.Players[owner].Name)
                : owner.ToString();

        /// <summary>
        /// Joins the names using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="ids">The ids</param>
        /// <param name="resolve">The resolve</param>
        /// <returns>The string</returns>
        private static string JoinNames(GameDatabase db, IEnumerable<string> ids, Func<GameDatabase, string, string> resolve)
        {
            List<string> names = new List<string>();
            if (ids != null)
            {
                foreach (string id in ids)
                {
                    if (!string.IsNullOrWhiteSpace(id)) names.Add(resolve(db, id));
                }
            }

            return string.Join(", ", names);
        }

        /// <summary>
        /// Classes the key using the specified cls
        /// </summary>
        /// <param name="cls">The cls</param>
        /// <returns>The string</returns>
        private static string ClassKey(string cls) => cls == "worker" || cls == "light" || cls == "medium" || cls == "heavy" || cls == "hero" || cls == "support" || cls == "siege"
            ? "wiki.class." + cls
            : cls;

        /// <summary>
        /// Builds the unit using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="unit">The unit</param>
        /// <returns>The entry</returns>
        private static WikiEntry BuildUnit(GameDatabase db, UnitDef unit)
        {
            WikiEntry entry = new WikiEntry
            {
                Id = unit.Id,
                Name = Loc.T(unit.Name),
                Subtitle = FactionName(db, unit.Faction) + " | " + Loc.T(ClassKey(unit.Class)),
                PortraitSprite = unit.Sprite,
                Icon = "unit_" + unit.Id
            };
            Normal(entry, Loc.T("wiki.label.faction") + ": " + FactionName(db, unit.Faction) + "  |  " + Loc.T("wiki.label.class") + ": " + Loc.T(ClassKey(unit.Class)));
            if (!string.IsNullOrWhiteSpace(Loc.T(unit.Description))) Normal(entry, Loc.T(unit.Description));
            Heading(entry, "wiki.section.economy");
            Accent(entry, "wiki.label.cost", unit.Food, unit.Gold, unit.Wood);
            Text(entry, "wiki.label.time", unit.TrainSeconds);
            Heading(entry, "wiki.section.stats");
            Normal(entry, Loc.T("wiki.label.hp") + ": " + unit.Hp.ToString("0") + "  |  " + Loc.T("wiki.label.armor") + ": " + (unit.Armor * 100f).ToString("0") + "% (" + Loc.T("wiki.armor." + unit.ArmorType) + ")  |  " + Loc.T("wiki.label.speed") + ": " + unit.Speed.ToString("0.##"));
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.sight") + ": " + unit.Sight.ToString("0.#") + "  |  " + Loc.T("wiki.label.pop") + ": " + unit.Pop + "  |  " + Loc.T("wiki.label.upkeep") + ": " + unit.Upkeep.ToString("0.##") });
            if (unit.IsWorker || unit.CarryCapacity > 0)
            {
                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.carry") + ": " + unit.CarryCapacity.ToString("0.#") + "  |  " + Loc.T("wiki.label.gather_rate") + ": " + unit.GatherRate.ToString("0.##") + "/s  |  " + Loc.T("wiki.label.build_power") + ": " + unit.BuildPower.ToString("0.##") });
            }

            if (unit.IsWorker) Text(entry, "wiki.flag.worker");
            if (unit.IsHero) Text(entry, "wiki.flag.hero");
            if (unit.CrewRequired > 0) Text(entry, "wiki.flag.crew", unit.CrewRequired);
            if (unit.TransportCapacity > 0) Text(entry, "wiki.flag.transport", unit.TransportCapacity);
            if (unit.IsNaval) Text(entry, "wiki.flag.naval");
            if (unit.IsStationary) Text(entry, "wiki.flag.stationary");
            if (unit.IsAnimal) Text(entry, "wiki.flag.animal");
            if (unit.CanCrossWalls) Text(entry, "wiki.flag.crosswalls");
            if (unit.Captureable) Text(entry, "wiki.flag.captureable");
            if (unit.WoodPerShot > 0) Text(entry, "wiki.flag.wood_shot", unit.WoodPerShot);
            if (unit.ChargeDamage > 0f) Text(entry, "wiki.flag.charge", unit.ChargeDamage);
            if (unit.SplashDamage > 0f) Text(entry, "wiki.flag.splash", unit.SplashDamage, unit.SplashRadius);
            if (unit.DeathSplashDamage > 0f) Text(entry, "wiki.flag.death_splash", unit.DeathSplashDamage, unit.DeathSplashRadius);
            Heading(entry, "wiki.section.combat");
            WeaponLine(db, entry, "wiki.label.weapon_primary", unit.DefaultPrimaryWeapon);
            if (!string.IsNullOrEmpty(unit.DefaultSecondaryWeapon)) WeaponLine(db, entry, "wiki.label.weapon_secondary", unit.DefaultSecondaryWeapon);
            if (!string.IsNullOrEmpty(unit.DefaultShield) && db.TryEquipment(unit.DefaultShield, out EquipmentDef shield))
            {
                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.shield") + ": " + Loc.T(shield.Name) + " (+" + (shield.ArmorBonus * 100f).ToString("0") + "% " + Loc.T("wiki.label.armor") + ")" });
            }

            if (!string.IsNullOrEmpty(unit.AbilityId) || !string.IsNullOrEmpty(unit.AbilityEffect))
            {
                Heading(entry, "wiki.section.abilities");
                string abilityName = string.IsNullOrEmpty(unit.AbilityId) ? Loc.T(unit.Name) : Loc.T(unit.AbilityName);
                Accent(entry, "wiki.ability.tooltip", abilityName, unit.AbilityCooldown, unit.AbilityDuration, unit.AbilityRadius, unit.AbilityValue);
                if (!string.IsNullOrEmpty(unit.AbilityEffect))
                {
                    Normal(entry, Loc.T("wiki.label.effect") + ": " + Loc.T("wiki.ability_effect." + unit.AbilityEffect));
                }

                if (!string.IsNullOrEmpty(unit.AbilityStatus))
                {
                    Text(entry, "wiki.ability.status", Loc.T("wiki.status." + unit.AbilityStatus), unit.AbilityStatusValue > 0f ? unit.AbilityStatusValue : unit.AbilityValue, unit.AbilityStatusDuration > 0f ? unit.AbilityStatusDuration : unit.AbilityDuration);
                }

                if (!string.IsNullOrEmpty(unit.AbilitySummon) && db.TryUnit(unit.AbilitySummon, out UnitDef summon))
                {
                    Text(entry, "wiki.ability.summon", Loc.T(summon.Name));
                }

                if (unit.AbilityRevealRadius > 0f)
                {
                    Text(entry, "wiki.ability.reveal", unit.AbilityRevealRadius, unit.AbilityDuration);
                }
            }

            if (unit.HeroSkills != null && unit.HeroSkills.Count > 0)
            {
                Heading(entry, "wiki.label.hero_skills");
                foreach (HeroSkillDef skill in unit.HeroSkills)
                {
                    Text(entry, "wiki.hero_skill", skill.Level, Loc.T(skill.Name), Loc.T(skill.Description), Loc.T("wiki.effect." + skill.Effect), skill.EffectValue * 100f);
                }
            }

            Heading(entry, "wiki.section.requirements");
            List<string> trainedAt = new List<string>();
            foreach (BuildingDef building in db.Buildings)
            {
                if (building.Trains != null && building.Trains.Contains(unit.Id)) trainedAt.Add(Loc.T(building.Name));
            }

            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.trained_at") + ": " + (trainedAt.Count > 0 ? string.Join(", ", trainedAt) : "-") });
            return entry;
        }

        /// <summary>
        /// Weapons the line using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="entry">The entry</param>
        /// <param name="labelKey">The label key</param>
        /// <param name="weaponId">The weapon id</param>
        private static void WeaponLine(GameDatabase db, WikiEntry entry, string labelKey, string weaponId)
        {
            if (!db.TryEquipment(weaponId, out EquipmentDef weapon))
            {
                return;
            }

            entry.Lines.Add(new WikiLine
            {
                Kind = WikiLineKind.Normal,
                Text = Loc.T(labelKey) + ": " + Loc.T(weapon.Name) + " - " + weapon.Damage.ToString("0.#") + " " + Loc.T("wiki.damage." + weapon.DamageType) +
                       ", " + Loc.T("wiki.label.range") + " " + weapon.Range.ToString("0.##") + ", " + Loc.T("wiki.label.cooldown") + " " + weapon.Cooldown.ToString("0.##") + " s"
            });
        }

        /// <summary>
        /// Builds the building using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="building">The building</param>
        /// <returns>The entry</returns>
        private static WikiEntry BuildBuilding(GameDatabase db, BuildingDef building)
        {
            WikiEntry entry = new WikiEntry
            {
                Id = building.Id,
                Name = Loc.T(building.Name),
                Subtitle = FactionName(db, building.Faction) + " | " + Loc.T("wiki.section.roster") + " " + building.Width + "x" + building.Height,
                PortraitSprite = "b_" + building.Id + ".bmp",
                Icon = "b_" + building.Id
            };
            Normal(entry, Loc.T("wiki.label.faction") + ": " + FactionName(db, building.Faction));
            if (!string.IsNullOrWhiteSpace(Loc.T(building.Description))) Normal(entry, Loc.T(building.Description));
            Heading(entry, "wiki.section.economy");
            Accent(entry, "wiki.label.cost", 0, building.Gold, building.Wood);
            Text(entry, "wiki.label.time", building.BuildSeconds);
            Normal(entry, Loc.T("wiki.label.buildable") + ": " + Loc.T(building.Buildable ? "wiki.yes" : "wiki.no"));
            Heading(entry, "wiki.section.stats");
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.hp") + ": " + building.Hp.ToString("0") + "  |  " + Loc.T("wiki.label.armor") + ": " + (building.Armor * 100f).ToString("0") + "%  |  " + Loc.T("wiki.label.footprint") + ": " + building.Width + "x" + building.Height + "  |  " + Loc.T("wiki.label.sight") + ": " + building.Sight.ToString("0.#") });
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.workers") + ": " + building.WorkerSlots + "  |  " + Loc.T("wiki.label.popcap") + ": +" + building.PopCapBonus });
            if (building.StorageBonus > 0)
            {
                string resourceName;
                switch (building.StorageResource)
                {
                    case "gold": resourceName = Loc.T("wiki.label.gold"); break;
                    case "wood": resourceName = Loc.T("wiki.label.wood"); break;
                    case "food": resourceName = Loc.T("wiki.label.food"); break;
                    case "goldWood": resourceName = Loc.T("wiki.storage.goldWood"); break;
                    case "all": resourceName = Loc.T("wiki.storage.all"); break;
                    default: resourceName = Loc.T("wiki.storage.other"); break;
                }

                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.storage") + ": +" + building.StorageBonus + " (" + resourceName + ")" });
            }

            if (building.IsDropoff) Text(entry, "wiki.label.dropoff");
            if (building.FoodPerWorkerSecond > 0f) Normal(entry, Loc.T("wiki.label.production") + ": " + building.FoodPerWorkerSecond.ToString("0.##") + " " + Loc.T("wiki.label.food") + "/s");
            if (building.GoldPerWorkerSecond > 0f) Normal(entry, Loc.T("wiki.label.production") + ": " + building.GoldPerWorkerSecond.ToString("0.##") + " " + Loc.T("wiki.label.gold") + "/s");
            if (building.Research) Text(entry, "wiki.label.research");
            if (building.RequiresGoldNode) Text(entry, "wiki.label.goldnode");
            if (building.RequiresCoast) Text(entry, "wiki.label.requires_coast");
            if (building.BuildsShipsOnCoast) Text(entry, "wiki.label.ships_coast");
            if (building.IsWall) Text(entry, "wiki.label.wall");
            if (building.IsGate) Text(entry, "wiki.label.gate");
            if (building.IsTower)
            {
                Text(entry, "wiki.label.tower");
                Text(entry, "wiki.label.tower_garrison", building.GarrisonCapacity);
                Text(entry, "wiki.label.tower_volley", building.TowerDamage, building.TowerRange, building.TowerCooldown);
            }
            if (building.IsTrap) Text(entry, "wiki.label.trap", building.TrapDamage, building.TrapRadius);
            if (building.FireVulnerable) Text(entry, "wiki.label.fire");
            if (building.MaxCount > 0 && building.Buildable) Normal(entry, Loc.T("wiki.label.maxcount") + ": " + building.MaxCount);
            if (building.AuraRadius > 0f)
            {
                Text(entry, "wiki.label.aura", building.AuraRadius);
                if (building.AuraDamageMultiplier > 1f) Text(entry, "wiki.label.aura_damage", building.AuraDamageMultiplier);
                if (building.AuraHealPerSecond > 0f) Text(entry, "wiki.label.aura_heal", building.AuraHealPerSecond);
                if (building.AuraEnemySlow > 0f) Text(entry, "wiki.label.aura_slow", building.AuraEnemySlow * 100f);
            }

            Heading(entry, "wiki.section.roster");
            if (building.Trains != null && building.Trains.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (string unitId in building.Trains)
                {
                    if (db.TryUnit(unitId, out UnitDef unit)) names.Add(Loc.T(unit.Name));
                }

                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.trains") + ": " + string.Join(", ", names) });
            }

            if (!string.IsNullOrEmpty(building.UpgradesTo) && db.TryBuilding(building.UpgradesTo, out BuildingDef upgrade))
            {
                Text(entry, "wiki.label.upgrades", Loc.T(upgrade.Name));
                Text(entry, "wiki.label.upgrade_cost", building.UpgradeCostGold, building.UpgradeCostWood, building.UpgradeSeconds);
            }

            if (!string.IsNullOrEmpty(building.RequiresBuilding) && db.TryBuilding(building.RequiresBuilding, out BuildingDef required))
            {
                Normal(entry, Loc.T("wiki.label.requires_building") + ": " + Loc.T(required.Name));
            }

            if (!string.IsNullOrEmpty(building.RequiresTech) && db.TryTech(building.RequiresTech, out TechDef tech))
            {
                Normal(entry, Loc.T("wiki.label.requires_tech") + ": " + Loc.T(tech.Name));
            }

            return entry;
        }

        /// <summary>
        /// Builds the tech using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="tech">The tech</param>
        /// <returns>The entry</returns>
        private static WikiEntry BuildTech(GameDatabase db, TechDef tech)
        {
            WikiEntry entry = new WikiEntry
            {
                Id = tech.Id,
                Name = Loc.T(tech.Name),
                Subtitle = Loc.T("wiki.tab.technologies"),
                Icon = "tech_" + tech.Id
            };
            if (!string.IsNullOrWhiteSpace(Loc.T(tech.Description))) Normal(entry, Loc.T(tech.Description));
            Heading(entry, "wiki.section.economy");
            Accent(entry, "wiki.label.cost_short", tech.CostGold, tech.CostWood);
            Text(entry, "wiki.label.time", tech.Seconds);
            Heading(entry, "wiki.section.requirements");
            Normal(entry, Loc.T("wiki.label.faction") + ": " + (string.IsNullOrEmpty(tech.Faction) ? Loc.T("wiki.all_factions") : FactionName(db, tech.Faction)));
            if (!string.IsNullOrEmpty(tech.RequiresTech))
            {
                Normal(entry, Loc.T("wiki.label.requires_tech") + ": " + TechName(db, tech.RequiresTech));
            }

            Heading(entry, "wiki.section.notes");
            if (!string.IsNullOrEmpty(tech.Effect))
            {
                Normal(entry, Loc.T("wiki.label.effect") + ": " + Loc.T("wiki.effect." + tech.Effect) + " +" + (tech.EffectValue * 100f).ToString("0.#") + "%");
            }

            if (!string.IsNullOrEmpty(tech.Unlocks))
            {
                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Accent, Text = Loc.T("wiki.label.unlock_equip") + ": " + EquipmentName(db, tech.Unlocks) });
            }

            return entry;
        }

        /// <summary>
        /// Builds the equipment using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="item">The item</param>
        /// <returns>The entry</returns>
        private static WikiEntry BuildEquipment(GameDatabase db, EquipmentDef item)
        {
            WikiEntry entry = new WikiEntry
            {
                Id = item.Id,
                Name = Loc.T(item.Name),
                Subtitle = Loc.T("wiki.kind." + item.Kind) + (string.IsNullOrEmpty(item.Family) ? string.Empty : " | " + Loc.T("wiki.family." + item.Family)),
                Icon = "equip_" + item.Id
            };
            if (!string.IsNullOrWhiteSpace(Loc.T(item.Description))) Normal(entry, Loc.T(item.Description));
            Heading(entry, "wiki.section.stats");
            Normal(entry, Loc.T("wiki.label.kind") + ": " + Loc.T("wiki.kind." + item.Kind));
            if (!string.IsNullOrEmpty(item.Family)) Normal(entry, Loc.T("wiki.label.family") + ": " + Loc.T("wiki.family." + item.Family));
            if (item.Kind == "weapon")
            {
                Normal(entry, Loc.T("wiki.label.damage") + ": " + item.Damage.ToString("0.#") + " (" + Loc.T("wiki.damage." + item.DamageType) + ")");
                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.range") + ": " + item.Range.ToString("0.##") + "  |  " + Loc.T("wiki.label.cooldown") + ": " + item.Cooldown.ToString("0.##") + " s  |  " + Loc.T("wiki.label.vs_building") + ": " + item.VsBuilding.ToString("0.##") + "x" });
                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.ranged") + ": " + Loc.T(item.Ranged ? "wiki.yes" : "wiki.no") + "  |  " + Loc.T("wiki.label.two_handed") + ": " + Loc.T(item.TwoHanded ? "wiki.yes" : "wiki.no") });
            }
            else
            {
                Normal(entry, Loc.T("wiki.label.armor_bonus") + ": +" + (item.ArmorBonus * 100f).ToString("0") + "%");
            }

            Normal(entry, Loc.T("wiki.label.value") + ": " + item.Value);
            Heading(entry, "wiki.section.requirements");
            if (item.Initial) Text(entry, "wiki.label.initial");
            if (!string.IsNullOrEmpty(item.Tech))
            {
                Normal(entry, Loc.T("wiki.label.craft") + ": " + (db.TryTech(item.Tech, out TechDef tech) ? Loc.T(tech.Name) : item.Tech));
                entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = Loc.T("wiki.label.cost_short", item.CostGold, item.CostWood) + "  |  " + Loc.T("wiki.label.craft_time", item.CraftSeconds) });
            }

            return entry;
        }

        /// <summary>
        /// Builds the faction using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="faction">The faction</param>
        /// <returns>The entry</returns>
        private static WikiEntry BuildFaction(GameDatabase db, FactionDef faction)
        {
            WikiEntry entry = new WikiEntry
            {
                Id = faction.Id,
                Name = Loc.T(faction.Name),
                Subtitle = Loc.T("wiki.label.motto") + ": " + Loc.T(faction.Motto),
                Icon = "faction"
            };
            Heading(entry, "wiki.section.identity");
            Normal(entry, Loc.T("wiki.label.motto") + ": " + Loc.T(faction.Motto));
            if (!string.IsNullOrWhiteSpace(Loc.T(faction.Description))) Normal(entry, Loc.T(faction.Description));
            if (faction.GatherBonus > 0f) Text(entry, "wiki.label.gather_bonus", faction.GatherBonus * 100f);
            if (faction.BuildSpeedBonus > 0f) Text(entry, "wiki.label.build_bonus", faction.BuildSpeedBonus * 100f);
            Heading(entry, "wiki.section.roster");
            List<string> unitNames = new List<string>();
            foreach (UnitDef unit in db.Units)
            {
                if (unit.Faction == faction.Id) unitNames.Add(Loc.T(unit.Name));
            }

            Normal(entry, Loc.T("wiki.tab.units") + ": " + string.Join(", ", unitNames));
            List<string> buildingNames = new List<string>();
            foreach (BuildingDef building in db.Buildings)
            {
                if (building.Faction == faction.Id && building.Buildable) buildingNames.Add(Loc.T(building.Name));
            }

            Normal(entry, Loc.T("wiki.tab.buildings") + ": " + string.Join(", ", buildingNames));
            List<string> techNames = new List<string>();
            foreach (TechDef tech in db.Techs)
            {
                if (string.IsNullOrEmpty(tech.Faction) || tech.Faction == faction.Id) techNames.Add(Loc.T(tech.Name));
            }

            Normal(entry, Loc.T("wiki.tab.technologies") + ": " + string.Join(", ", techNames));
            return entry;
        }

        /// <summary>
        /// Builds the mission using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="info">The info</param>
        /// <returns>The entry</returns>
        private static WikiEntry BuildMission(GameDatabase db, MissionInfo info)
        {
            MissionDef mission = GameDatabase.LoadMission(info.Id);
            WikiEntry entry = new WikiEntry
            {
                Id = info.Id,
                Name = Loc.T(mission.Name),
                Subtitle = Loc.T(info.Description),
                Icon = "missions"
            };
            Heading(entry, "wiki.label.briefing");
            Normal(entry, Loc.T(mission.Briefing));
            Heading(entry, "wiki.label.map");
            string weather = string.IsNullOrEmpty(mission.Weather) ? "clear" : mission.Weather;
            string mapName = Loc.T("wiki.map." + mission.Map.MapId);
            entry.Lines.Add(new WikiLine
            {
                Kind = WikiLineKind.Normal,
                Text = Loc.T("wiki.label.map") + ": " + mapName + " (" + mission.Map.Width + "x" + mission.Map.Height + ")  |  " + Loc.T("wiki.label.weather") + ": " + Loc.T("wiki.weather." + weather) +
                       "  |  " + Loc.T("wiki.label.wind") + ": (" + mission.WindX.ToString("0.##") + ", " + mission.WindY.ToString("0.##") + ")"
            });
            List<string> players = new List<string>();
            foreach (PlayerDef player in mission.Players)
            {
                players.Add(Loc.T(player.Name) + " (" + FactionName(db, player.Faction) + ")");
            }

            Normal(entry, Loc.T("wiki.label.players") + ": " + string.Join(" | ", players));
            if (mission.InitialUnits.Count > 0 || mission.InitialBuildings.Count > 0)
            {
                Heading(entry, "wiki.label.initial_forces");
                for (int owner = 0; owner < mission.Players.Count; owner++)
                {
                    Dictionary<string, int> buildings = new Dictionary<string, int>();
                    Dictionary<string, int> units = new Dictionary<string, int>();
                    foreach (StartBuildingDef start in mission.InitialBuildings)
                    {
                        if (start.Owner != owner) continue;
                        string name = BuildingName(db, start.Def);
                        buildings[name] = buildings.TryGetValue(name, out int count) ? count + 1 : 1;
                    }

                    foreach (StartUnitDef start in mission.InitialUnits)
                    {
                        if (start.Owner != owner) continue;
                        string name = UnitName(db, start.Def);
                        units[name] = units.TryGetValue(name, out int count) ? count + 1 : 1;
                    }

                    if (buildings.Count == 0 && units.Count == 0) continue;
                    List<string> parts = new List<string>();
                    foreach (KeyValuePair<string, int> pair in buildings) parts.Add(pair.Key + " x" + pair.Value);
                    foreach (KeyValuePair<string, int> pair in units) parts.Add(pair.Key + " x" + pair.Value);
                    Normal(entry, PlayerName(mission, owner) + ": " + string.Join(", ", parts));
                }
            }

            Heading(entry, "wiki.label.objectives");
            foreach (ObjectiveDef objective in mission.Objectives)
            {
                List<string> details = new List<string>();
                if (!string.IsNullOrEmpty(objective.Building)) details.Add(Loc.T("wiki.label.building") + ": " + BuildingName(db, objective.Building));
                if (!string.IsNullOrEmpty(objective.Unit)) details.Add(Loc.T("wiki.label.target") + ": " + UnitName(db, objective.Unit));
                if (objective.Kind == "CaptureArea" || objective.Kind == "Escort")
                {
                    details.Add(Loc.T("wiki.label.position") + ": (" + objective.Col + ", " + objective.Row + ")");
                    if (objective.Radius > 0f) details.Add(Loc.T("wiki.label.radius") + ": " + objective.Radius.ToString("0.#"));
                }

                if (objective.Kind == "CollectResource")
                {
                    details.Add(Loc.T("wiki.label.amount") + ": " + objective.Amount.ToString("0") + " " + Loc.T("wiki.label." + objective.Resource));
                }
                else if (objective.Kind == "SurviveTime" || objective.Kind == "CaptureArea")
                {
                    details.Add(Loc.T("wiki.label.duration") + ": " + objective.Amount.ToString("0") + " s");
                }

                List<string> rewardParts = new List<string>();
                if (objective.Reward != null)
                {
                    if (objective.Reward.Gold > 0) rewardParts.Add("+" + objective.Reward.Gold + " " + Loc.T("wiki.label.gold"));
                    if (objective.Reward.Wood > 0) rewardParts.Add("+" + objective.Reward.Wood + " " + Loc.T("wiki.label.wood"));
                    if (objective.Reward.Food > 0) rewardParts.Add("+" + objective.Reward.Food + " " + Loc.T("wiki.label.food"));
                }

                string reward = rewardParts.Count > 0 ? "  |  " + Loc.T("wiki.label.reward") + ": " + string.Join(", ", rewardParts) : string.Empty;
                string kind = Loc.T("wiki.objective." + objective.Kind);
                string state = objective.Primary ? Loc.T("wiki.label.primary") : Loc.T("wiki.label.optional");
                entry.Lines.Add(new WikiLine
                {
                    Kind = objective.Primary ? WikiLineKind.Accent : WikiLineKind.Normal,
                    Text = (objective.Primary ? "* " : "- ") + Loc.T(objective.Text) + " [" + kind + " - " + state + "]" +
                           (details.Count > 0 ? " (" + string.Join("; ", details) + ")" : string.Empty) + reward
                });
            }

            Heading(entry, "wiki.label.ai");
            if (mission.Ai != null && !string.IsNullOrEmpty(mission.Ai.Barracks))
            {
                List<string> aiParts = new List<string>();
                aiParts.Add(Loc.T("wiki.label.composition") + ": " + JoinNames(db, mission.Ai.Composition, UnitName));
                aiParts.Add(Loc.T("wiki.label.barracks") + ": " + BuildingName(db, mission.Ai.Barracks));
                aiParts.Add(Loc.T("options.difficulty") + ": " + Loc.T("difficulty." + (string.IsNullOrEmpty(mission.Ai.Difficulty) ? "normal" : mission.Ai.Difficulty)));
                if (!string.IsNullOrEmpty(mission.Ai.SupportBuilding))
                {
                    aiParts.Add(Loc.T("wiki.label.support") + ": " + BuildingName(db, mission.Ai.SupportBuilding) + " (" + JoinNames(db, mission.Ai.SupportUnits, UnitName) + ")");
                }

                if (!string.IsNullOrEmpty(mission.Ai.SiegeBuilding))
                {
                    aiParts.Add(Loc.T("wiki.label.siege") + ": " + BuildingName(db, mission.Ai.SiegeBuilding) + " (" + JoinNames(db, mission.Ai.SiegeUnits, UnitName) + ")");
                }

                Normal(entry, string.Join("  |  ", aiParts));
                Text(entry, "wiki.label.waves", mission.Ai.WaveFirstSeconds, mission.Ai.WaveIntervalSeconds, mission.Ai.WaveBaseSize, mission.Ai.WaveSizeGrowth, mission.Ai.MaxUnits);
            }

            return entry;
        }

        /// <summary>
        /// Builds the guide using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The entry</returns>
        private static WikiEntry BuildGuide(string id)
        {
            WikiEntry entry = new WikiEntry
            {
                Id = id,
                Name = Loc.T("wiki.guide." + id + ".title"),
                Subtitle = Loc.T("wiki.tab.guide"),
                Icon = "guide"
            };
            string body = Loc.T("wiki.guide." + id + ".body");
            foreach (string paragraph in body.Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(paragraph))
                {
                    entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = paragraph.Trim() });
                }
            }

            return entry;
        }
    }
}
