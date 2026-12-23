# Plan vivo — Ancient Wars: Sparta (RTS 2D de gestión en tiempo real)

> **Proyecto:** `src/Alis.Sample.Ancient.Wars.Sparta.csproj`
> **Pruebas:** `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj`
> **Carpeta del sample:** `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/`
> **Referencia de estudio:** *Ancient Wars: Sparta* (2006, World Forge / Playlogic).
> Manual original en [`original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf`](original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf),
> **Enciclopedia documental** en [`original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`](original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf)
> (48 pp., edición 20/12/2026: mecánicas, catálogos, campañas, interfaz, audio y fuentes)
> y artículo de Wikipedia aportado por el usuario (modos, economía, combate, campañas, recepción).

Este directorio es el **plan completo y vivo** del juego. Todo lo que hay que construir, lo que
ya está hecho y lo que falta vive aquí en Markdown, separado por áreas. **Este plan se actualiza
a medida que se avanza**: cada tarea completada se marca en `06-hoja-de-ruta.md`, se anota en
`10-registro-de-progreso.md` y, si cambia el código o la arquitectura, se refleja en
`02-estado-actual.md`.

---

## Galería y tráilers

Tráilers en [`docs/videos/`](../../../../../../docs/videos/): [`15 s`](../../../../../../docs/videos/ancient_wars_sparta_trailer_15s.mp4),
[`30 s`](../../../../../../docs/videos/ancient_wars_sparta_trailer_30s.mp4) y
[`60 s`](../../../../../../docs/videos/ancient_wars_sparta_trailer_60s.mp4). Todas las capturas están en
[`docs/screenshoots/README.md`](../../../../../../docs/screenshoots/README.md) (20 imágenes de juego real).

| | |
|---|---|
| <img src="../../../../../../docs/screenshoots/01_main_menu.png" alt="Menú principal" width="420"> | <img src="../../../../../../docs/screenshoots/02_faction_select.png" alt="Selector de facción" width="420"> |
| <img src="../../../../../../docs/screenshoots/04_loading_cinematic.png" alt="Cinemática de carga" width="420"> | <img src="../../../../../../docs/screenshoots/05_custom_game_preview.png" alt="Vista previa de mapa" width="420"> |
| <img src="../../../../../../docs/screenshoots/06_options_video_fps.png" alt="Opciones Vídeo con FPS" width="420"> | <img src="../../../../../../docs/screenshoots/09_wiki_units.png" alt="Wiki de unidades" width="420"> |
| <img src="../../../../../../docs/screenshoots/11_gameplay_base.png" alt="Base y HUD" width="420"> | <img src="../../../../../../docs/screenshoots/14_gameplay_combat.png" alt="Combate" width="420"> |
| <img src="../../../../../../docs/screenshoots/16_gameplay_naval.png" alt="Naval" width="420"> | <img src="../../../../../../docs/screenshoots/20_gameplay_unit_designer.png" alt="Diseñador de unidad" width="420"> |

---

## Índice de documentos

| Documento | Qué contiene |
|---|---|
| [`00-vision-y-alcance.md`](00-vision-y-alcance.md) | Visión del juego 2D, pilares de diseño, alcance por versiones, qué queda fuera y política de propiedad intelectual. |
| [`01-analisis-referencia.md`](01-analisis-referencia.md) | Análisis del juego original (manual + Wikipedia): modos, economía, trabajadores, edificios, unidades, equipo, combate, campañas, UI y críticas. **Traducción de cada sistema a 2D** y qué adoptamos. |
| [`02-estado-actual.md`](02-estado-actual.md) | Estado real del proyecto hoy: qué está implementado, mapa de código, datos, pruebas, cómo ejecutarlo y brechas frente al diseño completo. |
| [`03-diseno-juego.md`](03-diseno-juego.md) | GDD operativo 2D: bucle, recursos, trabajadores, edificios, unidades, diseñador de unidad, combate, héroes, apoyo, asedio, monturas, naval, niebla, campañas, IA, HUD y controles. |
| [`04-arquitectura-tecnica.md`](04-arquitectura-tecnica.md) | Arquitectura de software: simulación determinista, tick fijo, comandos/eventos, datos JSON AOT-safe, presentación desacoplada, rendimiento y extensiones previstas. |
| [`05-render-2d-y-assets.md`](05-render-2d-y-assets.md) | Cómo se ve y se dibuja el juego en 2D: cámara, tiles, sprites, Y-sort, animaciones, HUD, niebla 2D, pipeline de assets y brecha de arte. |
| [`06-hoja-de-ruta.md`](06-hoja-de-ruta.md) | **Hoja de ruta viva** por fases con casillas `[x]`/`[ ]` y backlog priorizado. Es el documento que más se actualiza. |
| [`07-plan-de-pruebas.md`](07-plan-de-pruebas.md) | Estrategia de pruebas, catálogo actual, pruebas a añadir por fase y criterios de aceptación. |
| [`08-riesgos-y-decisiones.md`](08-riesgos-y-decisiones.md) | Decisiones de diseño ya tomadas (ADR resumidos), riesgos y preguntas abiertas. |
| [`09-guia-de-datos.md`](09-guia-de-datos.md) | Esquema JSON actual y futuro, cómo añadir edificios, unidades, equipo, tecnologías, misiones, mapas y facciones. |
| [`10-registro-de-progreso.md`](10-registro-de-progreso.md) | Bitácora cronológica del avance del plan y siguiente paso recomendado. |
| [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md) | **Síntesis de la Enciclopedia documental, inventario de lo que tenemos, brecha detallada frente al original y siguientes pasos ajustados en 2D** (fuente de verdad para priorizar F4/F5). |
| [`12-interfaz-original.md`](12-interfaz-original.md) | **Clon de la interfaz original**: inventario de pantallas, fidelidad visual, arte procedural propio, navegación y capturas automatizadas. |
| [`13-audio.md`](13-audio.md) | **Audio**: módulo reutilizable `Alis.Core.Audio`, catálogo de 289 clips, música adaptativa, ambientes, SFX, voces de unidad y narración de cinemática EN/ES/FR, opciones de mezcla, arte sonoro y validación. |
| [`14-animaciones.md`](14-animaciones.md) | **Animaciones**: UV y tinte de sprites en el motor, hojas 6×30 de unidades (5 vistas canónicas → 8 direcciones con espejo), 4×8 de edificios (4 fachadas 2,5D), props/obra/agua, atlas de 24 efectos y herramientas, estados/adjuntos y validación. |
| [`15-lanzamiento-v1.md`](15-lanzamiento-v1.md) | **Release v1.0**: manual resumido, checklist de criterios de éxito, telemetría de equilibrio, empaquetado/AOT/CI y deuda post-1.0. |

Los documentos originales del juego de referencia están en `original_game/` y **no se modifican**.

---

## Leyenda de estado

| Símbolo | Significado |
|---|---|
| ✅ | Hecho, probado y ejecutándose en el juego actual. |
| 🟡 | Parcial: existe una base o una parte, falta completar el comportamiento del diseño. |
| ⬜ | Pendiente: no existe todavía. |
| 🧪 | Pendiente de prueba específica o de verificación manual. |

En `06-hoja-de-ruta.md` las tareas usan casillas Markdown (`- [x]` / `- [ ]`) e identificadores
`F4-03`, `F5-01`, etc. para poder referenciarlas desde commits, issues y el registro de progreso.

---

## Instantánea del estado (última actualización: 2026-12-22)

- **Compila** en `net8.0` y `net10.0` (Debug). El proyecto agregado `Alis.csproj` permite bloques
  `unsafe` para el interop COM generado de `WindowsPlayer`, de modo que `Release` y `PublishAot`
  compilan sin overrides manuales.
- **Wiki/Enciclopedia:** `GameScreen.Wiki` (F2, menú, pausa y HUD) con 7 capítulos y 193 entradas trilingües, retratos 96×96 e iconos 32×32 redibujados (312 BMP de UI); 748 chunks de terreno para 25 mapas únicos (24 públicos + campo de pruebas solo Debug) y decodificador BMP corregido (`pixelDataOffset`).
- **Traducción, diálogos y cinemáticas:** tres idiomas EN/ES/FR (1181 claves idénticas) sobre `Alis.Extension.Language.Translator`; diálogos de campaña sobre `Alis.Extension.Language.Dialogue` (`campaign_dialogues.json`, `CampaignDialogue`) y **cinemáticas de 3 planos para las 12 misiones + prólogo por campaña + escaramuza** (`cinematics.json`, `CinematicCatalog`/`CinematicDirector`/`CinematicCamera`) con cámara sobre mapa vivo, subtítulos y 123 WAV de narración hablada EN/ES/FR (`Voice/Cinematics`).
- **Efectos, partículas y sombras:** `Alis.Core.Graphic` añade `ParticleSystem`/`ParticleEmitter`, `WorldEffectsBatch` (`Context.WorldEffects`) y `WorldEffectsRenderer` con shaders procedurales para sombras suaves y partículas (`Soft/Spark/Smoke/Debris/Ring`); el sample los usa en `ViewSync`/`ParticleEffects` para pasos, estelas, trabajo, impactos, áreas, humo, derrumbes, estados y habilidades.
- **Pase de arte pixel-art:** `tools/game_art.py` rediseña las **67 unidades** (48×48; elefantes 64×64; arietes/naves pesadas 56×48), **70 edificios** (huella exacta 32/64/96/128, arquitectura griega/persa/egipcia), props (árbol 48×56, oro/caza 48×40, obra 64×64), 165 hojas de animación con celdas adaptadas, atlas `fx_world.bmp` redibujado, 137 retratos 96×96 y 3 pantallas de carga regeneradas; `ArtScaleTests` (4 casos) protege escala, celdas y variedad direccional.
- **Resolución adaptable y opciones gráficas reales:** el juego arranca por defecto en **pantalla completa** (`Windowed=false`, salvo que Opciones → Vídeo → Modo de pantalla guarde Ventana), con `IWindowModePlatform`/`GraphicManager.SetFullscreen` en macOS/Windows/Linux/web; en modo ventana usa 6 resoluciones 4:3/16:9 (`ALIS_RTS_RESOLUTION`), front-end sobre lienzo 1280×720 con letterbox y partida con viewport lógico/HUD/puntero adaptados (`ScreenLayout`, `UiBatch.Transform`, `CameraRig.SetViewportSize`, métricas de `GraphicManager`/`MacWindow`). Las opciones de Vídeo actúan sobre el render: contraste en shaders (`Sprite`/`WorldEffectsRenderer`), calidad de sombras, reflejos/refracción del agua, luces dinámicas (`ui_light_glow.bmp`), huellas/partículas y calidad de texturas (`TextureUploader.Downscale` con recarga de sprites); preajustes `high`/`medium`/`low`/`custom`, panel en tarjetas con información de ventana/framebuffer/escala y **límite de FPS 30/60/120** aplicado en vivo con pacing preciso (`ContextHandler`) y vsync del driver desactivado en macOS. El render comparte texturas de sprites por recurso, reutiliza estado GL en pasadas contiguas y cachea punteros OpenGL, samplers/glifos y clips de animación.
- **Exportación Web (`browser-wasm`):** el sample se publica como bundle estático (`index.html`,
  `main.js`, `_framework/`, `app.ico`, `app.bmp`) con WebGL2 (`libGL`/`libEGL`), OpenAL y
  `localStorage`; el host y el puente nativo viven en `src/web/` (`native/alis_web.c` y stubs).
  `WebAssemblyPlatform` usa el bucle `emscripten_set_main_loop_arg` y callbacks
  `[UnmanagedCallersOnly]`, `Gl.WebGLMode` traduce shaders a GLSL ES 3.00, `BrowserPlayer` comparte
  contexto OpenAL y `PersistentStorage` conserva perfiles/guardados (`alis:`). El canvas llena el
  viewport con *backing store* ajustado a `devicePixelRatio` (tope 2×), resize y clics en coordenadas
  lógicas. Verificado en Chrome headless (menú, partida, wiki, input, audio, persistencia, `F5`,
  DPR 1×/2× y redimensionado); los builds nativos mantienen AOT y backend de escritorio. Detalle en
  `../README.md` y `04-arquitectura-tecnica.md` §3.1.
- **Mapas propios únicos y decorados:** 12 mapas de campaña, 9 personalizados, 3 especiales y 1 campo de pruebas solo Debug (25 layouts de 40×32 a 72×56; 24 públicos) con ríos, vados, islas con calzadas, pasos, oasis, nodos ampliados y 12 decoraciones procedurales temáticas por mapa (`tools/map_layouts.py` + `generate_terrain_assets.py`, 748 chunks); pruebas `MapLayoutTests`.
- **HUD limpio y confirmaciones:** la barra de partida solo muestra héroe, ayuda y audio (el resto vive en la pausa/teclas); Opciones en partida oculta resolución/modo de pantalla/Red y conserva la ventana al restaurar valores; salir, abandonar, reiniciar, cambiar de misión, cargar, sobrescribir/borrar ranuras/perfiles/progreso o dejar una sala piden confirmación modal (`HudController.Confirm.cs`).
- **Interfaz completa replicada:** menú principal con emblema y título en placa opaca bajo la franja superior, **Jugadores** con perfiles múltiples, selector de facción previo a campaña (Espartanos/Egipcios/Persas), selector de campaña/misiones, carga narrativa, partida personalizada con filas por participante y vista previa táctica detallada a escala del mapa (terreno texturizado, rejilla, reglas, escala, recursos y bases), opciones de 5 pestañas (Vídeo/Audio/Juego/Red/Controles), guardar/cargar con nombre y `F5`, multijugador en red para hasta 4 jugadores sobre `Alis.Extension.Network` (salas anfitrión/invitado, sondeo, chat y lockstep), chat y diplomacia (`TransferCommand`), HUD con viento/minimapa de trapecio/pips/estrellas/banderín, tooltips opacos acotados al viewport, pausa con guardar y reiniciar, wiki y resultados. **312 BMP de UI** y 1181 claves EN/ES/FR; detalle en `12-interfaz-original.md`.
- **HUD sin solapes y pausa sin cambio rápido de misión:** objetivos/avisos, consejos y registro de
  eventos ocupan columnas responsivas separadas (izquierda, centro y derecha) que se recalculan al
  abrir/cerrar sin pisarse; el consejo sigue visible con el registro F12 abierto. La pausa táctica
  retira «Campaña» y la tecla `M` ya no abre el cambio rápido de misión (19 acciones remapeables).
- **Voces de selección por unidad:** cada una de las **67 unidades** tiene un clip corto propio
  (`voice.unit.<id>`, 0,19–0,43 s) con perfil por facción/clase/rol; al seleccionar suena solo a
  veces (~50 %, héroes siempre lo intentan) con intervalo global de 2,4 s, *cooldown* de 9 s por
  unidad y silencio durante narración; `AudioCatalog` reúne **289 clips / 289 WAV** (83 cues de
  unidad + 123 narraciones) y `GameAudioTests` cubre catálogo, duración y limitación.
- **Fortificaciones conectadas y torres de muralla:** los edificios normales mantienen su fachada frontal y las murallas, puertas y torres usan hojas de enlace 4×32 con 16 máscaras de vecinos (rectos, esquinas, cruces y remates) y 2 estados; las puertas se abren o cierran a demanda (`ToggleGateCommand`, con impacto en pathfinding, física, guardado, `SimHash` y red) y las 3 torres de muralla (`watchtower`, `persian_watchtower`, `egyptian_watchtower`) se construyen sobre un tramo propio completado, sustituyen la muralla, alojan hasta 4 unidades o piezas de artillería con `GarrisonCommand` y disparan descargas a enemigos visibles; `FortificationsTests` (5) y pruebas de animación/HUD cubren el flujo.
- **Campo de pruebas solo Debug:** Partida personalizada muestra un mapa extra `[DEBUG]` (`The Testing Grounds`, 72×56, 8 plazas) únicamente en compilaciones `Debug`; al elegir Lacedemonios, Persas o Egipcios coloca todos los edificios y unidades de esa facción, con tripulación y naves en el agua, recursos abundantes y todas las tecnologías/equipos desbloqueados, más un modo libre sin oponentes. En `Release` el catálogo no lo expone; pruebas `TestingGroundsTests` (5) y `RtsGameStateTests.CustomGame_DebugTestingGrounds_ShouldAllowEveryFaction`.
- **Pruebas del sample: 545/545 en verde** en `net8.0` y `net10.0` (incluye datos, localización trilingüe, diálogos, niebla, diseñador, física de juego sobre `Alis.Core.Physic` (`SimPhysicsTests`), economía fiel, IA económica/adaptativa y las 3 facciones, campañas/mapas/escaramuza, guardado/carga con `SimHash`, perfiles múltiples, `PersistentStorageTests` 3, opciones extendidas, multijugador en red de hasta 4 jugadores, transferencias, texto por teclado, audio, animaciones, partículas/sombras, clima/fuego, layout/resolución (`ScreenLayoutTests` 28), preajustes/calidad (`GraphicsOptionsTests` 7, `TextureQualityTests` 2), escala y direccionalidad del arte (`ArtScaleTests` 4), diseños de mapa únicos/decorados (`MapLayoutTests` 3), `RetrainingTests` 4, `EquipmentVisualTests` 3, `TestingGroundsTests` 5 y presupuesto de rendimiento). Los módulos Network (**1151/1151**), `Alis.Core.Physic` (**4681/4681**), Translator (**180/180**), Dialogue (**151/151**) y `Alis.Core.Audio` (**693/693**, incluidas `BrowserPlayerLoopSemanticsTests` 2) suman sus propias suites; `Alis.Test` (**1010/1014**), `Alis.Core.Ecs.Test` (**3191/3191**) y `Alis.Core.Graphic.Test` (**1583/2196**, 613 omitidas, con `GlWebGLModeTests` 5) cubren viewport/redimensionado, `UiBatch.Transform`, `TextureUploader.Downscale`, contraste y `WorldEffectsTests` (9/9).
- **Compatibilidad AOT obligatoria:** analizadores ALIS/AOT activos en el proyecto del juego y
  publicación nativa `osx-arm64` (`dotnet publish -c Release -f net10.0 -r osx-arm64`) verificada
  sin diagnósticos ALIS/IL; binario nativo arrancado con captura real. Ver D-16 y `04` §6.1.
- **Jugable:** tres facciones (Lacedemonios, Persas y Egipcios) y tres misiones completas
  (`thermopylae`, `persia`, `egypt`) con victoria/derrota/reinicio, economía, construcción,
  diseñador de unidad con coste variable y stock de botín, entrenamiento, investigación/fabricación,
  reparación, caza, talleres con trabajadores, estancias, formaciones, héroes con habilidades y
  revivir, unidades de apoyo con estados/área, niebla de guerra, triggers/objetivos, cola
  cancelable, minimapa circular con marcadores, perfil persistente y **clon de interfaz original**:
  menú principal, perfil, selector de campaña/misiones, carga narrativa, partida personalizada,
  opciones, cargar, créditos, multijugador (sala), pausa táctica, ayuda, registro F12, diseñador y
  resultados, **cinemáticas locutadas y subtituladas EN/ES/FR**, y **audio original completo**
  (10 pistas adaptativas, 3 ambientes, 70 SFX, 206 voces = 83 cues de unidad + 123 narraciones, mezclador
  persistente y pestaña Audio) y **animaciones procedurales** (165 hojas de
  frames para unidades, edificios, herramientas, props y efectos). Las confirmaciones de unidad son
  cues formantes no lingüísticos; la narración de cinemáticas sí es hablada y subtitulada en los
  tres idiomas. La brecha completa está en `11-enciclopedia-y-brecha.md`, el detalle
  de pantallas en `12-interfaz-original.md`, el de audio en `13-audio.md` y el de animaciones en
  `14-animaciones.md`.
- **Idiomas:** el juego está en **inglés (por defecto), español y francés**; botones `EN`/`ES`/`FR`
  en la barra superior y el menú, tecla `L` (ciclo inglés → español → francés) o variable
  `ALIS_RTS_LANG=en|es|fr`. El código, los identificadores y los assets están en inglés; la
  documentación (este `docs/`) está en español. Los textos viven en
  `src/Assets/Data/strings-{en,es,fr}.json` (1181 claves) y en los campos trilingües
  `{ "en": …, "es": …, "fr": … }` de `gamedata.json`/misiones; los diálogos en
  `campaign_dialogues.json`.
- **Estado de Fase 4:** gestión fiel básica (diseñador de unidad, coste variable, stock de botín, talleres con trabajadores, reparación y caza), niebla de guerra 2D, habilidades de héroe, estados/daño en área, todas las unidades de apoyo, grupos/Modificadores de selección, modo de arma manual, **tres facciones jugables** (Lacedemonios, Persas, Egipcios) con misiones propias, triggers/objetivos nuevos, cola con cancelación/reembolso, minimapa con niebla/marcadores, perfil persistente y menús de misión/pausa. Tras la Enciclopedia documental, el orden ajustado (plazas/almacenes fieles, catálogos completos de facción, mejoras de edificio, máquinas/monturas/naval, campañas/mapas, IA por trabajadores, pantallas/guardado, audio/arte) está en `11-enciclopedia-y-brecha.md` §4 y en el backlog de `06`. El audio (F4-70…F4-72) ya está implementado y validado.
- **Cobertura del diseño completo:** Fases 0–3 completas; Fase 4 (contenido y sistemas del original:
  3 facciones jugables, diseñador de unidad, niebla, apoyo completo, monturas, naval, campañas) y
  **v1.0 completada** (98/101 tareas; las 4 restantes son F6 post-1.0): catálogo documentado de 3 facciones, asedio/tripulación/naval/monturas, campañas de 12 misiones, escaramuza de 0–8 jugadores según capacidad del mapa, IA económica/adaptativa, guardado/carga, opciones/remap, clima/fuego, rendimiento y release. Detalle en `06-hoja-de-ruta.md` y `15-lanzamiento-v1.md`.

### Cómo ejecutar y probar

```bash
# Desde la raíz del repositorio Alis
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0

dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0

# Exportación web (servir AppBundle por HTTP y abrir en un navegador con WebGL2)
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r browser-wasm
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Release/net10.0/browser-wasm/AppBundle
python3 -m http.server 8765
```

Guía de juego, controles y arquitectura resumida: [`../README.md`](../README.md).

---

## Cómo mantener este plan

1. **Al terminar una tarea** de la hoja de ruta: marca `[x]` en `06-hoja-de-ruta.md` y añade una
   entrada con fecha en `10-registro-de-progreso.md` (qué se hizo, archivos clave, pruebas).
2. **Si cambia el estado técnico** (nuevos sistemas, archivos, cifras de tests, datos): actualiza
   `02-estado-actual.md` y, si aplica, `04-arquitectura-tecnica.md` o `05-render-2d-y-assets.md`.
3. **Si se toma una decisión de diseño** (por ejemplo: isométrico vs. cenital, stock limitado de
   armas de botín, número de misiones): anótala en `08-riesgos-y-decisiones.md` y ajusta
   `03-diseno-juego.md`.
4. **Si se añade contenido o cambia el esquema JSON**: actualiza `09-guia-de-datos.md`.
5. **Nuevas pruebas**: añádelas al catálogo de `07-plan-de-pruebas.md`.
6. La instantánea de este README (fecha, nº de tests, fase actual) se actualiza en cada iteración.

> **Notas de estado:** el sample se renombró y movió a `alis.sample.ancient.wars.sparta/src`
> (espacio de nombres `Alis.Sample.Ancient.Wars.Sparta`); los `using` que quedaron sin actualizar
> en `test/` se restauraron. El nombre visible del juego es **Ancient Wars: Sparta** en ventana,
> menú, carga, créditos y bundle; los créditos citan **ALIS Engine - https://www.alisengine.com**.
> El código, ids y assets están en inglés y el juego es trilingüe inglés/español/francés
> (ver `10-registro-de-progreso.md`).
