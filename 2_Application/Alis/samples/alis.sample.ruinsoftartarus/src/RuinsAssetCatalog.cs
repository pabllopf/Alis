// --------------------------------------------------------------------------
//  File:RuinsAssetCatalog.cs
//  Alis: Ruins of Tartarus - catalog of every embedded sprite and sound resource
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    ///     Central inventory of the embedded Ruins of Tartarus asset pack. Gameplay and UI
    ///     reference these groups so every original tile, character, enemy, item, decoration,
    ///     input glyph, icon, background, font atlas and sound is reachable by the sample.
    /// </summary>
    public static class RuinsAssetCatalog
    {
        /// <summary>Animated player sprite sheet.</summary>
        public const string PlayerSheet = "Sprites/Players/Blacksmith-001/Blacksmith-001.bmp";

        /// <summary>Animated mushroom sprite sheet (also tinted for the boss).</summary>
        public const string MushroomSheet = "Sprites/Enemys/Mushroom-001.bmp";

        /// <summary>Default box tile used as a frame ornament/fallback.</summary>
        public const string DefaultBox = "Sprites/Board/Default/Default-Box.bmp";

        /// <summary>Legacy bitmap font atlas stored in the pack.</summary>
        public const string FontAtlas = "font/mono.bmp";

        /// <summary>Animated menu/backdrop backgrounds.</summary>
        public static readonly string[] Backgrounds =
        {
            "Sprites/Background/Frame001.bmp",
            "Sprites/Background/Frame002.bmp"
        };

        /// <summary>All five floor tile resources.</summary>
        public static readonly string[] Floors =
        {
            "Sprites/Board/Floor/Floor-001.bmp",
            "Sprites/Board/Floor/Floor-002.bmp",
            "Sprites/Board/Floor/Floor-003.bmp",
            "Sprites/Board/Floor/Floor-004.bmp",
            "Sprites/Board/Floor/Floor-005.bmp"
        };

        /// <summary>All five wall tile resources.</summary>
        public static readonly string[] Walls =
        {
            "Sprites/Board/Wall/Wall-001.bmp",
            "Sprites/Board/Wall/Wall-002.bmp",
            "Sprites/Board/Wall/Wall-003.bmp",
            "Sprites/Board/Wall/Wall-004.bmp",
            "Sprites/Board/Wall/Wall-005.bmp"
        };

        /// <summary>Player and enemy projectile sprites.</summary>
        public static readonly string[] Bullets =
        {
            "Sprites/Bullets/Bullet-001.bmp",
            "Sprites/Bullets/Bullet-002.bmp",
            "Sprites/Bullets/Bullet-003.bmp",
            "Sprites/Bullets/Bullet-004.bmp",
            "Sprites/Bullets/Bullet-005.bmp",
            "Sprites/Bullets/Bullet-006.bmp",
            "Sprites/Bullets/Bullet-007.bmp",
            "Sprites/Bullets/Default-Icon-Bullet.bmp"
        };

        /// <summary>Keyboard keycap glyphs.</summary>
        public static readonly string[] Keycaps = BuildKeycaps();

        /// <summary>Xbox controller button glyphs.</summary>
        public static readonly string[] XboxButtons = BuildPrefixed("Sprites/Buttons/Xbox/",
            "Button_A", "Button_B", "Button_LB", "Button_X", "Button_Y", "DPapDown", "DPapLeft", "DPapRight",
            "DPapUp", "LStick", "LT", "RB", "RStick", "RT", "Select", "Start");

        /// <summary>PlayStation controller button glyphs.</summary>
        public static readonly string[] PlayStationButtons = BuildPrefixed("Sprites/Buttons/PlayStation/",
            "Button_Box", "Button_Circle", "Button_Triangle", "Button_Xes", "DPadDown", "DPadLeft", "DPadRight",
            "DPadUp", "L1", "L2", "LStick", "OPT", "R1", "R2", "RStick", "SHR");

        /// <summary>Every decorative prop and portal sprite in the pack.</summary>
        public static readonly string[] DecorationSprites = BuildDecorationSprites();

        /// <summary>Character portrait icons used by the main menu roster.</summary>
        public static readonly string[] HeroPortraits =
        {
            "Sprites/Icons/Players/Archer_M_Icon.bmp",
            "Sprites/Icons/Players/Blacksmith_M_Icon.bmp",
            "Sprites/Icons/Players/Default-Icon-Player.bmp",
            "Sprites/Icons/Players/Elf_F_Icon.bmp",
            "Sprites/Icons/Players/Elf_M_Icon.bmp",
            "Sprites/Icons/Players/Mage_M_Icon.bmp",
            "Sprites/Icons/Players/Ranger_M_Icon.bmp",
            "Sprites/Icons/Players/Template-Icon-Player.bmp",
            "Sprites/Icons/Players/Townsfolk_F_Icon.bmp",
            "Sprites/Icons/Players/Townsfolk_M_Icon.bmp",
            "Sprites/Icons/Players/Wizard_F_Icon.bmp"
        };

        /// <summary>Item HUD icons.</summary>
        public static readonly string[] ItemIcons =
        {
            "Sprites/Icons/Items/Coin-Icon-001.bmp",
            "Sprites/Icons/Items/Default-Icon-Item.bmp",
            "Sprites/Icons/Items/Heart-Icon-001.bmp",
            "Sprites/Icons/Items/Key-Icon-001.bmp",
            "Sprites/Icons/Items/Potion-Icon-001.bmp",
            "Sprites/Icons/Items/Potion-Icon-002.bmp",
            "Sprites/Icons/Items/Potion-Icon-003.bmp",
            "Sprites/Icons/Items/Potion-Icon-004.bmp"
        };

        /// <summary>Pickup and inventory sprites.</summary>
        public static readonly string[] ItemSprites =
        {
            "Sprites/Items/Coin-001.bmp",
            "Sprites/Items/Heart-001.bmp",
            "Sprites/Items/Key-001.bmp",
            "Sprites/Items/Potion-001.bmp",
            "Sprites/Items/Potion-002.bmp",
            "Sprites/Items/Potion-003.bmp",
            "Sprites/Items/Potion-004.bmp"
        };

        /// <summary>Pet and enemy icons for the sidebar bestiary and help overlay.</summary>
        public static readonly string[] EnemyIcons =
        {
            "Sprites/Icons/Enemys/Default-Icon-Enemy.bmp",
            "Sprites/Icons/NPCs/Default-Icon-NPC.bmp",
            "Sprites/Icons/Pets/Bat-Icon-001.bmp",
            "Sprites/Icons/Pets/Default-Icon-Pet.bmp",
            "Sprites/Icons/Pets/Eye-Icon-001.bmp",
            "Sprites/Icons/Pets/Slime-Icon-001.bmp",
            "Sprites/Icons/Pets/Slime-Icon-002.bmp"
        };

        /// <summary>Legacy banner flags included in the pack.</summary>
        public static readonly string[] Flags =
        {
            "Sprites/Icons/Flags/England.bmp",
            "Sprites/Icons/Flags/France.bmp",
            "Sprites/Icons/Flags/Spain.bmp"
        };

        /// <summary>All pet sprite sheets.</summary>
        public static readonly string[] PetSprites =
        {
            "Sprites/Pets/Bat-001/Bat-001.bmp",
            "Sprites/Pets/Eye-001/Eye-001.bmp",
            "Sprites/Pets/Slime-001/Slime-001.bmp",
            "Sprites/Pets/Slime-002/Slime-002.bmp"
        };

        /// <summary>Soundtrack and sound effect resources.</summary>
        public static readonly string[] Sounds =
        {
            "Sounds/Accept-001.wav",
            "Sounds/Boss-001.wav",
            "Sounds/Cancel-001.wav",
            "Sounds/Dash-001.wav",
            "Sounds/Dungeon-001.wav",
            "Sounds/Enemy-001.wav",
            "Sounds/Enemy-002.wav",
            "Sounds/Hit-001.wav",
            "Sounds/Hit-002.wav",
            "Sounds/Menu-001.wav",
            "Sounds/Portal-001.wav",
            "Sounds/Round-001.wav",
            "Sounds/Spend-001.wav",
            "Sounds/Sword-001.wav",
            "Sounds/Sword-002.wav",
            "Sounds/Take-001.wav"
        };

        /// <summary>Every embedded image resource in deterministic order.</summary>
        public static readonly string[] AllImageResources = BuildAllImages();

        /// <summary>Total number of embedded image files.</summary>
        public static int ImageCount => AllImageResources.Length;

        /// <summary>Total number of embedded sound files.</summary>
        public static int SoundCount => Sounds.Length;

        /// <summary>Returns the bestiary icon for an enemy archetype.</summary>
        /// <param name="kind">Enemy archetype.</param>
        /// <returns>Icon resource path.</returns>
        public static string EnemyIcon(RuinsEnemyKind kind)
        {
            switch (kind)
            {
                case RuinsEnemyKind.Bat:
                    return "Sprites/Icons/Pets/Bat-Icon-001.bmp";
                case RuinsEnemyKind.Eye:
                    return "Sprites/Icons/Pets/Eye-Icon-001.bmp";
                case RuinsEnemyKind.Slime:
                    return "Sprites/Icons/Pets/Slime-Icon-001.bmp";
                case RuinsEnemyKind.Boss:
                    return "Sprites/Icons/NPCs/Default-Icon-NPC.bmp";
                default:
                    return "Sprites/Icons/Enemys/Default-Icon-Enemy.bmp";
            }
        }

        /// <summary>Returns the small-slime icon used for split enemies.</summary>
        /// <returns>Icon resource path.</returns>
        public static string SmallSlimeIcon => "Sprites/Icons/Pets/Slime-Icon-002.bmp";

        /// <summary>Returns the potion HUD/pickup icon matching a variant index.</summary>
        /// <param name="variant">Zero-based potion variant.</param>
        /// <returns>Icon resource path.</returns>
        public static string PotionIcon(int variant)
        {
            int index = ((variant % 4) + 4) % 4;
            return ItemIcons[4 + index];
        }

        /// <summary>Returns the potion pickup sprite matching a variant index.</summary>
        /// <param name="variant">Zero-based potion variant.</param>
        /// <returns>Sprite resource path.</returns>
        public static string PotionSprite(int variant)
        {
            int index = ((variant % 4) + 4) % 4;
            return ItemSprites[3 + index];
        }

        /// <summary>
        /// Builds the keycaps
        /// </summary>
        /// <returns>The string array</returns>
        private static string[] BuildKeycaps()
        {
            List<string> list = new List<string>();
            for (int i = 0; i <= 9; i++)
            {
                list.Add("Sprites/Buttons/Computer/Keycode_" + i + ".bmp");
            }

            string letters = "ABCDEFHIJKLMNOPQRSTUVWXYZ";
            for (int i = 0; i < letters.Length; i++)
            {
                list.Add("Sprites/Buttons/Computer/Keycode_" + letters[i] + ".bmp");
            }

            list.Add("Sprites/Buttons/Computer/Keycode_Alt.bmp");
            list.Add("Sprites/Buttons/Computer/Keycode_Ctrl.bmp");
            list.Add("Sprites/Buttons/Computer/Keycode_Enter.bmp");
            list.Add("Sprites/Buttons/Computer/Keycode_Esc.bmp");
            list.Add("Sprites/Buttons/Computer/Keycode_Space.bmp");
            list.Add("Sprites/Buttons/Computer/Keycode_Tab.bmp");
            return list.ToArray();
        }

        /// <summary>
        /// Builds the prefixed using the specified folder
        /// </summary>
        /// <param name="folder">The folder</param>
        /// <param name="names">The names</param>
        /// <returns>The result</returns>
        private static string[] BuildPrefixed(string folder, params string[] names)
        {
            string[] result = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                result[i] = folder + names[i] + ".bmp";
            }

            return result;
        }

        /// <summary>
        /// Builds the decoration sprites
        /// </summary>
        /// <returns>The string array</returns>
        private static string[] BuildDecorationSprites()
        {
            List<string> list = new List<string>();
            AddPrefixed(list, "Sprites/Decoration/Anchor-", 1, 2);
            AddPrefixed(list, "Sprites/Decoration/Barrel-", 1, 2, 3, 4, 5);
            AddPrefixed(list, "Sprites/Decoration/Bottle-", 1, 2, 3, 4);
            AddPrefixed(list, "Sprites/Decoration/Cauldron-", 1);
            AddPrefixed(list, "Sprites/Decoration/Coconut-", 1, 2, 3, 4, 5);
            AddPrefixed(list, "Sprites/Decoration/Conch-", 1);
            AddPrefixed(list, "Sprites/Decoration/Cup-", 1, 2, 3, 4, 5);
            AddPrefixed(list, "Sprites/Decoration/Flag-", 1, 2);
            AddPrefixed(list, "Sprites/Decoration/Pearl-", 1);
            AddPrefixed(list, "Sprites/Decoration/Plate-", 1, 2, 3, 4, 5, 6);
            AddPrefixed(list, "Sprites/Decoration/Poster-", 1, 2);
            AddPrefixed(list, "Sprites/Decoration/Potatos-", 1);
            AddPrefixed(list, "Sprites/Decoration/Rock-", 1, 2, 3, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20);
            AddIndexed(list, "Sprites/Decoration/Seaweed-", 1, 25);
            AddPrefixed(list, "Sprites/Decoration/Skull-", 1, 2, 3, 4);
            AddPrefixed(list, "Sprites/Decoration/Start-", 1, 2);
            AddPrefixed(list, "Sprites/Decoration/Tap-", 1, 2);
            AddPrefixed(list, "Sprites/Decoration/Tools-", 1, 2);
            AddPrefixed(list, "Sprites/Decoration/Vase-", 1, 2, 3);
            AddPrefixed(list, "Sprites/Decoration/Window-", 1, 2);
            return list.ToArray();
        }

        /// <summary>
        /// Adds the prefixed using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="prefix">The prefix</param>
        /// <param name="indexes">The indexes</param>
        private static void AddPrefixed(List<string> list, string prefix, params int[] indexes)
        {
            for (int i = 0; i < indexes.Length; i++)
            {
                list.Add(prefix + indexes[i].ToString("000") + ".bmp");
            }
        }

        /// <summary>
        /// Adds the indexed using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="prefix">The prefix</param>
        /// <param name="first">The first</param>
        /// <param name="last">The last</param>
        private static void AddIndexed(List<string> list, string prefix, int first, int last)
        {
            for (int i = first; i <= last; i++)
            {
                list.Add(prefix + i.ToString("000") + ".bmp");
            }
        }

        /// <summary>
        /// Builds the all images
        /// </summary>
        /// <returns>The string array</returns>
        private static string[] BuildAllImages()
        {
            List<string> list = new List<string>();
            list.AddRange(Backgrounds);
            list.Add(DefaultBox);
            list.AddRange(Floors);
            list.AddRange(Walls);
            list.AddRange(Bullets);
            list.AddRange(Keycaps);
            list.AddRange(XboxButtons);
            list.AddRange(PlayStationButtons);
            list.AddRange(DecorationSprites);
            list.Add(MushroomSheet);
            list.AddRange(EnemyIcons);
            list.AddRange(Flags);
            list.AddRange(ItemIcons);
            list.Add("Sprites/Icons/UI/Backpack.bmp");
            list.AddRange(HeroPortraits);
            list.AddRange(ItemSprites);
            list.AddRange(PetSprites);
            list.Add(PlayerSheet);
            list.Add("Sprites/Weapons/Sword-001.bmp");
            list.Add(FontAtlas);
            return list.Distinct(StringComparer.Ordinal).ToArray();
        }
    }
}
