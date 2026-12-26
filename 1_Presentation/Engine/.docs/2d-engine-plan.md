# Plan de evolución del Engine hacia un motor 2D completo

## Restricciones
- Solo se usan módulos y librerías ya presentes en el repositorio (`Alis.Core.*`, `Alis.Extension.Graphic.Ui`, `Alis.Core.Aspect.Data`, etc.).
- No se añaden paquetes NuGet ni dependencias externas.
- Todo el código nuevo debe compilar para Windows, macOS, Linux, `browser-wasm` y publicaciones AOT.
- No se usa reflexión dinámica ni generación de código en tiempo de ejecución para datos del editor.

## Arquitectura objetivo
1. **Modelo de escena 2D** (`Alis.App.Engine.Editor`):
   - `SceneDocument`, `SceneObject`, transform 2D, formas, color, orden de dibujo, física básica y metadatos.
2. **Estado del editor**:
   - Selección, herramienta activa, vista de escena (pan/zoom), cuadrícula, snapping, portapapeles, undo/redo y reproducción.
3. **Render 2D del editor**:
   - Render inmediato con `ImDrawList` (compatible con desktop y WebGL2/WASM): grid, ejes, mundo, formas, selección y gizmos.
   - Sprites/texturas BMP/PNG, líneas, polígonos y texto con culling y orden por capas.
   - Batching OpenGL y render del Game View a framebuffer (`SceneGlRenderer`), con fallback a `ImDrawList`.
4. **Editores visuales**:
   - Scene View con selección, mover, rotar y escalar.
   - Hierarchy con visibilidad, bloqueo, creación, duplicado y borrado.
   - Inspector con escena, transform, forma, color y física.
   - Project con gestión de escenas y proyecto.
   - Game View con simulación Play/Pause/Step/Stop.
5. **Persistencia y assets**:
   - Escenas en JSON propio sobre `JsonNativeAot` (sin reflexión).
   - Escritorio: sistema de archivos del proyecto.
   - Web: puente `localStorage` ya existente en `alis_web.c`.
6. **Animación y audio 2D**:
   - Animator por clips/frames (`SceneAnimationClip`), reproducción, eventos y vínculo opcional con clips de audio.
   - Audio 2D y espacial mediante `Alis.Core.Audio` (`SceneAudioSystem` sobre `AudioEngine`, `AudioMixer` y `AudioLibrary`).
   - Física sobre `Alis.Core.Physic` ya integrada en M3; audio mediante `Alis.Core.Audio`.
7. **Flujo de juego y build**:
   - Integración con ECS/escena runtime de Alis, componentes de gameplay, guardado de proyectos y perfiles de compilación.

## Hitos
- **M0. Base multiplataforma** (completado antes de este plan): host desktop + `browser-wasm`, ImGui, docking, OpenGL/WebGL2 y corrección de P/Invoke WASM.
- **M1. Núcleo del editor 2D (completado)**:
  - Modelo de escena serializable AOT.
  - Scene View con grid, pan/zoom, selección y gizmos de mover/rotar/escalar.
  - Hierarchy, Inspector, Project, Settings y Game View básica.
  - Undo/redo, portapapeles, guardado/carga de escena y simulación simple de gravedad/colisiones.
- **M2. Render 2D avanzado (completado)**:
  - Sprites con textura (BMP/PNG embebidos o del proyecto), recorte de sprite sheet, orden por capas, culling, líneas, texto y polígonos.
  - Batching OpenGL y render final del Game View en textura o framebuffer.
- **M3. Física 2D (completado)**:
  - Cuerpos rígidos, colisionadores AABB/círculo/polígono, triggers, fricción, rebotes, joints básicos.
  - Integración con `Alis.Core.Physic` existente.
- **M4. Animación y audio 2D (completado)**:
  - Animator por clips/frames, reproducción, eventos y audio 2D/espacial mediante `Alis.Core.Audio`.
- **M5. Gameplay y ECS (completado)**:
  - Componentes de comportamiento, scripts/acciones integradas, escenas runtime enlazadas con `Alis.Core.Ecs`.
  - Sistemas de cámara, input y culling.
- **M6. Herramientas de autoría**:
  - Tilemap, editor de sprites, timeline, prefabs, historial de cambios expandido y perfiles.
- **M7. Build y publicación**:
  - Exportación de escena/proyecto, perfiles desktop/web y pruebas de publicación AOT por plataforma.

## Estado del hito M1
Implementado en esta iteración:
- `EditorState`, `SceneDocument`, `SceneObject`, `SceneGeometry`, `SceneDocumentCodec`, `SceneStorage`.
- Guardado/carga JSON AOT-safe y almacenamiento web en `localStorage`.
- Scene View con pan/zoom, grid, snapping, selección, mover, rotar, escalar y crear formas.
- Hierarchy, Inspector, Project, Settings y Game View con simulación Play/Pause/Step/Stop.
- Undo/redo y portapapeles.
- Publicación NativeAOT verificada en macOS (`dotnet publish -c Release -f net8.0 -r osx-arm64`).

## Estado del hito M2
Implementado en esta iteración:
- `SceneShapeKind` con `Line`, `Polygon` y `Text`; modelo `SceneObject` con textura, sprite sheet (`SpriteColumns`, `SpriteRows`, `SpriteFrame`, `FlipX`, `FlipY`), grosor de línea, lados de polígono y texto con tamaño de fuente.
- `SceneGeometry` con polígonos regulares, endpoints y hit test de líneas, bounds de texto y `PointInPolygon`.
- `TextureImageLoader` (BMP con `Alis.Core.Graphic.Image` + decodificador PNG propio con `ZLibStream`) y `TextureLibrary` (cache y carga desde proyecto o assets embebidos).
- `SceneRenderer` con orden `Layer -> Order -> Id`, culling por viewport, estadísticas (`LastDrawnObjects`, `LastCulledObjects`), sprites con UV de sprite sheet, líneas, texto, polígonos y selección.
- `SceneGlRenderer`: batching OpenGL (`VAO`/`VBO`, shader con color/UV, textura blanca 1x1) y framebuffer offscreen reutilizable con resize; adaptación WebGL2 mediante `Gl.ShaderSource`.
- Game View renderizado al framebuffer OpenGL con overlay de texto y fallback a `ImDrawList`; Scene View e Inspector ampliados para las nuevas formas, texturas y sprites.
- Assets de ejemplo embebidos y de proyecto: `Assets/Sprites/Engine_hero_sheet.png` (4 frames 32x32) y `Engine_platform.bmp`.
- Serialización JSON AOT-safe de todos los campos nuevos y escena de ejemplo actualizada.
- Tests: Engine 232/232 y Hub 103/103; solución Debug sin errores; Release web (`browser-wasm`) verificado en Chrome headless (sprites BMP/PNG, sprite sheet, texto, polígono, línea y Game View con FBO, sin excepciones); publicación NativeAOT `osx-arm64` verificada y Hub Release desktop/web compilados.

## Estado del hito M3
Implementado en esta iteración:
- `SceneJoint` (`Distance`, `Revolute`, `Weld`) con anclas locales, frecuencia/damping, motor de revolución, `Enabled` y `CollideConnected`; serialización JSON AOT-safe, clonado y edición en Inspector.
- `SceneObject` ampliado con `IsTrigger`, `Density` y `FixedRotation`.
- `ScenePhysicsWorld` sobre `Alis.Core.Physic.Dynamics.WorldPhysic` con escala física `100 px = 1 m`, subpasos de `1/60 s`, gravedad por cuerpo (`GravityScale`), límites de mundo estáticos, cuerpos rígidos estáticos/dinámicos y sincronización de posición/rotación/velocidad de vuelta a la escena.
- Colisionadores: caja/AABB para rectángulo, cápsula, línea, texto y vacío; círculo para círculo; polígono convexo para triángulo y polígono regular.
- Triggers/sensores con eventos de entrada y salida (`ScenePhysicsTriggerEvent`) sin bloqueo físico.
- Fricción y restitución aplicadas a los fixtures; joints `Distance`, `Revolute` y `Weld` con motores y propiedades editables.
- `SceneSimulation` mantiene un mundo físico persistente por escena y `EditorState` expone `RuntimePhysics`, reproduciendo el snapshot de Play con un mundo nuevo y limpiándolo en Stop.
- Vista de escena con visualización de joints, triggers diferenciados y HUD con cuerpos/joints/contactos; Inspector con nuevas propiedades físicas y sección de joints; Game View con estadísticas de simulación.
- Escena de ejemplo ampliada con péndulo (Distance), manivela (Revolute), trigger y 15 objetos / 2 joints.
- Tests: Engine 239/239 y Hub 103/103; solución Debug sin errores; Release web (`browser-wasm`) verificado en Chrome headless con Play (cuerpos cayendo, joints, contactos y triggers sin excepciones); publicación NativeAOT `osx-arm64` verificada.

## Estado del hito M4
Implementado en esta iteración:
- `SceneAnimationClip` con frames de sprite sheet, FPS, loop y eventos por frame; `SceneAnimationEvent` con nombre y audio opcional; catálogo en `SceneDocument.AnimationClips`.
- `SceneAudioClip` serializable (recurso WAV, bus, loop, volumen base, cooldown, instancias y prioridad) y campos de fuente de audio en `SceneObject`: `AudioClipId`, `AudioEnabled`, `AudioSpatial`, `AudioPlayOnStart`, `AudioVolume`, `AudioMaxDistance`.
- `SceneAnimationPlayer`: reproducción automática (`AnimationAutoPlay`), control `Play`/`Stop`, velocidad (`AnimationSpeed`), actualización de `SpriteFrame`, lazo y eventos disparados una vez por cruce de frame (`SceneAnimationEventInstance`).
- `SceneAudioSystem` sobre `Alis.Core.Audio.AudioEngine`: catálogo `AudioLibrary`, `AudioMixer`, reproducción 2D (`Play`), espacial con atenuación por distancia (`PlayAt`), fuentes loop (`StartLoop`), cooldown, límites de voces y parada por objeto.
- `SceneRuntime` compone física + animación + audio; los eventos de animación pueden disparar clips de audio 2D o espaciales.
- `EditorState` expone `Runtime`, `RuntimePhysics`, `RuntimeAnimation` y `RuntimeAudio`; `Play` crea el runtime y `Stop` lo libera.
- Inspector con secciones Animator y Audio 2D/Espacial: selección/creación/borrado de clips, edición de frames, FPS, loop, eventos, recursos WAV, buses, volumen, distancia máxima, listener y botones Play/Stop de fuente durante Play.
- Vista de escena con marcador del listener de audio y HUD con clips/audio; Game View con contadores de eventos de animación y voces/loops de audio.
- Escena de ejemplo ampliada: clip `Hero Walk` (4 frames, eventos Footstep), catálogo de 3 clips de audio y fuentes asignadas a Hero Sprite y Coin; assets WAV embebidos en `Assets/Audio` y copiados al proyecto sample.
- Serialización JSON AOT-safe de clips de animación, eventos, clips de audio, listener y campos de objeto; tests: Engine 245/245 y Hub 103/103; solución Debug sin errores; Release web verificado en Chrome headless con Play (animación activa y eventos sin excepciones); publicación NativeAOT `osx-arm64` verificada.

## Estado del hito M5
Implementado en esta iteración:
- `SceneBehavior` y `SceneAction` serializables: comportamientos `PlayerController`, `Patrol`, `Rotator`, `FollowTarget`, `Oscillator` y `TriggerActions`; acciones `PlayAudio`, `PlayAnimation`, `SetVelocity`, `ApplyImpulse`, `SetActive` y `Destroy`.
- `SceneEcsRuntime` enlaza cada `SceneObject` con una entidad de `Alis.Core.Ecs.Scene` mediante componentes `SceneEcsLink`, `SceneEcsTransform`, `SceneEcsVelocity`, `SceneEcsRenderable` y tags de comportamiento; mantiene además una entidad de cámara `SceneEcsCamera` y consultas ECS para los sistemas.
- `SceneInputSystem` / `SceneInputState` con ejes de movimiento y detección de pulsaciones (`Jump`, `Action`, `Fire`); `SpaceWork` lee WASD/flechas, Espacio, E y F desde ImGui y alimenta a `EditorState`.
- `SceneGameplaySystem` ejecuta comportamientos antes de la física, aplica velocidad/impulsos/transformaciones mediante `ScenePhysicsWorld` y procesa eventos de trigger para lanzar scripts de acciones integrados.
- `SceneCamera2D` y `SceneCameraSystem`: seguimiento de objetivo con offset, suavizado exponencial, zoom y limitación al mundo; Game View usa la cámara runtime y muestra marcador en Scene View.
- `SceneCullingSystem`: actualiza `SceneEcsRenderable.Culled/Visible` mediante consulta ECS y expone estadísticas de visibles/descartados usadas en el HUD.
- Inspector con ajustes de cámara, editor de comportamientos y acciones (tipos, objetivos, clips, valores, activar/destruir) y controles de edición; HUD de Game View con estadísticas de cámara/culling y ayuda de controles.
- Escena de ejemplo ampliada a 16 objetos: controlador para Player, dron con Patrol, trigger con acciones de audio/animación/velocidad/destrucción y cámara siguiendo al Player.
- Tests: Engine 253/253 y Hub 103/103; solución Debug sin errores; Release web verificado en Chrome headless con Play e input de movimiento (sin excepciones); publicación NativeAOT `osx-arm64` verificada.

## Estado de la interfaz de herramientas (estilo Rider)
- `EditorToolWindowManager` gestiona visibilidad, foco y restauración de dock de las ventanas de herramientas (`Hierarchy`, `Project`, `Inspector`, `NodeGraph`, `Assets`, `Console`, `AudioPlayer`, `Preview`, `VideoPlayer`, `Settings`, `Scene`, `Game`).
- Sidebars laterales funcionales con botones que abren/enfocan ventanas (Shift+clic oculta) y botón de reset de layout; el layout por defecto registra los dock IDs para restaurar ventanas ocultas.
- Barra inferior tipo Rider con accesos a Console/Assets/Audio, estado Edición/Play/Pausa, escena, objetos, joints, contadores de errores/avisos/logs clicables (abren Console filtrada), FPS y rama Git real (`EditorProjectInfo`).
- `ConsoleWindow` con búsqueda, filtros por severidad, copiar, auto-scroll, limpieza, métricas y consola de comandos (`help`, `play`, `pause`, `stop`, `step`, `save`, `load`, `sample`, `new`, `scene`, `spawn`, `select`, `delete`, `duplicate`, `copy`, `paste`, `frame`, `reset layout`, `graphics`, `nodes`, `node ...`).
- `AssetsWindow` con árbol/navegación de proyecto y pack embebido (`AssetRegistry.GetResourceNames`), búsqueda, refresco, subir carpeta, vista grid/lista, creación de carpeta/scene/clips y asignación explícita de texturas/audio al objeto seleccionado.
- `AudioPlayerWindow` con mezclador real por buses, mute, stop global, preview de clips y fuentes de audio de objetos en Play.
- `ProjectWindow` con eliminación de escenas guardadas (`SceneStorage.Delete`) y `SettingsWindow` con reset de layout.

## Estado de Assets: iconos, previews y reproductor integrado
- `EditorIcons` / `EditorIconKind`: suite vectorial propia dibujada con `ImDrawList` (carpetas, sprite sheets, imágenes, fotos, audio, vídeo, código, configuración, fuentes, archivos, escena, shader, binario y controles de reproducción/zoom/transporte), sin atlas ni fuentes externas.
- `AssetsWindow` en dos columnas: árbol de carpetas y grid/lista de assets con miniaturas reales de imágenes. En web lista y lee el pack embebido; en escritorio usa el sistema de archivos del proyecto.
- Las previews se muestran fuera de Assets en ventanas de herramientas dedicadas: `PreviewWindow` (`Preview`) para imágenes/sprites, `VideoPlayerWindow` (`Video Player`) para vídeo y `AudioPlayerWindow` (`Audio Player`) para audio (comparte ventana con el mixer runtime). Se abren/enfocan automáticamente al seleccionar o hacer doble clic en un asset, están registradas en `EditorToolWindowManager`, tienen botones en la sidebar y docks por defecto en el layout.
- Preview de imágenes/sprites: decodificación PNG (incluye paletas 1/2/4 bit), BMP y JPEG baseline propio (`JpegDecoder`), fondo de transparencia, zoom, ajuste y rejilla de sprite sheet con columnas/filas/frame editable.
- Preview de audio: reproductor integrado con visualizador, Play/Pause/Stop, loop, mute, volumen, tiempo, progreso/seek y asignación al objeto seleccionado. Doble clic inicia la reproducción.
- Preview de vídeo: reproductor integrado con frames en textura OpenGL. En web usa un elemento de vídeo oculto + canvas puenteado desde `alis_web.c`; en escritorio decodifica frames con el módulo opcional existente `Alis.Extension.Media.FFmpeg` (`FfMpegWrapper` / `NativeVideoSource`). Controles Play/Pause/Stop, seek (web), loop, mute, volumen y tiempo, sin abrir reproductores externos.
- Assets de ejemplo nuevos: `Photos/Engine_photo.jpg` y `Video/Engine_trailer.mp4`, también copiados al proyecto sample.
- Tests: Engine 264/264 y Hub 103/103; solución Debug sin errores; Release web verificado en Chrome headless con ventanas Preview/Audio Player/Video Player, assets embebidos, foto, sprite sheet, audio y vídeo reproduciendo frames en tiempo real sin excepciones; publicación NativeAOT `osx-arm64` verificada.

## Estado de backends gráficos y módulos opcionales
- Contrato neutral de gráficos en `4_Operation/Graphic/src/Backends/GraphicsBackends.cs`: `IGraphicsBackend`, `IGraphicsSession`, `IGraphicsDevice`, `GraphicsBackendRegistry` y `GraphicsRuntime`. El motor (`Engine`, `SceneGlRenderer`, `TextureLibrary`) ya no llama directamente a `Gl`; consume el dispositivo activo y compila aunque no exista ningún módulo gráfico.
- Módulos opcionales en `1_Presentation/Extension/Graphic`:
  - `OpenGL` (`Alis.Extension.Graphic.OpenGL`, id `opengl`, prioridad 100): backend funcional con sesión de plataforma nativa, contexto OpenGL/WebGL2 y dispositivo OpenGL (shaders, VAO/VBO/EBO, texturas, FBO, estados, blend, uniforms y draw calls).
  - `Vulkan` (`Alis.Extension.Graphic.Vulkan`, id `vulkan`), `Direct3D` (`Alis.Extension.Graphic.Direct3D`, id `direct3d11`) y `Metal` (`Alis.Extension.Graphic.Metal`, id `metal`): módulos independientes que registran su descriptor y detectan el runtime nativo disponible; quedan listados en Settings con su estado y el motor hace fallback seguro a otro backend disponible.
- Activación/desactivación por propiedades MSBuild: `AlisGraphicsOpenGL`, `AlisGraphicsVulkan`, `AlisGraphicsDirect3D`, `AlisGraphicsMetal`; si falta el `.csproj` del módulo se omite automáticamente mediante `Exists(...)` sin tocar el código del motor. También son opcionales `AlisExtensionMediaFFmpeg`, `AlisExtensionUpdater` y `AlisExtensionFileDialog`.
- Selección de API en `GraphicsBackendSettings`: orden de prioridad, preferencia persistida (localStorage en web, archivo temporal en escritorio), override por variable `ALIS_GRAPHICS_BACKEND` y logs de backend activo/fallback al arrancar. `SettingsWindow` muestra la sección **Graphics API** y `ConsoleWindow` añade el comando `graphics [id]`.
- La decodificación de vídeo de escritorio queda aislada en `NativeVideoSource` (`ALIS_EXTENSION_MEDIA_FFMPEG`): si el módulo FFmpeg se excluye, el motor compila y muestra un error controlado en la vista previa de vídeo.
- Verificación: Engine 268/268, Hub 103/103, solución Debug sin errores/avisos, compilación del Engine con todos los módulos opcionales desactivados (`AlisGraphics*=false`, `AlisExtension*=false`) correcta, Release web `browser-wasm` verificado en Chrome headless, publicación NativeAOT `osx-arm64` correcta y decodificación de vídeo nativa FFmpeg verificada por test.


## Estado de scripting visual con nodos (estilo Blueprints)
Implementado en esta iteración:
- Modelo serializable y clonable en `SceneNodeGraph.cs`: `SceneNodeGraph` (nombre, `Enabled`, nodos, enlaces, `NextNodeId`/`NextLinkId`), `SceneGraphNode` (posición, `Enabled`, título, actor, evento, condición, delay y mensaje) y `SceneGraphLink` con pines de ejecución deterministas (`SceneNodePins`).
- Tipos de nodo: `EventStart`, `EventTick`, `EventInput` (`Action`, `Jump`, `Fire`), `EventTrigger`, `Action`, `Branch` (`InputAction`, `InputJump`, `InputFire`, `TargetActive`, `AlwaysTrue`, `AlwaysFalse`), `Delay` y `Log`. Las acciones reutilizan `SceneActionKind` de M5: `PlayAudio`, `PlayAnimation`, `SetVelocity`, `ApplyImpulse`, `SetActive` y `Destroy`.
- Validación de pines y ejecución: `CanConnect` rechaza nodos inexistentes, autoconenxiones, pines incompatibles y ciclos; `Validate` comprueba ids únicos, enlaces huérfanos y ciclos; `FindFreeNodePosition` coloca nodos nuevos sin solaparse.
- Persistencia AOT-safe en `SceneDocumentCodec`: `NodeGraph` por objeto (`Nodes`, `Links`, todos los campos y enums), clonado profundo en `SceneObject`/`SceneNodeGraph` y compatibilidad con escenas sin grafo. `EditorState` expone `EnsureNodeGraph`, `DeleteNodeGraph`, `AddGraphNode`, `RemoveGraphNode`, `ConnectGraphNodes` y `RemoveGraphLink` con undo/redo y bloqueo en Play; un grafo nuevo arranca con `Event Start -> Action: Play Audio`.
- Runtime `SceneNodeScriptSystem` integrado en `SceneRuntime`: `EventStart` una vez, `EventTick` cada frame, `EventInput` por flanco de pulsación, `EventTrigger` al entrar un cuerpo en un trigger (el objetivo `-1` resuelve al cuerpo que entra); fan-out de salidas, rutas True/False del `Branch`, `Delay` no reentrante con temporizador y `Log` a Logger/Console. Las acciones se ejecutan mediante `SceneGameplaySystem.ExecuteAction`; objetivo `0` = propietario, `-1` = objeto entrante, `>0` = id concreto. Límite de profundidad 64, grafos/nodos deshabilitados ignorados y estado de timers reiniciado al liberar el runtime.
- Ventana `NodeGraphWindow` (`Node Graph`) registrada en `EditorToolWindowManager` (`EditorToolWindowId.NodeGraph`), sidebar izquierda, dock por defecto y `SpaceWork`; usa `ImNodes` con estilo propio por tipo de nodo, pan/zoom, selección, arrastre, `Arrange`, alta de nodos (`+ Start`, `+ Tick`, `+ Input`, `+ Trigger`, `+ Action`, `+ Branch`, `+ Delay`, `+ Log`), borrado de grafo/nodo/enlace (botón o tecla Delete), tooltip y feedback de errores de conexión. En Play muestra contadores del sistema de scripts y queda en solo lectura.
- Inspector lateral de la ventana: nombre del grafo, título/Enabled del nodo, `InputEvent`, `ActionKind`, objetivo (propio/entrante/objetos de la escena), clip de audio/animación, vector velocidad/impulso, booleano Active, `Condition`, `DelaySeconds`, mensaje de Log y borrado de nodo/enlace; Inspector general añade sección **Node Script** con apertura/creación/borrado del grafo.
- Escena de ejemplo: `Goal Blueprint` en `Goal Trigger` (7 nodos, 5 enlaces): `Event Start -> Log "Goal trigger armed"` y `On Trigger Enter -> Branch (Target Active: Player) -> Log "Goal reached!" -> Action Play Animation (Hero Sprite, Hero Walk)` con rama falsa `Log "Goal triggered"`.
- Consola: `nodes` abre/enfoca la ventana y resume el grafo del objeto seleccionado; `node new|delete|add <kind>|remove <id>|link <from> <to>|link <fromNodeId> <fromPin> <toNodeId> <toPin>|info` crea y edita grafos con validación real (mismas reglas de ciclos/pines que la UI).
- Correcciones de base ImGui/ImNodes necesarias para el editor: firmas nativas correctas para APIs con punteros (`IsLinkCreated`, `IsLinkDestroyed`, `IsLinkDropped`, `IsNodeHovered`, `IsLinkHovered`, `IsLinkStarted`, `IsPinHovered`, selección y `IsAnyAttributeActive`) y `ImGui.TextUnformatted` corrige el puntero `text_end` (antes el ancho de texto era 0 y colapsaba nodos/medidas); `EditorToolWindowManager.ShowAndFocus` selecciona la pestaña dock real con `SetWindowFocus(nombre)`.
- Tests nuevos: `SceneNodeGraphTests` (modelo/validación/clonado, round-trip JSON, grafo de ejemplo, runtime start/tick/input/branch/fanout/delay/timers/trigger/objetivo `-1`/grafos y nodos deshabilitados, edición/undo/bloqueo en Play) y `NodeGraphWindowTest` (registro de tool window, render nativo de los estados sin selección/sin grafo/grafo de ejemplo/Play con dimensiones de nodo, medición de texto y comandos de consola).
- Verificación: Engine 279/279, Hub 103/103, tests de nodos de `Alis.Extension.Graphic.Ui.Test` 275/275, solución Debug y Release web `browser-wasm` sin errores; verificación en Chrome headless del editor de nodos en web (grafo de ejemplo visible con nodos, pines, enlaces, inspector y Play) sin excepciones; publicación NativeAOT `osx-arm64` verificada.


## Estado de iconos de aplicación y menús superiores
- Iconos visibles multiplataforma: se generaron recursos nativos `Engine_app.ico`, `Engine_app.icns` y `Engine_app_256.bmp` para Engine y `logo.ico`, `logo.icns` y `logo_256.bmp` para Hub a partir del logo oficial. Los `.csproj` declaran `ApplicationIcon` y copian los iconos a salida/publicación; Engine y Hub aplican el icono de ventana al arrancar (`PNG` en macOS, `ICO` en Windows, `BMP` en Linux y `app.png`/favicon en web). Linux publica el icono ARGB mediante `_NET_WM_ICON`; el bundle macOS de Hub usa `logo.icns` en `Info.plist`/`Resources`; los `index.html` web declaran favicon y `apple-touch-icon`.
- Menús unificados: `EditorMenuCatalog` (Engine) y `HubMenuCatalog` (Hub) definen grupos `Alis`, `File`, `Edit`, `View`, `Assets`, `GameObject`, `Component`, `Tools`, `Window` y `Help` con acciones y atajos; `TopMenuAction` implementa operaciones reales (escena, undo/redo, portapapeles, play/pausa/step/stop, vistas, ventanas de herramientas, layout, ayuda, salir) sin lanzar `NotImplementedException` desde la UI. `NativeAppMenu` instala el menú nativo de macOS vía AppKit/NSMenu con callback gestionado AOT-safe y atajos; en Windows/Linux/web los mismos menús se dibujan dentro de la ventana (debajo de la barra de título): Engine los integra en la barra superior del DockSpace y Hub en su ventana principal. Si el menú nativo macOS no estuviera disponible, se usa automáticamente el menú interno como fallback.
- Verificación: tests Engine (campaña de menús/iconos añadida) y Hub (catálogo/acciones de menú añadidos), compilación web y capturas Chrome headless de Engine y Hub mostrando iconos/favicon y menús desplegables funcionales sin excepciones.

## Estado del sistema multiidioma (Engine y Hub)
- Núcleo compartido `Alis.Core.Aspect.Data.Localization` (`Loc`, `LanguageInfo`): catálogos JSON UTF-8 planos (`texto fuente => traducción`), normalización de códigos (`es-ES`, `es_ES`, `ES` → `es`), detección al arranque (`ALIS_LANGUAGE` → preferencia guardada → cultura del sistema → inglés), fallback a inglés y al propio texto fuente, formato cultural (`Loc.F` con placeholders), evento `LanguageChanged`, carga/mezcla de catálogos y registro de entradas externas. Es 100 % AOT-safe (sin reflexión ni generadores en runtime) y usa `JsonNativeAot.ParseStringDictionary`.
- Catálogos embebidos y copiados a `Localization/Locales/<código>.json` en `1_Presentation/Engine/src/Localization/Locales` (698 claves) y `1_Presentation/Hub/src/Localization/Locales` (86 claves) para `en`, `es`, `fr`, `de`, `pt` e `it`. Los archivos externos junto al ejecutable (`Localization/Locales/<código>.json`) se mezclan automáticamente sobre los embebidos para actualizar traducciones sin recompilar; Engine y Hub exponen `Reload()`/`ReloadExternalCatalogs()` y un botón de recarga en Settings.
- `EngineLocalization` y `HubLocalization` registran los idiomas, resuelven el idioma inicial y persisten la preferencia (`localStorage` en web con claves `engine.language`/`hub.language`, archivo temporal en escritorio). Engine ofrece selector de idioma en Settings y Hub en Preferences; ambos menús incluyen un grupo **Language** con todos los idiomas nativos (también en el menú nativo de macOS, que se reconstruye al cambiar de idioma).
- Traducción de la interfaz: menús y acciones (`EditorMenuCatalog`, `TopMenuAction`, `HubMenuCatalog`, `HubMenuAction`), barras laterales/inferiores, ventanas de herramientas y títulos estables con `###ID` (Engine), Inspector, Assets, Console, Node Graph, Settings, Scene/Game/Project/Hierarchy, Preview/Audio/Video, modales y estados; Hub (Projects, Installs, Learn, Community, Preferences, About y menús). Los textos de datos (nombres de escenas/objetos/proyectos, rutas o recursos) se mantienen tal cual.
- Pruebas añadidas: `LocalizationTests` (Engine) y `HubLocalizationTests` (Hub) verifican registro de los 6 idiomas, catálogos completos sin claves ausentes, traducción y formato en español/francés/alemán/portugués/italiano, override de entradas, fallback, render nativo de Settings en español y etiquetas de menú de Hub localizadas.

## Integración explícita de módulos Alis en el runtime (2026-12-26)
- `SceneRuntime` expone `PhysicsWorld` (`Alis.Core.Physic.WorldPhysic`), `EcsWorld` (`Alis.Core.Ecs.Scene`), `AudioEngine` (`Alis.Core.Audio.AudioEngine`) y el backend de `Alis.Core.Graphic`; integra `SceneVfxSystem` (partículas sobre `Alis.Core.Graphic.Effects`) en el paso y dispose.
- `ScenePhysicsWorld` añade `RayCast`, `QueryAabb` y `QueryPoint` respaldados por el broadphase y raycast de `Alis.Core.Physic`.
- `EngineModuleSnapshot`/`EngineModuleStatus` resumen los módulos activos; `GameWindow` muestra el snapshot y la consola admite `modules`; `EditorState` registra `MODULE_RUNTIME_READY`.
- Verificación: `EngineModuleIntegrationTests` (3) en `Alis.Test`, `EngineModuleUsageTests` (2) en `Engine.Test`; `Alis.Test` 1117 (+4 omitidos), `Engine.Test` 310; `Alis` Release `netstandard2.0` correcta.

## Todos los módulos Alis.Core.Aspect en el Engine (2026-12-26)
- `EngineAspectRuntime : IAspectCore` agrega `Aspect.Time.Clock`, `Aspect.Logging` (LoggerFactory/ILogger/MemoryLogOutput/LogLevelFilter), `Aspect.Memory.AssetRegistry`, `Aspect.Data.Localization.Loc`, `Aspect.Math.Vector2F` y `Aspect.Fluent.IBuild<ScenePreferences>` (`EnginePreferencesBuilder`).
- `SpaceWork.Aspect`, `Engine.Run` (preferencias Fluent por defecto y trazas de sesión), `SettingsWindow`, `GameWindow` y el nuevo comando de consola `aspect` consumen el runtime Aspect.
- Verificación: `EngineAspectRuntimeTests` (3), `Engine.Test` 313/313, `Alis.Test` 1117 (+4 omitidos), `Alis` Release `netstandard2.0` correcta. Commit: `1a2bf7440`.
