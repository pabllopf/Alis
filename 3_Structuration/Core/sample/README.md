# Alis Core Sample - Core Systems Validation Lab

`Alis.Core.Sample` exercises and validates every lower module aggregated by `Alis.Core`:

- `Alis.Core.Aspect`
- `Alis.Core.Aspect.Time`
- `Alis.Core.Aspect.Memory`
- `Alis.Core.Aspect.Logging`
- `Alis.Core.Aspect.Math`
- `Alis.Core.Aspect.Data`
- `Alis.Core.Aspect.Fluent`
- `Alis.Core.Audio`
- `Alis.Core.Ecs`
- `Alis.Core.Graphic`
- `Alis.Core.Physic`

The default run is deterministic, headless and returns a non-zero exit code when any check fails, so it can be used as a local smoke test or CI validation step.

## Usage

```bash
# Run every validation check
dotnet run --project 3_Structuration/Core/sample/Alis.Core.Sample.csproj

# Inspect available modules and checks
dotnet run --project 3_Structuration/Core/sample/Alis.Core.Sample.csproj -- --list

# Run selected modules only
dotnet run --project 3_Structuration/Core/sample/Alis.Core.Sample.csproj -- --module math,ecs,physic

# Only print failures and the final summary
dotnet run --project 3_Structuration/Core/sample/Alis.Core.Sample.csproj -- --quiet

# Render a software-framebuffer dashboard image with the result
dotnet run --project 3_Structuration/Core/sample/Alis.Core.Sample.csproj -- --quiet --export /tmp/core-dashboard.bmp

# Show help
dotnet run --project 3_Structuration/Core/sample/Alis.Core.Sample.csproj -- --help
```

Exit codes:

- `0`: all selected checks passed.
- `1`: at least one validation check or dashboard export failed.
- `2`: invalid command-line arguments or no matching module selection.

## Validated systems

1. **Aspect**: `IAspectCore` contract and the generated `CoreModuleManifest` module inventory.
2. **Time**: `Clock` start/stop/restart/reset lifecycle, elapsed units and measurement delay.
3. **Memory**: embedded `assets.pack` indexing, case/separator-insensitive lookup, stream reads, temp extraction, re-registration cache invalidation and error contracts.
4. **Logging**: logger factories, minimum levels, all severities, exception entries, level/name/conditional/sampling/composite filters, simple/compact/JSON formatters, structured properties, correlation IDs, scopes, memory/async/file/console/debug outputs and the static legacy facade.
5. **Math**: `Vector2F/3F/4F`, `Matrix2X2/3X2/3X3/4X4`, shape structs, colors, `CustomMathF`, `Helper`, `Quaternion`, `RandomUtils`, `FastImmutableArray` and hash helpers.
6. **Data**: generated JSON model round-trip covering primitives, enums, arrays, 2D arrays, lists, dictionaries, nested objects, structs, custom/ignored properties and special types; parser and escape handling; malformed input exceptions; JSON file persistence; `Loc` catalogs, language switching, fallback, missing keys, merges, preferences and change events.
7. **Fluent**: builder words (`IWithName`, `IWithModel`, `IWithColor`, `IWithTag`), `IBuild`, `IHasBuilder`, `KeyEventInfo` modifiers and `IOnInit`/`IOnUpdate`/`IOnDestroy` lifecycle callbacks through ECS.
8. **Audio**: clip library and errors, mixer buses/events/mute/effective volume, `AudioSettings` normalization and `AudioConfiguration`, deterministic fake-player `AudioEngine` voices, cooldowns, instance limits, spatial attenuation, voice stealing, loop refresh, `MusicDirector` crossfades and the platform `Player` contract.
9. **ECS**: entity/component CRUD, runtime type APIs, safe `Has`/`TryGet` on unknown types, deconstruction, scene and per-entity events, `With`/`Not` rules, delegate/inline queries, entity and chunk enumeration, `CreateMany`, `EnsureCapacity`, `CreateFromObjects`, `CommandBuffer` entity creation/mutation/clear/playback, `ComponentHandle`, generic events, runtime enumeration and the original `ConsoleText` update component.
10. **Graphic**: BMP/PNG/JPEG decoding, embedded asset loading, software framebuffer blending/clipping/primitives/sprites/color grading, deterministic particles, shadow/particle effect batches and vertex geometry, bitmap font metrics, `UiBatch`/`UiRenderer` vertex generation, `UiViewport`, `UiMenu`, render option presets/normalization/configuration and backend registry/selector/runtime.
11. **Physic**: world gravity and stepping, body factories (circle, rectangle, polygon, ellipse, capsule, rounded rectangle, gear, arcs, edge, loop), collision callbacks, sensors, category filters, forces/impulses/torques, gravity/velocity-limit/buoyancy controllers, joints, spatial queries, origin shift, cloning/transforms, paths and path distribution.

## Defects surfaced and fixed

The validation checks exposed and drove fixes for several defects in lower modules:

- `Alis.Core.Aspect.Data`: `JsonSerializer` now escapes quotes, backslashes and control characters in string values and property names, so strings containing quotes/newlines round-trip correctly.
- `Alis.Core.Ecs`:
  - `CommandBuffer` now copies queued component values into created entities during playback and disposes component handles.
  - `CommandBuffer.Clear` now clears queued component additions, disposes pending component handles and resets the pending entity builder.
  - Per-entity event subscriptions preserve the shared `EventRecord` when an entity subscribes to multiple event kinds.
  - `Has(Type)`, `TryHas(Type)` and `TryGet(Type, out object)` return `false` for unknown component types instead of throwing.
- `Alis.Core.Physic`: `VelocityLimitController` now clamps actual linear/angular speed instead of scaling velocity using per-step displacement.

## Verification

- `dotnet build 3_Structuration/Core/sample/Alis.Core.Sample.csproj -f net8.0` and `-f net10.0`: 0 warnings, 0 errors.
- `Alis.Core.Sample` execution on `net8.0` and `net10.0`: 11/11 modules, 41/41 checks passed.
- `Alis.Core.Aspect.Data.Test`: 921 passed.
- `Alis.Core.Ecs.Test`: 3191 passed.
- `Alis.Core.Physic.Test`: 7802 passed.
- `Alis.Core.Test`: 2 passed.
