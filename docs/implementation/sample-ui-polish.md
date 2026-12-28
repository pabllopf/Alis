# Sample UI Polish, Owned Sprites and Localization Pass

This pass reviewed all twenty Alis samples for UI readability, visual identity, overlap/transparency
problems, English/Spanish/French localization coverage and owned artwork. Every sample keeps its
simulation rules and tests intact while presenting its own themed interface and sprites.

## Shared widget toolkit

`4_Operation/Graphic/src/Ui/UiWidgets.cs` adds reusable themed immediate-mode widgets with five
ornament families (`Sharp`, `CutCorner`, `Beveled`, `Pixel`, `Ornate`):

- `UiWidgets.Panel` - opaque fills, optional double/bevel/pixel/ornate frames, modal drop shadow.
- `UiWidgets.Button` - selection, hover and disabled states with readable minimum text scale.
- `UiWidgets.Slider` - track, fill, ticks, framed knob and focused highlight.
- `UiWidgets.Toggle` - labelled on/off switch pill.
- `UiWidgets.ProgressBar` - framed health/stat/progress bar with highlight, shade and ticks.
- `UiWidgets.Chip` - compact metadata/pill badge.
- `UiWidgets.ModalScrim` - full-canvas dim layer so modal panels never compete with HUD text.

Every sample supplies its own `UiWidgetTheme` palette/shape and local motifs; shared code is limited
to drawing primitives so each game retains a distinct identity. Unit tests live in
`4_Operation/Graphic/test/Ui/UiWidgetsTests.cs`.

## Per-sample UI changes

| Sample | Theme and key UI work |
|---|---|
| `alis.sample.asteroid` | Cut-corner space-arcade theme; opaque menu/HUD panels, custom buttons, volume slider, score/wave/lives cards, aligned pointer hitboxes, modal scrims; HUD hidden behind pause/game-over. |
| `alis.sample.dino` | Warm beveled desert theme; parchment panels, custom buttons, volume slider, score/best/speed bars, larger control hints, hidden HUD during modals. |
| `alis.sample.flappy.bird` | Pixel-art teal/yellow theme; chunky frames, custom menu/game-over buttons, volume slider, score/best/stat panels, fixed menu hitbox dimensions. |
| `alis.sample.pong` | Neon sharp theme; custom paddles/ball/court sprites, volume slider, first-to-5 progress bars, scoreboard modals, aligned menu hitboxes (300 vs 310 fix). |
| `alis.sample.snake` | Emerald pixel-garden theme; snake head/body/tail/food sprites, framed board, score/best/speed HUD, volume slider, clamped popup, modal scrims. |
| `alis.sample.empty` | Navy/teal circuit theme; branded emblem, opaque health-check rows, status chips, summary progress bar. |
| `alis.sample.egg` | Espresso/amber beveled kitchen theme; custom menus/HUD/order cards/eggs, doneness meter, result cards, readable hints. |
| `alis.sample.king.platform` | Midnight/gilded royal theme; ornate frames, heraldic menu, score/coins/level/lives cards, progress bars, modal stats. |
| `alis.sample.inefable` | Obsidian-violet gothic theme; custom menus, wave/kills/combo chips, health and ability bars, restyled banners/enemy bars/results. |
| `alis.sample.beatemup` | Neon carbon/cyan/magenta theme; custom HUD portrait/bars/chips, redesigned options with sliders, modal keys/result screens, widened character select. |
| `alis.sample.ruinsoftartarus` | Dungeon/gold ornate theme; three-card HUD, sidebar chips/progress, opaque modal/help/codex panels, localized multiline objectives. |
| `alis.sample.splitcamera` | Navy/gold cut-corner theme with P1 cyan/P2 orange cards; symmetrical menu cards, per-player HUD bars, guide/results overlays, world labels under HUD. |
| `alis.sample.city.builder` | Civic dashboard sharp theme; four stat tiles with bars, status chips, readable build bar, rebuilt inspector/modal screens, raised world labels. |
| `alis.sample.rope.physics` | Blueprint cut-corner theme; gear/rope motifs, readable menus/HUD/lab, custom sliders/toggles, status chips, modal scrims and raised prompts. |
| `alis.sample.space.simulator` | Astronomical instrument theme; custom menu buttons, larger inspector, interactive property slider/toggle, telemetry rows/bar, constrained orrery labels. |
| `alis.sample.infernal.protocol` | Dark industrial ember cut-corner theme; hazard stripes/rivets/stat cards, sliders/toggles, HUD cards/bars/chips, modal scrims; HUD suppressed under modals. |
| `alis.sample.survival` | Rugged wilderness beveled theme; readable menus/options sliders/HUD/hotbar/panels/debug, strong scrims replacing world HUD under modals. |
| `alis.sample.tower.defense` | Medieval fortress ornate theme; custom menus/options/HUD/build/placement/help/result screens, bars/chips, removed micro-text, modal scrims. |
| `alis.sample.rogue` | Obsidian dungeon/relic ornate theme; custom menu and audio panel (toggle/slider), HUD chips/bars, rebuilt sidebar/inventory/level-up/help/results, hidden HUD under modals. |
| `alis.sample.ancient.wars.sparta` | Bronze/marble ornate + cut-corner compact themes; larger HUD/front-end/overlay/wiki/map-preview text, custom options sliders/toggles/buttons, modal scrims and overlap fixes. |

## Readability and visual fixes

- Body text was enlarged or removed where it was below comfortable readability; dense micro-text
  lists were condensed into chips, bars and short rows.
- Modal screens use opaque panel fills and `ModalScrim` darkening; underlying HUD text is hidden or
  skipped while modal menus, inventories, pause, game-over or result screens are open.
- Menu/pointer hitboxes were aligned with the custom drawn buttons and panels, fixing known
  mismatches in Pong, Flappy Bird and several layout-driven samples.
- New labels introduced by the UI pass were added with matching placeholders to every sample's
  English, Spanish and French tables, keeping F8/language switching and key parity intact.

## Rogue owned art and audio

`docs/scripts/macos/generate_rogue_assets.py` generates an original deterministic pack:

- Hero sheet (4 directions x 4 frames), unique directional sheets for Goblin, Skeleton, Cultist,
  Brute, Giant Rat, Wraith and the Ashen Warden boss, including new Rat and Wraith enemy types
  with their own stats, spawn weights, names and localized enemy tables.
- Four themed 48x48 tile sheets (`cellar`, `flooded`, `ember`, `throne`) with two floor and two
  wall variants each, animated wall braziers with warm light pools, drifting theme-colored motes,
  soft character shadows, animated exit portal, relic bloom, coins, braziers, projectiles,
  slash arcs, chest open/closed sprites, potions/equipment drops, glow/shadow helpers and logo.
- New audio: footsteps, goblin/skeleton/cultist/brute/rat/wraith/boss cues, projectile sound and
  four seamless looping floor ambience tracks. Rogue now plays footsteps while moving, roving
  enemy ambience and the current floor ambience through the existing volume controls.

## Standalone sprites for minimal samples

`docs/scripts/macos/generate_mini_sample_sprites.py` generates unique assets and app icons for the
remaining rectangle-only samples: Pong paddles/ball/court emblem/logo, Snake head/body/tail/food/logo
and the Empty base-sample emblem. All other samples already had their own sprite folders.

## Verification

- `Alis.Core.Graphic.Test` UI widget tests pass (9 new widget tests; full suite 2138 passed, 613 skipped).
- All 20 sample test projects pass on both `net8.0` and `net10.0`, including new Rogue sprite/audio
  integrity and enemy archetype tests and new Infernal Protocol sheet/particle/death tests.
- Full Debug solution build: 0 warnings, 0 errors.
