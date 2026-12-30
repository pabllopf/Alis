# Performance Benchmark Pass

A focused, short-duration benchmark pass was run with the repository benchmark module
(`1_Presentation/Benchmark/src/Alis.Benchmark.csproj`) to measure core engine hot paths rather than
running the very large comparative ECS matrix.

## Short benchmark setup

- Added `QuickConfig` with a `Job.ShortRun`-style in-process job (3 warmups, 3 measured iterations,
  memory diagnoser, CSV + GitHub Markdown exporters).
- Added `AlisPerformanceBenchmarks` covering 11 representative operations:
  - ECS: one-component inline query, two-component delegate query, one- and four-component
    add/remove cycles, scene create/dispose.
  - UI: text-heavy vertex generation, batch queue/transform/clear, bitmap-font measurement.
  - Particles: burst emission, steady-state 2048-particle updates, and an emit + update frame.
- Kept every benchmark short and deterministic; the full baseline and post-change passes finish in
  roughly 77 seconds each.

Example command:

```bash
ALIS_BENCH_LABEL=baseline \
ALIS_BENCH_OUT="$(pwd)/1_Presentation/Benchmark/src/Results/performance-baseline" \
./1_Presentation/Benchmark/src/bin/Release/lib/Alis.Benchmark \
  --quick --filter '*AlisPerformanceBenchmarks*'
```

Raw reports and CSV data are stored in:

- `1_Presentation/Benchmark/src/Results/performance-baseline/`
- `1_Presentation/Benchmark/src/Results/performance-after/`

## Baseline analysis

The baseline exposed three actionable areas:

1. **ECS structural changes spend work re-resolving the destination archetype.** The neighbor cache
   already stores a direct `Archetype` reference, but the hot path still constructed a
   `GameObjectType` and looked up `WorldArchetypeTable` for every component add/remove.
2. **Particle updates copy large structs repeatedly.** `ParticleSystem.Update` read each `Particle`
   by value from `List<Particle>`, wrote it back through the list indexer, and compacted through a
   third struct copy. Emission also re-read invariant emitter settings and appended particle by
   particle.
3. **UI command and text preparation does unnecessary work per frame.** Left-aligned text still
   measured its width, glyph quads checked capacity per glyph and wrote vertices through many
   small calls, and command transforms went through `List<T>` indexers repeatedly.

## Improvements applied

### 1. ECS neighbor-cache direct archetype hits

- `GameObject.TraverseThroughCacheOrCreate` now reads the cached `Archetype` reference directly and
  only falls back to the cold path on a miss.
- Added `Archetype.OwnerScene` and validated ownership on cache hits so the static per-type
  neighbor cache stays correct when multiple scenes are created or disposed.
- The cold path now stores the archetype reference directly in `ArchetypeNeighborCache`.

### 2. Particle system span/ref frame path

- `ParticleSystem.Update` uses `CollectionsMarshal.AsSpan` and a `ref Particle` on .NET 8+ so live
  particles are advanced in place and only compacted when expired particles exist.
- `ParticleSystem.Emit` hoists invariant emitter settings, colors, drag, size and lifetime values
  outside the particle loop and writes the requested burst into one pre-sized span instead of
  repeated `List.Add` calls. Older target frameworks keep the original fallback path.

### 3. UI command and bitmap-text pipeline

- `UiRenderer.AppendText` skips width measurement for left-aligned text (the common case).
- Text glyph capacity is reserved once per pass, and glyph quads are written directly into the
  vertex staging buffer without a capacity check or method call per glyph.
- `UiRenderer.BuildVertexData` and `BuildImageVertexData` use uninitialized output arrays on
  .NET 8+ because the complete range is immediately overwritten.
- `UiBatch.Transform` uses spans on .NET 8+ to avoid repeated list indexer overhead.
- `BitmapFont.TryGetGlyph` is marked for aggressive inlining and width/height measurement uses
  indexed string loops.

## Results comparison

Environment: Apple M3 Max, .NET 8.0.27, Arm64 RyuJIT, Release build, ShortRun (3 warmups, 3
iterations, in-process emit toolchain). Means are in nanoseconds per benchmark operation.

| Benchmark | Baseline | After | Change |
|---|---:|---:|---:|
| `Ecs_AddRemove_OneComponent` | 35,067.8 ns | 30,367.8 ns | **-13.4%** |
| `Ecs_AddRemove_FourComponents` | 54,098.2 ns | 49,293.6 ns | **-8.9%** |
| `Particle_Update_2048` | 136,563.5 ns | 90,990.2 ns | **-33.4%** |
| `Particle_Emit_1024` | 27,589.4 ns | 26,828.9 ns | **-2.8%** |
| `Particle_EmitAndUpdate_Frame` | 36,107.0 ns | 32,512.3 ns | **-10.0%** |
| `Ui_BuildVertexData_TextHeavy` | 116,149.3 ns | 110,313.1 ns | **-5.0%** |
| `Ui_Batch_QueueAndTransform` | 795.7 ns | 693.7 ns | **-12.8%** |
| `Ecs_Query_Inline_OneComponent` | 585.1 ns | 582.6 ns | unchanged (noise) |
| `Ecs_Query_Delegate_TwoComponents` | 2,731.8 ns | 2,740.0 ns | unchanged (noise) |
| `Ecs_CreateAndDisposeScene_2048` | 22,731.1 ns | 22,675.3 ns | unchanged (noise) |
| `BitmapFont_MeasureWidth` | 28,080.8 ns | 28,073.1 ns | unchanged (noise) |

The unchanged control rows confirm that the short pass did not produce broad regressions while the
three targeted hot paths improved.

## Verification

- `dotnet build alis.slnx -c Debug --no-restore`: 0 warnings, 0 errors.
- `Alis.Core.Ecs.Test`: 3191 passed.
- `Alis.Core.Graphic.Test`: 2129 passed, 613 skipped.
- `Alis.Extension.Graphic.Ui.Test`: 10527 passed.
- All 20 sample test projects passed on both `net8.0` and `net10.0`.
- `Alis.Test` still has only the two pre-existing `ApplicationCatalogGeneratorTest` namespace
  assertion failures (`Alis.Test.CatalogTestGame` vs generated
  `Alis.Test.Generator.CatalogTestGame`), unchanged by this pass.

## Follow-up pass: bitmap-font line scanning (30/12/2026)

### Problem

`BitmapFont.MeasureWidth` and `MeasureHeight` scanned every UTF-16 code unit in managed loops
to locate line breaks. The existing `BitmapFont_MeasureWidth` benchmark (1024 measurements of a
113-character single-line UI label per operation) showed the per-character branch dominating the
cost even though the label contained no line break.

### Optimization

The measurement helpers now use `string.IndexOf('\n')` (and the indexed overload for subsequent
lines) to delegate line-break discovery to the runtime's vectorized character search. The
single-line fast path returns directly, while multiline width still selects the widest line and
height still counts every line. Behavior for empty input, trailing newlines, consecutive
newlines, scale factors and UTF-16 code-unit counts is unchanged.

### Benchmark evidence

Environment: Apple M3 Max, .NET 8.0.27, Arm64 RyuJIT, Release build, `QuickConfig` (3 warmup,
3 measured iterations, in-process emit toolchain).

| Benchmark | Before | After | Change |
|---|---:|---:|---:|
| `BitmapFont_MeasureWidth` | 48.59 us | 8.575 us | **-82.4% (5.67x faster)** |

Both runs allocated 0 bytes per operation. Raw reports are stored in
`.memory/knowledge/benchmark-results/bitmapfont-before/` and
`.memory/knowledge/benchmark-results/bitmapfont-after/`.

### Tests and compatibility

- Added `BitmapFontMeasureCoverageTests` with characterization cases for null/empty input,
  scaling, multiline widest-line selection, consecutive/trailing newlines and UTF-16 code units.
- Full `Alis.Core.Graphic.Test`: **2176 passed, 0 failed, 613 skipped**.
- `Alis.Sample.Flappy.Bird` desktop `net8.0` build succeeds with 0 warnings and 0 errors.
- Uses only `string.IndexOf`, available across `netstandard2.0` to `net10.0` and all platforms.
