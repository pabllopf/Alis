# Circuit Master Implementation Notes

`CIRCUIT MASTER` is a complete 2D digital electronics and automation simulator sample under
`2_Application/Alis/samples/Circuit_Master/`. The source project is
`Alis.Sample.CircuitMaster.csproj`, the test project is `Alis.Sample.CircuitMaster.Test.csproj`,
and both are registered in `alis.slnx` under `Circuit_Master`. It uses ALIS
`ImmediateModeGame`, `UiBatch`, `UiWidgets`, `AudioSource`/`PlaySound`, the shared language
translator and the embedded ALIS asset pack at a 1280x720 logical resolution.

## Core architecture

- `Core/CircuitTypes.cs` - logic states, terminals, components, wires, subcircuits, projects,
  diagnostics, signals and math helpers.
- `Circuit/CircuitGraph.cs` - graph operations, connection validation (direction/width/duplicates),
  pruning, grouping, clipboard/duplicate, project and subcircuit cloning and automatic subcircuit
  extraction with boundary port creation and wire retargeting.
- `Components/ComponentCatalog.cs` - library metadata, categories, technical cards, descriptions,
  truth tables and usage examples.
- `Components/ComponentFactory.cs` - 66 component kinds with dynamic terminals, bus widths,
  configurable input counts/control widths and rotated terminal geometry.
- `Simulation/SimulationModels.cs` - simulation settings, runtime terminals/nodes and state snapshots.
- `Simulation/LogicEvaluator.cs` - gate truth tables, tri-state drivers, multiplexers, encoders,
  decoders, adders, subtractors, ALU, SR/D/JK/T flip-flops, latches, registers, counters, shift
  registers, memory, ROM, bus split/merge, timers, comparators, sequencers, state controllers,
  sensors, motor phase and automation module behavior.
- `Simulation/SimulationEngine.cs` - hierarchical flattening of custom subcircuits, union-find
  netlist construction, event-driven affected-only propagation, propagation-delay scheduling,
  multi-driver/bus conflict resolution, fixed 10 ms simulation ticks, clock generation, edge
  detection, oscillation protection, history capture and deterministic real-time advancement
  independent of render frame rate.
- `Simulation/ErrorDetector.cs` - floating inputs, unpowered components, unknown signals, output
  conflicts, unconnected outputs, combinational loops, runtime oscillations, floating clocks,
  width/direction mismatches, missing subcircuits and configuration range validation.
- `Instruments/Instruments.cs` - functional multimeter (logic state, voltage, continuity, open,
  bus values), logic analyzer (edge counts, period, frequency), oscilloscope (pause, scales,
  two channels) and signal generator configuration.
- `Editor/UndoRedoSystem.cs` - project snapshot undo/redo.
- `Challenges/ChallengeSystem.cs` - 26 challenges across 5 levels with behavioral evaluators
  (exhaustive truth tables, display sweeps, clocked register/counter/latch tests, ALU operation
  sweeps, access-code behavior and timed automation scenarios) plus scoring.
- `Challenges/TutorialSystem.cs` - three interactive guided labs that validate placement, wiring
  and live switch/clock behavior step by step.
- `Examples/ExampleCircuits.cs` - ten loadable sandbox designs: AND, XOR, half adder, 4-bit bus
  adder, binary counter, digital clock, traffic light, binary calculator, shift register and
  access controller.
- `Persistence/SaveSystem.cs` - validated line-based project serialization (components,
  properties, labels, rotations, groups, wires, waypoints, colors, subcircuit definitions and
  ports), three save slots, progress/settings persistence and corrupt/truncated/incompatible file
  rejection.
- `Core/CircuitMasterGame.cs` - game state, project operations, selected subcircuit hierarchy view,
  undo/redo commands, challenge/tutorial orchestration, simulation controls, probe/instrument API,
  favorites, progress and logging.
- `Director/CircuitDirector*.cs` - main menu, options, save slots, challenge/tutorial/library
  browsers, professional editor panels (library with search/categories/favorites, property
  inspector and technical card, console/errors/analyzer/scope/multimeter/stats/generator tabs),
  top toolbar, camera and direct canvas interactions, animated wire signal pulses, live component
  state overlays, evaluation modal and status toasts.

## Editor interaction

- Left-click components to select, drag to move; Shift selects multiple; drag on empty canvas for
  a marquee selection; group/ungroup selected components.
- Click a terminal to probe it and start a wire; drag to another terminal or click waypoints and
  then a valid terminal to create multi-segment orthogonal wires. Invalid connections are rejected
  with an explanation.
- Click library items to enter placement mode, click canvas to place, or drag from the library;
  right-click/Escape cancels. `R` rotates, `C/V` copy/paste, `D` duplicates, `Delete` removes,
  `Z/Y` undo/redo, `G/U` group/ungroup, `F` fit, mouse wheel zooms, middle mouse or PAN tool pans.
- Input components can be toggled directly during simulation: switches, buttons (momentary),
  DIP switches, selectors and presence/temperature sensors.
- Space toggles run/pause, `N` advances one fixed simulation tick, RESET clears runtime state.
- Double-click a custom subcircuit component or use the inspector VIEW button to enter its
  read-only hierarchy view; Escape returns to the project root.

## Presentation and assets

`docs/scripts/macos/generate_circuit_master_assets.py` deterministically generates 82 original
assets: logo, dark PCB workbench and menu backdrops, component icons for every catalog key and
synthesized WAV cues for clicks, placement, wires, connect, toggle, error, success, failure,
step, alarm, confirmation and looping lab ambience. The live canvas renders detailed vector-style
lighting, LED glows, 7-segment and matrix displays, rotating motor shafts, animated signal pulses,
grid alignment points, terminal states and selection/conflict highlights.

## Tests

`Alis.Sample.CircuitMaster.Test` contains 35 xUnit tests covering every logic gate truth table,
multi-input gates, tri-state and bus conflict resolution, floating inputs, all combinational
blocks, ALU operations, buses, propagation delays, combinational cycles and runtime oscillation,
large-circuit affected-only updates, latches and all flip-flops, registers, binary/decade/
programmable counters, shift registers, memory/register bank/RAM/ROM, timers/time comparator/
automation module/sequencers, editor commands and undo/redo, subcircuit extraction/reuse/nesting,
project save/load/corruption validation, progress persistence, interactive tutorial progression,
all 26 challenge definitions and evaluators, all ten example circuits, multimeter/logic analyzer/
oscilloscope/generator instruments, frame-rate-independent fixed-tick simulation, localization
parity and embedded asset pack integrity.
