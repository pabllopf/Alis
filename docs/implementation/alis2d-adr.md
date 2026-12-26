# ADRs de ALIS 2D (H0)

## ADR-01 — Lenguaje y toolchain
- **Decisión:** todo el código propio del motor, editor, runtime, datos y herramientas se mantiene en **C#** sobre los proyectos existentes (`Alis.Core.*`, `Alis.App.Engine` con Hub integrado, extensiones).
- **Toolchain local Auditada:** SDK .NET 10.0.203 (global.json 10.0.0 latestMajor), con SDK 8.0.420/8.0.421/9.0.313/7.0.410/6.0.428/3.0.103/2.2.207 instalados. Los proyectos de aplicación apuntan a `net8.0`; las bibliotecas compartidas usan la matriz de `.config/Config.props` (Debug `net8.0;net10.0`, Release matriz histórica).
- **Consecuencia:** no se añaden lenguajes de scripting propietarios (Lua/GDScript/JS) ni se enlaza un motor externo. Los únicos componentes no C# son dependencias de plataforma ya presentes: `cimgui` (UI inmediata), puente web `alis_web.c`/Emscripten/OpenAL/libEGL y bindings de ventana/GPU por SO.

## ADR-02 — Convenciones de coordenadas y render
- **Decisión:** se conserva la convención existente del editor: mundo 2D con **X a la derecha e Y hacia abajo** (coherente con pantalla), rotación en grados con la matriz `SceneGeometry.RotateVector`, escala local y pivote en el centro del objeto; colores RGBA lineales en `Vector4F`; UV de sprites: fila 0 arriba, columna 0 izquierda, sin premultiplicado.
- **Motivo:** migrar a Y-arriba rompería escenas, física, editor y serialización existentes sin beneficio inmediato. Cualquier back-end futuro debe adaptar su proyección en el host, no cambiar el modelo.
- **No cambio de arquitectura** en transforms/serialización.

## ADR-03 — Modelo de escena, ECS y datos
- **Decisión:** `SceneDocument`/`SceneObject` siguen siendo el documento de autoría canónico, serializado con `SceneDocumentCodec` (JSON propio AOT-safe). `SceneRuntime` clona la escena para Play y sincroniza entidades `Alis.Core.Ecs`; nunca modifica el documento de autoría hasta Stop.
- **Extensiones:** los datos nuevos se agregan a los DTO/modelos existentes (no se crean assemblies/módulos nuevos sin aprobación). Los IDs de objeto son enteros estables dentro de la escena; el runtime usa snapshots/clones.
- **Persistencia:** escritura por archivo temporal + reemplazo seguro en `SceneStorage`; no se usa `BinaryFormatter` ni deserialización de código.

## ADR-04 — Gráficos y backends
- **Decisión:** contrato neutral existente en `Alis.Core.Graphic.Backends` (`IGraphicsBackend`, `IGraphicsSession`, `IGraphicsDevice`) con registro por módulos opcionales. OpenGL/WebGL2 es el backend real verificado; render software/inmediato 2D (`SceneRenderer`/`SceneGlRenderer` con `ImDrawList` y FBO) cubre editor y fallback; Vulkan/Direct3D/Metal son cápsulas de detección/registro y devuelven estado no disponible con fallback.
- **Consecuencia:** no se añade un quinto backend ni shaders de gameplay; el render 2D sigue siendo C# + comandos de dispositivo.

## ADR-05 — Plataforma y capacidades
- **Decisión:** las interfaces de plataforma existentes (`INativePlatform`, `NativeAppMenu`, `Localization`, `SceneStorage`) centralizan el interop por host. En web la lógica sigue en C# y el bootstrap/event loop usa el runtime WASM + puente existente.
- **Seguridad/límites:** validación de rutas y URLs en tools/menús, sin carga dinámica de assemblies ni código externo en runtime portable.

## ADR-06 — Módulos opcionales y no nuevos módulos
- **Decisión:** H0 no crea nuevos proyectos ni módulos. Las carencias se implementan dentro de los proyectos existentes (`Engine` con Hub integrado, bibliotecas `Alis.Core.*`) hasta que el propietario apruebe un módulo nuevo. Cualquier propuesta de módulo nuevo debe preguntarse antes y explicar objetivo, dependencias y aislamiento.

## ADR-07 — Localización y accesibilidad
- **Decisión:** sistema `Loc` en `Alis.Core.Aspect.Data` con catálogos JSON planos embebidos/anulables externamente; claves = texto fuente inglés; fallback en cascada; 6 idiomas (`en`, `es`, `fr`, `de`, `pt`, `it`). Aporta base para LOC-* del plan.
