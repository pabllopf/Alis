# Auditoría H0 — ALIS 2D sobre el repositorio existente

Fecha de auditoría: 25/12/2026. Commit base auditado: `7d549bcc2` (más H0).
Objetivo: mapear el plan maestro C# modular al código real, sin asumir nombres propuestos ni eliminar capacidades existentes.

## 1. Entorno y toolchain real
- OS de auditoría: macOS 27.3 arm64 (`osx-arm64`).
- SDK .NET: 10.0.203 activo; instalados 2.2.207, 3.0.103, 6.0.428, 7.0.410, 8.0.420/421, 9.0.313, 10.0.203 y preview 11.
- Runtimes disponibles: 2.2.8, 3.0.3, 6.0.36, 7.0.20, 8.0.26/27, 9.0.15, 10.0.7. No hay runtimes .NET Framework nativos en este host (solo Windows podría ejecutarlos).
- Solución: `alis.slnx`; build Debug verificado; `Alis.App.Engine` (con Hub integrado como modo del host) apunta a `net8.0`; bibliotecas compartidas usan la matriz de `.config/Config.props`. Publicación NativeAOT `osx-arm64` y Release `browser-wasm` verificadas en la sesión previa.
- Dependencias no C# ya presentes (no se añaden nuevas): `cimgui` nativo (UI ImGui; runtime por RID), puente `alis_web.c`/Emscripten/OpenAL/libEGL en web, bindings P/Invoke de Win32/X11/AppKit/OpenGL en `Alis.Core.Graphic`, OpenAL/GL nativos usados por audio/video. Toda la lógica de motor/editor/runtime/DTO/serialización propia es C#.

## 2. Mapa real de subsistemas

| Plan (concepto) | Implementación real existente | Estado | Tests |
|---|---|---|---|
| Core/Math/IDs/tiempo | `Alis.Core`, `Alis.Core.Aspect.Math`, `Alis.Core.Aspect.Time` | EXISTING/PARTIAL | suites de Core/Math en el repo |
| Localización | `Alis.Core.Aspect.Data.Localization.Loc` + catálogos de `Alis.App.Engine` (en, es, fr, de, pt, it) | EXISTING (parcial: sin pseudolocale/plural/ICU avanzado) | `LocalizationTests`, `HubLocalizationTests` |
| Escenas/entidades/jerarquía | `SceneDocument`, `SceneObject`, `SceneDocumentCodec`, `SolutionWindow` | EXISTING (modelo plano, sin GUID/subID ni prefabs) | `EditorStateTests`, `SceneNodeGraphTests` |
| Inspector/undo/redo | `EditorState` snapshots JSON, `InspectorWindow` | EXISTING | `EditorStateTests`, `EditorUiWorkflowTests` |
| Lienzo 2D/gizmos/selección | `SceneWindow`, `SceneView`, `SceneGeometry`, `SceneRenderer` | EXISTING | `SceneWindowTest`, `EngineCoordinateTests` |
| Simulación/Play/Pause/Step/Stop | `EditorState`, `SceneRuntime` | EXISTING (delta clamp 50 ms, sin fixed-step configurable) | `EditorStateTests`, `SceneGameplayEcsTests` |
| Assets/catálogo/import | `AssetsWindow`, `AssetRegistry`, `TextureImageLoader`, `JpegDecoder`, `TextureLibrary`, previews | EXISTING (sin `.meta`/GUID persistente ni reimport keys) | `AssetsWindowTest`, `EditorStateTests` |
| Render 2D/sprites/atlas | `SceneRenderer`, `SceneGlRenderer`, shaders GL/WebGL embebidos | EXISTING | tests de render/Golden parciales |
| Cámaras/culling/layers | `SceneCamera2D`, `SceneCameraSystem`, `SceneCullingSystem`, order/layer | EXISTING (sin parallax/rigs) | `SceneGameplayEcsTests` |
| Materiales/luces/post | no hay pipeline de materiales/luces 2D | MISSING / H4 | — |
| TileSets/TileMaps | solo referencias textuales; sin modelo tilemap | MISSING / H3 | — |
| Animación frames/clips | `SceneAnimationClip`, `SceneAnimationPlayer` | EXISTING (sin timeline/curvas/state machine) | `SceneAnimationAudioTests` |
| Skeleton/Rig/IK | no existe | MISSING / H5 | — |
| Partículas/trails | no existe | MISSING / H4 | — |
| Física 2D/colisiones/triggers/joints | `ScenePhysicsWorld` sobre `Alis.Core.Physic` | EXISTING | `ScenePhysicsTests` |
| Movimiento/controlador | behaviors PlayerController/Patrol/Rotator/Follow/Oscillator | EXISTING/PARTIAL | `SceneGameplayEcsTests` |
| Input | `SceneInputSystem` (polling teclas), `SpaceWork` mapeo fijo WASD/Espacio/E/F | PARTIAL (sin ActionMap remapeable) | tests de input ECS |
| Audio 2D/mixer | `SceneAudioSystem`, `SceneAudioClip`, `AudioPlayerWindow` | EXISTING | `SceneAnimationAudioTests`, `AudioPlayerWindowTest` |
| UI de juego/controles | no hay UI runtime 2D; ImGui es editor | MISSING / H4 | — |
| Scripting C#/eventos | behaviors/actions C# estáticos + grafo visual (`SceneNodeGraph`, `SceneNodeScriptSystem`) | PARTIAL (sin API de scripts C# registrable) | `SceneNodeGraphTests` |
| Programación visual | `NodeGraphWindow` con ImNodes, Event/Action/Branch/Delay/Log | EXISTING | `NodeGraphWindowTest` |
| Navegación/IA | no existe | MISSING / H5 | — |
| Datos/guardado runtime | `SceneDocumentCodec`/`SceneStorage` (escena completa); sin snapshot runtime dedicado | PARTIAL | `EditorStateTests`, `SceneNodeGraphTests` |
| Red/multiplayer | `Alis.Extension.Network` existe como extensión; runtime local sin red | X / NO IMPLEMENTAR según plan | — |
| Herramientas procedurales/kits | fuera de alcance X | X | — |
| Consola/diagnóstico | `ConsoleWindow` con filtros/métricas/comandos; `ConsoleDiagnostics` | EXISTING/PARTIAL | `ConsoleWindowTest` |
| Profiler/memoria | FPS/HUD/contadores; sin profiler formal | PARTIAL / MISSING H4 | — |
| Exportación/build/CLI | build SDK y bundles csproj; sin CLI de proyecto/headless | PARTIAL / H2 | tests de build manuales |
| Testing/QA | project tests Engine/Installer/extensiones; sin matriz CI 17 TFM/12 RID | PARTIAL | — |
| Plugins/paquetes/SDK | registro de extensiones/backends existente; sin paquetes/lockfile | PARTIAL | `GraphicsBackendTests` |
| VCS/colaboración | solo Git host; fuera del motor | T/limitado | — |
| Seguridad/recuperación | validación de rutas/URLs puntual; sin safe mode/recovery general | PARTIAL | — |
| Documentación/onboarding | `.docs/2d-engine-plan.md`, readme; sin API reference generada | PARTIAL | — |
| Núcleo/jobs/plataforma | `INativePlatform`, `GraphicsBackendSettings`, `NativeAppMenu`, capacidad web/desktop | EXISTING/PARTIAL | `GraphicsBackendTests`, Web tests |
| Geometría vectorial/curvas/texto | `SceneGeometry`, texto de escena simple; sin curvas/vector paths | PARTIAL | `SceneGeometry` tests |
| Búsqueda/productividad editor | búsqueda jerarquía/assets/consola | PARTIAL | tests UI |

## 3. Brechas priorizadas (revisión del plan)

### H0 (esta entrega)
- [x] Auditoría real (`docs/implementation/alis2d-audit.md`).
- [x] ADRs de convenciones/toolchain/arquitectura (`docs/implementation/alis2d-adr.md`).
- [x] Manifiesto machine-readable `compatibility/results.json` con las 29 filas (17 TFM + 12 RID) y móviles PLANIFICADOS, sin certificaciones falsas.
- [x] Tracker `docs/implementation/alis2d-tracker.json`.
- [x] Tests de validación del manifiesto y de la documentación H0.
- [ ] Cerrar evidencia de más RIDs/TFMs (requiere runners Windows/Linux/ARM32/musl reales; no disponibles en este host).

### H1/H2/H3 siguientes incrementos sugeridos (sin crear módulos nuevos)
1. **API de scripting C# estática** (SCR-02/04/05): interfaz de script de runtime, registro estático AOT-safe, asociación a objetos, eventos Start/Tick/Trigger, serialización y tests.
2. **Prefabs** (PFB-01/02/03/05/06): plantillas serializables, instancia con IDs nuevos, enlace/variantes y tests de roundtrip/undo.
3. **TileSets/TileMaps** (TIL-01/03/04): modelo de tiles, celdas con coordenadas negativas, capas, dirty/chunks, render básico y tests.
4. **Snapshots runtime/save-game** (DAT-03/04/05): captura/restauración de estado dinámico de runtime, validación de versión/corruptos y tests.
5. **ActionMap de entrada** (INP-03/04): acciones nombradas, bindings de teclado, snapshots y tests.
6. **Perfil portable y harness TFM/RID** (CMP-02..23): proyectos de consumo y matriz de evidencia; no crear nuevos módulos de runtime sin aprobación.
7. **Cliente CLI/headless** (BLD/OPS): validación/exportación desde línea de comandos en el host existente, sin UI obligatoria.
8. **Diferidos/no hacer:** 3D, red multijugador, frameworks de género, editores de imagen/DAW, marketplace, VCS embebido, análisis semántico complejo de merge, IA de gameplay; Android/iOS solo contratos planeados.

## 4. CMP-01..24 — estado inicial
- CMP-01: auditado en este documento (dependencias nativas inventariadas).
- CMP-02..05: parcial; matriz multi-TFM existente en `.config/Config.props`; falta harness por TFM y evidencia Windows.
- CMP-06..23: estado por fila en `compatibility/results.json`; no se reclama `CERTIFIED` sin dispositivo/runner real.
- CMP-24: `PLANNED`; sin SDK/dispositivo móvil, solo extension points de plataforma existentes.

## 5. Decisiones que requieren aprobación del propietario antes de crear módulos nuevos
Cualquier extracción a nuevos ensamblados (`Alis.Graphics2D`, `Alis.Modules.*`, `Alis.Tools.*`, `Alis.Editor.*` como proyectos separados) requiere pregunta explícita. Mientras tanto, las features se implementan en `Alis.App.Engine`/bibliotecas existentes para no romper la solución ni multiplicar assemblies.
