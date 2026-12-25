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
   - En fases posteriores, sprites/texturas y batching OpenGL para el runtime de juegos.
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
6. **Física, animación y audio 2D**:
   - Colisiones AABB/círculo, cuerpos estáticos/dinámicos, triggers, eventos.
   - Animación por frames/hojas de sprites, timeline y curvas.
   - Audio mediante `Alis.Core.Audio`.
7. **Flujo de juego y build**:
   - Integración con ECS/escena runtime de Alis, componentes de gameplay, guardado de proyectos y perfiles de compilación.

## Hitos
- **M0. Base multiplataforma** (completado antes de este plan): host desktop + `browser-wasm`, ImGui, docking, OpenGL/WebGL2 y corrección de P/Invoke WASM.
- **M1. Núcleo del editor 2D (en curso)**:
  - Modelo de escena serializable AOT.
  - Scene View con grid, pan/zoom, selección y gizmos de mover/rotar/escalar.
  - Hierarchy, Inspector, Project, Settings y Game View básica.
  - Undo/redo, portapapeles, guardado/carga de escena y simulación simple de gravedad/colisiones.
- **M2. Render 2D avanzado**:
  - Sprites con textura (BMP/PNG embebidos o del proyecto), recorte de sprite sheet, orden por capas, culling, líneas, texto y polígonos.
  - Batching OpenGL y render final del Game View en textura o framebuffer.
- **M3. Física 2D**:
  - Cuerpos rígidos, colisionadores AABB/círculo/polígono, triggers, fricción, rebotes, joints básicos.
  - Integración con `Alis.Core.Physic` existente.
- **M4. Animación y audio 2D**:
  - Animator por clips/frames, reproducción, eventos y audio 2D/espacial mediante `Alis.Core.Audio`.
- **M5. Gameplay y ECS**:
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
