# 02 — Estado actual del proyecto

> Fecha de corte: **2026-12-23** (actualización v1.0; el inventario detallado inferior se conserva como histórico y el estado vigente está resumido en la §0). Este documento describe lo que existe *hoy* en el repositorio, no
> lo que se planea. El plan está en `06-hoja-de-ruta.md`; la **brecha detallada frente a la
> Enciclopedia documental** (y los siguientes pasos ajustados) está en
> [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md). Antes de esta última iteración el
> inventario ampliado se mantuvo en `10-registro-de-progreso.md`.

<p align="center"><img src="screenshoots/11_gameplay_base.png" alt="Base lacedemonia en las Termópilas con HUD de partida." width="760"><br><sub>Base lacedemonia en las Termópilas con HUD de partida.</sub></p>


<p align="center"><img src="screenshoots/16_gameplay_naval.png" alt="Unidades navales y costa con reflejos de agua." width="760"><br><sub>Unidades navales y costa con reflejos de agua.</sub></p>


## 0. Actualización v1.0 (2026-12-21)

- **561/561 pruebas** del sample en `net8.0` y `net10.0`; **1151/1151** de `Alis.Extension.Network`;
  **4681/4681** de `Alis.Core.Physic`; 180/180 de `Alis.Extension.Language.Translator`;
  151/151 de `Alis.Extension.Language.Dialogue`; 693/693 del módulo de audio; AOT `osx-arm64`
  verificado con captura nativa.
- **Contenido:** 3 facciones, 16 equipos, 14 tecnologías, 70 edificios, 67 unidades, 12 misiones
  (4 por facción) sobre 12 mapas propios únicos, 1181 claves trilingües EN/ES/FR, diálogos de campaña con el módulo
  `Dialogue` y una fuente bitmap ampliada con los acentos franceses y el apóstrofo tipográfico.
- **Sistemas:** tripulación/captura, monturas/transporte, armas estacionarias, murallas/puertas/
  trampas (bases enemigas fortificadas en campaña y escaramuza), tripulación y embarque desde HUD
  y clic derecho, escalas de asalto con dos plazas, naval/costas, IA económica por defecto +
  adaptativa/retirada/apoyo/asedio para las 3
  facciones, escaramuza configurable de 0–8 jugadores según la capacidad original de cada mapa
  (Waterway/Thirst 8, Six Roads 6, Oasis/Archipelago/Ancient Sign 4, Over the River/Lake of
  War/Eternal Enmity 2), **multijugador en red para hasta 4 jugadores** sobre `Alis.Extension.Network`
  (anfitrión/invitado WebSocket, sondeo de salas, lobby/chat sincronizados y lockstep determinista
  de comandos con chat Todos/Aliados), selector de facción previo a campaña (Espartanos/Egipcios/Persas),
  guardado/carga JSON versionado con roundtrip exacto de
  `SimHash`, opciones/remap/escala UI/tutorial/autoguardado, clima/incendios, **antorchas de fuego
  contra edificios y murallas con deterioro gradual y reparación que sofoca las llamas**, tinte de sprites,
  **física de juego sobre `Alis.Core.Physic`** (cuerpos dinámicos circulares, estáticos de
  terreno/agua/muros/puertas/edificios/nodos, filtros, raycasts, consultas AABB y separación suave
  por sensor), caché de auras y presupuesto de rendimiento ≤4 ms con 500 unidades + 200 edificios.
- **Campaña de marketing: 6 tráilers profesionalizados EN/ES (2026-12-23):** se estrena una
  campaña de lanzamiento con **2 spots de 15 s, 2 de 30 s y 2 de 60 s** (versiones inglesa y
  española): `ancient_wars_sparta_trailer_{15,30,60}s_{en,es}.mp4` (1920×1080, 30 fps,
  H.264/AAC `+faststart`). Incluyen portada y contracartela localizadas, rótulos de
  características (3 imperios, 12 campañas, 67 unidades, 70 edificios, ciudades y murallas
  completas, guerra terrestre/naval, economía/diplomacia/formaciones, 3 idiomas y multijugador
  de hasta 4 jugadores), letterbox cinematográfico y **música épica original exclusiva para
  tráiler** (`docs/videos/audio/trailer_epic_{15,30,60}s.wav`, sintetizada desde cero en
  `tools/generate_trailer_music.py`, sin reutilizar la música del menú). El material se captura
  del juego real con escenas automatizadas (`ALIS_RTS_CAPTURE=1` + `ALIS_RTS_TRAILER_SCENE`:
  `ui`, `city_sparta/persia/egypt`, `units_land`, `units_naval`, `battle_land`, `battle_naval`)
  que muestran las 3 capitales amuralladas con todos sus edificios, las 67 unidades en desfile,
  combates con HUD y la lobby de 4 jugadores; los rótulos se componen con CoreText/AppKit
  (`tools/render_trailer_overlays.swift`) y el montaje se automatiza con `tools/generate_trailers.py`.
  Los 3 tráilers originales de documentación se conservan.
- **Mapas grandes con streaming gráfico y culling (2026-12-23):** `ViewSync` deja de instanciar
  todos los chunks del mapa al inicio y mantiene activas solo las porciones visibles (con 1 chunk
  de prefetch): `SetCameraView`/`SetViewBounds` transmiten el rectángulo visible de la cámara y
  `SyncTerrain` crea/libera sprites de chunks 8×8, mientras `SimWorld` conserva siempre toda la
  lógica, nodos, edificios, unidades, pedidos e IA del mapa completo. Las texturas de chunks
  retirados se guardan en una caché acotada (`MaxInactiveTerrainTextures = 48`) y las más antiguas
  se liberan de GPU con `TextureUploader.ReleaseSpriteTexture`. También se transmiten las
  superposiciones de costa (`SyncWater`), y se aplica culling por viewport a unidades, edificios,
  nodos/fauna, cadáveres/escombros, proyectiles, efectos, partículas y sombras; las animaciones y efectos de
  lo que queda fuera de cámara no se actualizan. En el motor, `Sprite.Visible` permite saltar
  sprites ocultos antes de animar/ordenar/dibujar y `GraphicManager.SortSpritesByDepth` usa una
  ordenación estable O(n log n) por fusión (antes inserción O(n²)) para grandes lotes visuales.
  El HUD pre-culla overlays y luces por viewport y cachea los tramos de terreno del minimapa por
  mapa (y la niebla cada 0,2 s), evitando recorrer el mapa completo cada frame. Pruebas nuevas
  `LargeMapStreamingTests` (2) sobre un mapa de **160×112**: validan que solo se activan chunks
  cercanos, que la lógica y las órdenes siguen activas fuera de pantalla, que la costa aparece al
  desplazar la cámara y que la caché de texturas retiradas permanece acotada (+2; total **561**).
- **Terreno pixel-art con autotiles integrados (2026-12-23):** `tools/generate_terrain_assets.py`
  sustituye las transiciones rectas por un renderizador de terreno con ruido continuo por píxeles
  (hierba, tierra/arena, bosque y roca), paleta suave y detalles deterministas (matas, flores,
  ondas de arena, guijarros, hojarasca, setas, grietas y musgo), más autotiles por máscara de 8
  vecinos: esquinas redondeadas y bordes tramados entre hierba, arena y bosque, playa húmeda y
  orillas con espuma/agua somera en el mar (el interior del mar conserva el oleaje y el flujo RNG
  heredados), y mesetas de roca con esquinas redondeadas, bisel iluminado, acantilados con
  estratos, sombra proyectada y pedruscos. Se regeneran los **748 chunks** de los 25 layouts sin
  cambios en simulación, `SimHash` ni guardado.
- **Escala coherente de monturas, carros y arietes (2026-12-23):** `draw_ram_frame` se redibuja
  sobre lienzo 64×48 (cabeza de bronce con cuernos, tronco largo, tejado con costillas, dos ruedas
  grandes, tripulación y estandarte) y `draw_chariot_frame` sobre 72×56 (caballos a tamaño completo,
  carro con rueda radiada, conductor/arquero y guadañas en el carro de batalla).
  `ViewSync.UnitBaseVisualScale` aplica 1,18× a caballos, camellos y corceles (incluida su sombra)
  antes del modificador de carga, y se regeneran sprites base, hojas de animación y previews de
  UI; `ArtScaleTests` y `ViewSyncEventsTests` cubren las nuevas proporciones.
- **Fauna visible y reactiva (2026-12-23):** `AnimalHomeRadius` pasa a 13 casillas, el paseo usa
  radio 8 y la huida 4,8; los animales arrancan antes (esperas iniciales 0,15–0,6 s), eligen
  objetivos alcanzables con `IsAnimalPathClear`, rodean obstáculos, reintentan un paso corto en
  islotes/rincones y huyen más lejos. Se mantiene el determinismo y el guardado; nueva prueba
  `AnimalEcologyTests.CampaignAnimalsShouldRoamVisiblyAcrossTheMap` (+1; total **561**).
- **Indicador de selección discreto y oculto bajo menús (2026-12-23):** el anillo verde neón
  de selección pasa a un doble trazo tenue (sombra oscura + jade translúcido `UiTheme.Selection`
  alfa 190) más pequeño y con pulso suave (`DrawUnitSelectionRing`); los edificios seleccionados
  usan contorno fino con sombra. Además, `HudController.IsWorldOverlaySuppressed` deja de dibujar
  todos los overlays de mundo (anillos, barras, pips, marcadores de orden, previsualización de
  formación, colocación, banderas) cuando hay pausa, ayuda, confirmación, resultados, diseñador,
  menú de misiones o diplomacia abiertos, de modo que el menú tapa por completo el campo de
  batalla y no se cuela ningún indicador verde. Prueba nueva en `RtsGameStateTests`
  `PauseOverlay_ShouldHideWorldSelectionMarkersAndUseSubtleRing` (+1; total **561**).
- **Formaciones por rangos, preview orientable y actitud global (2026-12-23):** `FormationLayouts`
  clasifica cada unidad con `FormationRole` (cuerpo a cuerpo y animales delante, arqueros/unidades a
  distancia, artillería/asedio y héroes/ilotas trabajadores al final) y reparte filas o columna en
  ese orden; `MoveCommand.Facing` (serializado también en red) orienta la formación y las unidades
  giran al llegar. Mantener el botón derecho sobre el suelo activa una previsualización de destinos
  fantasma con flecha de orientación que sigue al ratón (`RtsGame.BeginFormationDrag`,
  `UpdateFormationDrag`, `CommitFormationDrag`, `HudController.DrawFormationPreview`); soltar confirma
  el movimiento en esa dirección. `IssueStance` y `HandleStance` aplican la actitud a todas las
  unidades seleccionadas, incluidas mixtas con ilotas o unidades inactivas, y los botones solo se
  marcan activos si toda la selección coincide. Pruebas nuevas en `FormationTests` (3),
  `OrdersTests` (1) y `RtsGameStateTests` (2); `NetworkProtocolTests` amplía el roundtrip de
  `MoveCommand.Facing` (+6; total **561**).
- **Plazas visibles y carga dinámica en vehículos, animales y asedio (2026-12-23):** `Unit`
  expone `SlotCapacity`, `OccupiedSlots`, `FreeSlots` y `HasSlotIndicator` sumando tripulación y
  pasajeros (bestias, carros, naves y armas de asedio). `HudController.DrawUnitSlotPips` dibuja
  encima de cada portador visible un cuadrado por plaza: amarillo para ocupada y gris para libre.
  La ocupación modifica el juego y la presentación: `SimWorld.GetUnitLoadSpeedMultiplier` frena el
  movimiento hasta un 18 % a plena carga, `GetUnitLoadDamageMultiplier` suma hasta un 20 % de daño
  con pasajeros y `GetUnitLoadCooldownMultiplier` reduce hasta un 15 % la recarga; la embestida gana
  además un 25 % por carga. `ViewSync` acelera la animación de portadores vacíos y la vuelve más
  pesada con carga (1,25×→0,75×), aumenta ligeramente su escala y tinte, ensancha su sombra y
  espacia las huellas. Pruebas nuevas en `TransportAndSiegeTests`, `ViewSyncEventsTests` y
  `RtsGameStateTests` (+3; total **561**).
- **Campo de pruebas y bordes jugables (2026-12-23):** el campamento del mapa de pruebas se
  desplaza a `(8,8)` (29×23 casillas) con su dársena privada en `x=36..45`, `y=19..30`; las bases,
  unidades, nodos y anclas del modo completo quedan separados varios casillas de los bordes
  (`SkirmishBuilder.BaseAnchors`, reserva de borde ≥6, misión y 63 chunks regenerados). Además,
  `CameraRig.SetScreenMargins` con `TopPlayfieldInset=340` y `BottomPlayfieldInset=192` permite panear
  los bordes del mapa por debajo/cima del HUD para que ninguna casilla quede atrapada en una zona
  no jugable. Pruebas en `TestingGroundsTests` y `CameraRigTests` (sin cambiar el total **561**).
- **Iconos personalizados de mejoras, armas y unidades (2026-12-23):** `tools/generate_ui_assets.py`
  añade 14 iconos de tecnología `ui_i_tech_<id>.bmp`, 67 previews de entrenamiento
  `ui_i_unit_<id>.bmp` con la unidad y las insignias de su armamento, y 67 retratos de carga
  `ui_p_unit_<id>.bmp` con los iconos del loadout. La rejilla de investigación usa el icono de
  cada tecnología, la de entrenamiento el preview de cada unidad (incluidos barcos y máquinas), el
  diseñador muestra los iconos del loadout activo sobre el retrato, las mejoras de edificio usan el
  icono del edificio destino y la wiki prioriza los iconos personalizados en todas las categorías
  (`unit_<id>`, `b_<id>`, `tech_<id>`, `equip_<id>`) con retrato de carga en el detalle de unidad.
  Pruebas nuevas en `EquipmentVisualTests` (2) y `RtsGameStateTests` (1), total **561**.
- **HUD en columnas separadas (2026-12-23):** los objetivos/avisos quedan en la columna izquierda
  (`HudObjectivesX=56`, ancho responsivo 230–306), los consejos en la columna central superior
  entre ambos (ancho hasta 640, visible también con el registro F12 abierto) y el registro de
  eventos en la columna derecha (ancho 300–430); `TryGetHudTutorialBounds`, `HudEventLogWidth/X` y
  `HudPanelsBottom` recalculan límites sin solapes a 1280×720 y 1024×768 y recortan filas/avisos
  sobre la barra inferior. La pausa táctica elimina el botón «Campaña» y la tecla `M` deja de
  abrir el cambio rápido de misión (19 acciones remapeables); pruebas
  `HudOverlays_ShouldKeepObjectivesTutorialAndEventLogSeparated` y
  `PauseMenu_ShouldNotOfferQuickMissionSwitching` (total **561**).
- **Rendimiento y límite de FPS (2026-12-23):** se cachean los punteros OpenGL (`Gl.GetCommand`),
  las texturas de sprites se comparten por recurso (`TextureUploader.GetOrCreateSpriteTexture`),
  las pasadas contiguas de `Sprite` reutilizan programa/VAO/mezcla/binding, `UiRenderer` cachea
  samplers y `BitmapFont` usa tabla ASCII, y `AnimationLibrary` reutiliza nombres de hoja y clips.
  `ContextHandler` aplica un limitador preciso con `Stopwatch` y espera híbrida sueño+giro, lee
  `GraphicSetting.TargetFrames` en cada frame (30/60/120 FPS), desactiva vsync en macOS
  (`ISwapIntervalPlatform`) y limita el bucle web por rAF. Opciones → Vídeo permite elegir **30,
  60 o 120 FPS** (por defecto 60) y lo persiste en `PlayerProfile.FpsLimit`; pruebas
  `GraphicsOptionsTests.ShouldValidateAndCycleFpsLimits`,
  `ProfileStoreTests`, `AnimationTests.SheetAndClipLookupsShouldReuseCachedInstances` y
  `RtsGameStateTests` (total **561**).
- **Cursor solo para acciones de ilotas en partida (2026-12-23):** `HudController.DrawCursor`
  ignora los iconos de hover de todas las regiones UI/menús y dibuja siempre la flecha por defecto
  en menús, opciones, wiki, pausa, HUD, botones y paleta de construcción. `GetCursorHint` exige
  ilotas/trabajadores propios seleccionados y solo muestra iconos de acciones de ilotas en el mundo
  (talar, cazar, oro, construir, reparar, tripular, embarcar, mover y colocación de edificio);
  selecciones militares y objetivos enemigos mantienen la flecha. Pruebas actualizadas en
  `RtsGameStateTests.Hud_ShouldResolveContextualCursorIconsOverWorldAndHud` y
  `Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked` (total **561**).
- **Galería, tráilers y captura reproducible (2026-12-23):** **20 capturas** de juego real en
  [`screenshoots/`](screenshoots/README.md) y **3 tráilers** (15 s,
  30 s y 60 s) en [`videos/`](videos/README.md), codificados en
  1920×1080/30 fps H.264/AAC con la música original del juego. La captura usa el nuevo modo
  `ALIS_RTS_TRAILER=1` (guion de 60 s: menús → facción → campaña → cinemática → economía → marcha
  → combate → naval → diplomacia/registro/ayuda/pausa) y `ALIS_RTS_RECORD`/`ALIS_RTS_RECORD_FRAMES`
  de `GraphicManager`, que escribe fotogramas RGBA crudos sin depender de captura de pantalla del
  sistema; también se añaden `ALIS_RTS_CAMERA`, `ALIS_RTS_SELECT_UNIT`/`ALIS_RTS_SELECT_BUILDING`
  y las pantallas `eventlog`/`help` para documentación. La misión inicial acepta ya cualquier
  plantilla de `MissionCatalog.FindTemplate` (incluido `testing_grounds` en Debug). Todos los
  documentos Markdown y README incluyen capturas actualizadas.
- **Voces de selección personalizadas (2026-12-23):** las **67 unidades** tienen un clip corto propio
  (`voice.unit.<id>`, 0,19–0,43 s, pico 0,60) con perfil por facción/clase/rol; al seleccionar
  (clic, caja, mismo tipo, grupo, trabajador ocioso o retrato de héroe) suenan de forma ocasional
  (~50 %, héroes siempre lo intentan) con separación global de 2,4 s, *cooldown* de 9 s por unidad,
  una instancia y silencio durante narración; 289 WAV totales (166 base + 123 narraciones) y
  `GameAudioTests` (4 casos).
- **Fortificaciones conectadas (2026-12-23):** los edificios ordinarios miran siempre de frente
  a cámara y murallas, puertas y torres usan hojas de enlace **4×32** con 16 máscaras de vecinos
  (rectos, esquinas, cruces y remates) y 2 estados; las puertas se abren/cierran a demanda con
  `ToggleGateCommand` (pathfinding, física, guardado, `SimHash` y red) y las 3 torres de muralla
  (`watchtower`, `persian_watchtower`, `egyptian_watchtower`) se construyen sobre un tramo propio
  completado, alojan hasta 4 unidades o piezas de artillería con `GarrisonCommand` y disparan
  descargas a enemigos visibles; 7 pruebas nuevas (`FortificationsTests`, animación y HUD).
- **Perfiles de compilación Debug/Release:** en `Debug`, `GameBuild` desbloquea todas las
  misiones y campañas (`MissionCatalog.IsSelectable`), concede al jugador humano todas las
  tecnologías y equipos (aplicando sus bonificaciones pasivas una vez), muestra un rótulo de
  compilación de pruebas y el título de ventana `[DEBUG]`, y emite trazas `[ALIS-DEBUG]` al log
  y al overlay F3 (inicio, perfiles, misiones, guardado/carga, eventos clave y snapshots
  periódicos). En `Release` el progreso secuencial, la economía y la UI son normales, sin trazas
  ni desbloqueos, listo para publicar (`dotnet publish -c Release`). Pruebas: `DebugBuildTests`.
- **Campo de pruebas solo en Debug:** nueva plantilla `mission_testing_grounds.json`
  (`testing_grounds`, 72×56, 63 chunks propios) visible en Partida personalizada únicamente al
  compilar en `Debug` (`FrontEndCatalog.DebugMaps`, `MissionCatalog.CustomTemplates`, etiqueta
  `[DEBUG]` y nota en la vista previa). Al elegir cualquiera de las tres facciones, el mapa coloca
  todos sus edificios y unidades (con tripulación en máquinas y naves y cascos navales en el agua),
  aporta 5000 de oro/madera/comida y, junto al desbloqueo Debug, todas las tecnologías y equipos;
  sin rivales usa un modo libre de 24 h. En `Release` desaparece del catálogo y `SkirmishBuilder`
  cae en la plantilla normal. Pruebas: `TestingGroundsTests` (5 casos),
  `RtsGameStateTests.CustomGame_DebugTestingGrounds_ShouldAllowEveryFaction` y la validación de
  inicio naval en `GameDataValidationTests`.
- **Identidad visual Ancient Wars: Sparta:** título público `Ancient Wars: Sparta` en ventana, menú,
  carga, créditos y metadatos; los créditos mencionan el motor gráfico **ALIS Engine** y
  `https://www.alisengine.com` (trilingüe). Icono de app propio en pixel art (`Assets/Icon/app.bmp`
  y `app.ico`: marco de bronce biselado, campo negro y lambda dorada con bisel, dibujado en rejilla
  lógica de 64×64 y escalado 4× sin interpolación a 256×256), emblema de escudo con lambda, fondos
  de menú/campaña rediseñados, anillo de minimapa ornamentado,
  retratos con marco bronce/carmesí y **244 iconos** sobre placas de obsidiana con bisel de bronce y
  glifos rediseñados (moneda lambda, ánfora con trigo, casco de población, martillo/cincel, pergamino
  con pluma, busto clásico, etc.). `UiTheme` pasa a paleta de piedra/bronce/oro con acentos carmesí.
- **Cinemáticas y narrativa audiovisual:** 3 prólogos de campaña + 12 cinemáticas de misión +
  escaramuza (41 líneas, 3 planos por misión) con guion trilingüe EN/ES/FR, subtítulos y voz
  hablada en los tres idiomas (`Assets/Audio/Voice/Cinematics/`, 123 WAV con voces neuronales
  fluidas de `edge-tts` a 24 kHz, casting por hablante en inglés y dirección natural de ritmo y
  tono sin remuestreo ni saturación), cámara cinematográfica
  sobre el mapa vivo con anclas semánticas, zoom, paneos, fundidos, letterbox, atmósfera y
  controles de avance/omisión; detalle en `04` §4.1 y `12` §5.
- **Estrellas de campaña y recompensas:** cada misión de campaña puntúa de 0 a 3 estrellas según
  las tareas cumplidas (`MissionStars`: máximo con todas las tareas, menos con victoria parcial,
  cero en derrota; `ProtectBuilding` cuenta como cumplida si sobrevive al final). El perfil guarda
  la mejor nota por misión (`MissionBestStars`) y `CampaignProgress` desbloquea la siguiente
  misión con al menos 1 estrella. Completar cada campaña desbloquea un **mapa especial** y una
  **unidad especial** de su facción; obtener 3 estrellas en las 12 misiones desbloquea una **unidad
  única por facción** (6 unidades nuevas, 67 en total, entrenables en el cuartel y bloqueadas en
  simulación/HUD hasta cumplir el requisito). Tres plantillas especiales propias (`special_hot_gates`, `special_royal_road`, `special_nile_delta`)
  y nueve plantillas personalizadas (`mission_custom_*.json`), más la plantilla de pruebas solo
  Debug (`mission_testing_grounds.json`), con layout, recursos y decoración temática propios
  (748 chunks en 25 `mapId`: 24 públicos + 1 de pruebas solo Debug) se eligen desde Partida
  personalizada; el selector de campaña muestra estrellas/estado de
  recompensas y los resultados notifican los desbloqueos. Pruebas: `CampaignStarsTests` y
  `CampaignProgress`/perfil/simulación.
- **Mecánicas originales ampliadas:** equipos/alianzas en batalla personalizada y sala local
  (visión compartida, objetivos, auras, trampas, IA y minimapa aliados), **abordaje naval** con
  superioridad de infantería de marina y tripulación de presa, aura de armadura de **escudos
  estacionarios** con tripulación, habilidades de héroe de **niveles 4–6** (potencia, radio,
  recarga y armadura) persistentes, **campamento de curación** temporal del sanador e IA que usa
  habilidades de héroe y revive héroes caídos.
- **Vista previa táctica detallada en Partida personalizada:** la pantalla de configuración dibuja
  el mapa real del escenario seleccionado (`SkirmishPreview` desde `SkirmishBuilder.BuildPreview`
  con caché por mapa/facciones/rivales y `ChunkSize`): terreno con texturas procedurales
  deterministas (hierba, bosque con copas, arena con motas, rocas facetadas, agua con oleaje y
  espuma en costas), rejilla de chunks, reglas/ticks en los bordes, marcadores propios de
  madera/oro/caza, bases con muralla/bandera y número, barra de escala de 8 casillas y etiquetas
  de tamaño; todos los mapas públicos comparten escala para comparar su forma y tamaño real, y el
  campo de pruebas de 72×56 se ajusta al marco. Leyenda con los iconos reales de recursos y bases;
  se actualiza al cambiar de mapa o de rivales. Pruebas: `MapPreviewTests` (2),
  `RtsGameStateTests.CustomGame_ShouldRenderTacticalMapPreviewAndRefreshLegend` y
  `RtsGameStateTests.CustomGame_MapPreview_ShouldRenderTerrainDetailsScaleAndResourceIcons`.
- **Unidades de exhibición en Partida personalizada:** cada participante (jugador humano o IA,
  también en multijugador) empieza con un caballo de su facción con jinete montado, una montura
  especial con sus jinetes (carro de batalla lacedemonio, elefante de guerra persa, carro pesado
  egipcio, con conductor cuando lo exige) y una máquina de asedio con tripulación (catapulta,
  ariete persa o lanzapiedras). `StartUnitDef` admite `carrierIndex`/`asCrew`,
  `SimWorld.Initialize` monta jinetes y asigna tripulación al crear la partida, y
  `SkirmishBuilder` los coloca de forma determinista; pruebas: `SkirmishStartingForcesTests` (4).
- **HUD depurado y confirmaciones modales:** la barra superior de partida pasa de nueve accesos rápidos a solo dos toggles aplicables (ayuda y audio); Opciones abierta desde una batalla oculta resolución, modo de pantalla y la pestaña Red, y Restaurar valores conserva la ventana. `HudController.Confirm.cs` dibuja un diálogo modal de Sí/Cancelar antes de salir del juego, abandonar la batalla, reiniciar escenario, cambiar de misión, cargar sobre la partida actual, sobrescribir/borrar ranuras, borrar perfil, reiniciar progreso o dejar una sala multijugador; bloquea input/simulación de fondo y las acciones destructivas aceptan Intro o clic seguro. Pruebas: `RtsGameStateTests` (2 nuevos flujos de confirmación y opciones en partida).
- **Pulido visual de UI y tooltips opacos:** `DrawTooltip` usa fondo opaco `#06080b` (alfa 255), borde dorado, sombra, relleno y ajuste al viewport; `Wrap` divide palabras largas; el menú principal coloca emblema y título en una placa opaca propia bajo la franja superior; el icono de trabajadores ociosos pasa sobre el minimapa; registro F12 a la derecha y tutorial oculto solo en overlays modales; diplomacia libre de la columna de objetivos; textos de Opciones, Partida personalizada, Carga/Guardado, Multijugador, perfil y wiki ajustados al ancho real o con `FitText`; `InkSolid` opaco. Pruebas: `MainMenu_ShouldRenderUnsplitOpaqueTitleAndOpaqueClampedTooltip`, `HudOverlays_ShouldKeepObjectivesTutorialAndEventLogSeparated` y `HudController_Wrap_ShouldSplitLongWords` (3 nuevas; total **561**).
- **Reentrenamiento pagado y temporizado:** las unidades entrenadas ya no cambian de equipo gratis;
  el panel de selección muestra el equipo en solo lectura y un botón **Reentrenar** que abre el
  diseñador en modo reentrenamiento. Confirmar cobra recursos y stock de botín por cada unidad del
  grupo de forma atómica, pasa las unidades a `UnitState.Retraining` con temporizador (inmóviles,
  sin órdenes ni combate, pero atacables y mortales) y aplica el nuevo loadout solo al terminar;
  requiere un edificio propio completado que entrene la clase. Pruebas: `RetrainingTests` (4),
  `RtsGameStateTests.Retraining_ShouldOpenDesignerQueuePaidOrderAndRenderProgress`,
  `UnitDesignerTests` y `NetworkProtocolTests` actualizadas; 18 claves nuevas EN/ES/FR (**1181**).
- **Iconos y animaciones de equipo:** cada una de las 16 piezas de `gamedata.json` tiene un icono
  de 32×32 único (`ui_i_equip_<id>.bmp` con silueta propia: armas, escudos, ariete, piedra,
  espolón, colmillos, ballesta, puños) usado en el panel de selección, las filas del diseñador,
  el taller y las entradas de la wiki (`WikiCatalog`), y una hoja de animación direccional 6×30
  propia (`e_<id>_sheet.bmp`) con movimiento distinto por arma/escudo. Las 14 unidades militares
  humanoides usan hojas de cuerpo sin equipo horneado y `ViewSync` compone las capas de arma y
  escudo del loadout vivo en idle/caminar/ataque/trabajo. Pruebas: `EquipmentVisualTests` (5) e
  `ImageLoadingTests`/`AnimationTests`/`WikiCatalogTests` actualizadas.
- **Animales de caza por ecosistema:** cada mapa asigna fauna nativa según su ecosistema
  (`highlands`: íbice/ciervo; `plains`: ciervo/jabalí; `desert`: gacela/órix/avestruz; `nile` y
  `wetlands`: gacela/órix/avestruz; `coast`: jabalí/ciervo; `islands`: íbice/jabalí) mediante
  `AnimalSpecies`. Los nodos de caza (`p_animal_<especie>` 64×48 + hoja 4×1) pasean por su
  territorio, huyen de los trabajadores, se detienen acorralados, se persiguen y esquilan hasta
  agotar la carne; su posición, celda, hogar, objetivo y temporizadores se guardan y entran en
  `SimHash`. Pruebas: `AnimalEcologyTests` (4) y `AnimalArtTests` (1).
- **Mapas más grandes, únicos y decorados:** cada una de las 12 misiones de campaña, las 9 plantillas
  personalizadas, las 3 especiales y la de pruebas solo Debug tiene su propio `mapId`, rejilla y
  tamaño (de 40×32 a 72×56; campaña 48×40/56×40). `tools/map_layouts.py` define 25 layouts temáticos
  (24 públicos + campo de pruebas) con ríos, vados, islas con
  calzadas, pasos, oasis y más nodos (`wood`/`gold`/`hunt`); `generate_terrain_assets.py` añade
  transiciones de orilla/bosque y 12 decoraciones procedurales temáticas por mapa (columnas, escudos,
  estandartes, braseros, obeliscos, palmeras, altares, ánforas, aperos de asedio y pecios) sin saturar
  el terreno ni tocar la simulación. Pruebas: `MapLayoutTests` (3) y conteos actualizados en
  `GameDataTests`/`CampaignTests`.
- **Minas de oro justas en Partida personalizada:** `SkirmishBuilder.EnsureBaseGoldNodes` añade
  un yacimiento de oro propio cerca de la base de cada participante (humano o IA) sin solapar
  edificios, muros ni unidades, y `AiDirector.FindOwnGoldNode` elige el depósito más cercano a su
  sede que no esté más cerca de otra base, evitando que la IA construya su mina junto a la del
  jugador; pruebas: `SkirmishGoldDistributionTests` (2).
- **Arte/audio:** sprites pixel-art refinados (contorno, sombreado por materiales, emblemas de
  facción y escala legible) para las **67 unidades** (48×48; elefantes 64×64; arietes 64×48;
  carros 72×56; naves pesadas 56×48; monturas y corceles a 1,18×), **70 edificios** de
  32/64/96/128 px según huella, props (árbol 48×56,
  oro/caza 48×40, obra 64×64) y atlas de 24 efectos redibujado; **165 hojas de animación**
  direccionales: unidades **6×30** (6 clips × 5 vistas canónicas S/SE/E/NE/N, con espejo para las
  occidentales → **8 direcciones**, luz de borde y vista trasera con capa), edificios **4×8** (2
  clips × 4 fachadas 2,5D con volumen); terreno pixel-art autotileado (suelos sin costuras,
  esquinas redondeadas, acantilados y orillas integradas);
  **460 BMP de UI** (244 iconos 32×32, 204 retratos 96×96, 8 fondos/marcos/halo y anillo de
  minimapa ornamentado), **6 especies de fauna de caza** con BMP 64×48 y hoja 4×1 propia,
  **partículas y sombras procedurales** (`Effects/`), **748 chunks de
  terreno** y 289 WAV propios; assets heredados sin licencia retirados del sample (D-20).
- **Resolución adaptable y opciones gráficas reales:** el juego arranca por defecto en **pantalla
  completa** (`Windowed=false`) mediante `IWindowModePlatform`/`GraphicManager.SetFullscreen`
  (macOS `toggleFullScreen:`, Windows sin bordes sobre el monitor, Linux EWMH, web Fullscreen API);
  Opciones → Vídeo incluye **Modo de pantalla** (Pantalla completa / Ventana) persistido en el
  perfil. En modo ventana se usan 6 resoluciones 4:3/16:9, persistidas y forzables con
  `ALIS_RTS_RESOLUTION`; front-end sobre lienzo lógico 1280×720 con letterbox y partida con
  viewport lógico según ventana y escala UI (`ScreenLayout`, puntero convertido a coordenadas
  lógicas, `UiBatch.Transform`, `CameraRig.SetViewportSize`).
  Contraste global en shaders (`Sprite`/`WorldEffectsRenderer`), calidad de texturas con
  `TextureUploader.ResourceScaleProvider`/`Downscale` y recarga de sprites, sombras/agua/luces/
  huellas/partículas gobernadas por `ViewSync`/`HudController`, y panel de Opciones reorganizado en
  tarjetas con información de ventana/framebuffer/escala. El **límite de fotogramas** (30/60/120
  FPS) se elige en Opciones → Vídeo, se aplica en vivo a `GraphicSetting.TargetFrames` y se guarda
  en el perfil (`FpsLimit`).
- **Interfaz y navegación:** todas las pantallas enmarcadas usan placa de título, greca griega
  (meandro) en paneles, botones biselados con remaches y paleta bronce/oro/piedra; los paneles de
  menús, popups, confirmaciones, HUD y overlays son **opacos** (alfa 255) con scrim modal oscuro y
  botones de contraste alto para que el fondo nunca transparente los textos; `UiTheme.FitText`
  evita que etiquetas y botones se salgan de su caja (también en francés), las descripciones se
  envuelven y los campos de texto muestran el cursor al final. El HUD de partida se acerca a la
  captura original: paneles flotantes opacos sin bandas opacas a todo lo ancho, panel de
  objetivos con pergamino, minimapa circular ornamentado, tira de recursos enmarcada y rejilla de
  órdenes con marco de greca; el panel de selección se limita a 780 px lógicos para ultra-ancho y
  pausa/ayuda/diseñador/chat/diplomacia se adaptan al alto lógico (incluida escala UI 1,3×). El cursor
  contextual sustituye el puntero del sistema por iconos de acción (hacha al talar, arco al cazar,
  espada al atacar, martillo al construir/reparar, etc.) tanto sobre la rejilla de órdenes y menús
  como sobre objetivos del mundo. Los consejos de partida se activan/desactivan desde la propia tarjeta o Opciones → Juego, con preferencia persistente (`ShowTutorialHints`).
  En macOS la ventana se limita y centra dentro del escritorio visible al cambiar resolución.
  Referencia y detalle en `12-interfaz-original.md`.
- **Exportación Web (`browser-wasm`):** el sample se publica también como bundle estático
  (`index.html`, `main.js`, `_framework/`, `app.ico` y `app.bmp`) con Mono + Emscripten/WebGL2 y
  OpenAL. El perfil `browser-wasm` solo se activa con `RuntimeIdentifier=browser-wasm` y no toca
  el AOT de escritorio. `WebAssemblyPlatform` usa callbacks `[UnmanagedCallersOnly]` y un bucle
  `emscripten_set_main_loop_arg`; `Gl.WebGLMode` adapta shaders a GLSL ES 3.00;
  `BrowserPlayer` comparte contexto OpenAL y aplica ganancia mediante `alisSetSourceGain`;
  `PersistentStorage` mapea perfiles y partidas a `localStorage` (`alis:`) manteniendo archivos
  normales en escritorio. `Debug` conserva el desbloqueo y trazas `[ALIS-DEBUG]` en navegador;
  `Release` mantiene la progresión normal. El canvas ocupa el viewport del navegador y sincroniza
  el *backing store* con `devicePixelRatio` (tope 2×), de modo que la resolución GL, el layout y
  los clics coinciden en cualquier tamaño de ventana y al redimensionar/pasar a pantalla completa.
  Verificado en Chrome headless con capturas de menú, campaña, partida y wiki en 900×600, 1920×1080
  y 1280×720 a DPR 2×, redimensionado en vivo, entrada, audio, persistencia, `F5` y arranque
  Debug/Release (`net10.0` y `net8.0`).
- **Enciclopedia y corrección visual:** pantalla `GameScreen.Wiki` (F2, menú principal, pausa y HUD)
  con 7 capítulos y 193 entradas trilingües generadas desde datos (unidades, edificios, tecnologías,
  equipo, facciones, 12 misiones y 11 guías), búsqueda por lista desplazable, ficha con retrato,
  estadísticas/requisitos/recompensas, **enlaces cruzados clicables** entre entradas (unidades,
  edificios, tecnologías, equipo, facciones, misiones y guías) con historial Atrás/Adelante
  (botones, Backspace y Alt+flechas), y navegación por teclado/ratón. `Image.LoadFromStream` salta
  al `pixelDataOffset` del BMP (antes leía 20 bytes de cabecera y desplazaba cada fila 5 px con
  wrap), eliminando el recorte torcido de sprites, iconos y texto de terreno; los chunks usan
  `chunk_{mapId}_r{fila}_c{col}.bmp`.
- **Pendiente:** sólo `F6-02`…`F6-04` (editor, más contenido y mods), post-1.0; `F6-01`
  (multijugador en red) está completado. Detalle y checklist en `15-lanzamiento-v1.md` y
  `06-hoja-de-ruta.md`.

## 1. Instantánea

| Aspecto | Estado |
|---|---|
| Ruta del sample | `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/` |
| Proyecto de juego | `src/Alis.Sample.Ancient.Wars.Sparta.csproj` (`net8.0;net10.0`, salida Exe) |
| Proyecto de pruebas | `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj` (`net8.0;net10.0`, xUnit) |
| Espacios de nombres | `Alis.Sample.Ancient.Wars.Sparta[.Game.*]` (juego) y `...Test.*` (pruebas) |
| Nombre visible del juego | **Ancient Wars: Sparta** (título único en ventana, menú, diálogo, bundle macOS y créditos; sin «Alis» en el título); sample `Ancient.Wars.Sparta`; créditos con **ALIS Engine - https://www.alisengine.com** |
| Compilación Debug | ✅ 0 errores en `net8.0` y `net10.0`; analizadores ALIS y AOT activos en el proyecto del juego |
| Publicación AOT | ✅ `dotnet publish -c Release -f net10.0 -r osx-arm64` sin errores ALIS/IL; binario nativo arrancado y capturado |
| Exportación Web | ✅ `dotnet publish -c Release -f net10.0 -r browser-wasm` genera `AppBundle/` con WebGL2/OpenAL; canvas ajustado al viewport del navegador con DPR 1×/2×, resize en vivo, clics escalados, menú, partida, wiki, audio, `F5` y `localStorage` verificados en Chrome headless (900×600, 1920×1080 y 1280×720); también `net8.0` y `Debug` |
| Pruebas del sample | ✅ **561/561** en `net8.0` y `net10.0`; **1151/1151** de `Alis.Extension.Network` |
| Pruebas de motor relacionadas | ✅ **4681/4681** de `Alis.Core.Physic` + 50 filtradas en `net8.0` + **180/180** de `Alis.Extension.Language.Translator` + **151/151** de `Alis.Extension.Language.Dialogue` + **693/693** del módulo `Alis.Core.Audio` + **1010/1014** de `Alis.Test` (4 omitidas), **3191/3191** de `Alis.Core.Ecs.Test` y **1583/2196** (613 omitidas) de `Alis.Core.Graphic.Test`, con viewport/redimensionado, `UiBatch.Transform`, `Downscale` y contraste de efectos |
| Ejecución real | ✅ Arranque por defecto en pantalla completa (AOT macOS 1920×1080 lógico / 3840×2160 framebuffer; opción Ventana persistida en el perfil) y ventana redimensionable (1024×768, 1280×720, 1600×900 con `ALIS_RTS_RESOLUTION`); ratón y teclado validados en macOS; capturas nativas verificadas de menú, opciones (5 pestañas), wiki, carga narrativa (EN/ES/FR), partida y mapas |
| Facciones | **3**: Lacedemonios, Persas y Egipcios (todas jugables) |
| Misiones jugables | **12** (4 por facción) en 12 mapas propios + **12 mapas personalizados públicos** (9 documentados y 3 especiales) + **1 campo de pruebas solo Debug** con plantilla propia; catálogo `MissionCatalog` con estrellas, desbloqueo y campañas |
| Datos | 3 facciones · 16 equipos · 14 tecnologías · 70 edificios · 67 unidades · 12 misiones |
| Idiomas | Inglés (por defecto), español y francés; código, identificadores, assets y datos fuente en inglés; documentación en español |
| Perfil | `ProfileStore` JSON: idioma, última misión, completadas, **mejor puntuación de 0–3 estrellas por misión (`MissionBestStars`)**, mezclador, vídeo/juego (**`Windowed` falso = pantalla completa por defecto**, **límite FPS 30/60/120 (`FpsLimit`)**), **remap de 19 teclas, escala UI, tutorial, autoguardado, pausa por foco**; **guardado/carga v1 en 6 plazas (`SaveStore`)** |
| Arte activo | 67 BMP de unidades + 70 de edificios + props + **748 chunks de terreno** + **165 hojas de animación** + atlas `fx_world.bmp` 4×24 + **460 BMP de interfaz** (244 iconos, 204 retratos, 7 fondos/marcos y 3 estandartes de facción) + **289 WAV de audio**; assets heredados retirados (D-20) |
| Documentación | `src/README.md` + `src/docs/` (español) |
| Referencias originales | manual PDF + **Enciclopedia documental PDF** + artículo de Wikipedia (en `original_game/` y `01`/`11`) |

## 2. Mapa de código

```text
src/
├─ Program.cs                      # Compone ajustes/escena con RtsGame
├─ Assets/
│  ├─ Data/gamedata.json           # Facciones, equipo, tecnologías, edificios, unidades (textos {en,es,fr})
│  ├─ Data/strings-{en,es,fr}.json  # 1181 claves idénticas de UI, avisos, ayuda, tooltips y wiki
│  ├─ Audio/{Music,Ambience,Sfx,Voice}/       # Música, ambientes, SFX y voces WAV originales
│  ├─ Data/mission_*.json · mission_custom_*.json · mission_special_*.json · mission_testing_grounds.json  # 12 misiones + 9 personalizadas + 3 especiales + 1 de pruebas solo Debug
│  ├─ Data/campaign_dialogues.json # Árboles de diálogo de las 3 campañas y la escaramuza
│  ├─ Sprites/…                    # BMP base, 748 chunks de terreno (25 layouts, 24 públicos + 1 solo Debug), 165 hojas *_sheet.bmp y fx_world.bmp 4×24
│  ├─ font/ · Icon/
│  └─ tools/generate_*.py          # Generadores deterministas de misiones trilingües, terreno por mapa, sprites, UI, audio y animaciones
├─ web/
│  ├─ index.html · main.js         # Host del navegador (canvas, carga de dotnet.js, feedback de errores)
│  └─ native/                      # alis_web.c (EM_JS, eventos, storage, audio) + stubs emscripten.c/libEGL.c/openal32.c
└─ Game/
   ├─ RtsGame.cs                   # Director único: input con modificadores, ticks, eventos, cámara, HUD, audio, perfil
   ├─ Audio/                       # AudioCatalog (289 clips), GameAudio (mezclador, música adaptativa, SFX, voces)
   ├─ Core/SimHash.cs              # Hash FNV-1a del estado (determinismo)
   ├─ Localization/                # Loc sobre Translator (EN/ES/FR, fallback), LocalizedText
   ├─ Persistence/ProfileStore.cs  # Perfil JSON (opciones/progreso)
   ├─ Persistence/PersistentStorage.cs # Archivos en escritorio o localStorage en navegador (alis:)
   ├─ Data/                        # Definitions POCOs + GameDatabase (carga/validación)
   ├─ Sim/                         # Simulación pura determinista 30 Hz:
   │  ├─ SimTypes/SimCommands/SimEvents/SimEntities/MapGrid
   │  ├─ SimPhysics.cs             # Adaptador determinista sobre Alis.Core.Physic (cuerpos, estáticos, filtros, queries, raycasts, separación)
   │  ├─ SimWorld*.cs              # Núcleo, comandos, movimiento, economía, combate, estados/vision
   │  ├─ UnitDesigner.cs           # Coste/tiempo variable, stock de botín, validación de loadout
   │  ├─ VisibilityGrid.cs         # Niebla por jugador (desconocido/explorado/visible)
   │  └─ StatusEffects.cs          # Estados temporales y consultas
   ├─ Ai/                          # Pathfinder A* con presupuesto, formaciones, AiDirector por oleadas
   ├─ Missions/                    # MissionCatalog + MissionRuntime (objetivos, triggers, victoria/derrota) + CampaignDialogue (módulo Dialogue)
   └─ Presentation/                # CameraRig, ViewSync (vistas animadas y efectos), SelectionState/Groups,
                                   # HudFrame, HudController, Animation/SpriteAnimation.cs
```

## 3. Qué está implementado

### 3.1 Datos y contenido

- **Facciones:** Lacedemonios, Persas y Egipcios, con edificios construibles, centro principal,
  trabajador, clases de infantería, héroe y unidades de apoyo. Las descripciones, nombres y
  habilidades están en `gamedata.json` en inglés, español y francés; los ids de datos son estables
y en inglés.
- **Edificios (34):** Lacedemonios — Acrópolis→Palacio, Almacén, Granero, Granja (3), Mina,
  Cuartel, Campo de tiro, Taller (2 plazas), Taller de asedio (requiere cuartel), Oráculo; Persas —
  Tachara, Cuartel persa, Redil (2), Refinería (3), Sala de trazado, Salón ritual, Choza del
  sanador, Almacenes de madera y alimento, Altar de fuego→Santuario, Corral de camellos→Granja de
  animales de guerra; Egipcios — Casa del Faraón→Palacio del Faraón, Oasis (4), Tamiz de oro (4),
  Cuartel egipcio, Campo de tiro egipcio, Casa del conocimiento, Templo egipcio, Almacenes de
  madera y alimento. Almacenes/capacidades por recurso y raza; mejoras temporizadas con coste.
- **Unidades (24):** Lacedemonios — Ilota, Psilo, Espartiata (id `spartiate`), Hoplita, Leónidas,
  Flautista, Misterio, Ariete; Persas — Esclavo, Arquero persa, Lancero persa, Inmortal, Jerjes,
  Sanador, Acólito de fuego; Egipcios — Nubio, Mighty Nadsez, Guardia del Faraón, Arquero egipcio,
  Inaros (héroe propio D-15), Sacerdote de Horus, Sacerdote de Anubis, Sacerdotisa de Bast,
  Pantera. Héroes a nivel 6 con habilidades; veteranos de 3 rangos para guerreros ordinarios.
- **Carga AOT-safe:** `GameDataJson` y `JsonRead` construyen los POCOs con el árbol JSON
  AOT-safe sobre `Alis.Core.Aspect.Data.Json.JsonNativeAot` (`Game/Core/AlisJson.cs`), sin
  `System.Text.Json` ni `JsonSerializer` reflexivo; `ProfileStore` lee y escribe con el mismo
  JSON de ALIS; las tablas de `Loc` y los JSON de datos/misiones se leen de `assets.pack` con
  `AssetRegistry`.
- **Equipo (10):** 3 ranuras, coste/tiempo variable, stock de botín limitado, venta de botín
  individual o por lotes de 5 a mitad de valor, armas a dos manos incompatibles con escudo,
  investigación/fabricación y **reentrenamiento pagado y temporizado** (las unidades ya entrenadas
  no cambian de loadout gratis; durante el entrenamiento quedan inmóviles, ignoran órdenes, no
  combaten y siguen siendo atacables). **Tecnologías (5)**, habilidades de héroe/apoyo, estados y triggers
  descritos en `09-guia-de-datos.md` y `11-enciclopedia-y-brecha.md`.
- **Misiones (3):** `mission_thermopylae.json`, `mission_persia.json`, `mission_egypt.json`;
  mapa 56×40 con 8×8 tiles por chunk, 22 árboles, 7 yacimientos de oro y 9 nodos de caza; jugadores,
  edificios/unidades iniciales, objetivos primarios/secundarios y configuración de IA.

### 3.2 Simulación (`Game/Sim`, `Game/Ai`, `Game/Missions`)

- **Tick fijo de 30 Hz**, determinista, sin dependencias de render; comandos aplicados al inicio del
  tick; eventos drenados por presentación/misiones.
- **Comandos:** mover/atacar-mover, atacar, detener, recolectar, cazar, construir, reparar,
  saquear, asignar trabajador, colocar edificio, entrenar (con `Loadout` opcional de diseñador),
  investigar, fabricar, equipar, estancia, formación, alternar arma (`ToggleWeaponCommand`),
  habilidad de héroe, habilidad de apoyo (`UseAbilityCommand`), punto de reunión, elegir habilidad
  de héroe (`ChooseHeroSkillCommand`), revivir héroe (`ReviveHeroCommand`), cancelar cola
  (`CancelQueueCommand`).
- **Economía:** madera (tala/carga/descarga), oro por mina/refinería/tamiz con plazas, alimento por
  granja/redil/oasis y caza (`hunt`), almacenamiento global con tope, mantenimiento y hambruna al
  10 %; construcción con auto-asignación; **talleres que exigen 1–2 trabajadores** (1,5× con dos);
  **reparación con coste en madera**, auto-reparación y auto-saqueo; **diseñador de unidad** con
  coste/tiempo variable y **stock limitado de botín** (`LootStock`) consumido al encolar/equipar;
  cola cancelable con reembolso de recursos y stock.
- **Combate y apoyo:** matriz de daño, armadura, estancias y formaciones, adquisición limitada por
  niebla (`VisibilityGrid`), veteranos de 3 rangos para guerreros; héroe con XP, niveles
  (umbrales 100/250/450/700), **elección de habilidades** de héroe y auras de mando, Arenga,
  revivir héroes con coste y `DefeatOnHeroDeath`; estados temporales (veneno, quemadura, ceguera,
  ralentización, rotura de armadura, buff de daño, regeneración); habilidades de apoyo: cura +
  pulso de visión, daño en área + estado, ceguera/quemadura, armadura/veneno y cura + invocación.
- **Misiones:** `MissionRuntime` evalúa objetivos `DestroyAll`, `ProtectBuilding`,
  `CollectResource`, `KillHero`, `SurviveTime`, `Escort`, `CaptureArea` (secuenciales mediante
  `Sequential`), dispara triggers (`time`, `areaEntered`, `unitKilled`, `buildingDestroyed`,
  `objectiveState`) con acciones (`spawnUnits`, `message`, `reward`, `addObjective`,
  `completeObjective`, `endMission`), otorga recompensas y decide victoria/derrota.
- **IA (`AiDirector`):** modo guionizado por defecto (ingresos por segundo, entrenamiento según
  composición, oleadas); perfiles de dificultad fácil/normal/difícil; **modo económico opcional**
  (`EconomicMode`) sin ingresos mágicos: entrena trabajadores, construye almacenes/granja/mina/
  cuartel, asigna trabajadores y recolecta. **Pendiente:** activar economía en misiones por
  defecto, IA militar adaptativa (F4-51) y validación de las 3 facciones (F4-53).

### 3.3 Presentación, HUD y experiencia

- **Cámara 2D cenital** (`CameraRig`): paneo WASD/flechas/botón central/minimapa, zoom anclado al
  cursor, límites del mapa, arranque centrado en la sede.
- **Mundo:** `ViewSync` sincroniza sprites de terreno por chunks, unidades, edificios, nodos
  (árbol/oro/caza), cadáveres, flechas, fauna de caza animada (`p_animal_*`) y escombros; oculta enemigos y nodos no visibles/explorados
  por niebla; volteo e inclinación/embestida procedural.
- **Niebla:** overlay en mundo y minimapa; estados desconocido/explorado/visible; adquisición,
  clic y selección de enemigos limitadas; pulsos de visión temporales.
- **HUD:** barra superior limpia (retrato de héroe, toggles de Ayuda y Audio, viento, pausa/velocidad 1x/2x/4x y recursos/población/oleada; las pantallas de campaña/opciones/wiki/idioma/registro/depuración ya no se mezclan ahí y quedan en pausa o teclas), objetivos con progreso/recompensas,
  notificaciones clicables con salto de cámara, minimapa con nodos/unidades/edificios/pings/
  marcadores de objetivo/puntos de ociosos, barra de grupos clicable, panel de selección con
  estadísticas/equipo de solo lectura/botón Reentrenar/progreso de reentrenamiento/colas cancelables, tarjeta de comandos contextual (construcción, órdenes,
  estancias/formaciones, arma, habilidad de héroe/apoyo, entrenar, investigar/fabricar, diseñador,
  elección de habilidad de héroe, revivir héroe), tooltips, ayuda F1, depuración F3, pausa,
  menú de misiones (`M`), menú de pausa (`Esc`), fin de misión.
- **Feedback:** marcadores de órdenes en mundo, pistas contextuales de cursor, pings de minimapa,
  barras de vida con Alt para todo lo visible, notificaciones posicionadas.
- **Trilingüe:** `Loc` es una fachada sobre `Alis.Extension.Language.Translator` con tablas
  `strings-{en,es,fr}.json` (1181 claves idénticas, inglés por defecto y reserva); botones
  `EN`/`ES`/`FR`, tecla `L` (ciclo inglés → español → francés) y variable `ALIS_RTS_LANG`; eventos
  guardan clave + argumentos y resuelven al leerse; todos los textos de datos/misión y los diálogos
  están en los tres idiomas. `LocTests` exige mismas claves, sin huecos y mismos marcadores de
  formato.
- **Interfaz clonada del original:** menú principal con perfil y barra lateral de botones; selector
  de facción con tres estandartes y medallones propios (Espartanos/Egipcios/Persas) previo al
  selector de campaña/misiones con lista, ilustración, relato desplazable y dificultad; pantalla de carga
  con cinemática sobre el mapa vivo (planos con cámara, subtítulos y voz EN/ES/FR) y prólogo de
  campaña; partida personalizada con los nueve mapas documentados, tres especiales desbloqueables y,
  en Debug, el campo de pruebas; opciones
  (vídeo/audio/juego/controles); cargar, créditos y sala multijugador; HUD con retrato de héroe,
  accesos rápidos, contadores de recursos, minimapa circular, panel de selección/equipo/cola,
  retratos de grupo y rejilla 4×3 de órdenes con iconos propios; diseñador inferior; pausa táctica,
  ayuda, registro F12, resultados y **Wiki/Enciclopedia** (7 capítulos, 193 entradas, F2, retratos
  y fichas completas EN/ES/FR). Arte procedural propio (460 BMP en `Assets/Sprites/UI/ui_*.bmp`, 244
  iconos 32×32, 204 retratos 96×96 y 3 estandartes de facción) y render de imágenes en `UiBatch`/`UiRenderer`. Detalle en
  `12-interfaz-original.md`.
- **Audio:** módulo reutilizable `Alis.Core.Audio` (`AudioMixer`, `AudioLibrary`, `AudioEngine`,
  `MusicDirector`) integrado con `GameAudio`/`AudioCatalog`: 10 pistas originales con música
  adaptativa (menú, campaña, carga por facción, calma/tensión/guerra, victoria/derrota), 3
  ambientes por misión, 70 SFX (interfaz, selección, órdenes, economía, construcción, combate,
  alertas), 83 voces formantes (16 de facción/héroe y 67 selecciones personalizadas), 123 narraciones de cinemática EN/ES/FR y sonidos de
  actividad visible (trabajo, martilleo,
  fuego en edificios dañados). Pestaña Audio con 5 volúmenes + 5 silencios + prueba de audio,
  tecla `N` y botón de altavoz en el HUD. Detalle en `13-audio.md`.
- **Perfil:** `ProfileStore` guarda idioma, última misión, misiones completadas, mejores
  estrellas por misión (`MissionBestStars`, con compatibilidad para perfiles antiguos), opciones de
  vídeo/juego y mezclador (`MasterVolume`, `MusicVolume`, `AmbienceVolume`, `SfxVolume`,
  `VoicesVolume`, `Muted` y silencios por categoría) en JSON de usuario; se actualiza al cambiar
  idioma/misión/opciones o ganar.
- **Física de juego (`Alis.Core.Physic`):** `Game/Sim/SimPhysics.cs` integra el módulo 4_Operation/Physic en la simulación determinista: mundo `WorldPhysic` sin gravedad, cuerpos dinámicos circulares con rotación fija para unidades, fixtures estáticos fusionados para terreno/agua/rocas y por edificio/nodo, categorías por dueño y reglas de naval/muros/puertas, raycasts para `IsLineWalkableFor`, consultas AABB para adquisición y auras, y sensor de separación suave (0,03 casillas/unidad/tick). El guardado reconstruye ambos mundos desde estado frío y conserva `SimHash`; detalle en `04-arquitectura-tecnica.md` §4.1.
- **Efectos, partículas y sombras:** `Alis.Core.Graphic.Effects` añade simulación determinista de partículas, sombras suaves y renderizado GL por lotes; `ViewSync`/`ParticleEffects` los usan para pasos, estelas, trabajo, impactos, áreas, humo/brasas, derrumbes, muertes, estados y habilidades sobre las hojas animadas. Detalle en `05-render-2d-y-assets.md` §7.1.
- **Animaciones:** `Sprite` del motor admite región UV (`SetSheetFrame`/`SetUvRect`) y el sample usa
  `AnimationLibrary`/`SpriteAnimationPlayer` + `ViewSync` para reproducir **165 hojas procedurales**
  67 unidades 6×30 (6 clips × 5 vistas canónicas; 8 direcciones con espejo) con celdas de 48/56/64 px (`idle`, `walk`, `attack`, `work`, `death`,
  `cast` completas), **16 hojas de overlay de equipo** `e_<id>_sheet.bmp` compuestas por `ViewSync` sobre las 14 unidades militares humanoides según el loadout (armas y escudos animados por pieza), **6 hojas 4×1 de fauna** `p_animal_<especie>_sheet.bmp` (64×48) animadas y orientadas por `Facing`, 70 edificios 4×8 (2 clips × 4 fachadas 2,5D) (`idle`/`active` con estandartes, antorchas, humo, forja,
  cultivos, oasis, flechas…), obra, árboles 48×56, oro 48×40, agua y flecha en hojas 4×1, y
  atlas `fx_world.bmp`
  4×24 con golpes, herramientas (`slash`, `thrust`, `chop`, `mine`, `hammer`, `hoe`, `bow`,
  `block`), impactos, polvo, humo, fuego, estados (`heal`, `poison`, `burn`, `stun`,
  `armor_break`, `aura`), fardos (`carry_*`), `stone`, `orb` y `wreck`. `ViewSync` elige clip por estado de simulacion,
  sincroniza efectos con el frame de impacto, anima muerte/casteo, adjunta estados/auras/humo/fuego
  a entidades y el HUD dibuja selección pulsante y destello de golpe. Detalle en `14-animaciones.md`.

## 4. Pruebas y verificación

- **561/561** pruebas xUnit del sample en `net8.0` y `net10.0` (incluye física de juego con `Alis.Core.Physic` validada por `SimPhysicsTests`, multijugador en red con sesiones WebSocket reales y lockstep de 4 jugadores, partículas/sombras, diálogos de campaña,
  glyphs franceses, localización trilingüe, validación de datos/misiones, JSON AOT-safe,
  aura/estadísticas/estados, niebla/entidades, HUD sin GL, selección, lobby, opciones, wiki y
  `PersistentStorageTests`; 93 casos nuevos sobre el desglose histórico de 199 y el pase de arte);
  el desglose histórico de 199 pruebas era:
  datos (12), localización (8), pathfinding (10), formaciones (8), IA (1), determinismo (3),
  diseñador (9), gestión (4), niebla (5), habilidades de héroe (3), apoyo/estados (5), revivir
  héroe (3), grupos de selección (4), triggers/misiones (5), catálogo de misiones (3), cola/
  feedback (3), perfil (4), economía (15), combate (24), cámara (10), UI (37), almacenes (3),
  mejoras (4), veteranía (2), IA economía/dificultad (2), órdenes (2), catálogo front-end (2),
  audio del sample (3), animaciones (5) — total 199. El módulo `Alis.Core.Audio` añade
  **693/693** pruebas (incluidas 10 de `AudioEngineTests` y 2 de `BrowserPlayerLoopSemanticsTests`), `Alis.Test` cubre UV/tinte/contraste de
  `Sprite` y **3 casos nuevos de `GraphicManagerViewportTests`** (métricas, redimensionado y
  fallback), `Alis.Core.Ecs.Test` queda en **3191/3191** y `Alis.Core.Graphic.Test` en
  **1583/2196** (613 omitidas por plataforma) con `WorldEffectsTests` en **9/9**.
- **Pase de arte (3 pruebas nuevas, total 322):** `ArtScaleTests` verifica la escala de las 67
  unidades, la huella exacta de los 70 edificios, la consistencia de las 165 hojas y los tamaños
  de props; capturas reales de `thermopylae`, `persia`, `egypt` y demo en `net10.0`.
- **Nuevas pruebas del pase técnico (40):** `ScreenLayoutTests` (28: 16:9, 4:3/ultrapanorámico, las 6 resoluciones soportadas y métricas irregulares,
  escala UI, letterbox, ida y vuelta de puntero y parseo de resoluciones), `GraphicsOptionsTests`
  (6: preajustes, ciclos, escala de texturas por recurso y resoluciones), `TextureQualityTests` (2:
  `Downscale` con alfa), `UiBatchTests.Transform`, 2 de `ParticlesAndShadowsTests` (calidad de
  sombras y agua) y 1 de perfiles (`custom`/`2560x1440`).
- **50 pruebas filtradas de motor** en `net8.0`: `KeyEventInfo`/`KeyModifiers`, `PointerState`,
  refresco de puntero, modificadores, overlay y orden/recorte de sprites.
- **Capturas reales:** `ALIS_RTS_SHOT` + `ALIS_RTS_DEMO` en `thermopylae`, `persia` y `egypt`
  (inglés, español y francés), más capturas de todas las pantallas con `ALIS_RTS_SCREEN=main|profile|campaign|
  loading|custom|options|load|credits|multiplayer|game|pause|designer` y de la pestaña Audio
  (`ALIS_RTS_OPTIONS_TAB=1`) en EN/ES/FR, revisadas sin excepciones; con audio activo se verificó la
  reproducción simultánea de música/ambiente y la limpieza de procesos al salir; `OpenGL error
  0x502` inicial es un aviso conocido del entorno macOS. `ALIS_RTS_NO_AUDIO=1` permite capturas
  sin audio.
- **Verificación AOT:** `dotnet publish -c Release -f net10.0 -r osx-arm64` con
  `RunAnalyzersDuringBuild=true` y `EnableAotAnalyzer=true` produce el binario nativo sin
  diagnósticos ALIS/IL; el binario `publish/Alis.Sample.Ancient.Wars.Sparta` arranca y genera una
  captura real (`ALIS_RTS_DEMO=1`, `ALIS_RTS_SHOT`).
- Comandos rápidos: ver `README.md` de `src/` y `07-plan-de-pruebas.md`.

## 5. Limitaciones conocidas hoy

El listado exhaustivo de brecha frente al original está en
[`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md). Resumen de lo que **no** existe aún:

- **Campañas largas:** la v1.0 incluye 12 misiones (4 por facción) en 12 mapas propios únicos y
  12 mapas personalizados; el original documenta 26 posiciones (9 Esparta, 8 Persia, 9 Egipto), de
  las que 13 tienen título identificado, por lo que faltan las posiciones restantes.
- **Guardado/carga de partida** (`F5-01`): sólo hay perfil de opciones/progreso.
- **Pantallas completas:** ya existen y son navegables (menú principal, perfil, campaña/misiones,
  carga, partida personalizada, opciones, cargar, créditos, multijugador en red, pausa, ayuda, F12,
  diseñador y resultados); faltan el guardado real de partidas (F5-01), remap de teclas (F5-07) y
  contenido de los nueve mapas personalizados sobre mapas propios (hoy reutilizan plantillas
  propias) y el estado de los tres mapas especiales desbloqueables ya implementados.
- **Catálogo fiel de facciones:** ya están Oráculo, Choza del sanador, Salón ritual, Altar/Santuario,
  Almacenes egipcios, mejoras Acrópolis→Palacio, Casa del Faraón→Palacio y reasignación de apoyos/
  clases; faltan aún parte de los edificios documentados (Gimnasio, Forja, Arena, Puerto, Establos;
  Armería, Hornos, Stud, Casa de guerra, Ballesta; Casa de armas, Cobertizo, Campamento de asalto,
  Taller de asedio, Astillero, Obelisco) y parte de tecnologías (ver doc 11).
- **Máquinas con tripulación y captura, monturas/animales, armas estacionarias, murallas/puertas/
  torres de muralla, trampas, escalas y naval:** implementados (incluidas murallas conectadas con
  esquinas, puertas abatibles y torres con guarnición y descargas); quedan variantes y pulido de
  balance documentados.
- **Héroes:** nivel máximo 6 y veteranos de 3 rangos ya implementados; faltan más habilidades por
  nivel y detalles documentados; Inaros es un héroe egipcio propio no confirmado en el original.
- **Economía/logística:** plazas de granja/tamiz corregidas, almacenes por raza, venta de botín
  (mitad de valor, individual o lotes de 5) y armas de dos manos implementados; falta el resto de
  logística documentada (transporte/carros si aplica, captura, etc.).
- **IA:** modo económico opcional de trabajadores y perfiles fácil/normal/difícil implementados;
  pendiente activar el modo económico por defecto en misiones nuevas e IA militar adaptativa.
- **Audio:** implementado (música adaptativa, ambientes, 70 SFX, 206 voces sintéticas y mezclador);
  faltan doblaje hablado de narración, más variantes musicales y sonidos específicos de sistemas
  futuros (clima, asedio/naval/monturas).
- **Animaciones:** implementadas por hojas de frames procedurales para todas las unidades,
  edificios, herramientas, props, agua, proyectiles y efectos; faltan animaciones para máquinas
  con tripulación, monturas y naval (aún no existen), tinte por shader (F4-91) y retratos animados
  en diálogos. **Clima/fuego propagado** siguen pendientes.
- **Pulido y release:** sin guardado, rendimiento/optimizaciones F4-92/93/F5-04, gestión de
  texturas, empaquetado, accesibilidad/remap completo ni editor/mods (F6-02…F6-04); el multijugador
  en red (`F6-01`) sí está implementado y probado con `Alis.Extension.Network`.

### Actualización de cierre (misma fecha)

Ya implementados desde la instantánea anterior: correcciones de plazas/apoyos/clases (F4-08/F4-33
y Paso 0), almacenes por raza (F4-07), mejoras y requisitos de edificios (F4-09), venta de botín y
armas a dos manos, veteranos de 3 rangos y héroes de nivel 6, IA económica opcional y perfiles de
dificultad (F4-52), patrulla/cola con Shift/F12 (F4-65). **Entrada de ratón corregida en macOS:**
`locationInWindow` se lee como `NSPoint`, se drena movimiento/rueda y se preservan los bordes de
botón/tecla; en el HUD los overlays bloquean clic derecho/minimapa y la ayuda se cierra con clic/Esc.
**Requisito AOT incorporado (D-16):** carga de datos/perfil sin reflexión, recursos vía
`assets.pack`, analizadores ALIS/AOT activos en el proyecto y publicación nativa verificada.
**Interfaz clonada (F4-63):** todas las pantallas y el HUD siguen el lenguaje visual original con
arte procedural propio y navegación completa. **Audio (F4-70…F4-72):** motor reutilizable en
`Alis.Core.Audio`, 289 WAV originales (166 base + 123 narraciones de cinemática), música adaptativa,
ambientes, SFX, voces, opciones de mezcla persistentes y subtítulos/cámara cinematográfica; validación AOT/nativa repetida con audio activo. **Animaciones (F4-81):** UV de
sprite en el motor, 165 hojas originales (unidades, equipos, fauna, edificios, obra, props, agua, flechas) y atlas
de 24 efectos, estados/auras adjuntos y efectos sincronizados con ataque/trabajo; validación AOT y
capturas en movimiento.
Total actualizado: **98 tareas hechas · 3 pendientes post-1.0**, **561/561 pruebas del sample** y **1151/1151 del módulo de red**; ver §0 y `15-lanzamiento-v1.md`. Lo que
sigue pendiente se lista en `11` §4 y en el backlog de `06`.

## 2026-12-26 — Modo de validación Debug con todas las características

- **`DebugValidation`** (`Game/Core/DebugValidation.cs`): 15 comprobaciones en compilación `Debug`
  que cubren catálogo de datos, 25 plantillas de misión, rosters de las 3 facciones, recompensas y
  mapas/unidades especiales, paridad de localización EN/ES/FR (1246 claves), enciclopedia (193
  entradas), mapas personalizados, campo de pruebas (72×56 con todos los edificios/unidades y
  desbloqueo total de tecnologías/equipos), determinismo (30 ticks con el mismo `SimHash`),
  roundtrip de guardado JSON + 10 ticks, catálogo de audio (289 clips y 5 buses), atajos,
  opciones gráficas, protocolo de red y cinemáticas/diálogos. En `Release` devuelve una lista
  vacía para no exponer contenido de pruebas.
- **Panel modal `F4` / botón `DEBUG` del menú principal** (`HudController.Debug.cs`): muestra
  resumen, lista de comprobaciones con tooltip técnico y acciones rápidas para ejecutar checks,
  desbloquear contenido + recursos, revelar el mapa, completar la campaña con 3 estrellas, iniciar
  el campo de pruebas, resolver victoria/derrota, abrir Opciones/Wiki/Partida
  personalizada/Cargar, alternar F3, ciclar calidad/FPS y cerrar. Bloquea ratón/teclado del mundo
  mientras está abierto y sustituye la pantalla subyacente para evitar texto/imágenes solapados.
- **Acciones y utilidades Debug:** `RtsGame.DebugApplyFullContent`, `DebugRevealMap`,
  `DebugCompleteCampaignProgress`, `DebugStartTestingGrounds`, `DebugFinishBattle(bool)` y
  `RunDebugValidation`; `SimWorld.RevealMapForTesting`/`ForceFinishForTesting` y
  `MissionRuntime.ForceFinishForTesting` bajo `#if DEBUG`. Variables
  `ALIS_RTS_DEBUG_PANEL=1` y `ALIS_RTS_DEBUG_VALIDATE=1` para abrir/ejecutar el panel al
  arrancar; captura real verificada del panel con 15/15 comprobaciones en verde.
- **Pruebas:** `test/Core/DebugValidationTests.cs` (4 casos) valida catálogo/resultados en
  Debug y vacío en Release, render del panel y acciones, cierre por scrim/botón principal y
  persistencia de la campaña completa; `DebugBuildTests`/`LocTests`/`TestingGroundsTests`
  siguen en verde. **563/563 pruebas** del sample en `Debug`/`Release` × `net8.0`/`net10.0`.

## 2026-12-26 — Personalización avanzada de partículas, sombras y luces

- **Pestaña Opciones → Efectos:** nueva sexta pestaña (`OptionsTab = 5`, visible también en
  partida) con **16 controles** aplicados en vivo:
  - **Partículas:** activar/desactivar, densidad (`0.25–2×`), tamaño (`0.5–2×`), duración
    (`0.5–2×`), velocidad (`0.5–2×`), opacidad (`0.2–1.5×`), presupuesto activo (`200–5000`,
    pasos de 100), influencia del viento (`0–2×`) y huellas/estelas.
  - **Sombras:** calidad (baja/media/alta), opacidad (`0.2–2×`), suavidad (`0.25–2×`), tamaño
    (`0.5–2×`) y dirección solar X/Y (`-1..1`) que desplaza la sombra proyectada.
  - **Luces:** activar/desactivar dinámicas, intensidad (`0.25–2.5×`), radio (`0.5–2×`),
    parpadeo (`0–2×`) y oscuridad nocturna (`0–2×`).
- **Motor (`ParticleSystem`)**: estilo global configurable (`Density`, `SizeScale`, `LifeScale`,
  `SpeedScale`, `OpacityScale`, `ActiveLimit`) con emisión fraccional determinista, límite activo
  además de la capacidad fija y alfa escalada; `ParticleEffects.SetStyle` y `ViewSync` propagan
  los valores del perfil (incluido el multiplicador de viento) sin limpiar partículas vivas.
- **Luces y clima:** `DrawDynamicLights` escala tamaño/alfa/pulso con intensidad, radio, parpadeo
  y noche; la capa nocturna y el multiplicador de oscuridad escalan juntos.
- **Perfiles:** las 16 opciones se serializan en JSON con compatibilidad hacia atrás, se
  normalizan a rangos válidos y los presets de calidad (`low`/`medium`/`high`) las configuran
  coherentemente; `ResetOptions` restaura los valores originales.
- **Pruebas:** `EffectsOptionsTests` (3: ajuste/límite/persistencia/reset, render completo de la
  pestaña, estilo de partículas/sombras en `ViewSync`), ampliación de `GraphicsOptionsTests`,
  `MultiProfileAndOptionsTests` y `WorldEffectsTests` (estilo y presupuesto del `ParticleSystem`);
  **568/568** pruebas del sample en `Debug`/`Release` × `net8.0`/`net10.0`, 10/10 en
  `WorldEffectsTests` y build `netstandard2.0` de `Alis.Core.Graphic` correcta.
