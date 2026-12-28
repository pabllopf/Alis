# Sample Audio and Effects Improvements

Every playable sample except `alis.sample.empty` received an audio, particle and visual-feedback pass
to make actions easier to read during gameplay. The empty base/health-check sample was intentionally
left unchanged because it has no playable simulation.

New WAV clips are deterministic and reproducible with the standard-library generator:

```bash
python3 docs/scripts/macos/generate_sample_sfx.py
```

The generated files are committed with the samples because they are embedded in each sample asset
pack. Existing soundtracks, voice lines and large sample asset catalogs were preserved; new cues are
additive and use the existing audio systems.

## Per-sample summary

- **Asteroid** - looping thrust engine audio, shield-hit cue, brighter wave layer, shockwave rings,
  debris particles, bullet trails and hit/damage/shield flashes.
- **Dino** - `DinoEvent` feedback for jump, land, score milestone and hit with jump/land/score/speedup/hit
  SFX, sand/spark/feather particles, score popups and milestone/hit flashes.
- **Egg** - kitchen SFX for sizzle, crack, pickup, perfect, good, burn, order, life lost, select and pan
  movement; looping sizzle audio, pan shake, order banner, perfect/burn flashes, score popups and
  crumb/oil/star particles. Obsolete Asteroids sound files were removed.
- **Flappy Bird** - flap/score/milestone/hit feedback with swoosh/milestone/hit/menu cues, feather and
  spark bursts, milestone rings, score popup/pulse, crash shake and flashes.
- **Inefable** - added dash, enemy death, wave start, boss roar and game-over cues; particles, rings,
  muzzle flashes, ambient motes, pickup/powerup popups, low-health frame and impact/event flashes.
- **King Platform** - jump/land/coin/stomp/hurt/complete/victory/game-over events with dedicated SFX,
  dust/coin/confetti particles, score popups, camera shake, flashes and menu sounds.
- **Pong** - paddle/wall/score/win SFX, ball trail, impact sparks/rings, score popup, paddle/wall/score
  flashes, ball glow and screen shake.
- **Rogue** - serialized `RogueEvent` feedback for attacks, hits, deaths, boss kill, hurt, potion,
  treasure, drops, chests, level-up, stairs, game over, victory and enemy shots; adds combat particles,
  rings, flashes, score popups, low-health frame and menu sounds.
- **Snake** - eat/die events with turn/eat/die/speedup/menu cues, food sparkles, eat/death bursts,
  rings, popup, flashes, screen shake and pulsing food/head outlines.
- **Space Simulator** - space ambient loop, add/remove/toggle/run cues, event particles/rings, flashes
  and pulsing selection brackets. The embedded-asset test was updated for the new clips.
- **Split Camera** - dash, revive, combo and menu-select cues, heavy combo popup, pickup/revive/wave/hurt
  flashes, low-health frames per view and layered enemy-defeat feedback.
- **Beat 'Em Up** - layered hit/block cues, enemy-hit sound, combo milestone popup/shockwave/sound and
  get-up feedback with dust.
- **City Builder** - `BuildSparkle` and `DemolitionDebris` particle families used by building, road,
  zone, upgrade, repair and demolition actions; richer multi-color celebrations on goals and a traffic
  vehicle cue on vehicle spawns.
- **Infernal Protocol** - repaired previously silent cues by routing them to existing clips, expanded
  explosions with smoke/embers, added melee sparks and rings, glory/death smoke and stronger low-health
  embers.
- **Rope Physics** - reusable ring pulses for hits, snaps, breaks, impacts and goals; richer debris/spark
  bursts and director hurt/pickup screen flashes.
- **Ruins of Tartarus** - heavy-hit rings, slash core flashes, death sparks, shockwave sparks, portal
  rings and director hurt/pickup/wave flashes with a low-health frame.
- **Survival** - ring pulses for pickups, construction, deaths and impacts; extra sparks and director
  hurt/pickup/storm flash overlays.
- **Tower Defense** - impact/build/sell/base-hit/curse rings, electric flash pulses and director
  hurt/buff/wave/curse flash overlays.
- **Ancient Wars: Sparta** - ring pulses on melee/arrow impacts, unit deaths and status effects; shorter
  selection-voice throttle and fallback throttling for responsive unit feedback.

## Verification

- `dotnet build alis.slnx -c Debug --no-restore` succeeds with zero warnings and zero errors.
- All sample test projects pass on both `net8.0` and `net10.0`, including the unchanged
  `Alis.Sample.Empty.Test`.
