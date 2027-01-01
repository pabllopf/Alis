# Generator Module Catalog

All generator projects in the repository are included in `alis.slnx` and `alis.sln` and are wired as
Roslyn analyzers through `.config/Config.props` and the shared project templates.

## Implemented source generators

- `Alis.Generator` (`ApplicationCatalogGenerator`) emits `Alis.Generator.ApplicationCatalog` with the
  concrete `IBuild<T>` and `IGame` implementation type names discovered in the current compilation.
- `Alis.Core.Generator` (`CoreModuleManifestGenerator`) emits `Alis.Core.Generator.CoreModuleManifest`
  with the current assembly identity and the referenced Alis assemblies and versions.
- `Alis.Core.Audio.Generator` (`AudioRuntimeCatalogGenerator`) emits
  `Alis.Core.Audio.Generator.AudioRuntimeCatalog` with `IPlayer` implementations and `AudioBus`
  name/value metadata.
- `Alis.Core.Graphic.Generator` (`GraphicsBackendCatalogGenerator`) replaces the empty
  `GitattributesGenerator` placeholder and emits `Alis.Core.Graphic.Generator.GraphicsBackendCatalog`
  with `IGraphicsBackend` implementations and `GraphicsBackendKind` metadata.
- `Alis.Core.Physic.Generator` (`PhysicTypeCatalogGenerator`) emits
  `Alis.Core.Physic.Generator.PhysicTypeCatalog` with concrete shape, joint and controller type names
  plus `ShapeType`, `JointType` and `BodyType` metadata.
- `Alis.Core.Aspect.Logging.Generator` (`LoggingComponentCatalogGenerator`) emits
  `Alis.Core.Aspect.Logging.Generator.LoggingComponentCatalog` with discovered logger, formatter,
  filter and output implementations plus `LogLevel` metadata.
- `Alis.Core.Aspect.Math.Generator` (`MathShapeCatalogGenerator`) emits
  `Alis.Core.Aspect.Math.Generator.MathShapeCatalog` with concrete `IShape` implementations.
- `Alis.Core.Aspect.Time.Generator` (`TimeRuntimeCatalogGenerator`) emits
  `Alis.Core.Aspect.Time.Generator.TimeRuntimeCatalog`, `TimeUnit`, unit conversion helpers and
  `Clock.ElapsedIn(TimeUnit)` when `Clock` is available.

The existing `Ecs`, `Data`, `Fluent` and `Memory` generators remain active alongside the module
catalogs:

- `Alis.Core.Ecs.Generator` (`ComponentUpdateTypeRegistryGenerator` and `GeneratorAnalyzer`) emits
  component update registrations, generic/custom init architecture files and compile-time diagnostics
  (`FR0000`–`FR0003`). The shared generator helpers (`EquatableArray`, `CustomHashCode`,
  `FastImmutableArray`, `RegistryHelpers`) now handle value equality, duplicate removals and indirect
  component interface inheritance correctly.
- `Alis.Core.Aspect.Data.Generator` (`SerializableSourceGenerator`) generates `IJsonSerializable`
  and `IJsonDesSerializable<T>` partial implementations for `[Serializable]` types. Generated code
  now supports global-namespace types, multiple complex-type properties and nullable-safe type
  classification.
- `Alis.Core.Aspect.Fluent.Generator` (`AotReflectionAnalyzer`) reports reflection, emit, dynamic and
  reflection-serializer hazards while allowing metadata-free `Type` flags and source-generated JSON
  metadata overloads.
- `Alis.Core.Aspect.Memory.Generator` (`ResourceAccessorGenerator`) emits `ResourceAnchor` and
  `AssemblyLoader` for executable projects and reports `ALIS0013` for non-executable libraries; mobile
  library compilations are accepted when MSBuild output metadata marks them as applications.

## Properties

- All generated types are internal, deterministic, reflection-free and AOT-safe.
- Generated output includes XML documentation and does not depend on runtime code generation.
- Generators report deterministic informational diagnostics (`ALIS0014` through `ALIS0021`) when their
  expected module metadata is absent from the compilation.
- `AotReflectionAnalyzer` (`ALIS001`–`ALIS010`) reports reflection/dynamic-code hazards; it allows
  metadata-free runtime type flags (`IsEnum`, `IsValueType`, `IsArray`, etc.) while still flagging
  metadata-bearing members such as `Type.Name`/`Type.FullName`.
- Each module generator is attached to its own module project in addition to the shared analyzer
  references, so module assemblies include their own catalog.
- `Alis.Generator` is now referenced by the application and presentation analyzer sets.

## Tests

Each generator has compile-time catalog tests and Roslyn driver tests covering discovery, filtering,
sorting, metadata diagnostics and deterministic output across all use cases, including
`Alis.Test`, `Alis.Core.Test`, `Alis.Core.Audio.Test`, `Alis.Core.Graphic.Test`,
`Alis.Core.Physic.Test`, `Alis.Core.Aspect.Logging.Test`, `Alis.Core.Aspect.Math.Test`,
`Alis.Core.Aspect.Time.Test`, `Alis.Core.Aspect.Memory.Test`, `Alis.Core.Aspect.Data.Test`,
`Alis.Core.Aspect.Fluent.Test` and `Alis.Core.Ecs.Test`. Analyzer diagnostics (`ALIS0014`–`ALIS0021`,
`FR0000`–`FR0003` and AOT reflection rules) and helper types are exercised directly through the
generator project references and Roslyn compilation drivers.
