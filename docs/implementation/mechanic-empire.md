# Mechanic Empire Implementation Notes

`MECHANIC EMPIRE` is a complete 2D automotive workshop simulator sample located under
`2_Application/Alis/samples/Mechanic_Empire/`. The source project is
`Alis.Sample.MechanicEmpire.csproj`, the test project is `Alis.Sample.MechanicEmpire.Test.csproj`,
and both are registered in `alis.slnx` under the `Mechanic_Empire` solution folder. It runs at a
designed 1280x720 logical resolution, uses ALIS `ImmediateModeGame`, `UiBatch`, `UiWidgets`,
`AudioSource`/`PlaySound`, the shared language translator and the ALIS embedded asset pack.
No external game engine or third-party art/audio is used.

## Gameplay loop

1. Receive a customer vehicle from the work-order queue and accept the job.
2. Inspect visible problems and run diagnostic tools to reveal hidden faults; confirm evidence
   and send a quote based on discovered/active faults.
3. Open the interactive engine bay, select any component and follow dependency-aware disassembly
   steps: disconnect, remove fasteners, drain fluid, remove wheels, disconnect battery negative,
   extract and later reverse the process to reassemble and reconnect everything.
4. Repair serviceable parts or buy replacement stock and fit it; unrepairable parts force
   replacement. Tools must be owned and compatible; torque-sensitive parts can be misinstalled.
5. Service fluids, inspect/repair leaks, set tire pressures, replace/balance tires and align wheels.
6. Start the test drive on the 2D test track. Engine power, cooling, brakes, grip, stability and
   behavior respond to component condition, fluids, faults, alignment, tire setup and mods.
7. Pass the test drive, deliver the vehicle, collect the invoice and reputation, and grow the
   workshop through upgrades, stock, staff, restoration projects and cosmetic/performance work.

## Systems and source layout

- `Core/MechanicTypes.cs` - enums and domain models for vehicles, components, fluids, tires,
  faults, customers, work orders, employees, warehouse, suppliers, ledger, events, diagnosis,
  repair options, tools, upgrades, modifications, active tasks and test-track state.
- `Core/MechanicGame.cs` and `Core/MechanicGame.Business.cs` - clock/day cycle, notices, sound
  cues, reputation tiers, seeded prototype and secondary jobs, order lifecycle, quotes, delivery,
  stock and suppliers, tools, workshop upgrades, hiring/assignment, employee automation, events,
  classic offers, paint/vinyl/rims, modifications, vehicle valuation and restoration/sales.
- `Core/MechanicGame.Save.cs` - versioned plain-text save/load (`MECHANIC_EMPIRE_SAVE_V1`) with
  three slots, full state serialization and validation, preserving counts without duplicating
  seeded content on load.
- `Vehicles/VehicleDatabase.cs` - 12 fictional models across Compact, Sedan, Sports, SUV, Van,
  Classic, Luxury and Race categories with factory profiles, fault generation and refresh logic.
- `Vehicles/TireSystem.cs` - tire pressure, wear, damage, mounting, replacement, balancing,
  alignment and grip calculation.
- `Components/ComponentDatabase.cs` - 71 component templates across engine, transmission, brakes,
  suspension, electrical, cooling, body and interior subsystems with prices, repairability,
  engine-bay diagram layout and prerequisite chains.
- `Diagnostics/DiagnosticSystem.cs` - visual inspection, OBD scanner, multimeter, battery tester,
  oil pressure gauge, compression tester, infrared thermometer and coolant pressure tester;
  discovers only matching hidden faults and records the test log.
- `Mechanics/ToolDatabase.cs` - 27 tools (hand, electric, machine and diagnostic) and 11 repair
  operations with costs, durations, condition/wear/dirt/corrosion/damage effects.
- `Mechanics/DisassemblySystem.cs` - dependency checks, battery negative/positive/fastener/extract
  order, generic disconnect/fasteners/extract/install/connect flow, tool compatibility, active
  hold-task execution, compatibility checks, replacement from warehouse and bench repair tasks.
- `Engine/FluidSystem.cs` - engine oil, coolant, brake fluid, power steering, transmission oil and
  fuel levels/quality/temperature/leaks, draining, refilling, leak-source checks and engine-run
  fluid heating/consumption.
- `Driving/TestTrackSystem.cs` - engine-start validation, effective power from components, fluids,
  faults and mods, 2D steering/throttle/brake physics, temperature model, braking-distance test,
  stability, acceleration and pass/fail validation including reassembly.
- `Business/BusinessDatabase.cs` - 10 workshop upgrades/zones, 13 performance/cosmetic mods and
  three suppliers with price multipliers, availability and delivery times.
- `Director/MechanicDirector*.cs` - ALIS director, menu/slot/settings/credits screens, workshop
  HUD, vehicle views, interactive engine bay with zoom/dependency overlays, diagnostics, inventory,
  work orders, economy ledger, employees, upgrades, paint/vinyl/rims/restoration and test track.
  Uses the shared `UiWidgets` cut-corner industrial theme, direct component clicks, tool cycling,
  hold-to-work progress bars, pointer/keyboard shortcuts and F8 language switching.
- `Localization/strings-en.json`, `strings-es.json`, `strings-fr.json` - 873 shared keys covering
  UI labels, data names/descriptions, faults, notices, events, upgrades, mods and phrase rules.
  `SampleLocalization.Initialize` loads them and hooks `UiBatch.TextTranslator`.

## Assets and audio

`docs/scripts/macos/generate_mechanic_empire_assets.py` deterministically generates 174 original
assets with anti-aliased gradients and procedural vector-style drawing: application logo,
workshop backdrop, 12 vehicle models x 4 views (side/front/rear/top), engine bay, underside,
interior and test-track backdrops, 71 component icons, 27 tool icons, 8 character portraits and
14 WAV cues (UI, ratchet, impact, scan, repair, cash, start, lift, drain, spray, workshop ambience
and engine loop). The assets are packed into the standard `Alis.Assets.assets.zip` resource.

## Controls

- Main menu / panels: mouse click or keyboard navigation, Enter/Space confirm, Esc back.
- Workshop: `V` vehicle, `G` engine bay, `D` diagnostics, `I` inventory, `O` work orders,
  `M` customization, `B` economy, `E` employees, `U` upgrades, `T` test track, `Esc` pause.
- Engine bay: click a component or use `W/S/Tab` or the `<`/`>` inspector buttons, hold `E`
  to run the next dependency step, `Q` cycles tools, `R` repairs, `X` replaces from stock.
- Diagnostics: `1-7` choose tool, `Enter` run, `C` confirm discovered faults, `Q` send quote.
- Test track: `W/S` throttle/brake, `A/D` steer, `Space` handbrake/brake test, `Enter` finish.
- Global: `F8` cycles English / Español / Français, `F5` save slot 1, `F9` load slot 1,
  `F11` toggles fullscreen.

## Tests

`Alis.Sample.MechanicEmpire.Test` contains 14 xUnit tests covering the mandatory end-to-end
prototype flow, the 12-model/8-category catalog, battery sequencing, prerequisite chains, repair
vs replacement and tool ownership, diagnostic constraints and quote rejection, warehouse/suppliers,
fluids/leaks/tires/driving physics, employees/upgrades/mods/paint/restoration/events, event timer,
full save/load round-trip, EN/ES/FR parity/translation coverage and the embedded asset pack.
