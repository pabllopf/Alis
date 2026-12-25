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
- `EditorToolWindowManager` gestiona visibilidad, foco y restauración de dock de las ventanas de herramientas (`Hierarchy`, `Project`, `Inspector`, `Assets`, `Console`, `AudioPlayer`, `Settings`, `Scene`, `Game`).
- Sidebars laterales funcionales con botones que abren/enfocan ventanas (Shift+clic oculta) y botón de reset de layout; el layout por defecto registra los dock IDs para restaurar ventanas ocultas.
- Barra inferior tipo Rider con accesos a Console/Assets/Audio, estado Edición/Play/Pausa, escena, objetos, joints, contadores de errores/avisos/logs clicables (abren Console filtrada), FPS y rama Git real (`EditorProjectInfo`).
- `ConsoleWindow` con búsqueda, filtros por severidad, copiar, auto-scroll, limpieza, métricas y consola de comandos (`help`, `play`, `pause`, `stop`, `step`, `save`, `load`, `sample`, `new`, `scene`, `spawn`, `select`, `delete`, `duplicate`, `copy`, `paste`, `frame`, `reset layout`).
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
