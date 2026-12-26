# 07 — Plan de pruebas

## 1. Estrategia

<p align="center"><img src="screenshoots/20_gameplay_unit_designer.png" alt="Diseñador de unidad cubierto por las pruebas de presentación." width="760"><br><sub>Diseñador de unidad cubierto por las pruebas de presentación.</sub></p>


<p align="center"><img src="screenshoots/13_gameplay_marching_army.png" alt="Ejército en marcha durante la partida automatizada de capturas." width="760"><br><sub>Ejército en marcha durante la partida automatizada de capturas.</sub></p>


| Nivel | Qué cubre | Dónde | Cuándo |
|---|---|---|---|
| **Unitarias de datos** | Carga de `gamedata.json` y de la misión, índices, validaciones (duplicados, referencias rotas, rangos, mapa, objetivos, IA). | `test/Data/GameDataTests.cs` | Siempre que cambian datos o validadores. |
| **Unitarias de simulación** | Cada sistema de `Game/Sim` y `Game/Ai` por separado, en mundos mínimos (`TestWorld.FlatMission`). | `test/Sim/*`, `test/Ai/*` | Con cada sistema nuevo o cambio de regla. |
| **Integración headless** | Varios sistemas juntos (recolectar → construir → entrenar → combatir → ganar/perder; misión real de 100 s con IA). | `test/Sim/*`, `test/Ai/AiDirectorTests.cs` | Con cada flujo de juego. |
| **Determinismo** | Replay de la misión real (3000 ticks con IA y comandos scriptados) comparando `SimHash`; secuencias RNG. | `test/Sim/DeterminismTests.cs` | Con cada cambio en la simulación. |
| **Presentación sin GL** | Cámara (`CameraRig`), UI inmediata (`UiBatch`/`BitmapFont`/vértices de `UiRenderer`). | `test/Presentation/*`, `test/Ui/*` | Con cada cambio de cámara o HUD. |
| **Localización** | Claves EN=ES=FR sin vacíos y con los mismos marcadores `{n}`, resolución en inglés/por defecto, cambio en caliente, fallback de clave y de traducción, textos trilingües de datos/misión y diálogos de campaña. | `test/Localization/LocTests.cs`, `test/Missions/CampaignDialogueTests.cs`, módulos Translator/Dialogue | Con cada texto, clave o dato nuevo. |
| **Motor (Fase 0)** | `PointerState`, refresco del puntero en `GraphicManager`, orden por `Depth`, `WriteBmp`, culling de `Sprite`. | `2_Application/Alis/test/...` | Con cada cambio en el motor. |
| **Visual / manual automatizada** | Arranque real, captura de fotogramas con `ALIS_RTS_SHOT` y demo con `ALIS_RTS_DEMO`; revisión de capturas. | `src/` + variables de entorno | Al cerrar cada hito. |
| **AOT y analizadores** | Cero diagnósticos `ALIS001`–`ALIS010` y `IL` de .NET con `RunAnalyzersDuringBuild=true` y `EnableAotAnalyzer=true`; `dotnet publish -c Release -f net10.0 -r <rid>` y arranque del binario nativo con captura. | `src/Alis.Sample.Ancient.Wars.Sparta.csproj` + comando `publish` | Cada cambio de datos, entrada/salida o release. |
| **Web (browser-wasm)** | `GlWebGLModeTests` (5, adaptación GLSL ES 3.00), `BrowserPlayerLoopSemanticsTests` (2, limpieza de voces) y `PersistentStorageTests` (3, rama de escritorio); humo en Chrome headless del bundle `AppBundle/` (WebGL2, canvas ajustado al viewport con DPR 1×/2× y resize en vivo, clics escalados, input, audio, `localStorage`, `F5` y wiki) en 900×600, 1920×1080 y 1280×720. | `4_Operation/Graphic/test`, `4_Operation/Audio/test`, `test/Persistence`, `src/web/` | Cada cambio de plataforma, audio, persistencia o release web. |
| **Rendimiento** | Escenarios headless de muchas unidades (tiempo por tick) y FPS en ejecución real. | `test/` (por crear `PerformanceTests`) + F3 | Fases 4–5 (presupuesto en `04-arquitectura-tecnica.md` §8). |

Convenciones (según `docs/testing-conventions.md` del repositorio): xUnit, nombres
`Should<Resultado>When<Condición>`, `[Theory]`/`[InlineData]` para fronteras, un comportamiento por
prueba, sin `Thread.Sleep`/`DateTime.Now`, tiempo y azar inyectados (tick fijo y `Rng` con semilla).
Las pruebas viven en `test/` (fuera de `src/`), que el `.csproj` del juego excluye de la compilación.

## 2. Catálogo actual — 561 pruebas del sample (net8.0 y net10.0) + 1151 del módulo de red

| Archivo | Casos | Qué cubre |
|---|---|---|
| `test/Localization/LocTests.cs` | 9 | Mismas claves EN/ES/FR sin valores vacíos y mismos marcadores `{n}`; cambio de idioma (EN/ES/FR) y formato de argumentos; clave desconocida (`!clave`) y código de idioma desconocido → inglés; `Toggle` EN→ES→FR→EN; `LocalizedText` con fallback y `FromKey`; `AlertEvent` resuelve al leerse; datos y 12 misiones con texto en los tres idiomas. |
| `test/Missions/CampaignDialogueTests.cs` | 5 | Historias de campaña y escaramuza cargadas, resolución de hablante/texto/opciones en EN/ES/FR, avance por `NextDialogId` hasta `end`, validación de opciones y cancelación. |
| `test/Sim/UnitDesignerTests.cs` | 10 | Coste/tiempo variable por loadout, recargo de piezas investigadas, stock de botín, consumo al encolar/equipar, reentrenamiento inválido/atómico, validación y spawn con el loadout diseñado. |
| `test/Sim/RetrainingTests.cs` | 4 | Reentrenamiento con coste/tiempo, bloqueo de órdenes y combate, ataque/muerte durante el entrenamiento, planificación de coste/stock para grupos (`PlanRetrain`) y roundtrip de guardado con `SimHash` idéntico. |
| `test/Presentation/AnimalArtTests.cs` | 1 | Los 6 sprites base 64×48 y las hojas 4×1 de fauna son únicos y tienen píxeles visibles; escalas y velocidades de huida coherentes. |
| `test/Presentation/EquipmentVisualTests.cs` | 5 | Iconos 32×32 únicos por equipo y su uso en la wiki, **iconos únicos de tecnología con su entrada de wiki**, **previews de entrenamiento y retratos de carga únicos por unidad con sus armas**, hojas de animación 6×30 únicas por arma/escudo y las 14 unidades militares humanoides con overlays de loadout. |
| `test/Sim/AnimalEcologyTests.cs` | 5 | Ecosistema→especies nativas por misión, paseo determinista dentro del territorio ampliado con celda sincronizada, caza de animales que huyen, roundtrip de guardado con `SimHash` y paseo visible de la fauna en campaña (`CampaignAnimalsShouldRoamVisiblyAcrossTheMap`). |
| `test/Sim/ManagementTests.cs` | 4 | Talleres con trabajadores (1×/1,5×), reparación con madera, auto-reparación y caza con depósito de alimento. |
| `test/Sim/TorchSiegeTests.cs` | 5 | Toda unidad que ataca un muro de madera, muro de piedra o edificio lanza una antorcha (`AttackEvent.Torch`), el fuego lo deteriora gradualmente sin reparación, el trabajador que repara sofoca las llamas y restaura salud, y el estado ardiente sobrevive al roundtrip de guardado con `SimHash` idéntico. |
| `test/Sim/UnlockProgressionTests.cs` | 4 | Las construcciones se desbloquean solo al completar el edificio prerrequisito o investigar la tecnología exigida; las cadenas de muros, mejoras (`palace`, `sanctuary`, `palace_of_the_pharaoh`) y tecnologías funcionan; la colocación bloqueada emite `place.requires_tech`; cada facción empieza con un subconjunto básico. |
| `test/Sim/FogOfWarTests.cs` | 5 | Visión propia, celdas exploradas recordadas, ocultación de enemigos, adquisición condicionada, límites de rejilla. |
| `test/Sim/HeroSkillTests.cs` | 3 | Elección de habilidades al subir nivel, efectos permanentes, aura de mando y validación de datos. |
| `test/Sim/SupportAbilityTests.cs` | 5 | Sanador (cura/pulso de visión), daño en área + quemadura, ceguera/veneno/rotura de armadura, cura+invocación y estados/ralentización. |
| `test/Sim/ReviveHeroTests.cs` | 3 | Caída del héroe, revivir con coste en edificio principal, rechazos y derrota al morir el héroe. |
| `test/Presentation/SelectionGroupsTests.cs` | 4 | Grupos Ctrl+1-9, selección aditiva, poda de muertos/enemigos, alternar con Mayús. |
| `test/Sim/MissionTriggerTests.cs` | 5 | Triggers por tiempo/área/bajas/estado, acciones (spawn, mensaje, recompensa, añadir objetivo, fin), objetivos SurviveTime/CaptureArea/Escort/KillHero secuenciales y validación. |
| `test/Missions/MapPreviewTests.cs` | 2 | La vista previa de escaramuza coincide con el mapa generado (terreno, recursos y bases) en todos los mapas personalizados (incluido el campo de pruebas solo Debug), y añade bases deterministas al cambiar el número de rivales. |
| `test/Missions/TestingGroundsTests.cs` | 5 | El campo de pruebas solo aparece y carga en Debug (en Release se oculta y cae a la plantilla normal); cada facción recibe todos sus edificios, unidades y opciones, con naves en agua y tripulación completa; el modo libre sin oponentes es determinista y el mapa admite hasta 8 plazas. |
| `test/Missions/SkirmishStartingForcesTests.cs` | 4 | Cada facción empieza en Partida personalizada con un caballo con jinete, su montura especial con jinetes y conductor, y una máquina de asedio tripulada; todas las plazas multijugador reciben el grupo de exhibición de su facción. |
| `test/Missions/SkirmishGoldDistributionTests.cs` | 2 | Cada base de cada mapa personalizado recibe un yacimiento de oro cercano y sin solapes, y la IA económica construye su mina en un depósito más cercano a su base que a la del jugador. |
| `test/Missions/MapLayoutTests.cs` | 3 | Los 12 mapas de campaña, los 12 personalizados/especiales públicos y el campo de pruebas solo Debug tienen dimensiones mínimas por capacidad, `mapId`/rejilla únicos, suficientes nodos de madera/oro/caza y terreno variado; los 748 chunks 256×256 (685 en Release) existen en `assets.pack` para los 25 `mapId` (24 en Release) y las bases opuestas quedan conectadas por tierra transitable en todos los mapas (vados y calzadas incluidos). |
| `test/Missions/MissionCatalogTests.cs` | 5 | Las 12 misiones cargan, validan y fortifican sus bases enemigas con murallas, puerta y trampas; rosters jugables de las 3 facciones (obreros, héroes, apoyo, talleres y plazas); escaramuzas fortificadas hasta capacidad máxima de mapa. |
| `test/Sim/QueueAndFeedbackTests.cs` | 3 | Cancelación de cola con reembolso de recursos y stock, y alertas con posición para minimapa. |
| `test/Persistence/ProfileStoreTests.cs` | 4 | Roundtrip JSON del perfil (nombre, idioma, dificultad, 5 volúmenes + silencios, brillo, cámara, calidad, barras, `FpsLimit`, `MissionBestStars`), perfil heredado sin campos de mezcla (completadas → 1 estrella), fallback ante archivo ausente/corrupto y normalización de estrellas/FPS. |
| `test/Audio/GameAudioTests.cs` | 4 | Catálogo de 289 clips (10 música en bucle, 3 ambientes, 70 SFX, 206 voces = 83 cues de unidad + 123 narraciones de cinemática, recursos únicos y helpers de misión/facción); fachada `GameAudio` (perfil→mezclador, cambio de estado musical con solape, ambiente, silencios, voces, narración `PlayNarration`/`StopNarration` y parada); 67 voces `voice.unit.<id>` únicas y cortas (0,08–0,5 s), emparejadas con `gamedata.json`, y `PlayUnitSelectVoice` con intervalo global de 2,4 s y silencio durante narración; modo desactivado (`ALIS_RTS_NO_AUDIO`). |
| `test/Missions/CinematicTests.cs` | 4 | Catálogo de cinemáticas (3 campañas, 12 misiones y escaramuza, líneas únicas, 3 idiomas con subtítulo y WAV de voz presentes en `assets.pack`), reproducción/prólogo/localización/avance automático/omisión, anclas semánticas e interpolación de cámara, y helpers de revelado de subtítulo y fundido. |
| `test/Presentation/AnimationTests.cs` | 9 | Nombres de hojas `u_*`/`b_*_sheet.bmp`, clips de unidad 6×30 (5 vistas canónicas × 8 direcciones con espejo), edificios 4×8 (2 clips × 4 fachadas 2,5D), fortificaciones 4×32 (16 máscaras de vecinos × 2 estados), props/agua/flecha/obra, atlas de 24 efectos y lógica de `SpriteAnimationPlayer` (bucle, fin en one-shot, avance por dt, UV de frame y `ReplaceClip`); reutilización en caché de nombres de hoja y clips. |
| `test/Sim/FortificationsTests.cs` | 5 | Máscaras de conexión de murallas (rectos, esquinas, cruces, aislados, sin conectar enemigos); puertas abiertas/cerradas en pathfinding, física, `ToggleGateCommand` y guardado; torres solo sobre muralla propia completada con sustitución del tramo; guarnición que oculta/inmoviliza unidades, dispara descargas, libera y sobrevive guardado determinista; destrucción de torre con liberación de guarnición. |
| `test/Sim/StorageTests.cs` | 3 | Capacidades de almacenamiento por recurso/raza, almacenes separados y selección de punto de descarga por recurso. |
| `test/Sim/UpgradeTests.cs` | 4 | Mejora Acrópolis→Palacio con coste/tiempo/identidad de objetivos, requisitos de edificio, aura Altar→Santuario y Casa del Faraón→Palacio. |
| `test/Ai/AiEconomyAndDifficultyTests.cs` | 2 | Perfiles de dificultad (ingresos/retardo de oleada) y modo económico con trabajadores reales sin ingresos mágicos. |
| `test/Sim/VeterancyTests.cs` | 2 | Héroes a nivel 6 sin elecciones atascadas y veteranos de 3 rangos para guerreros. |
| `test/Sim/OrdersTests.cs` | 3 | Patrulla ida/vuelta, destinos encolados con Shift y movimiento orientado con giro al llegar y roundtrip de guardado. |
| `test/Data/GameDataTests.cs` | 12 | Carga por defecto (3 facciones, 16 equipos, 14 tecnologías, 70 edificios, 67 unidades), resolución por id inglés de definiciones clave, referencias coherentes, edificios construibles por facción, misión embebida válida (56×40, 22 árboles, 7 yacimientos de oro, 9 nodos de caza, 3 objetivos), misión rota detectada, duplicados, unidad desconocida, arma inválida (daño/tipo), tecnología sin efecto, coste negativo. |
| `test/Persistence/ProfileStoreTests.cs` + `LocTests` + `GameDataTests` | — | Cubren implícitamente la carga AOT-safe con el JSON de ALIS (`Alis.Core.Aspect.Data.Json`) y `AssetRegistry` (datos, misiones, strings y perfil). |
| `test/Ai/PathfinderTests.cs` | 10 | Ruta recta, rodeo sin cortar esquinas ni pisar bloqueos, meta inalcanzable, snapping de meta y de inicio bloqueados, misma celda → lista vacía, diagonal entre dos bloqueos prohibida, presupuesto de peticiones por llamada, duplicados/cancelación, reset. |
| `test/Ai/FormationTests.cs` | 11 | Formación libre (todos al destino), unidad única en cualquier formación, línea (separación lateral), columna (detrás del destino), envoltura a segunda fila con >8, grupo vacío/nulo, orden mixto por rangos (melee/animales, distancia, asedio, ilotas) en línea y columna, y orientación explícita de la línea. |
| `test/Ai/AiDirectorTests.cs` | 1 | Misión real en headless: la IA entrena refuerzos, lanza al menos una oleada en 100 s, emite `WaveEvent` y alerta, y sus unidades salen del campamento hacia la Acrópolis. |
| `test/Sim/EconomyTests.cs` | 15 | Tala y depósito de madera, agotamiento de árbol y liberación de celda, granja solo produce con trabajador dentro, mina solo sobre yacimiento y produce con trabajador, límite de plazas, rechazo de colocación (solape, agua, fuera de mapa, recursos) sin cobrar, entrenamiento con coste/población/evento, tope de población, héroe único, investigación→fabricación→equipo (incluidas restricciones de arco/escudo y equipo no disponible), arqueros solo con arco disponible, efectos de tecnologías (recolección, armadura), hambruna hasta el 10 %, mantenimiento de alimento, botín de cadáver y auto-saqueo. |
| `test/Sim/CombatTests.cs` | 24 | Matriz de daño completa (9 cases), daño con armadura/escudo/tecnología, tope de armadura y daño mínimo, mantener posición no persigue, agresiva persigue, defensiva vuelve a su ancla, pasiva no inicia pero contraataca, arquero ataca a distancia sin moverse, elección de arma secundaria por alcance, XP y subida de nivel del héroe, Arenga (radio, multiplicador, recarga, caducidad), aura del flautista, daño de asedio del ariete frente a hoplita, victoria al destruir el Tachara, derrota al perder la Acrópolis. |
| `test/Sim/DeterminismTests.cs` | 3 | Replay de 3000 ticks de la misión real con comandos y IA → hashes iguales cada 300 ticks; comandos distintos → hashes distintos; RNG con semillas distintas. |
| `test/Presentation/FrontEndCatalogTests.cs` | 2 | Campañas→misiones, orden de facciones y estandartes, nueve mapas documentados + tres especiales bloqueados sin campaña + campo de pruebas solo Debug y ciclo de dificultad. |
| `test/Presentation/ParticlesAndShadowsTests.cs` | 7 | Emisores de partículas (polvo, trabajo, impactos, áreas, derrumbe, estados, habilidades, pasos), determinismo con semilla, colas de sombras/partículas de `ViewSync`, desactivación de partículas conservando sombras, calidad de sombras (`low`/`medium`/`high`) y reflejos/refracción del agua (ocultación y vaivén). |
| `test/Persistence/MultiProfileAndOptionsTests.cs` | 4 | Roundtrip y normalización de las opciones ampliadas de vídeo/red/cámara (incluido `Windowed`), resolución `2560x1440` y calidad `custom`, y creación, listado, cambio y borrado de perfiles locales conservando progreso. |
| `test/Presentation/ScreenLayoutTests.cs` | 28 | Lienzo 16:9/4:3/ultrapanorámico, mínimos legibles con escala UI, letterbox de front-end, conversión de puntero ida y vuelta, las 6 resoluciones soportadas, métricas irregulares (ultra-ancho, 800×600, 640×360) y parseo estricto de resoluciones. |
| `test/Presentation/GraphicsOptionsTests.cs` | 7 | Preajustes `high`/`medium`/`low` sobre sombras, agua, luces, huellas, partículas y texturas; ciclos de calidad y resolución; escala de texturas por recurso (terreno/agua, actor, objeto); límites FPS 30/60/120, normalización y ciclo con envoltura. |
| `test/Ui/TextureQualityTests.cs` | 2 | `TextureUploader.Downscale` con promedio ponderado por alfa y casos sin reducción/nulos. |
| `test/Presentation/ArtScaleTests.cs` | 4 | Cada una de las 67 unidades tiene sprite base ≥48 px y hoja 6×30 (6 clips × 5 vistas canónicas) con celdas de su tamaño; elefante de guerra, caballo, trirreme, carro de batalla (72×56), ariete (64×48) y camello mantienen su escala relativa; los 70 edificios ocupan exactamente su huella (32/64/96/128 px) con 58 hojas 4×8 (2 clips × 4 fachadas 2,5D) y 12 hojas de fortificación 4×32 (16 máscaras × 2 estados) coherentes; props refinados (`p_tree` 48×56, `p_gold`/`p_hunt` 48×40, `p_construction` 64×64, `p_arrow` 16×6) y hojas ambientales coincidentes; las vistas direccionales, fachadas 2,5D, máscaras de muro y puerta abierta/cerrada tienen píxeles distintos. |
| `test/Persistence/SaveMetadataUiTests.cs` | 1 | Nombre de guardado y facciones por oponente en metadatos/ranuras, reconstrucción de la escaramuza guardada. |
| `test/Presentation/LocalLobbyTests.cs` | 4 | Sala anfitriona con plazas IA hasta capacidad 4, ciclos de raza/color/equipo/mapa; invitados, snapshots `LobbyRoomState`, índice local por id, equipos, estado Listo, chat, recorte y límites de capacidad. |
| `test/Sim/TransferResourcesTests.cs` | 2 | Transferencia válida de oro/madera/comida entre jugadores y rechazo seguro de transferencias inválidas o sin recursos. |
| `test/Ui/TextInputBufferTests.cs` | 3 | Edición por teclado (letras, dígitos, espacio, borrar/retroceso), Mayús, límite de longitud, espacios iniciales y puntuación `:`, `/`, `?`, `+`, `=`, `;` para direcciones WebSocket. |
| `test/Missions/CampaignStarsTests.cs` | 7 | `MissionStars` (0/1/2/3 estrellas, `ProtectBuilding` superviviente, evento de fin), desbloqueo secuencial con ≥1 estrella, mapa/unidad especial al completar campaña, unidades únicas con 3 estrellas en todas las misiones, 3 plantillas especiales + 9 personalizadas públicas (+1 de pruebas solo Debug) y 12 mapas personalizados públicos distintos (13 en Debug), bloqueo de unidades en `SimWorld`, guardado de desbloqueos y `SimHash`. |
| `test/Missions/CampaignTests.cs` (ampliado) | 10 | Misiones de 1–4 humanos y hasta 8 asientos (humanos + IA) sobre los 12 mapas personalizados públicos (13 en Debug), 12 layouts de campaña únicos y mapas más grandes, objetivos ProtectBuilding/DestroyAll/SurviveTime por equipos, bases/cuarteles y simulaciones deterministas; validación de argumentos. |
| `test/Multiplayer/NetworkProtocolTests.cs` | 4 | Roundtrip AOT-safe de solicitudes, estados de sala, resúmenes, acciones, chat, errores y configuración de partida; los 35 comandos `SimCommand` (incluidos `Loadout`, `ToggleGateCommand` y `GarrisonCommand`), entradas malformadas/desconocidas y `NetworkSerializer`. |
| `test/Multiplayer/NetworkAddressTests.cs` | 10 | Formas válidas (`host:puerto`, `ws`, `wss`, `http(s)`) y rechazo de vacíos, esquemas no soportados, hosts/URLs y puertos inválidos. |
| `test/Multiplayer/NetworkMultiplayerSessionTests.cs` | 3 | Loopback real con 4 jugadores: sondeo, unión, quinto jugador rechazado, mutaciones propias de invitado, Listo, chat, inicio de partida, capacidad de mapa 2, desconexión/reingreso y errores de sondeo/unión. |
| `test/Multiplayer/NetworkLockstepMatchTests.cs` | 1 | Cuatro mundos deterministas reales por WebSocket: comandos de cada dueño, hashes `SimHash` idénticos, chat Todos/Aliados, salida de invitado y continuación del lockstep. |
| `test/Multiplayer/NetworkSessionRobustnessTests.cs` | 1 | Peticiones de unión inválidas/duplicadas/fuera de sesión, acciones suplantadas o desconocidas, chat malformado/vacío y clientes sin unir bloqueados. |
| `test/Multiplayer/NetworkSessionBranchTests.cs` | 1 | Guardas de `AttachMatchWorld`/avance/turnos, dueño local validado, mensajes de invitado malformados/duplicados/antiguos y chat de remitente desconocido. |
| `test/Presentation/WikiCatalogTests.cs` | 4 | Cobertura de los 7 capítulos y 193 entradas (67/70/14/16/3/12/11), textos sin claves sin resolver, descripciones/estadísticas/habilidades/objetivos/IA, cambio EN/ES/FR e iconos/retratos existentes (unidades, edificios, tecnologías y equipos con sus iconos personalizados). |
| `test/Ui/ImageLoadingTests.cs` | 2 | Lectura BMP desde `pixelDataOffset` sin desplazamiento por fila, y carga de los iconos `guide`/`keys`/`tech`/`faction` desde `assets.pack`. |
| `test/Presentation/CameraRigTests.cs` | 10 | Roundtrip pantalla↔simulación, límites al hacer paneo, centrado cuando el mapa cabe, zoom anclado al cursor, límites de zoom, resize a nueva misión, tamaño visible frente a zoom. |
| `test/Ui/UiBatchTests.cs` | 39 | `UiBatch` (rects inválidos, paneles con borde, líneas, textos, limpieza), `Scale`/`Transform` (escala y traslación de todos los comandos), `BitmapFont` (medidas, atlas 128×126, glifos conocidos/desconocidos y glifos franceses `àâèêëîïôùûÿœŒ’°`), `UiRenderer.BuildVertexData` (vértices de rect, línea, texto con sombra/alineación/multilínea) y comandos de imagen en capas. |

### Ampliación de cobertura del sample (2026-12-21)

Se añadieron **93 casos** (74 métodos, incluidas teorías) en 13 archivos nuevos y 2 suites existentes para cubrir ramas de error,
fronteras y estados sin renderizado:

| Archivo | Qué cubre |
|---|---|
| `test/Core/JsonReadTests.cs` | Helpers JSON AOT-safe: búsqueda exacta/case-insensitive y rechazo de no-objetos, lectura de string/bool/int/float con fallback, listas de strings, valores localizados, comentarios/fin de coma y enumeración de propiedades. |
| `test/Core/DebugValidationTests.cs` | 4 | Panel de validación Debug: 15 comprobaciones (datos, 25 misiones, facciones, recompensas, localización 1246 claves, wiki, mapas, campo de pruebas, determinismo, guardado, audio, entradas, gráficos, red y cinemáticas) en verde solo en Debug, render de panel y acciones rápidas, cierre por scrim y persistencia de campaña completa. |
| `test/Data/GameDataValidationTests.cs` | Validación de `GameDatabase` y misiones: facciones/equipo/tecnologías, edificios, unidades, mapa/nodos/jugadores/inicio (incluidos barcos solo en agua y unidades terrestres en tierra), objetivos, triggers/clima/IA y edificios de IA; consultas con fallback y errores. |
| `test/Persistence/PersistenceEdgeTests.cs` | Fronteras de `PersistentStorage` (operaciones vacías y patrones comodín), `ProfileStore` (campos ausentes/heredados) y `SaveStore` (plazas libres, metadatos cacheados/corruptos, versiones inválidas y reconstrucción de escaramuza). |
| `test/Presentation/LocalLobbyEdgeTests.cs` | 1 | Color/facción de respaldo del cuarto humano, capacidades de mapa 2/8, transiciones crear/browser y reset de sala. |
| `test/Presentation/RtsGameStateTests.cs` | Órdenes de tripulación/desembarque desde la selección, **columnas responsivas sin solape para objetivos/consejos/registro de eventos (consejo visible junto al registro) y pausa sin cambio rápido de misión (19 acciones remapeables)**, **validación de colocación de torre sobre muralla, botón de puerta abierta/cerrada, guarnición/liberación de torre y render de su tarjeta de comandos**, **cursor contextual solo para acciones de ilotas en mundo (flecha por defecto en HUD, menús y UI)**, **confirmaciones modales con panel opaco y scrim a pantalla completa**, **rejillas de entrenamiento/investigación con previews `unit_<id>` e iconos `tech_<id>`**, **previsualización orientable de formación con clic derecho y pips de plazas ocupadas/libres sobre portadores**, **actitud aplicada a toda la selección mixta**, y barra superior reducida a ayuda/audio, paleta de construcción con iconos únicos que se actualiza al desbloquear edificios, vista previa táctica detallada a escala (terreno texturizado, rejilla de chunks, reglas, barra de escala, iconos y bases) que se actualiza al cambiar mapa/rivales, **campo de pruebas solo Debug con etiqueta/nota y selección de las tres facciones**, **menú principal con placa de título opaca bajo la franja y tooltip opaco acotado**, **overlays sin solape con objetivos y tutorial oculto**, navegación headless de menús, estrellas de campaña/mapas especiales y reinicio de progreso con confirmación, selector de facción previo a campaña y retorno seguro, **diálogos modales de confirmación** para salir/abandonar/reiniciar/cambiar misión/cargar/sobrescribir/borrar/progreso y sala, **Opciones en partida sin resolución/modo de pantalla/Red y Reset conservando ventana**, **límite de FPS 30/60/120 en Opciones → Vídeo aplicado en vivo a `GraphicSetting.TargetFrames` y persistido**, escaramuza (capacidades 2–8, ciclos de rivales IA/plazas abiertas y equipos 1–4), créditos/carga, pestañas y opciones (volúmenes, vídeo, calidad, modo de pantalla con persistencia de `Windowed`, límite de FPS, red, teclas, reset persistido), salas reales anfitrión/invitado por loopback (crear/unirse/Listo/chat/salida), validación de direcciones, desconexión y wiki con enlaces/historial. |
| `test/Presentation/SelectionStateTests.cs` | Selección simple/aditiva/alterna, limpieza y poda de muertos, filtrado por propietario/rol y edificios destruidos. |
| `test/Presentation/UiThemeAndHudTests.cs` | Carga/caché de arte UI y rechazo de recursos ausentes, mapeo de iconos de cursor contextual (`axe`, `hunt`, `attack`, `repair`, `build`, `move`, `mount`, `embark`, `worker`) y arte del puntero, iconos únicos de los 60 edificios construibles (`ui_i_b_<id>.bmp`), cola de paneles/botones/iconos/barras/retratos/estrellas pixel-art de experiencia (`ExperienceStars_ShouldUseHeroLevelsVeteranRanksAndDrawYellowPixelStars`), `UiTheme.FitText` con truncado por ancho/escala, temporizadores/minimapa del HUD, nombres cortos de edificios, **partido de palabras largas en `Wrap`, **paleta y paneles opacos con alfa 255**, **iconos de edificio en la wiki** y ajuste de líneas/enlaces de la wiki. |
| `test/Presentation/LargeMapStreamingTests.cs` | 2 | Sobre un mapa de 160×112 comprueba que `ViewSync` solo activa chunks/costas/unidades/nodos cercanos a la cámara, que la lógica del mapa completo y las órdenes siguen activas fuera de pantalla, que la costa se activa al desplazar la vista y que la caché de texturas retiradas de chunks permanece acotada (`MaxInactiveTerrainTextures`). |
| `test/Presentation/ViewSyncEventsTests.cs` | Traducción determinista de eventos de simulación a efectos, proyectiles, casteos, estados y muertes; escala de animación, tamaño y sombra de portadores según ocupación. |
| `test/Sim/MapGridAndVisibilityTests.cs` | `MapGrid` (filas mal formadas, terreno/ocupación, celdas/centros, celda libre más cercana y colocación), `VisibilityGrid` (revelar/limpiar/restaurar) y `SimPhysics` (cuerpos dinámicos, consulta AABB, limpieza de resultados y sincronización de posiciones externas). |
| `test/Sim/SimPhysicsTests.cs` | 4 | Raycasts filtrados de muros/puertas/cruce de muros, dominio agua-tierra para barcos/unidades terrestres, separación suave por sensor y sincronización de colisionadores de nodos/edificios. |
| `test/Sim/SimModelHelpersTests.cs` | `SimMath` (distancias, clamp, movimiento, normalización/rotación y triángulo de daño), `Rng` determinista con estado, `Loadout` (normalización/formato), `UnitTrainPlan` y reglas/consultas de estados. |
| `test/Sim/SimWorldAuraAndStatsTests.cs` | Aura más fuerte independiente del orden, aura de guardia con escuderos aliados, elección de arma por alcance, multiplicadores de daño a distancia/asedio/fuego y validación de loadout/diseñador. |
| `test/Sim/SimWorldQueryEdgeTests.cs` | Contadores con claves mal formadas, visibilidad aliada/explorada/edificios/unidades embarcadas, resolución de entidades, recursos con topes, almacenes, afiliación y fabricación/equipo. |
| `test/Sim/SimWorldStatusEffectsTests.cs` | Aplicación/renovación/evento de estados, daño/curación/caducidad, pulso de visión temporal, aura curativa de edificio y ralentización enemiga por radio. |

Defectos de producción corregidos al añadir estas pruebas: la selección de aura más fuerte ya no se
pierde cuando un aura aliada más débil con radio mayor aparece antes en la lista; `LocalLobby.SetLocalName`
calcula el índice antes de cambiar el nombre local; `GameDatabase.Try*` rechaza ids nulos/vacíos;
`PersistentStorage.GetFiles` normaliza patrones nulos/vacíos; y los contadores de `SimWorld` ignoran
claves mal formadas sin lanzar excepción. Suites ejecutadas: **561/561** en `net8.0` y `net10.0`,
Debug y Release.

### Pruebas de motor añadidas en la Fase 0

| Archivo | Qué cubre |
|---|---|
| `2_Application/Alis/test/Core/Ecs/Systems/Input/PointerStateTests.cs` | Deltas, flancos de pulsado/soltado, rueda, coordenadas normalizadas, helpers de botones, reset. |
| `2_Application/Alis/test/.../Graphic/GraphicManagerPointerTests.cs` | `UpdatePointerState` con plataforma falsa: posición, botones, rueda, viewport, movimiento y flancos entre frames, caso sin plataforma. |
| `2_Application/Alis/test/.../Graphic/GraphicManagerOverlaySupportTests.cs` | Orden estable por `Sprite.Depth` (incluidos empates y casos límite) y escritura de BMP válido con RGBA→BGRA. |
| `2_Application/Alis/test/.../Render/SpriteCoverageTest.cs` y `SpriteEnhancedCoverageTests.cs` (actualizados) | Culling con el semiextenso correcto. |
| `2_Application/Alis/test/.../Graphic/GraphicManagerViewportTests.cs` | Métricas de ventana/framebuffer y `ViewportChangeSerial`, `ResizeWindow` con plataforma falsa, clamp de tamaños y fallback al `WindowSize` configurado; `SpriteGlCoverageTests`/`SpriteIsSpriteVisibleTest` actualizados al tinte/contraste y a la resolución efectiva de cámara. |

También existen pruebas de la UI en el proyecto del sample (`test/Ui/UiBatchTests.cs`, 39 casos)
porque el overlay forma parte del contrato que usa el juego.

Estado de ejecución: **561/561 en verde** en `net8.0` y `net10.0` para el sample y
**4681/4681** en `Alis.Core.Physic` (net8.0); `Alis.Test`
**1010/1014** (4 omitidas), `Alis.Core.Ecs.Test` **3191/3191**, `Alis.Core.Graphic.Test`
**1583/2196** (613 omitidas) y `WorldEffectsTests` **9/9** ejecutando con
`--settings /tmp/empty.runsettings` en macOS (el `StartupHook` heredado falla con el runsettings por
defecto); **180/180** Translator, **151/151** Dialogue y **693/693** `4_Operation/Audio/test` (10 de
`AudioEngineTests` + 2 de `BrowserPlayerLoopSemanticsTests`). `GlWebGLModeTests` (5) suma a
`Alis.Core.Graphic.Test`; la rama de escritorio de `PersistentStorageTests` (3) está en el sample.
La exportación web se valida con `dotnet publish -c Release -f net10.0 -r browser-wasm` y un humo
en Chrome headless sobre `AppBundle/` (`http://127.0.0.1:8765/index.html`).

## 3. Pruebas a añadir por fase

### Fase 4 — Gestión (4.1)

- Diseñador de unidad: cálculo de coste/tiempo por loadout; loadout por defecto según edificio;
  restricciones (arco+escudo, armas duplicadas, piezas no disponibles); entrenamiento con loadout
  elegido; aparecer con ese loadout; sin dinero no encola.
- Stock de botín: recogida y transporte al edificio principal; incremento de stock por pieza;
  consumo al equipar; verde/rojo según stock; mezcla botín/investigado; coste reducido con botín.
- Investigación/fabricación con trabajadores: sin trabajador no avanza; con 2 acelera; trabajador
  liberado al terminar.
- Reparación: coste/tiempo, tope de vida, solo edificios/máquinas dañadas, auto-reparación.
- Caza: nodo con cantidad, agotamiento, depósito de alimento.
- Almacenes/plazas por raza; mejoras de edificios (coste, requisitos, efectos, una sola vez);
  requisitos de construcción.

### Fase 4 — Facciones (4.2)

- Validación de datos de Persas y Egipcios (roster completo, referencias, entrenamientos, plazas).
- Pruebas de integración por facción: su economía funciona (esclavos → alimento/oro), entrenan sus
  clases, sus héroes tienen habilidad, sus edificios diferenciales aplican efectos.
- Comparativa de equilibrio: coste/eficacia de unidades equivalentes dentro de una banda.

### Fase 4 — Combate avanzado (4.3)

- Niebla: visibilidad por radio, explorado recordado, ocultar enemigos, adquisición solo con
  visibilidad, unidades que revelan, render (lógica de celdas visibles en pantalla).
- Héroes: XP → nivel → oferta de 3 habilidades → elegir una → efecto permanente; revivir (coste,
  bloqueo, misión de «no debe morir»).
- Apoyo y estados: ceguera (no ataca), quemadura/veneno (daño por tick), reducción de armadura,
  curación, tienda, pantera invocada, aura, ralentización; daño en área con centro/radio/límites.
- Máquinas: tripulación mínima, máquina sin tripulación inerte, captura al eliminar operarios,
  torre permite cruzar muro, embestida con daño al atacante, muerte del elefante con daño cercano.
- Animales: montar/desmontar, plazas por animal, armas no permitidas a caballo, captura.
- Muros/puertas/trampas: pathfinding rodea muros, puertas propias cruzan, trampas dañan, asedio
  contra muros.
- Naval: barcos solo en agua, embarque/desembarque en orillas, abordaje/captura, ataque a barcos.

### Fase 4 — Misiones, IA y UI (4.4–4.6)

- Triggers: cada condición y acción; objetivos secuenciales; `KillHero`, `SurviveTime`, `Escort`,
  `CaptureArea`; recompensas; validación de misiones rotas.
- Campañas: desbloqueo lineal, progreso persistente, carga de misión por id.
- Escaramuza: 0–8 jugadores según la capacidad original del mapa (2–8) y equipos 1–4.
- IA económica: crece, gasta, repone trabajadores, no se queda sin recursos; IA militar: ataca,
  defiende, usa estancias; dificultades.
- UI: regiones y clics de cada pantalla nueva (sin GL, con `HudFrame` simulado), modificadores de
  teclado (`KeyEventInfo`), grupos, minimapa con niebla.

### Fase 5

- Guardado: roundtrip `SaveGame` (hash igual, evolución igual); versiones y migración; carga de
  archivo corrupto → error controlado.
- Opciones/perfil: escritura/lectura, valores por defecto.
- Rendimiento: 300–500 unidades (tiempo medio de tick, máximos), pathfinding masivo, memoria
  estable en partidas largas.
- Pruebas de datos de todo el contenido final y de cada misión.

### Prioridades de prueba tras la Enciclopedia documental (2026-12-20)

- **Datos/gestión:** plazas exactas (granja 3, redil 2, refinería 3, oasis 4, tamiz 4), almacenes
  separados por raza/recurso, mejoras de edificio (Acrópolis→Palacio, Casa del Faraón→Palacio,
  Altar→Santuario, corral→granja de animales), venta de botín (mitad de valor, lotes de 5), armas de
  dos manos incompatibles con escudo, reasignación de apoyos por facción. Validación de datos y
  economía headless.
- **Héroes/unidades:** veteranos de 3 niveles, héroes de 6 niveles y habilidades por nivel, clases
  base documentadas (Spartiate, Mighty Nadsez, Kara, Noble) y sus variantes de equipo.
- **Asedio/monturas/naval:** tripulación mínima y captura de máquinas; montar/desmontar y
  embestidas/daño al morir elefante; muros/puertas/trampas/escalas; barcos en agua, embarque en
  orilla, abordaje, viento/fuego; pruebas de pathfinding y combate.
- **Misiones/campañas:** triggers adicionales (diálogo, oleada por trigger), campañas de 3–5
  misiones por facción, desbloqueo persistente, escaramuza configurable y 12 mapas propios únicos + 12 personalizados;
  validación de cada misión y simulación headless.
- **IA:** crecimiento económico sin ingresos mágicos por facción, composición adaptativa,
  dificultad fácil/media/difícil, defensa/retirada.
- **Interfaz/servicios:** menú principal, opciones persistentes (vídeo/audio/teclas), guardado/carga
  con `SimHash` roundtrip, cola Shift, patrullar, historial F12, retratos/iconos y arte/animaciones
  2D. **Animaciones cubiertas:** UV de `Sprite`, catálogo de clips 6×30/4×8/4×1/4×24, bucle y
  one-shot, y validación visual con capturas de demo en movimiento. **Audio ya cubierto:** mezclador
  de 5 buses, catálogo de 289 clips, música adaptativa con solape/reintento, ambientes por misión,
  SFX posicionales con cooldowns, voces de facción y perfil heredado; validación manual con capturas
  de la pestaña Audio EN/ES/FR y ejecución real con
  `afplay` simultáneo y salida limpia.

## 4. Criterios de aceptación (Definition of Done)

Una tarea de la hoja de ruta se considera terminada cuando:

1. La lógica nueva está en la capa correcta (`Sim` pura si es regla de juego; `Presentation` si es
   vista/UI) y no rompe el determinismo.
2. Hay pruebas nuevas que fallan antes y pasan después (unitarias + integración cuando aplique).
3. `dotnet test` del sample está en verde en `net8.0` y `net10.0`.
4. Si cambia un dato o se añade contenido, `Validate()`/`ValidateMission()` lo cubre y
   `GameDataTests` pasa.
5. El juego arranca y se puede jugar (o al menos se captura una pantalla con `ALIS_RTS_SHOT` si es
   visual); sin errores nuevos en consola.
6. Se actualizan `02-estado-actual.md`, `06-hoja-de-ruta.md` (casilla) y `10-registro-de-progreso.md`.
7. Si aplica, se actualiza `09-guia-de-datos.md` y/o `05-render-2d-y-assets.md`.

### Checklist manual por hito (smoke test)

- [ ] Arranca en macOS (y en Windows/Linux cuando se pueda) sin excepciones.
- [ ] Se ve el mapa completo y la cámara responde (WASD, centro, rueda, minimapa).
- [ ] Selección por clic, caja y doble clic; clic derecho en árbol, obra, granja, enemigo, suelo y cadáver.
- [ ] Construir granja/mina/cuartel/campo de tiro/taller; ver progreso y completarse.
- [ ] Entrenar unidades, investigar y fabricar equipo, equipar y ver cambios en el panel.
- [ ] Estancias y formaciones cambian el comportamiento visible.
- [ ] Oleada persa anunciada, se acerca y combate; victoria al destruir el Tachara; derrota si cae la Acrópolis.
- [ ] Pausa, velocidades, reinicio; pantalla final y botón.
- [ ] `ALIS_RTS_DEMO=1` con captura en varios fotogramas sin errores.

## 5. Comandos útiles

```bash
# Suite del sample (ambos TFMs)
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0

# Un filtro concreto
dotnet test ... --filter "FullyQualifiedName~CombatTests"

# Módulo de física

dotnet test 4_Operation/Physic/test/Alis.Core.Physic.Test.csproj -c Debug -f net8.0

# Pruebas de motor de la Fase 0
dotnet test 2_Application/Alis/test/Alis.Test.csproj -f net8.0 \
  --filter "FullyQualifiedName~PointerStateTests|FullyQualifiedName~GraphicManagerPointerTests|FullyQualifiedName~GraphicManagerOverlaySupportTests"

# Captura visual automatizada
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/batalla.bmp ALIS_RTS_SHOT_FRAME=230 dotnet bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll

# Panel de validación Debug (solo compilación Debug): 15 comprobaciones + captura
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_SCREEN=main ALIS_RTS_DEBUG_VALIDATE=1 ALIS_RTS_NO_AUDIO=1 \
  ALIS_RTS_SHOT=/tmp/debug_panel.bmp ALIS_RTS_SHOT_FRAME=30 \
  dotnet bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll

# Publicación AOT nativa y prueba de arranque (macOS Apple Silicon)
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/aot.bmp ALIS_RTS_SHOT_FRAME=50 bin/Release/net10.0/osx-arm64/publish/Alis.Sample.Ancient.Wars.Sparta
```


---

## Actualización v1.0 (2026-12-21)

El catálogo ejecutable suma **561 pruebas del sample** (incluidas las 4 de `CinematicTests`, las 7 de `CampaignStarsTests`, las 3 de `MapLayoutTests` y las 5 de `TestingGroundsTests`) en `net8.0` y `net10.0` (+ **1151/1151** del módulo `Alis.Extension.Network`, con integración loopback real de sesiones y desconexión + **4681/4681** de `Alis.Core.Physic`): incluye `SimPhysicsTests` (cuerpos, filtros, raycasts, agua/tierra y separación), `ParticlesAndShadowsTests` (partículas, sombras y ajustes de agua), `LocTests`/`CampaignDialogueTests` (paridad EN/ES/FR y diálogos), `WikiCatalogTests` (cobertura de las 193 entradas, paridad trilingüe, iconos/retratos), `ImageLoadingTests` (offset de píxeles BMP y carga de iconos),
`FactionDifferentialTests`, `TransportAndSiegeTests` (incluye trabajadores que caminan a tripular
una máquina y escalas que cruzan murallas con dos pasajeros), `CampaignTests`, `AiAdaptiveTests`,
`SaveStoreTests`, `OptionsAndRemapTests`, `BalanceTelemetryTests`, `WeatherAndEffectsTests`,
`PerformanceBudgetTests` (500 unidades + 200 edificios, tick medio ≤ 4 ms), ampliación de
`AnimationTests` (24 efectos), `UiBatchTests.Scale`/`Transform`, `ScreenLayoutTests` (28),
`GraphicsOptionsTests` (6), `TextureQualityTests` (2) y `ArtScaleTests` (3, escala y celdas de todo el arte de juego); el motor añade pruebas de tinte/contraste de
`Sprite`, viewport/redimensionado (`GraphicManagerViewportTests`), `UiBatch.Transform`,
`TextureUploader.Downscale` y contraste de `WorldEffectsRenderer`, y el módulo `Alis.Core.Audio`
mantiene 693/693. La publicación AOT nativa y las capturas de pantalla (incluidas 1024×768,
1280×720 y 1600×900) se validan en el job de CI y manualmente antes de cada release.

## Actualización 2026-12-26 — opciones de efectos

- `test/Presentation/EffectsOptionsTests.cs` (3): ajuste, límites, persistencia y reset de los 16
  controles de partículas/sombras/luces; render localizado de la pestaña **Efectos**; propagación
  del estilo de partículas (densidad/tamaño/vida/velocidad/opacidad/presupuesto/viento) y sombras
  (opacidad/suavidad/tamaño/offset) a `ViewSync`.
- `test/Presentation/GraphicsOptionsTests.cs` (+1): rangos, normalización, fracciones de slider y
  presets de calidad con los nuevos valores.
- `test/Persistence/MultiProfileAndOptionsTests.cs` (+1): roundtrip JSON y normalización de las
  nuevas opciones; `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` (+1): estilo global y
  presupuesto activo del `ParticleSystem`.
- Suite del sample: **568/568** en `Debug` y `Release` × `net8.0` y `net10.0`; claves EN/ES/FR:
  **1246** idénticas. Captura real de `ALIS_RTS_SCREEN=options ALIS_RTS_OPTIONS_TAB=5` revisada.
