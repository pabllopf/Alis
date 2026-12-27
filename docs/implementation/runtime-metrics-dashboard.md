# Runtime Metrics and Resource Dashboard

Pressing **Play** starts a metrics session and automatically shows/focuses the **Runtime
Metrics** tool window. The dashboard records per-frame performance and resource usage while
the simulation runs, keeps the last session after **Stop**, and renders everything with
**ImPlot**.

## Recorded metrics

`RuntimeMetricsTracker.Capture` records one `RuntimeMetricSample` per simulated frame:

- Timing: frame time (ms), FPS, simulation step (ms), runtime time.
- Process/host resources: normalized CPU %, managed heap bytes, working set bytes, private
  memory bytes, bytes allocated per frame and allocation rate (bytes/second).
- GC: gen0/gen1/gen2 collection counts.
- Scene/runtime modules: total/active objects, physics bodies/fixtures/joints/contacts/triggers,
  ECS entities/renderables, audio clips/active voices/loops, VFX effects/particles, animation
  events, node graphs/executed nodes/event firings/timers, C# script instances/updated scripts,
  scheduled tasks and deferred events.
- Rendering/culling: renderer objects, renderer culled, draw calls, vertices, culling
  visible/culled and scene-software fallback counters.

The new `RuntimeMetricSeries` entries make all of these available to
`RuntimeMetricsHistory.CopySeries` for plotting. Allocation rate is stored in
`RuntimeMetricSample.AllocatedBytesPerSecond`.

## ImPlot dashboard

`MetricsWindow` now has a compact session summary table above custom tab buttons:

- **Overview**: live resource snapshot bars (render objects, draw calls, physics bodies,
  contacts, ECS entities, audio voices, VFX particles, executed nodes) and frame-time
  histogram.
- **Performance**: frame time vs simulation time, FPS, and CPU % line plots.
- **Memory**: managed heap/working set/private memory, allocations per frame, allocation rate
  and GC collection line plots.
- **Rendering**: draw calls/renderer objects, renderer culled/culling visible, and renderer
  vertices.
- **Systems**: world objects/active/ECS, physics, audio/VFX, node-graph execution, and C#
  scripting/scheduling line plots.

The session summary reports current/average/1% low FPS, frame time p95/p99, average/peak CPU,
simulation timing, managed/working/private memory current and peak, allocation rate,
session allocations, GC collections, world counts and rendering counters. `RuntimeMetricsSummary`
computes these values and reuses a caller-owned scratch buffer for percentile sorting.

The toolbar includes **Play**, **Pause/Resume**, **Stop** and **Clear samples** controls and
shows recording/last-session status with frame count and session duration. Dashboard sections
use compact custom tab buttons so all plots stay readable in the narrow docked metrics panel.

## Tests

- `RuntimeMetricsTests` verifies ring-buffer series copy, new resource series, summary
  percentiles/peaks/allocations, Play capture/stop behavior and all five ImPlot dashboard tabs
  in a native ImGui session.
- Localization catalogs include the new dashboard labels and formats in all six languages.
