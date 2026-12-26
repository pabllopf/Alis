# 10 — Registro de progreso

Bitácora del avance del plan. Cada entrada indica fecha, qué se hizo, archivos/pruebas clave y el
siguiente paso. Las tareas concretas y su casilla viven en `06-hoja-de-ruta.md`.

<p align="center"><img src="screenshoots/06_options_video_fps.png" alt="Límite de FPS seleccionable en Opciones → Vídeo." width="760"><br><sub>Límite de FPS seleccionable en Opciones → Vídeo.</sub></p>


<p align="center"><img src="screenshoots/17_gameplay_diplomacy.png" alt="Diplomacia en partida con panel modal dedicado." width="760"><br><sub>Diplomacia en partida con panel modal dedicado.</sub></p>


Progreso global a la última fecha: **98 tareas hechas · 3 pendientes (post-1.0)**
(F0: 8/8 · F1: 12/12 · F2: 7/7 · F3: 7/7 · F4: 53/53 · F5: 10/10 · F6: 1/4).

---

## 2026-12-20 — Implementación inicial (Fases 0–3 y base de Fase 4)

Proyecto entonces en `samples/alis.sample.rts` (hoy renombrado, ver entrada siguiente).

- **Fase 0 — Motor:** `PointerState` en `Context.Pointer`; ratón de macOS a coordenadas de ventana
  con arrastres/botón central; overlay UI `UiBatch` + `BitmapFont` (atlas embebido de 115 glifos) +
  `UiRenderer` + `Context.Ui`; orden de sprites por `Sprite.Depth`; corrección del culling de
  `Sprite`; captura de fotograma a BMP; teclas extra sondeadas. Pruebas nuevas en
  `2_Application/Alis/test` y `test/Ui/UiBatchTests.cs`; tests de culling actualizados.
- **Fase 1 — Simulación:** `gamedata.json` + `mission_thermopylae.json` con validación; `SimWorld`
  con tick fijo, 16 comandos y 14 eventos; `MapGrid` + `Pathfinder` A* con presupuesto; movimiento
  y separación; economía (tala, granjas/minas con plazas, obra, colas); investigación, fabricación
  única y equipo; botín; combate (matriz de daño, estancias, leash, asedio); héroe con XP/niveles y
  Arenga; aura del flautista; hambruna; objetivos y victoria/derrota; IA por oleadas; `SimHash` y
  replay determinista.
- **Fase 2 — Vertical slice:** mapa por chunks, cámara con zoom anclado y límites, selección
  (clic/caja/doble clic), HUD completo (recursos con tasas, objetivos, avisos, minimapa, selección,
  comandos, tooltips, ayuda, depuración, fin de misión), colocación con fantasma, pausa y
  velocidades, automatización visual (`ALIS_RTS_DEMO`, `ALIS_RTS_SHOT`).
- **Fase 3 — Combate y ejército:** psilo/perieco/hoplita, cuartel y campo de tiro, equipo con ciclo
  de ranuras, botín y auto-saqueo, estancias/formaciones, Leónidas, flautista, ariete, flechas,
  barras de vida/obra, escombros.
- **Datos/arte:** `tools/generate_assets.py` genera la misión, 102 chunks de terreno y los sprites
  de unidades, edificios y props (56 BMP). `README.md` del sample con guía y arquitectura.
- **Verificación:** 117/117 pruebas del sample en `net8.0` y `net10.0`; ejecución real con capturas
  (portada, demo de economía, batalla del desfiladero). `0` errores de compilación Debug.
- **Incidencias resueltas durante la implementación:** culling de sprites descartaba la mitad
  exterior de la pantalla (semiextenso incorrecto); `Sprite.Render` duplicaba el offset de posición
  respecto al tamaño (ajuste de la escala de mundo a 1.0 y `32·zoom` px/tile); atasco de tráfico por
  separación demasiado fuerte (limitada a 0,03 casillas/unidad/tick); `AttackTimer` no se
  decrementaba (bloqueaba la re-adquisición de objetivos); el JSON embebido requería habilitar la
  reflexión de `System.Text.Json`; los nodos de oro/personas necesitaban recuento de botín de
  unidades enemigas fijas (cualquier unidad no trabajadora/no asedio deja cadáver).

## 2026-12-20 — Renombrado del proyecto y reparación de pruebas

- El sample pasó a `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/` con el proyecto en
  `src/Alis.Sample.Ancient.Wars.Sparta.csproj` y las pruebas en
  `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj`; espacios de nombres
  `Alis.Sample.Ancient.Wars.Sparta[.Game.*]`. Cambio realizado fuera de esta iteración.
- El renombrado dejó varios `using` de `test/` sin actualizar (errores `CS0246`: `Unit`,
  `Formation`, `UiTextAlign`, `Color`, `SimWorld`…). Se restauraron los `using` que faltaban en
  `test/Ai/*`, `test/Sim/*`, `test/Data/*`, `test/Ui/*`, `test/Presentation/*`.
- **Verificación:** `117/117` en `net10.0` y `net8.0`; compilación Debug (`0` errores); arranque
  real y captura con `ALIS_RTS_SHOT` usando el binario renombrado.
- **Nota:** aparecieron en `src/Assets/Sprites/` carpetas de sprites ajenas al juego actual (`UI`,
  `Enemys`, `Town`, `Dungeons`, `Items`, `NPCs`, `Pets`, `Places`, `Players`, `Projectiles`,
  `Company`, `Lights`; ~580 BMP) y `src/Assets/Sounds/{Effect,Extra,MainMenu,PauseMenu}`. No las
  referencia el código; se dejan intactas y se anota su revisión como tarea F4-83.

## 2026-12-20 — Plan vivo en `src/docs/`

- Creada la documentación del plan completo para el juego **2D**: visión y alcance, análisis de la
  referencia (manual original en `docs/original_game/` + artículo de Wikipedia) con traducción de
  cada sistema a 2D, estado actual del código, GDD, arquitectura técnica, render 2D y assets, hoja
  de ruta con casillas, plan de pruebas, riesgos/decisiones, guía de datos y este registro.
- Hoja de ruta creada con 34 tareas completadas (F0–F3) y 67 pendientes (F4: 53, F5: 10, F6: 4).
- **Siguiente paso recomendado:** F4-90 (modificadores Shift/Ctrl/Alt en el motor) → F4-01/F4-02/F4-03
  (diseñador de unidad con coste variable y stock limitado de botín con transporte) → F4-30 (niebla
  de guerra 2D) → F4-20/F4-21 (Persas y Egipcios jugables).

## 2026-12-20 — Localización bilingüe (EN/ES) y código en inglés

- **Tareas:** F4-66 completada (marcada en `06-hoja-de-ruta.md`). Queda anotada la persistencia
  del idioma en opciones para F5-02.
- **Qué se hizo:**
  - Núcleo de localización: `Game/Localization/LocalizedText.cs` (`{ en, es }` con resolución y
    fallback) y `Game/Localization/Loc.cs` (`Language`, `Current`, `SetLanguage`, `Toggle`,
    `Loc.T(clave, args)`, `HasKey`, tablas EN/ES embebidas). Inglés por defecto/reserva; códigos
    `en`/`es`; clave desconocida → `!clave`.
  - Tablas de UI en `Assets/Data/strings-en.json` y `strings-es.json` (238 claves cada una):
    HUD, tarjeta de comandos, equipamiento, ayuda, tips, avisos, costes, estados, estancias,
    formaciones, daños, armaduras, motivos de fin de misión.
  - `gamedata.json` y `mission_thermopylae.json` convertidos a textos bilingües (facciones, equipo,
    tecnologías, edificios, unidades, misión, briefing, jugadores y objetivos).
    `tools/generate_assets.py` emite ya la misión con objetos `{ en, es }`.
  - Validación (`GameDatabase.Validate`/`ValidateMission`) con mensajes en inglés y exigencia de
    ambos idiomas en los textos de datos/misión.
  - Simulación y presentación sin literales: `AlertEvent` guarda clave + argumentos y resuelve
    `Text` al leerse; `MissionEndedEvent` guarda clave de motivo; `RtsGame` y `HudController`
    emiten claves, tooltips, textos de ayuda y motivos de colocación (`MapGrid.PlacementErrorKey`).
  - Cambio de idioma en caliente: botón `ES`/`EN` en la barra superior, tecla `L` y variable
    `ALIS_RTS_LANG=en|es`; las notificaciones del HUD se localizan al dibujarse.
  - Código, comentarios, mensajes de validación y de pruebas traducidos a inglés; la
    documentación (`src/docs/` y `src/README.md`) sigue en español.
- **Archivos clave:** `Game/Localization/*`, `Assets/Data/strings-*.json`, `Assets/Data/gamedata.json`,
  `Assets/Data/mission_thermopylae.json`, `Game/Data/*`, `Game/Sim/*`, `Game/Ai/AiDirector.cs`,
  `Game/Missions/MissionRuntime.cs`, `Game/Presentation/HudController.cs`, `Game/RtsGame.cs`,
  `Program.cs`, `tools/generate_assets.py`, `test/Localization/LocTests.cs` y pruebas ajustadas.
- **Pruebas:** 117 → **125** (8 nuevas en `LocTests`: claves EN=ES sin vacíos, cambio de idioma y
  formato, clave/idioma desconocidos con fallback, `Toggle`, `LocalizedText`, `AlertEvent` al
  leerse y textos bilingües de todos los datos/misión). En verde en `net10.0` y `net8.0`.
- **Verificación manual:** compilación Debug sin errores; capturas reales con `ALIS_RTS_DEMO=1` y
  `ALIS_RTS_SHOT` en inglés (por defecto) y en español (`ALIS_RTS_LANG=es`), con HUD, ayuda,
  tarjeta de comandos y barras de construcción localizadas.
- **Incidencias / decisiones:** los recursos `strings.en.json`/`strings.es.json` colisionaban con
  los `.resources` satélite del SDK; se renombraron a `strings-en.json`/`strings-es.json` (D-13).
  Se añadió `EmbeddedResource` explícito para datos en el `.csproj` del sample.
- **Siguiente paso:** F4-90 (modificadores Shift/Ctrl/Alt en el motor) y después F4-01/F4-02/F4-03
  (diseñador de unidad con coste variable y stock de botín), como ya marcaba el backlog.

## 2026-12-20 — Gestión fiel, niebla, héroe, apoyo, estados y grupos

- **Tareas:** F4-01, F4-02, F4-03, F4-04, F4-05, F4-06, F4-10, F4-11, F4-30, F4-31, F4-32, F4-34, F4-61 y F4-90 completadas. F4-33 y F4-62 parciales. F4-07/08/09/20/21 y resto de F4/F5/F6 pendientes.
- **Qué se hizo:**
  - **Gestión:** diseñador de unidad modal (3 ranuras, coste/tiempo variable, stock, validación); `LootStock` por equipo con salvamento/consumo y fallback investigado; talleres con trabajadores (1×/1,5×); reparación con madera + auto-reparación; nodos `hunt` con `HuntCommand`, depósito de alimento y sprite `p_hunt.bmp`; Tab/contador de ociosos.
  - **Combate avanzado:** preferencia manual de arma (V); `HeroSkillDef` con 6 habilidades y elección al subir nivel; revivir héroes con coste en edificio principal y `DefeatOnHeroDeath`; estados temporales (veneno, quemadura, ceguera, ralentización, rotura de armadura, buff de daño, regeneración); habilidades de apoyo genéricas (cura, área, ceguera/quemadura, armadura/veneno, cura+invocación, pulso de visión) y unidad `sanador` lacedemonia.
  - **Niebla y entrada:** `VisibilityGrid` por jugador, visión por unidades/edificios (`sight` en datos), adquisición/click limitados por visibilidad, overlay en mundo y minimapa; `KeyModifiers` en motor (macOS/Linux/Win32) y `Context.Modifiers`; selección con Shift/Ctrl, mismo tipo, Alt para barras de vida, grupos Ctrl+1-9 con barra clicable.
  - **Motor:** `KeyEventInfo.Modifiers`, `IModifierKeySource`, `Context.Modifiers`; pruebas de motor para modificadores.
- **Archivos clave:** `Game/Sim/{UnitDesigner,VisibilityGrid,StatusEffects,SimWorld.Statuses}.cs`, `Game/Presentation/SelectionGroups.cs`, `Game/Game/Data/GameDatabase.cs`, `Game/Sim/*`, `Game/RtsGame.cs`, `Game/Presentation/{HudController,ViewSync,SelectionState}.cs`, `Assets/Data/{gamedata,mission_termopilas,strings-*}.json`, `tools/generate_assets.py`, `test/Sim/{UnitDesignerTests,ManagementTests,FogOfWarTests,HeroSkillTests,SupportAbilityTests,ReviveHeroTests}.cs`, `test/Presentation/SelectionGroupsTests.cs`, motor en `6_Ideation/Fluent`, `4_Operation/Graphic`, `2_Application/Alis`.
- **Pruebas:** 125 → **157** (12 nuevas en datos/localización ajustadas + 32 de gestión, niebla, héroe, apoyo, estados, grupos y combate). En verde en `net10.0` y `net8.0`; 47 pruebas filtradas del motor en `net8.0`.
- **Verificación manual:** compilación Debug del sample y capturas con `ALIS_RTS_DEMO=1`/`ALIS_RTS_SHOT` (pendiente revisión visual final de los nuevos overlays).
- **Incidencias / decisiones:** los talleres exigen trabajador y la validación lo garantiza; los nodos de caza se añaden a la misión generada (5 nodos); el estado de héroe caído se guarda en `PlayerState.FallenHeroes` para hashes y misión.
- **Siguiente paso:** añadir las unidades de apoyo de Persas/Egipto y facciones jugables (F4-20/F4-21), triggers/objetivos/campañas (F4-40…F4-45), IA económica/militar (F4-50…F4-53), UI completa (F4-60/F4-62…F4-65), audio y Fase 5.

## 2026-12-20 — Triggers, facciones jugables, misiones, cola y perfil

- **Tareas:** F4-20, F4-21, F4-33, F4-40, F4-41, F4-62 y F4-64 completadas (F4-34 y F4-32 ya estaban). Parciales: F4-22, F4-23, F4-42, F4-43, F4-45, F4-63, F4-65, F5-02.
- **Qué se hizo:**
  - **Misiones:** `TriggerDef` (time, areaEntered, unitKilled, buildingDestroyed, objectiveState; acciones spawnUnits, message, reward, addObjective, completeObjective, endMission), objetivos KillHero/SurviveTime/Escort/CaptureArea y cadenas secuenciales; contadores de bajas/destrucciones; validación completa.
  - **Facciones:** Egipcios añadido; Persas y Egipcios jugables con edificios propios (redil, refinería, sala de trazado, templo persa; palacio del Faraón, oasis, tamiz de oro, cuartel/campo de tiro egipcios, casa del conocimiento, templo egipcio), héroes Jerjes e Inaros con habilidades, y todas las unidades de apoyo (Misterio, Acólito de fuego, Sanador, Horus, Anubis, Bastet) con sprites generados. Tres misiones (`thermopylae`, `persia`, `egypt`), catálogo, menú de misiones (M) y `ALIS_RTS_MISSION`.
  - **UI/feedback:** cancelación de cola con reembolso de recursos/stock y botones en panel de edificio; alertas con posición, pings de minimapa, marcadores de objetivos, puntos de ociosos, notificaciones clicables para saltar la cámara, marcadores de órdenes en el mundo y pistas contextuales de cursor.
  - **Perfil:** `ProfileStore` JSON con idioma, última misión, misiones completadas y volúmenes; menú de pausa (Esc) con reanudar, misiones, idioma y salir; la misión ganada se marca como completada.
- **Archivos clave:** `Game/Missions/{MissionRuntime,MissionCatalog}.cs`, `Game/Missions/*`, `Game/Persistence/ProfileStore.cs`, `Game/Data/{Definitions,GameDatabase}.cs`, `Game/Sim/*`, `Game/Presentation/HudController.cs`, `Game/RtsGame.cs`, `Assets/Data/{gamedata,mission_*.json,strings-*}.json`, `Assets/Sprites/*`, `tools/generate_assets.py`, `test/Sim/{MissionTriggerTests,QueueAndFeedbackTests}.cs`, `test/Missions/MissionCatalogTests.cs`, `test/Persistence/ProfileStoreTests.cs`.
- **Pruebas:** 157 → **170** (13 nuevas) en `net10.0` y `net8.0`.
- **Verificación manual:** compilación Debug y arranque real con captura para `ALIS_RTS_MISSION=persia` y `ALIS_RTS_MISSION=egipto` (sin errores); revisión visual final pendiente.
- **Incidencias / decisiones:** la IA de las misiones nuevas reutiliza el director de oleadas con barracks de la facción enemiga; los objetivos secuenciales solo se encadenan con otros objetivos secuenciales previos; las misiones nuevas comparten el mapa del desfiladero (F4-45 parcial).
- **Siguiente paso:** IA económica/militar por trabajadores (F4-50…F4-53), máquinas/monturas/muros/naval (F4-35…F4-39), campañas y mapas propios (F4-42/F4-45), pantallas completas (F4-60/F4-63), audio (F4-70…F4-72), guardado (F5-01), opciones (F5-02) y pulido de release (F5-03…F5-10).

## 2026-12-20 — Integración de la Enciclopedia documental y plan ajustado

- **Fuente:** añadido `src/docs/original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`
  (48 pp., edición 20/12/2026). Se extrajo su contenido documental (sin copiar textos, arte ni
  audio) y se contrastó con el estado real del código y el plan.
- **Documento nuevo:** `docs/11-enciclopedia-y-brecha.md` con síntesis de la fuente (modos,
  interfaz/controles, economía y plazas exactas, catálogos por facción, diseñador/botín, héroes y
  veteranos, máquinas/monturas/defensas/naval, entorno, campañas 9/8/9 con 13 títulos, audio y
  fuentes), inventario de lo que ya tenemos, desviaciones detectadas y **matriz de brecha
  detallada + siguientes pasos ajustados en 7 pasos (Paso 0 a Paso 6)**.
- **Hallazgos que cambian el plan:**
  - Plazas documentadas: granja espartana 3 (hoy 2), tamiz egipcio 4 (hoy 3), redil 2, oasis 4,
    refinería 3; almacenes por raza; corregir en F4-07/F4-08.
  - Apoyos: Misterio es de Esparta (Oráculo), Sanador y Acólito de fuego de Persia, Horus/Anubis/
    Bast de Egipto; hoy están provisionalmente en otras facciones (reasignar).
  - Clases base: Spartiate y Mighty Nadsez documentadas; `perieco` se mapea a Spartiate.
  - Sólo Leónidas y Jerjes están confirmados como héroes jugables; Inaros es añadido propio (D-15).
  - Héroes de 6 niveles y veteranos de 3 niveles; armas de dos manos incompatibles con escudo;
    venta de botín a mitad de valor (individual o lotes de 5).
  - Campañas: 26 posiciones documentadas (9/8/9), 13 títulos; mantener 3–5 por facción como mínimo
    v1.0; mapas propios y escaramuza pendientes.
- **Documentos actualizados:** `01-analisis-referencia.md` (fuente y matriz de cobertura real),
  `02-estado-actual.md` (reescrito con el estado real a 170 pruebas y tres facciones),
  `03-diseno-juego.md` (aviso de vigencia + anexo 14 con ajustes de la Enciclopedia),
  `06-hoja-de-ruta.md` (tareas anotadas con detalles documentados + backlog y próximo paso
  ajustados), `07-plan-de-pruebas.md` (prioridades de prueba futuras), `08-riesgos-y-decisiones.md`
  (D-06 actualizado, D-14 referencia documental, D-15 Inaros propio, riesgo de alcance/evidencia),
  `09-guia-de-datos.md` (aviso de esquema actual y campos previstos), `docs/README.md` (índice e
  instantánea). Sin cambios de código en esta iteración: **170/170 pruebas siguen en verde**.
- **Próximo paso:** Paso 0 de `11` (corregir plazas, reasignar apoyos, renombrar clases, registrar
  D-15), luego F4-07/F4-09/F4-01-03 y completar catálogos de Persia/Egipto antes de asedio/naval,
  campañas, IA y pantallas.

## 2026-12-20 — Ejecución del plan ajustado: gestión fiel, equipo, veteranos, IA y órdenes

- **Tareas completadas:** F4-07, F4-08, F4-09, F4-22, F4-52, F4-65 (F4-50/51/53 parciales; Paso 0 aplicado).
- **Qué se hizo:**
  - **Datos/enciclopedia:** granja 3 plazas y tamiz egipcio 4; Misterio movido al Oráculo lacedemonio, Sanador a la Choza del sanador persa y templo persa renombrado Salón ritual (sólo Acólito); clase media `perieco` renombrada Espartiata/Spartiate; añadido Mighty Nadsez egipcio con sprite.
  - **Almacenes (F4-07/F4-08):** `storageResource` por recurso; Almacén espartano (oro/madera) + Granero (comida); Persia/Egipto con centro principal para oro (600) y almacenes separados de madera/alimento (+250); dropoff elegido según recurso; misiones persa/egipcia con almacenes iniciales; HUD con topes por recurso.
  - **Mejoras y requisitos (F4-09):** `UpgradeBuildingCommand` con coste/tiempo, cambio de definición y sprite, `BaseDefId` para objetivos; cadenas Acrópolis→Palacio, Casa del Faraón→Palacio del Faraón, Altar de fuego→Santuario (aura 1,10→1,15), Corral de camellos→Granja de animales de guerra; `RequiresBuilding` (taller de asedio exige cuartel) y botón/progreso de mejora; paginación de paleta de construcción.
  - **Equipo (F4-01/02/03):** `twoHanded` y `value` en equipo; armas a dos manos incompatibles con escudo (diseñador/equipar); `SellLootCommand` y botones x1/x5 en diseñador (mitad de valor).
  - **Héroes/veteranos:** héroes hasta nivel 6 con elecciones de habilidad acotadas; veteranos 1–3 para guerreros ordinarios con +8 % vida/daño por rango y aviso.
  - **IA (F4-50/52):** perfiles fácil/normal/difícil (ingresos, oleadas, cadencia, tope); modo económico opcional con trabajadores que entrenan, construyen almacenes/granja/mina/cuartel, asignan plazas y recolectan sin ingresos mágicos.
  - **Órdenes/feedback (F4-65):** `PatrolCommand`/botón Patrullar; `MoveCommand.Queue` con Shift+clic derecho y destinos encolados; registro de eventos F12 clicable; teclas F5–F12 en el motor.
  - **Motor:** añadidas F5–F12 a `GraphicManager.allKeys`.
- **Pruebas:** 170 → **186** (Motivo: nuevas StorageTests 3, UpgradeTests 4, AiEconomyAndDifficultyTests 2, VeterancyTests 2, OrdersTests 2, UnitDesignerTests +2, MissionCatalogTests +1; ajustes de Economy/Data/Loc). En verde en `net10.0` y `net8.0`.
- **Verificación:** compilación Debug 0 errores; suite sample 186/186 en ambos TFMs; pruebas de motor filtradas de teclas/modificadores en verde (pendiente repetir captura final tras estos cambios).
- **Siguiente paso:** F4-35/F4-37/F4-38 (máquinas con tripulación, estacionarias, muros/puertas/trampas), F4-36/F4-39 (monturas y naval), F4-42…F4-45 + F4-63/F5-01 (campañas, escaramuza, mapas, pantallas, guardado), F4-50/51/53 (IA adaptativa y por defecto), audio/arte y release F5.

## 2026-12-20 — Corrección de eventos de ratón en macOS y overlays del HUD

- **Problema:** el teclado funcionaba pero clic, rueda, selección y botones del ratón no respondían.
- **Causa raíz (motor):** `MacNativePlatform.UpdateMousePosition` trataba el retorno de
  `locationInWindow` como un puntero cuando es un `NSPoint` por valor; el puntero quedaba clavado en
  `(0, altura)`, sobre la barra inferior del HUD. Además `PollEvents` sólo procesaba un evento por
  fotograma (el movimiento encolaba los clics), la rueda sobrescribía el delta y `MacWindow.GetFrame`
  repetía el mismo error de struct.
- **Qué se hizo:**
  - `MacNativePlatform`: posición leída con `objc_msgSend_NSPoint`; `PollEvents` drena movimiento,
    arrastre y rueda y se detiene tras una transición de botón/tecla por fotograma para conservar
    los bordes de pulsación; la rueda acumula deltas entre eventos.
  - `MacWindow.GetFrame` delega en `ObjectiveCInterop.GetWindowFrame`.
  - Sample: `HudController.HandleClick` sincroniza la posición pulsada para minimapa; `IsPointerOverHud`
    incluye todas las regiones HUD (objetivos, avisos, registro F12, grupos…); clic derecho y arrastre
    del minimapa se bloquean con overlays modales; Esc y clic cierran la ayuda; los botones de la
    barra superior ya no quedan tapados por el panel de ayuda.
- **Verificación:** ejecución real en macOS moviendo el cursor con `CGWarpMouseCursorPosition` (el
  puntero sigue la coordenada de ventana correcta); compilación Debug sin errores; **186/186** pruebas
  del sample en `net10.0` y `net8.0`; **36** pruebas de motor de puntero/eventos; **41 + 23** pruebas
  de plataforma macOS (con runsettings sin hook por el fallo conocido de `StartupHook`); capturas
  reales de `thermopylae`, `persia` y `egypt` sin excepciones.
- **Siguiente paso:** continúa el backlog de `11`/`06` (asedio, monturas, naval, campañas, pantallas y guardado).

## 2026-12-20 — Requisito de compatibilidad AOT y carga de datos sin reflexión

- **Requisito añadido (D-16):** el juego debe publicarse con `PublishAot` sin reflexión dinámica ni
  serializadores reflexivos; los analizadores ALIS (`ALIS001`–`ALIS010`) y el analizador AOT de
  .NET deben quedar en cero errores y cada release debe verificar el binario nativo.
- **Qué se hizo:**
  - **Sample:** nuevos `Game/Core/JsonRead.cs` y `Game/Data/GameDataJson.cs` basados en
    `JsonDocument` para `GameDatabase` y misiones; `Loc` lee las tablas con `JsonDocument`;
    `ProfileStore` lee con `JsonDocument` y escribe con `Utf8JsonWriter`; se eliminaron los switches
    `JsonSerializer.IsReflectionEnabledByDefault` y `JsonOptions`/`DefaultJsonTypeInfoResolver`.
  - **Recursos:** `GameDatabase.ReadEmbeddedResource` usa `AssetRegistry` desde el `assets.pack`
    generado (sin `Assembly.GetManifestResource*`); se quitó el `EmbeddedResource` duplicado de
    `Assets/Data/**/*.json`.
  - **Proyecto del juego:** `RunAnalyzersDuringBuild=true` y `EnableAotAnalyzer=true` para que los
    diagnósticos ALIS y AOT (`ALIS007`, etc.) sean errores de build.
  - **Motor:** `Component.ResetForTests` recrea factorías con delegados genéricos guardados (sin
    `MakeGenericType`/`Activator`), `WebAssemblyPlatform` usa `Enum.GetValues<TEnum>()` en .NET
    moderno y el proyecto agregado `Alis.csproj` permite bloques `unsafe` para el interop COM
    generado de `WindowsPlayer`.
- **Verificación:** build Debug `net10.0` sin errores ALIS/IL; **186/186** pruebas del sample en
  `net8.0` y `net10.0`; **84** pruebas filtradas de registro de componentes en `Alis.Core.Ecs.Test`
  en verde; `dotnet publish -c Release -f net10.0 -r osx-arm64` completado; el binario nativo
  `publish/Alis.Sample.Ancient.Wars.Sparta` arrancó con `ALIS_RTS_MISSION=egipto`, `ALIS_RTS_DEMO=1`
  y generó una captura BMP de 14.745.654 bytes sin excepciones.
- **Siguiente paso:** mantener las reglas AOT en todo contenido nuevo y continuar el backlog de
  `11-enciclopedia-y-brecha.md`.

## 2026-12-20 — Clon de la interfaz original y arte procedural propio

- **Tarea completada:** F4-63 (pantallas e interfaz); F4-44/F4-43 quedan parciales (los nueve mapas personalizados reutilizan las tres plantillas de misión y las campañas aún tienen un episodio jugable por facción).
- **Qué se hizo:**
  - **Motor:** `UiBatch` admite `BackgroundImage` e `Image` con tinte y capa; `UiRenderer` añade shader de imagen, caché de texturas y orden fondo → sólidos/líneas → imágenes → texto; pruebas de comandos de imagen.
  - **Arte propio:** `tools/generate_ui_assets.py` genera 119 BMP en `Assets/Sprites/UI/ui_*.bmp` (fondos de menú/campaña, tres ilustraciones de carga, emblema, anillo de minimapa, iconos de recursos/órdenes/estancias/formaciones/equipo y retratos derivados de los sprites propios).
  - **Pantallas:** `FrontEndCatalog`/`GameScreen` y `RtsGame` incorporan menú principal, perfil, selector de campaña/misiones con ilustración/relato/dificultad, carga narrativa, partida personalizada con los 9 mapas documentados, opciones (vídeo/audio/juego/controles), cargar, créditos, sala multijugador, pausa táctica, ayuda, registro F12 y resultados. `HudController` se divide en parciales (`FrontEnd`, `Skin`, `Overlays`) con `UiTheme`/`UiAssets`; el HUD pasa a barra superior con héroe/accesos/velocidad/recursos, objetivos y avisos, minimapa circular, retrato/estadísticas/equipo/experiencia/cola, retratos de grupo y rejilla 4×3 de órdenes; diseñador inferior; selección con anillo verde.
  - **Perfil/opciones:** `PlayerProfile` añade nombre, dificultad, barras de vida siempre visibles, brillo, velocidad de cámara y calidad; `ProfileStore` los persiste con el parser AOT-safe. `ALIS_RTS_SCREEN` permite capturar cada pantalla.
  - **Textos:** 429 claves bilingües EN/ES (antes 300) con paridad comprobada por `LocTests`.
- **Verificación:** build sin errores ALIS/IL; **190/190 pruebas del sample** en `net8.0` y `net10.0`; capturas reales de `main`, `profile`, `campaign`, `loading`, `custom`, `options`, `load`, `credits`, `multiplayer`, `game`, `pause` y `designer` (revisadas visualmente); publicación AOT `osx-arm64` sin diagnósticos ALIS/IL y arranque del binario nativo con captura de la pantalla de campaña (`ALIS_RTS_SCREEN=campaign`).
- **Siguiente paso:** continuar sistemas del original (máquinas/tripulación, monturas, defensas/naval, campañas/mapas), guardado real F5-01, remap F5-07 y audio/animaciones.

## 2026-12-20 — Banda sonora, SFX, voces, ambientes y sistema de audio reutilizable

- **Tareas completadas:** F4-70, F4-71 y F4-72 (audio del original; sin copiar OST/voces).
- **Qué se hizo:**
  - **Motor (`Alis.Core.Audio`):** nuevos `AudioMixer` (buses maestro/música/ambiente/efectos/voces con volumen y *mute*), `AudioClip`, `AudioLibrary`, `AudioEngine` (pool de voces sobre `IPlayer`, handles, cooldowns, límite de instancias, robo por prioridad, atenuación posicional `smoothstep`, refresco de bucles, tolerancia a fallos) y `MusicDirector` (estados musicales con solape de 0,8 s y reintento). 10 pruebas nuevas en `4_Operation/Audio/test/AudioEngineTests.cs`; suite del módulo **691/691** en `net8.0`.
  - **Arte sonoro propio:** `tools/generate_audio_assets.py` (Python estándar, determinista) sintetiza **166 WAV base (~21 MB)** en `Assets/Audio/{Music,Ambience,Sfx,Voice}`: 10 pistas (menú, campaña, 3 cargas por facción, calma, tensión, guerra, victoria, derrota), 3 ambientes (costa/desierto/Nilo) y 70 SFX + 83 voces formantes de unidad. Síntesis Karplus-Strong, tablas aditivas de cuernos/aulos/flautas/coros/bajos, tambores de membrana, metales inarmónicos y voces por formantes; bucles circulares/sin costura.
  - **Integración en el sample:** `Game/Audio/AudioCatalog.cs` (289 clips con bus/ganancia/cooldown/prioridad) y `Game/Audio/GameAudio.cs` (fachada). `RtsGame.UpdateAudio` adapta la música por pantalla y **calor de combate** (calma/tensión/guerra con histéresis), inicia ambientes por misión, para el ambiente en pausa y reproduce SFX de eventos de simulación (ataques, proyectiles, bajas, obras, destrucción, tecnología, fabricación, oleada, objetivos, alertas, saqueo). Sonidos de selección/órdenes/economía/combate, voces de confirmación/ataque/selección por facción y actividad visible (tala/mina/granja/martilleo/crepitar de fuego).
  - **Interfaz y opciones:** pestaña **Audio** con 5 deslizadores (general/música/ambiente/efectos/voces), 5 silencios por categoría, «Probar audio» y nota; tecla `N` y botón de altavoz en la barra superior del HUD (iconos `ui_i_sound/mute/audio.bmp`, 207 BMP de UI); clics/confirmaciones/cancelaciones/pestañas/deslizadores en pantallas y HUD. `PlayerProfile` añade `MasterVolume`, `AmbienceVolume`, `VoicesVolume`, `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted` (más los previos), persistidos y normalizados en `ProfileStore` con compatibilidad de perfiles heredados.
  - **Textos:** 439 claves bilingües EN/ES (+10) con paridad en `LocTests`.
  - **Automatización:** `ALIS_RTS_NO_AUDIO=1` (modo silencioso sin reproductores) y `ALIS_RTS_OPTIONS_TAB=1` para capturar la pestaña Audio.
- **Archivos clave:** `4_Operation/Audio/src/{AudioMixer,AudioClip,AudioLibrary,AudioEngine,MusicDirector}.cs`, `4_Operation/Audio/test/AudioEngineTests.cs`, `src/Game/Audio/{AudioCatalog,GameAudio}.cs`, `src/tools/generate_audio_assets.py`, `src/Assets/Audio/**`, `src/Game/Persistence/{PlayerProfile,ProfileStore}.cs`, `src/Game/RtsGame.cs`, `src/Game/Presentation/{HudController.FrontEnd,HudController.Skin,HudController.Overlays}.cs`, `test/Audio/GameAudioTests.cs`, `test/Persistence/ProfileStoreTests.cs`, `docs/13-audio.md`.
- **Pruebas:** 190 → **194** en el sample (4 nuevas: perfil heredado + 3 de `GameAudioTests`), en verde en `net8.0` y `net10.0`; 681 → **691** en `Alis.Core.Audio.Test`.
- **Verificación:** compilación sin errores ALIS/AOT; capturas revisadas de Opciones→Audio en inglés y español y del menú en español; publicación AOT `osx-arm64` (binario ~26 MB) y arranque nativo con audio activo capturando `main` y `options`; en ejecución real se observaron dos `afplay` simultáneos (música + ambiente) con volumen efectivo correcto y ninguno quedó vivo tras salir limpiamente.
- **Incidencias / decisiones:** D-18 (audio propio + módulo reutilizable); los WAV heredados de `Assets/Sounds/` siguen sin usar; el backend por procesos se mantiene tras `IPlayer`; en aquel corte no había doblaje hablado (las cinemáticas actuales añaden narración EN/ES/FR + subtítulos).
- **Siguiente paso:** continuar sistemas del original (máquinas/tripulación, monturas, defensas/naval, campañas/mapas propios), guardado real F5-01, remap F5-07 y arte/animaciones.

## 2026-12-20 — Sistema de animaciones por hojas UV para unidades, edificios, herramientas y efectos

- **Tarea completada:** F4-81 (animaciones por frames); F4-91 queda parcial (rect UV en `Sprite`
  implementado, tinte por shader pendiente). F4-82 avanza con impactos/humo/fuego/auras/estados.
- **Qué se hizo:**
  - **Motor (`Sprite`):** región UV (`UvOffsetX/Y`, `UvScaleX/Y`, `SetUvRect`, `ResetUvRect`,
    `SetSheetFrame`), shader con `uvOffset`/`uvScale` compatible con `flip` y tamaño visible basado
    en el frame (una celda de 32×32 en una hoja 192×192 sigue ocupando un tile). 4 pruebas nuevas
    `SpriteUvAnimationTests`.
  - **Sistema del sample:** `Game/Presentation/Animation/SpriteAnimation.cs` con
    `SpriteAnimationClip`, `SpriteAnimationPlayer` (bucle, one-shot, dt real, aplicación de UV) y
    `AnimationLibrary` (unidades 6×6: idle/walk/attack/work/death/cast; edificios 4×2: idle/active;
    obra/props/agua/flecha 4×1; atlas `fx_world.bmp` 4×24 con 21 efectos).
  - **Arte procedural:** `tools/generate_animation_assets.py` genera **134 hojas BMP (~31 MB)**:
    24 unidades (humanoides con armas/herramientas/escudos/crestas, ariete 48×32 y pantera),
    34 edificios (estandarte de facción ondeante, antorchas/braseros, humo de chimenea, forja con
    chispas, cultivos/animales, oasis con ondas, minas con farol/destellos, flechas en campos de
    tiro, cuarteles y santuarios), `p_construction_sheet`, `p_tree/p_gold/p_hunt/p_water/p_arrow_sheet` y
    `fx/fx_world.bmp` (slash, thrust, chop, mine, hammer, hoe, block, impact, dust, smoke, fire,
    heal, poison, burn, stun, armor_break, aura, bow y fardos carry_wood/gold/food).
  - **`ViewSync`:** vistas animadas para unidades, edificios, nodos, agua de costa y flechas;
    selección de clip por estado/`AttackWindup`/casteo; efectos sincronizados con el frame 2 de
    ataque/trabajo; animaciones de muerte al recibir `UnitDiedEvent`; efectos transitorios (72 máx.)
    y adjuntos por clave para fardos, estados, auras, humo (<55 % vida) y fuego (<28 %); colapso de
    edificios con polvo/impacto/humo/fuego. El HUD añade anillo de selección pulsante y destello
    de golpe (`HitFlash`).
  - **Integración de eventos:** `UnitDiedEvent` → `AddUnitDeath`; `StatusAppliedEvent` →
    `AddStatusEffect`; `AreaDamageEvent`, obra colocada/terminada/destruida, spawn de cola y
    habilidades (`NotifyCast`) → efectos.
- **Archivos clave:** `2_Application/Alis/src/Core/Ecs/Components/Render/Sprite.cs`,
  `2_Application/Alis/test/Core/Ecs/Components/Render/SpriteUvAnimationTests.cs`,
  `src/Game/Presentation/Animation/SpriteAnimation.cs`, `src/Game/Presentation/ViewSync.cs`,
  `src/Game/Presentation/HudController.cs`, `src/Game/RtsGame.cs`,
  `src/tools/generate_animation_assets.py`, `src/Assets/Sprites/**/*_sheet.bmp`,
  `src/Assets/Sprites/fx/fx_world.bmp`, `test/Presentation/AnimationTests.cs`, `docs/14-animaciones.md`.
- **Pruebas:** 194 → **199** en el sample (+5 de `AnimationTests`), en verde en `net8.0` y
  `net10.0`; 4 nuevas de UV de `Sprite` en `Alis.Test` (25/25 filtradas de sprites); 691/691 de
  audio sin regresiones.
- **Verificación:** compilación sin errores ALIS/AOT; capturas reales del demo en movimiento
  (fotogramas 90/150/220) revisadas con unidades animadas, granja con estandarte/cultivos,
  ripples de agua y combate; `SimHash`/determinismo intactos (presentación pura); publicación AOT
  `osx-arm64` (binario ~26 MB) y arranque nativo con capturas de `main`, `options` y demo en
  movimiento (audio activo, sin excepciones ni procesos `afplay` residuales).
- **Incidencias / decisiones:** D-19 (hojas UV procedurales; sin huesos ni subframes; sin tinte por
  shader todavía). El `Animator` previo del motor no se modificó; el reproductor del sample usa
  `Sprite.SetSheetFrame` y no recarga texturas por frame.
- **Siguiente paso:** continuar sistemas del original (máquinas/tripulación, monturas, defensas/
  naval, campañas/mapas propios), guardado real F5-01, remap F5-07 y ampliar hojas/animaciones
  cuando existan esas mecánicas; tinte por shader F4-91.

---

## Plantilla para nuevas entradas

```markdown
## AAAA-MM-DD — Título breve

- **Tareas:** F4-XX, F4-YY (marcadas en `06-hoja-de-ruta.md`).
- **Qué se hizo:** …
- **Archivos clave:** …
- **Pruebas:** nº antes → nº después (TFM); pruebas nuevas: …
- **Verificación manual:** captura/ejecución…
- **Incidencias / decisiones:** (enlazar con `08-riesgos-y-decisiones.md` si es una decisión).
- **Siguiente paso:** …
```


---

## Iteración 2026-12-21 — cierre de Fase 4 y Fase 5 (v1.0)

- **Datos y facciones (F4-20/21/22/23):** catálogo documentado completo: 3 facciones, **16 equipos**
  (familias asta/espada/proyectil/escudo/hacha/asedio, armas a dos manos), **14 tecnologías**
  (las 9 nombradas: `spartiate_mobilization`, `hoplite_training`, `sharpshooting`,
  `dual_sword_combat`, `aishma`, `cambio_de_espiritu`, `fuerza_del_nilo`, `fire_breath`,
  `equilibrio_mejorado`), **70 edificios** y **61 unidades** con nombres/descripciones EN/ES y
  validación estricta. Nuevos efectos de tecnología (daño a distancia, velocidad, visión,
  habilidades, asedio, construcción, mantenimiento), pasivas de facción (Esparta +15 % obra;
  Persia +10 % recolección; Egipto +5 % recolección y +5 % obra), aura de Santuario
  (daño + curación) y ralentización del Obelisco.
- **Asedio, animales, defensas y naval (F4-35…39):** tripulación (`CrewCommand`, máquinas
  inertes/capturables sin operarios), captura de máquinas/barcos/animales heridos,
  `MountCommand`/`DismountCommand`, `EmbarkCommand`/`DisembarkCommand`, capacidad de transporte,
  embestida (`ChargeDamage`), muerte con daño en área (elefantes), máquinas estacionarias con
  consumo de madera (ballesta), catapulta y máquina lanzadora con daño en área que afecta a
  aliados, murallas de madera/piedra con vulnerabilidad al fuego, puertas transitables por el
  dueño, trampas de estacas/piedra, pathfinding consciente de dueño/agua/muros, barcos sólo por
  agua, construcción costera (Puerto/Astillero) y persa en costa (`sala_de_trazado`).
- **Campañas, mapas y modos (F4-42…45):** **12 misiones** (4 por facción) en cadenas con
  desbloqueo secuencial, **5 layouts propios** (desfiladero, costa, desierto, llanura, islas)
  generados por `tools/generate_campaigns.py`, escaramuza configurable 0–4 jugadores
  (`SkirmishBuilder`: facción, mapa, dificultad, rivales IA y plazas abiertas) y pantallas de
  selección con bloqueo/progreso.
- **IA (F4-50/51/53):** modo económico activado en las 12 misiones (sin ingreso mágico), reparto
  racional de trabajadores entre producción/recolección, construcción de almacenes/granjas/minas/
  cuarteles/apoyo/asedio, mejora del cuartel general, tripulación de máquinas, composición
  adaptativa según armadura enemiga, uso de habilidades de apoyo, repliegue de heridos,
  formaciones alternas y ataque a la sede enemiga para múltiples IA.
- **Guardado y opciones (F5-01/02/07):** `SaveStore` JSON versionado v1 con 6 plazas, guardado
  rápido en pausa, carga/borrado desde el menú y autoguardado opcional al ganar; roundtrip exacto
  de `SimHash` y misma evolución. Perfil ampliado con remap de 19 acciones, escalado de UI
  (0,8–1,3×, motor `UiBatch.Scale`), consejos de tutorial, pausa al perder foco y opciones de vídeo.
- **Presentación y motor (F4-60/80/82/83/91/92/93, F5-05/06):** sprites/hojas/retratos procedurales
  para todo el contenido nuevo (61 unidades, 70 edificios, 207 BMP de UI), atlas de efectos de
  **24 filas** (`stone`, `orb`, `wreck`), clima lluvia/nieve/polvo + ciclo día-noche + viento,
  incendio y propagación en madera, tinte multiplicativo en `Sprite`, `UiBatch.Scale`, retirada de
  assets heredados sin licencia (D-20), `ClearAll` de vistas al salir, hash espacial para
  separación/adquisición y caché de auras por tick.
- **Calidad y release (F5-03/04/08/09/10):** `BalanceTelemetry` (partidas headless, CSV, espejos
  por facción), prueba de presupuesto **500 unidades + 200 edificios con tick medio ≤ 4 ms**, CI
  multiplataforma (`net8.0`/`net10.0` + AOT linux/windows/macos), icono de aplicación corregido,
  manual/checklist en `15-lanzamiento-v1.md`.
- **Pruebas:** **246/246** en `net8.0` y `net10.0` (+41 desde 199) y 691/691 de audio. Quedan
  únicamente `F6-02`…`F6-04` (post-1.0; `F6-01` se completó después).

---

## Iteración 2026-12-21 — wiki, iconos y corrección del decodificador BMP

- **Wiki / Enciclopedia:** `GameScreen.Wiki` + `HudController.Wiki.cs` + `Game/Wiki/WikiCatalog.cs`;
  7 capítulos (Unidades, Edificios, Tecnologías, Equipo, Facciones, Misiones, Guía), 184 entradas
  bilingües de 12 misiones / 61 unidades / 70 edificios / 14 tecnologías / 16 equipos / 3 facciones
  / 11 guías, con descripciones, costes, estadísticas, armas, habilidades, requisitos, bonus,
  fuerzas iniciales, objetivos/recompensas, composición y oleadas de IA. Navegación por teclado
  (flechas, RePág/AvPág, Inicio/Fin, F2/Esc), ratón (pestañas, filas, rueda, Volver) y acceso desde
  menú principal, pausa, HUD y `F2`; capturas automatizadas con `ALIS_RTS_SCREEN=wiki`,
  `ALIS_RTS_WIKI_CAT`, `ALIS_RTS_WIKI_ENTRY`.
- **Iconos/retratos:** `tools/generate_ui_assets.py` redibuja los 72 iconos 32×32 con superficie
  vectorial supermuestreada 4× (contornos, sombras, brillos y nuevos iconos `keys`, `faction`,
  `tech`, `guide`), 128 retratos 96×96 con fondo/rayos/marco metálico y emblema rediseñado; total
  **207 BMP de UI** (`ui_*.bmp`, 72 iconos + 128 retratos + 7 fondos/marcos).
- **Bug de render BMP (sprites/animaciones torcidos):** `Image.LoadFromStream` leía píxeles desde
  el offset 34 (cabecera) en BMP sin comprimir en lugar de `pixelDataOffset`, desplazando cada fila
  5 px a la derecha y haciendo reaparecer el borde cortado a la izquierda; corregido con
  `Seek(pixelDataOffset)` y regresiones en `ImagePixelOffsetTests` /
  `ImageLoadingTests.LoadShouldNotShiftRowsWhenHeaderHasExtraBytes`. Todos los sprites, iconos,
  retratos y chunks quedan alineados.
- **Terreno por mapa:** `generate_terrain_assets.py` + `mapId` en `MapDef`/JSON + `ViewSync` con
  `ceil` generan **102 chunks** para los 5 layouts (30 desfiladero, 20 costa, 20 desierto, 20 islas,
  12 llanura); se retiran los 30 chunks antiguos sin `mapId`.
- **Pruebas:** 240 → **246** en `net8.0` y `net10.0` (+4 `WikiCatalogTests`, +2 `ImageLoadingTests`);
  691/691 audio; 5/5 UV/tinte de `Sprite` filtradas; AOT `osx-arm64` y capturas nativas de menú,
  wiki EN/ES, `thermopylae` y `sparta_coast` verificadas.

## 2026-12-21 — Tres idiomas (EN/ES/FR), ids/assets en inglés y diálogos de campaña

- **English-only en código, ids y assets:** se renombraron **479 archivos** de `Assets/` (sprites,
  hojas, retratos, UI, terreno, JSON de misión y audio según corresponda) y todos los ids de
  facciones, unidades, edificios, tecnologías, equipo, habilidades, mapas, misiones, jugadores y
  triggers a inglés (`lacedaemonians`, `persians`, `egyptians`, `thermopylae`, `mountain_pass`,
  `spartiate`, `hoplite`, `barracks`, `siege_workshop`, `p_tree`, `p_gold`, `p_hunt`, etc.).
  Se actualizaron referencias en `gamedata.json`, las 12 misiones, catálogos, HUD, IA, pruebas y
  generadores; `Program.cs` pasa a nombres ingleses y la documentación conserva el español.
- **Traducción EN/ES/FR:** `strings-fr.json` y campos `fr` en `gamedata.json` y las 12 misiones;
  `LocalizedText` admite `{ en, es, fr }` o clave (`FromKey`) y la validación exige los tres
  idiomas. `Loc` es ahora una fachada sobre `Alis.Extension.Language.Translator` con
  `JsonTranslationProvider` (JSON plano AOT-safe con `JsonDocument`), fallback inglés, ciclo
  EN→ES→FR, `HasKey`/`Table`/`Raw`; el perfil persiste `en`, `es` o `fr`. **929 claves idénticas**
  en las tres tablas, incluidas las nuevas de misiones, campañas, mapas, escaramuza y diálogo.
- **Módulos genéricos ampliados con pruebas:** `JsonTranslationProvider` y
  `TranslationManager.GetKeys/HasLanguage` (Translator: **180/180** pruebas); `DialogManager`
  con resolvedor de texto (`SetTextResolver`, `ResolveText`, `CurrentText`,
  `GetAvailableOptionTexts`), `DialogOption.NextDialogId` (`end` cierra), `DialogManager.Reset`
  (Dialogue: **151/151** pruebas). APIs retrocompatibles y sin reflexión.
- **Diálogos de campaña:** `Assets/Data/campaign_dialogues.json` define las historias
  `lacedaemonian`, `persian`, `egyptian` y `skirmish`; `Game/Missions/CampaignDialogue.cs` las
  carga y las conduce con `DialogManager`. La pantalla de carga muestra hablante, texto y opciones
  traducidas (clic, `Intro`/`Espacio` elige la primera; `Esc` entra en batalla). Pruebas nuevas en
  `CampaignDialogueTests` (5 casos).
- **Fuente bitmap:** `BitmapFontData` pasa de 115 a **141 glifos** para dibujar todo el francés
  (`àâèêëîïôùûÿœÀÂÈÊËÎÏÔÙÛŸŒ`, apóstrofo tipográfico `’` y `°`) sin signos `?`; prueba de glifos
  ampliada en `UiBatchTests`.
- **Generadores deterministas:** `generate_assets.py` y `generate_campaigns.py` emiten misiones
  trilingües con textos limpios, ids/nombres ingleses y sin chunks obsoletos; se corrigieron
  `paint_archery_range`/`paint_siege_workshop`, los muros por facción (`b_persian_*`,
  `b_egyptian_*`) y la animación de minas (`_building_kind`); el resto de generadores reproduce
  byte a byte los assets actuales.
- **Verificación:** **255/255** pruebas del sample en `net8.0` y `net10.0`; 180/180 Translator;
  151/151 Dialogue; 691/691 audio; AOT `osx-arm64` publicada sin diagnósticos `ALIS`/`IL`; capturas
  nativas del menú y de la carga narrativa en EN/ES/FR y de la campaña persa en francés, sin
  caracteres sustituidos.

## 2026-12-21 — Partículas y sombras procedurales en el módulo gráfico

- **Módulo `Alis.Core.Graphic` (`4_Operation/Graphic/src/Effects/`):**
  - `ParticleSystem`, `ParticleEmitter`, `Particle` y `ParticleShape` (`Soft`, `Spark`, `Smoke`,
    `Debris`, `Ring`): simulación determinista con xorshift y semilla, aceleración, arrastre
    exponencial, rotación/velocidad angular, interpolación de tamaño/color, capacidad limitada y
    `Clear()` que reinicia el flujo aleatorio.
  - `WorldEffectsBatch` y `Context.WorldEffects`: cola de sombras suaves y partículas por fotograma.
  - `WorldEffectsRenderer`: shaders GL 330 para sombras elípticas con opacidad/suavidad/rotación y
    partículas procedurales, dibujadas por lotes; constructores de vértices sin GL para pruebas.
- **Motor:** `GraphicManager` renderiza las sombras entre sprites de fondo (`Depth < 0`) y de primer
  plano (`Depth >= 0`), las partículas después de los sprites y vacía el batch.
- **Juego:** `Game/Presentation/ParticleEffects.cs` define emisores propios (polvo de pasos, estela
  de barcos, virutas/hojas/oro, chispas/sangre/cascotes, flechas, área de fuego/piedra, humo/brasas,
  derrumbes, muertes, estados y habilidades); `ViewSync` encola sombras de unidades, edificios,
  nodos y cadáveres visibles y dispara partículas desde eventos, trabajo, movimiento y estados.
  `RtsGame` conecta impactos melee, áreas, apariciones, obra y recolección. Todo es presentación
  (sin cambios en `SimHash`).
- **Pruebas:** 8 nuevas en `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` y 4 en
  `test/Presentation/ParticlesAndShadowsTests.cs`; sample **270/270** (`net8.0` y `net10.0`).
  Capturas nativas de demo verificadas con sombras bajo unidades/edificios y partículas de combate/
  construcción.

## 2026-12-21 — Replicación completa de la interfaz del original

- **Menú principal y perfiles:** menú con emblema, título, franja de perfil activo y panel de nueve
  entradas (Un jugador, Partida personalizada, Multijugador, Cargar, Opciones, Jugadores, Wiki,
  Créditos, Salir); acceso rápido a idioma/wiki/audio. Ventana **Jugadores** con lista de perfiles
  locales activos, campo de texto por teclado, Crear/Usar/Eliminar (mínimo uno), Reiniciar avance y
  ficha con las 12 misiones. `ProfileStore` archiva cada identidad en `profiles/` y
  `ProfileStore.ListProfiles/CreateProfile/SelectProfile/DeleteProfile` gestionan el cambio sin
  perder progreso.
- **Selectores y partida personalizada:** selector de campaña con flechas, lista con bloqueos/OK,
  descripción, vista previa, relato desplazable, dificultad y OK/Volver; carga narrativa con panel
  de diálogo/opciones, emblema, título, progreso y aviso de salto. Partida personalizada con los
  nueve mapas en formato `(plazas) Nombre`, tabla Jugador/Raza/Color/Equipo con fila humana y
  filas IA cíclicas (facción/color/equipo), contadores de IA/plazas abiertas, dificultad y vista
  previa; `SkirmishBuilder.Build` acepta facciones por oponente y se persisten en los metadatos
  del guardado.
- **Opciones completas:** cinco pestañas Vídeo/Audio/Juego/Red/Controles. Vídeo añade resolución,
  contraste, calidad de sombras, texturas de terreno/objetos/actores, reflejos, refracción, luces,
  huellas y partículas; Juego añade velocidad de cámara por teclado, sensibilidad de ratón;
  Red añade adaptador y puerto; Controles mantiene el remap de 19 acciones. `PlayerProfile` y
  `ProfileStore` persisten y normalizan todos los campos; brillo/contraste, velocidades/ratón,
  partículas/huellas y audio se aplican en vivo.
- **Guardado con nombre y carga:** nueva pantalla `GameScreen.SaveGame` accesible desde la pausa
  (y `F5` para guardado rápido) con seis ranuras, nombre editable, tiempo y `SimHash`; la pausa
  añade Guardar partida y Reiniciar escenario. `SaveMetadata.Name` y
  `SkirmishOpponentFactions` se leen/escriben con compatibilidad hacia atrás.
- **Multijugador local tipo LAN (histórico):** modelo `LocalLobby` con navegador, formulario de anfitrión,
  lista de partidas encontradas y sala con raza/color/equipo ciclables, IA añadible/retirable,
  estado Listo y chat; después se sustituyó por salas WebSocket reales sobre
  `Alis.Extension.Network` (`F6-01`).
- **HUD, chat y diplomacia:** indicador de viento con flecha; minimapa circular con trapecio de
  cámara, terreno opcional, modo de color ejército/aliado-enemigo y seis botones de anillo
  (cámara al edificio principal, terreno, colores, chat, diplomacia, ocultar paneles); pips
  amarillos de trabajadores; nivel de unidad y estrellas de veterano; banderín de reunión en el
  mundo; chat superpuesto Todos/Aliados e historial local; panel de diplomacia con destinatario y
  transferencia real de recursos mediante `TransferCommand` (oro/madera/comida) con alerta;
  `TransferCommand` integrado en el bucle determinista de comandos.
- **Entrada de texto:** `TextInputBuffer` (AOT-safe) mapea teclas de letras/dígitos/espacio/
  retroceso para nombres de perfil/guardado, chat de sala y chat de partida.
- **Arte:** 11 iconos nuevos generados por `tools/generate_ui_assets.py` (`chat`, `diplomacy`,
  `home`, `map`, `color`, `panel_hide`, `panel_show`, `wind`, `network`, `profile`, `team`);
  total **207 BMP de UI** (72 iconos, 128 retratos, 7 fondos/marcos).
- **Localización:** **929 claves idénticas** EN/ES/FR (nuevas claves de perfiles, opciones,
  guardado, multijugador, chat, diplomacia, viento y avisos de transferencia).
- **Pruebas:** 5 archivos nuevos (10 casos) + 1 caso en `ParticlesAndShadowsTests`; sample
  **270/270** en `net8.0` y `net10.0`, Translator 180/180, Dialogue 151/151, Audio 691/691,
  `WorldEffectsTests` 8/8, AOT `osx-arm64` sin diagnósticos ALIS/IL y capturas nativas de todas
  las pantallas nuevas.

## 2026-12-21 — Resolución adaptable, opciones gráficas reales y pulido técnico

- **Layout independiente de resolución:** nuevo `Game/Presentation/ScreenLayout.cs`
  (`ScreenLayout`, `ScreenLayoutCalculator.FrontEnd/Gameplay/TryParseResolution`): front-end sobre
  lienzo lógico 1280×720 centrado con letterbox; partida llenando la ventana con viewport lógico
  derivado de la altura y `UiScale` (mínimos legibles 1000×620). `RtsGame` actualiza layout y
  cámara (`CameraRig.SetViewportSize`), mapea el puntero de ventana a coordenadas lógicas y aplica
  `UiBatch.Transform(scale, offsetX, offsetY)` al HUD. `HudFrame` añade límites de ventana y el
  HUD pinta bandas de letterbox del color de fondo.
- **Ventana/métricas de motor:** `GraphicManager` expone `WindowWidth/Height`,
  `FramebufferWidth/Height`, `ViewportChangeSerial`, `RefreshViewportMetrics`, `ResizeWindow` y
  aplica `GlViewport` con el framebuffer real; `MacWindow.SetSize` usa `setContentSize:` y
  `RefreshSize` lee el `frame` de la vista. `GraphicManagerViewportTests` (3 casos) cubre métricas,
  redimensionado, clamps y fallback. Corregidos también los tests de `SpriteGlCoverageTests`
  (falta `glUniform4f` en la tabla falsa) y `SpriteIsSpriteVisibleTest` (posición fuera del
  semiextenso real de cámara).
- **Opciones gráficas conectadas al render:** `Sprite.GlobalContrast` y
  `WorldEffectsRenderer.GlobalContrast` se envían como uniforme `contrast` en sus shaders;
  `TextureUploader.ResourceScaleProvider` + `Downscale` reducen texturas por nombre de recurso
  (`chunk_`/agua → terreno, `u_` → actores, resto → objetos) y `Sprite.InvalidateTexture` +
  `ViewSync.RefreshSpriteTextures` recargan las texturas al cambiar calidad. `ViewSync` gobierna
  calidad de sombras, reflejos/refracción del agua; `HudController.DrawDynamicLights` dibuja halos
  con `ui_light_glow.bmp` (211 BMP de UI, generado por `tools/generate_ui_assets.py`);
  huellas/partículas se apagan en sus emisores. `GraphicsOptions` define preajustes
  `high`/`medium`/`low`/`custom`, ciclos y 6 resoluciones (1024×768, 1280×720, 1366×768,
  1600×900, 1920×1080, 2560×1440); `ProfileStore` normaliza las nuevas resoluciones/`custom` y
  `ALIS_RTS_RESOLUTION` fuerza el tamaño inicial.
- **Panel de Opciones:** `HudController.FrontEnd.cs` reorganiza las cinco pestañas en tarjetas con
  cabecera de perfil, iconos, filas/controles estilizados, pie de estado y ficha de ventana/
  framebuffer/escala de render; nuevos textos EN/ES/FR (total **1037 claves idénticas**) y sin
  glifos no soportados por la fuente bitmap en las etiquetas.
- **Pruebas y verificación:** 30 pruebas nuevas en el sample (`ScreenLayoutTests` 18,
  `GraphicsOptionsTests` 6, `TextureQualityTests` 2, `UiBatchTests.Transform`,
  `ParticlesAndShadowsTests` sombras/agua +2, `MultiProfileAndOptionsTests` custom/2560x1440 +1)
  → **300/300** en `net8.0` y `net10.0`; `Alis.Test` **1010/1014** (4 omitidas),
  `Alis.Core.Ecs.Test` **3191/3191**, `Alis.Core.Graphic.Test` **1578/2191** (613 omitidas) con
  `--settings` vacío y `WorldEffectsTests` 9/9. Validación nativa con `ALIS_RTS_RESOLUTION` en
  1024×768 y 1600×900 (capturas de menú y partida, framebuffer Retina 2×) y comparación de perfiles
  `low`/`high`; publicación AOT `osx-arm64` sin diagnósticos ALIS/IL.

## 2026-12-21 — Pase de arte pixel-art: unidades, animales, edificios, props y efectos

- **Nuevo renderizador `tools/game_art.py`:** arte procedural determinista con contorno de 1 px,
  sombreado por materiales, bloques/tejados/columnas, armaduras, escudos con emblema de facción,
  máscaras divinas, animales, naves, máquinas y props. `generate_assets.py` delega la generación
  de sprites en él; `generate_animation_assets.py` reutiliza el nuevo renderizador para hojas y
  atlas de efectos; `generate_ui_assets.py` reescala retratos y pantallas de carga.
- **Escala:** 61 unidades en lienzos de 48×48 (pies a y=40, anclaje de media tile conservado),
  elefantes 64×64, arietes y naves pesadas 56×48, trirremes/barcos pesados 56×48; 70 edificios con
  la huella exacta (32/64/96/128) y props árbol 48×56, oro/caza 48×40, obra 64×64, escombros/
  cadáver 32×32, flecha 16×6. La barra de vida del HUD sube a `0,74` del tile para no tapar las
  crestas nuevas.
- **Contenido visual:** hoplitas/espartiatas/Leónidas con corintio, cresta y escudo lambda;
  inmortales/lanceros/nobles persas con tiara, escamas y sol alado; guardia del Faraón y sacerdotes
  con nemes y máscaras de Horus/Anubis/Bastet; héroes con capa y oro; caballos con brida y manta;
  camellos con albarda; elefantes con colmillos y torre de guerra con arqueros; pantera con collar
  dorado; carros con caballos/sierpes; arietes cubiertos con testa de bronce; catapultas, torre de
  asedio, ballesta, escalas y armas estacionarias; 9 naves con remos, ram de bronce y velas de
  facción. Edificios: Acrópolis/Palacio, Tachara, Casa/Palacio del Faraón, 3×3 militares/talleres/
  puerto/astillero/establos, 2×2 granjas/rediles/oasis/tienda de sanador/templos de fuego/templo
  egipcio/oráculo/forja/fundición, 1×1 minas/refinería/tamiz/murallas/puertas/trampas/obelisco.
  Props y `fx_world.bmp` 4×24 redibujados; retratos 96×96 (ajuste 72 px) y cargas (sprites a 2×)
  regenerados.
- **Animaciones:** se corrigió la hoja de unidades para que las 6 filas sean `idle`, `walk`,
  `attack`, `work`, `death` y `cast` (antes `cast` se sobrescribía con `death`); las celdas de las
  134 hojas usan el tamaño del sprite base (48/56/64 px) y `build_generic_unit_sheets` ya no fuerza
  32×32. Las hojas de props usan las nuevas dimensiones (árbol 192×56, oro/caza 192×40).
- **Pruebas y verificación:** `test/Presentation/ArtScaleTests.cs` (3 casos) valida 61 unidades,
  70 edificios, 134 hojas y props → sample **322/322** en `net8.0` y `net10.0`; capturas reales de
  `thermopylae`, demo, `persia` y `egypt`, retratos y cargas revisadas visualmente; el pipeline
  `generate_assets.py` → `generate_animation_assets.py` → `generate_ui_assets.py` se ejecutó sin
  cambios en datos/misiones.


## 2026-12-21 — Mecánicas originales: equipos, abordaje, auras y progresión

- **Equipos y alianzas:** `PlayerDef.Team`/`PlayerState.Team` (0 = todos contra todos; equipos
  positivos iguales = aliados), persistido en guardado y pasado desde `SkirmishBuilder`,
  `RtsGame` (batalla personalizada) y `LocalLobby`. `SimWorld.AreAllied`/`AreHostile` gobiernan
  adquisición y ataque, visibilidad y niebla compartidas (incluido minimapa y cursor), captura,
  trampas, puertas, auras de mando/edificio/sanador/ralentización, objetivos de misión e IA;
  `SkirmishBuilder` omite objetivos contra oponentes aliados. Color de minimapa aliado y pruebas
  de visión, ataque aliado, trampas y objetivos.
- **Abordaje naval:** una nave de guerra con infantería embarcada puede enganchar y abordar una
  nave enemiga adyacente si sus marines superan a los defensores (o igualan con la nave al 45 % o
  menos), eliminando tripulación/pasajeros enemigos y capturando el casco con un marine de presa;
  barcazas sin arma y condiciones inválidas no abordan. Avisos trilingües propios
  (`alert.boarding_captured`/`alert.boarding_lost`) y guía naval de la wiki actualizada.
- **Escudos estacionarios:** `GuardAuraRadius`/`GuardAuraArmorBonus` en `UnitDef` y datos; un
  escudo con tripulación concede +8 % de armadura a aliados en 4 casillas (no a enemigos); el
  bonus entra en `GetUnitArmor` y se refleja en la wiki y la ficha.
- **Héroes niveles 4–6:** nuevas habilidades por nivel (Leónidas 9 en total; Jerjes e Inaros 6)
  con efectos `abilityPower`, `abilityRadius`, `abilityCooldown` y `armorBonus`, aplicadas a la
  habilidad activa, radio/recarga, armadura y persistidas en guardado; la wiki las muestra con
  claves de efecto trilingües.
- **Curación persistente:** `HealingZone` + `UnitDef.AbilityZone*`; el sanador despliega un
  campamento temporal de 4,5 casillas, 8 s y 5 PV/s que cura aliados (no enemigos), se dibuja en
  el HUD y se guarda/restaura con `HealingZoneSave`.
- **IA:** `TryUseSupportAbilities` usa también habilidades activas de héroe (sin depender de
  `AbilityEffect`) cuando hay tropas y enemigos cerca; `TryReviveFallenHero` revive héroes caídos
  con recursos y cuartel principal, con temporizador persistido.
- **Pruebas y verificación:** 13 pruebas nuevas (`AllianceTests` 3, `NavalBoardingTests` 2,
  `GuardAuraTests` 2, `HeroSkillTests` +2, `SupportAbilityTests` +1, `ReviveHeroTests` +2,
  `SaveStoreTests` +1) → sample **322/322** en `net8.0` y `net10.0`; 1037 claves EN/ES/FR idénticas;
  actualizados `SimHash`, `SaveStore`/`SaveState`, validación de datos y documentación.


## 2026-12-21 — Perfiles de compilación: Debug desbloqueado con trazas, Release normal

- **`Game/Core/GameBuild.cs`:** bandera de compilación `IsDebug`/`UnlockAllContent` (`true` en
  `Debug`, `false` en `Release`), buffer de trazas recientes y `Trace`/`TraceWarning` con
  `[Conditional("DEBUG")]` (en `Release` el compilador elimina las llamadas; el log y el overlay
  no reciben trazas de desarrollo).
- **Debug desbloqueado:** `RtsGame.IsMissionUnlocked` y el selector de campaña usan
  `MissionCatalog.IsSelectable(unlockAll, ...)`; en `Debug` todas las misiones y campañas están
  disponibles sin completar la anterior. Al iniciar o cargar una partida, el jugador humano
  recibe todas las tecnologías y equipos mediante `SimWorld.UnlockAllContentForTesting` (idempotente:
  aplica cada bonificación pasiva de tecnología una sola vez y marca el equipo como fabricado);
  la UI muestra el rótulo trilingüe `debug.build_banner` y el título `Ancient Wars: Sparta [DEBUG]`.
- **Trazas especiales Debug:** `[ALIS-DEBUG]` en el log para arranque/entorno, perfiles, selección
  y carga de misiones, override de desbloqueo, inicio de partida, guardado/carga/borrado, eventos
  clave (objetivos, oleadas, tecnología, equipo, capturas, fin de misión) y snapshots cada 5 s con
  el overlay F3 visible; las últimas 12 trazas se muestran también dentro del overlay de depuración.
- **Release listo para publicar:** sin override de misiones, sin tecnologías/equipos regalados,
  sin rótulo/trazas Debug y con el título normal; el progreso secuencial y la economía se conservan.
  `Program.cs` cambia el título de ventana según `#if DEBUG` y no usa reflexión ni APIs no AOT-safe.
- **Pruebas y verificación:** `test/Sim/DebugBuildTests.cs` (3 casos) cubre el override de selección
  y las banderas por configuración, el desbloqueo idempotente de tecnologías/equipos con bonos
  pasivos y el buffer de trazas condicional. Sample **322/322** en `net8.0` y `net10.0` tanto en
  `Debug` como en `Release`; 1037 claves EN/ES/FR idénticas; verificación visual Debug/Release y
  publicación AOT final.


## 2026-12-21 — Identidad Ancient Wars: Sparta y nuevo arte de interfaz

- **Nombre público:** `Program.cs`, menú, pantalla de carga, créditos, metadatos del ensamblado y
  bundle macOS usan **Ancient Wars: Sparta**; se elimina «Alis» del título y del tagline. El menú
  muestra `ANCIENT WARS` + `SPARTA` con el nuevo emblema; el bundle macOS se publica como
  `AncientWarsSparta.app` (display name `Ancient Wars: Sparta`).
- **Créditos y motor:** los créditos trilingües indican **ALIS Engine - https://www.alisengine.com**
  y la pila técnica (ECS de Alis, OpenGL 3.3, UI inmediata, assets empaquetados); el resto de la
  interfaz no usa la marca Alis como título del juego.
- **Icono y emblema propios:** `tools/generate_ui_assets.py` genera `Assets/Icon/app.bmp` y
  `Assets/Icon/app.ico` (PNG RGBA 256×256 incrustado) con un diseño original: marco de bronce con
  remaches, escudo espartano rojo con lambda dorada, casco corintio con penacho carmesí y lanzas
  cruzadas; `ui_emblem.bmp` es el nuevo escudo circular con lambda y remaches (sustituye el
  emblema anterior). El diseño no reutiliza ningún píxel del icono previo ni del juego original.
- **Interfaz más fiel al original:** `UiTheme` pasa a una paleta de piedra oscura, bronce, oro
  antiguo y carmesí; los **72 iconos** `ui_i_*.bmp` se redibujan sobre placas biseladas de
  obsidiana con marco de bronce y nuevos glifos clásicos (moneda con lambda, ánfora y espigas,
  casco corintio de población, martillo y cincel, pergamino con pluma, busto heroico, etc.).
  Se regeneran los **128 retratos** con fondo carmesí/ámbar y marco de bronce, los fondos de menú
  (templo, hoplitas, naves, estandartes) y campaña (columnata, grecas, estandartes, medallones),
  el anillo de minimapa con remaches y puntos cardinales, y las pantallas de carga existentes.
- **Pruebas y verificación:** 2 pruebas nuevas (`LocTests` de marca/créditos y URL;
  `ImageLoadingTests` de emblema, fondos y anillo) → sample **322/322** en `net8.0` y `net10.0`;
  **1037 claves** EN/ES/FR idénticas; capturas reales de menú, créditos, campaña y partida;
  publicación AOT `osx-arm64` con bundle `AncientWarsSparta.app` y nuevo icono `.icns`.


## 2026-12-21 — Wiki navegable: enlaces cruzados e historial

- **Enlaces cruzados automáticos:** `WikiCatalog` construye un índice localizado de entradas por
  nombre y alias de facción (`Sparta`/`Esparta`/`Sparte`, `Persia`, `Egipto`…) y resalta las
  menciones dentro de las líneas de todas las entradas (unidades, edificios, tecnologías, equipo,
  facciones, misiones y guías). `WikiLine.Links` guarda posición, longitud, categoría, id y nombre
  destino; los enlaces no se solapan, respetan límites de palabra, admiten plurales EN/ES/FR y
  omiten autoenlaces.
- **Render clicable:** `HudController.Wiki` dibuja cada segmento con fuente monoespaciada
  (`BitmapFont.Advance`), subrayado dorado, resaltado al pasar el ratón y tooltip «Abrir: …»;
  al hacer clic llama a `RtsGame.NavigateWikiLink(categoría, id)`. El ajuste de líneas conserva y
  recorta los intervalos de enlace por línea visual (`BuildWikiDisplayLines`).
- **Historial y navegación cómoda:** pilas Atrás/Adelante (hasta 64 posiciones) con botones en la
  barra inferior, `Backspace` para volver y `Alt+Izquierda`/`Alt+Derecha` (además de pestañas,
  lista, flechas, RePág/AvPág y F2/Esc). El historial se actualiza al cambiar de categoría,
  entrada o enlace y se limpia al abrir la wiki desde fuera.
- **Textos y pruebas:** nuevas claves trilingües `wiki.link_tip`, `wiki.history_back`,
  `wiki.history_forward` y pista `wiki.hint` actualizada (total **1037 claves** idénticas).
  `WikiCatalogTests` valida enlaces esperados, destinos existentes, rangos, no solapamiento,
  ajuste de líneas y localización ES; sample **322/322** en `net8.0` y `net10.0`. Captura real de
  la wiki verificada con enlaces subrayados y botones de historial.


## 2026-12-21 — Exportación Web (`browser-wasm`): WebGL2, OpenAL y persistencia en navegador

- **Perfil web del sample:** `Alis.Sample.Ancient.Wars.Sparta.csproj` activa un bloque solo para
  `RuntimeIdentifier=browser-wasm`: Mono WebAssembly sin AOT de escritorio, `WasmBuildNative=true`,
  `EmccFlags` con `FULL_ES3`/WebGL2 (`MAX_WEBGL_VERSION=2`, `MIN_WEBGL_VERSION=2` y
  `GL_ENABLE_GET_PROC_ADDRESS=1` en .NET 10), enlace `-lGL -lopenal` y los archivos de `src/web/`
  (`index.html`, `main.js` y los `NativeFileReference` de `alis_web.c`, `emscripten.c`, `libEGL.c`
  y `openal32.c` con `ScanForPInvokes`). `.config/Config.props` limita la lista de
  `RuntimeIdentifiers` cuando ya hay un RID y evita que el SDK web de .NET 8 fuerce `OutputType=Exe`
  en las bibliotecas referenciadas; los perfiles nativos Windows/Linux/macOS no cambian.
- **Host y puente nativo:** `src/web/index.html` contiene el canvas 1280×720, pantalla de carga y
  overlay de errores; `src/web/main.js` carga `_framework/dotnet.js` con `withModuleConfig({ canvas })`,
  llama a `runtime.runMain(getConfig().mainAssemblyName, queryArgs)` (compatible con la API de .NET 8
  y .NET 10) y mantiene el foco del teclado; `src/web/native/alis_web.c` implementa con
  `EM_JS` los eventos HTML5, consola, título/icono, pantalla completa, pointer lock, vibración y
  `localStorage`. Los stubs `emscripten.c`, `libEGL.c` y `openal32.c` permiten al runtime construir
  las tablas de P/Invoke de las bibliotecas Emscripten (`emscripten`, `libEGL`, `openal32`).
- **Bucle y entrada:** `ContextHandler` detecta `OperatingSystem.IsBrowser()` y arranca
  `Emscripten.SetMainLoopArg` con un callback `[UnmanagedCallersOnly]` y un `GCHandle`; al terminar
  cancela el bucle y ejecuta `OnStop`/`OnExit` una vez, sin `Thread.Sleep` en `browserwasm`.
  `WebAssemblyPlatform` registra callbacks `[UnmanagedCallersOnly]` (sin
  `Marshal.GetFunctionPointerForDelegate`), traduce coordenadas CSS a píxeles lógicos, conserva
  modificadores (`getModifierFlags` → `IModifierKeySource`), botones y rueda (`PollEvents` +
  `ConsumeMouseWheel`) y conecta foco/cierre/gamepads. `GraphicManager` elige
  `WebAssemblyPlatform` en `browserwasm` y usa el icono servido por el host (`app.ico`).
- **WebGL2:** `Gl.WebGLMode` y `Gl.AdaptShaderForWebGL` convierten GLSL 330/150 en GLSL ES 3.00
  (`#version 300 es` en la primera línea y precisión `highp`); `Sprite` y `BoxCollider` generan sus
  shaders ES y `Sprite.InitializeSharedResources` enlaza el programa antes de `GlUniform1I` (evita
  el `0x502` del primer frame). Se mantienen captura a BMP, overlay UI, partículas/sombras y Wiki.
- **Audio:** `Player.CheckOs()` usa `BrowserPlayer` en navegador; comparte un único dispositivo y
  contexto OpenAL, crea/libera `source`/`buffer` en `Stop`, soporta pausa/reanudación/bucle/volumen
  y consulta `AL_SOURCE_STATE` para `Playing`. En `browserwasm` la ganancia se aplica con
  `alisSetSourceGain(uint, int)` (evita P/Invoke float del intérprete) y en escritorio se conserva
  `alSourcef` y el evento inmediato de fin de reproducción; `WindowsPlayer` excluye sus interfaces
  COM/WASAPI del build web porque el generador de tablas P/Invoke de .NET 8 no acepta sus nombres
  COM generados.
- **Persistencia:** `PersistentStorage` mantiene `File`/`Directory` en escritorio y en navegador usa
  `window.localStorage` con prefijo `alis:` (`alisStorageGet/Set/Remove/Keys` y liberación con
  `alisStorageFree`). `ProfileStore`, `SaveStore` y perfiles múltiples leen/escriben a través de
  ella; el perfil web por defecto es `/alis/AncientWarsSparta/profile.json`. Sobreviven a recargas,
  cambio de idioma y `F5`.
- **Pruebas nuevas:** `4_Operation/Graphic/test/GlWebGLModeTests.cs` (5 casos de adaptación GLSL ES),
  `4_Operation/Audio/test/Players/BrowserPlayerLoopSemanticsTests.cs` (2 casos de liberación y
  pausa) y `test/Persistence/PersistentStorageTests.cs` (3 casos de la rama de escritorio);
  `GlWebGLModeTests` incluido en `Alis.Core.Graphic.Test` (**1583/2196**, 613 omitidas), audio
  **693/693** y sample **459/459** en `net8.0` y `net10.0` (Debug y Release; el presupuesto de
  rendimiento se ejecutó aislado por la carga de la máquina).
- **Verificación en navegador:** `dotnet publish -c Release -f net10.0 -r browser-wasm` (y
  `-f net8.0`) genera `src/bin/Release/<tfm>/browser-wasm/AppBundle/` y, servido por HTTP en Chrome
  headless con SwiftShader, inicia WebGL2 y shaders ES, pinta menú/partida/wiki, atiende
  ratón/teclado/`F5`, reproduce audio OpenAL sin errores, persiste claves `alis:` en `localStorage`
  (`profile.json`, `profiles/profile_player.json`, `saves/slot1.json`) y no emite trazas
  `[ALIS-DEBUG]` en Release; el build Debug conserva desbloqueo y trazas. Única advertencia
  esperada: `AudioContext` antes del primer gesto del usuario.
- **Siguiente paso:** mantener la compatibilidad web al añadir sistemas (probar cambios de input,
  audio y persistencia con el bundle `browser-wasm`) y conservar la publicación AOT nativa como
  compuerta de release en escritorio.


## 2026-12-21 — Ampliación de pruebas unitarias del sample y correcciones de ramas límite

- **93 casos nuevos en 13 archivos** (`test/Core/JsonReadTests.cs`, `test/Data/GameDataValidationTests.cs`,
  `test/Persistence/PersistenceEdgeTests.cs`, `test/Presentation/{LocalLobbyEdgeTests,RtsGameStateTests,SelectionStateTests,UiThemeAndHudTests,ViewSyncEventsTests}.cs`
  y `test/Sim/{MapGridAndVisibilityTests,SimModelHelpersTests,SimWorldAuraAndStatsTests,SimWorldQueryEdgeTests,SimWorldStatusEffectsTests}.cs`):
  cubren validación de datos y misiones, lectura JSON AOT-safe, niebla/`MapGrid`/`SimPhysics`,
  economía/recursos/entidades, auras y estadísticas, estados y pulsos, selección/grupos, lobby,
  HUD/tema/UI sin GL, navegación de menús/opciones/wiki, eventos de `ViewSync` y persistencia con
  casos corruptos o vacíos. Detalle en `07-plan-de-pruebas.md`.
- **Defectos corregidos:** `SimWorld.GetAuraMultiplier`/`RefreshCombatCaches` conservan el aura más
  fuerte aunque antes aparezca otra más débil de mayor radio; `LocalLobby.SetLocalName` calcula el
  índice de jugador local antes de modificar el nombre; `GameDatabase.TryBuilding/TryUnit/TryEquipment/TryTech`
  rechazan ids nulos o vacíos; `PersistentStorage.GetFiles` normaliza patrones nulos/vacíos; y
  `SimWorld.MatchCounterKey` ignora claves mal formadas sin lanzar excepción.
- **Verificación:** suite del sample **459/459** en `net8.0` y `net10.0`, Debug y Release (con
  `/tmp/alis_seq.runsettings` para aislar el presupuesto de rendimiento bajo carga); web
  `browser-wasm` y AOT `osx-arm64` revalidados tras los cambios.


## 2026-12-21 — Corrección de resolución, DPR y clics en la ejecución web

- **Síntoma:** en pantallas Retina (DPR 2×) el canvas de 1280×720 se dibujaba con un viewport GL de
  2560×1440, por lo que el juego se veía ampliado/recortado; además el canvas no se adaptaba al
  tamaño real del navegador al redimensionar y los clics dependían de un tamaño lógico fijo.
- **Cambios:** `index.html` hace que `#canvas` ocupe `100vw×100vh`. `alis_web.c` añade
  `syncCanvasToViewport`, `getViewportWidth/Height` y `getCanvasPixelWidth/Height`: el *backing
  store* se ajusta a `innerWidth×innerHeight × min(devicePixelRatio, 2)`, el CSS al viewport y se
  registra el evento `resize`. `WebAssemblyPlatform` sincroniza el canvas en inicialización,
  `SetSize`, resize y `GetWindowMetrics`, informando a `GraphicManager` de las dimensiones CSS y
  físicas reales. El puente de puntero actualiza `g_windowWidth/g_windowHeight` al sincronizar,
  de modo que clics/rueda/conversión a coordenadas lógicas coinciden en cualquier tamaño y DPR.
  En navegador, el perfil de resolución no fuerza un canvas más grande que la ventana.
- **Verificación:** `dotnet publish -c Release -f net10.0 -r browser-wasm` y pruebas en Chrome
  headless con `900×600` DPR 1×, `1920×1080` DPR 1× y `1280×720` DPR 2×: capturas nítidas sin
  recorte, canvas igual al viewport (`900×600`, `1920×1080`, `2560×1440` físicos a DPR 2×),
  navegación a campaña/wiki y cambio EN→ES→FR con clics escalados, resize en vivo
  (`900×600→720×510`, `1280×720→1024×612`) con canvas y layout actualizados, partida + `F5`,
  guardado en `localStorage` y 0 trazas `[ALIS-DEBUG]` en Release. Suite del sample **459/459** en
  `net8.0`/`net10.0` Debug/Release y pruebas `WebAssembly`/`EmscriptenWeb` del motor gráfico en
  verde (407/407 ejecutadas, 584 omitidas por plataforma).


## 2026-12-21 — Pulido de interfaz intuitiva y sin solapes (referencia PDF pp. 49–64)

- **Revisión visual completa:** se capturaron y revisaron todas las pantallas (`main`, `profile`,
  `campaign`, `loading`, `custom`, `options`, `load`, `save`, `credits`, `multiplayer`,
  `mp-create`, `mp-join`, `mp-room`, `game`, `pause`, `designer`, `wiki`, `chat`, `diplomacy`,
  `hidden`) en español, inglés y francés, más partida/pausa/diseñador a 1024×768 y 1920×1080, y
  se validó el bundle web en Chrome headless (900×600 y 1280×720 a DPR 2×).
- **Correcciones de composición:** placa de título segura por encima del friso; pies y botones
  por encima del friso inferior; `UiTheme.FitText` aplicado a botones y celdas; `DrawTextInput`
  con desplazamiento horizontal de la cola; campaña con subtítulo en su panel y scroll interior;
  partida personalizada con tabla, controles y resumen sin desbordes en francés; opciones con
  pestañas y nota de resolución en dos líneas; guardado/carga con columnas separadas; créditos
  centrados; multijugador y wiki con filas/paneles ajustados; HUD inferior ampliado de forma
  dinámica, títulos de retrato centrados, instrucciones completas, aviso tutorial envuelto y
  ayuda en dos columnas; pausa y diseñador dentro del área jugable sin tapar el HUD.
- **Pruebas y verificación:** nuevo caso `UiTheme_FitText_ShouldTruncateToAvailableWidth`; suite
  del sample **459/459** en `net8.0` y `net10.0`, Debug y Release. Capturas finales sin textos
  cortados fuera de panel ni solapes; web Release compilada y comprobada con selección de
  edificio, ayuda F1, campaña y clics escalados.


## 2026-12-21 — Partida personalizada de hasta 8 jugadores según la capacidad original del mapa

- **Análisis de mapas:** se mantuvieron las capacidades documentadas en el PDF original:
  `waterway`/The Waterway 8, `thirst`/Thirst 8, `six_roads`/Six Roads 6, `oasis`/Oasis 4,
  `archipelago`/Archipelago 4, `ancient_sign`/Ancient Sign 4, `over_the_river`/Over the River 2,
  `lake_of_war`/Lake of War 2 y `eternal_enmity`/Eternal Enmity 2. La pantalla de Partida
  personalizada limita ahora los rivales IA y plazas abiertas a `capacidad − 1` (hasta 7) y
  muestra una fila por asiento del mapa (1 humana + hasta 7 de IA/abiertas), en lugar de quedarse
  en 4 jugadores.
- **Generador de escaramuzas:** `SkirmishBuilder.MaxPlayers` pasa a 8; los contendientes se
  reparten sobre 8 anclas alrededor del mapa (esquinas, lados medios y ejes), con reserva de
  espacio, base y cuartel garantizados para todos los jugadores activos y búsqueda ampliada del
  cuartel si el radio corto está ocupado. Se corrigió además el selector de facción por defecto
  para que no entre en bucle al superar tres oponentes (se permiten facciones repetidas cuando ya
  están las tres presentes). Los equipos del modo personalizado ciclan 1–4.
- **Pruebas nuevas/actualizadas:** `CampaignTests` valida misiones de todas las combinaciones de
  capacidad (2–8), facciones, IA y plazas abiertas, construye una batalla con todos los asientos
  IA para cada uno de los 9 mapas, comprueba base y cuartel por jugador y ejecuta un mundo de 8
  jugadores; `RtsGameStateTests` cubre los ciclos de 0–7 rivales, plazas abiertas, equipos 1–4 y
  el recorte al cambiar a mapas de menor capacidad. Suite del sample **459/459** en `net8.0` y
  `net10.0`, Debug y Release.
- **Verificación web:** bundle `browser-wasm` Release publicado y probado en Chrome headless:
  Waterway muestra 8 asientos y permite configurar 7 rivales IA; al seleccionar Over the River la
  tabla se reduce a 2 asientos; al volver a Waterway con 7 IA se inicia la batalla de 8 jugadores
  con objetivos para los 7 cuarteles enemigos, sin errores ni trazas `[ALIS-DEBUG]`.

## 2026-12-21 — Multijugador en red para hasta 4 jugadores sobre Alis.Extension.Network (`F6-01`)

- **Módulo genérico:** se ampliaron `NetworkServerManager` y su interfaz con sesiones reales
  (`JoinSessionAsync`, `LeaveSessionAsync`, `GetSessionPlayers`, `BroadcastToSessionAsync`),
  enrutado de mensajes por `SenderId`/conexión, aviso y limpieza automática de desconexiones,
  envío seguro en cliente/transporte con resolución de hosts (`localhost`, IPv4/IPv6), tamaño de
  fragmentos y `NetworkPayloadMessage` AOT-safe. Se añadieron pruebas unitarias y de integración
  loopback reales (1151/1151 en `Alis.Extension.Network`) con cobertura de sesiones, sesiones
  cerradas/llenas, desconexiones, fragmentación, concurrencia, resolución DNS y errores.
- **Sample:** se referencia `1_Presentation/Extension/Network/src/Alis.Extension.Network.csproj`
  y se añaden `NetworkProtocol`, `NetworkAddress`, `NetworkMultiplayerSession`, `LocalLobby`
  sincronizado (hasta 4 plazas simultáneas), `SkirmishBuilder.BuildMultiplayer` (1–8 asientos,
  humanos + IA, objetivos ProtectBuilding/DestroyAll/SurviveTime por equipos, base y cuartel para
  cada uno) y `SimWorld.LocalPlayerId`/`LocalVictory` (la simulación usa siempre el primer humano
  como `HumanPlayerId` determinista). `RtsGame` integra el pump de red, crea la batalla en todos
  los pares y encola comandos locales en un lockstep de 30 Hz; el chat de partida viaja por la
  misma red con canal Todos/Aliados y la desconexión se refleja en la UI.
- **UI y textos:** navegador y formulario de creación con dirección de escucha editable, pantalla
  de unión con dirección de servidor, botón Actualizar/Buscar y listado de salas reales, sala con
  contador `jugadores/máximo`, chat y notas de red; nuevas claves EN/ES/FR (1037 claves idénticas),
  arreglo de truncados en tarjetas y `TextInputBuffer` admite `:`, `/`, `?`, `=`, `+`.
- **Pruebas:** sample **459/459** en `net8.0` y `net10.0` (Debug y Release), incluidas pruebas
  reales de loopback con 4 sesiones, sondeo/unión, rechazo del quinto jugador, capacidad 2,
  desconexión y reingreso, mutaciones/chat/Listo, lockstep de 4 mundos con `SimHash` igual,
  chat, salida de un invitado y continuación, mensajes malformados y ramas de error. Se añadieron
  `Multiplayer/*Tests` y se actualizaron `LocalLobbyTests`, `LocalLobbyEdgeTests`, `CampaignTests`,
  `RtsGameStateTests` y `TextInputBufferTests`.
- **Verificación:** capturas nativas Debug en español de `multiplayer`, `mp-create`, `mp-join` y
  `mp-room`; prueba entre dos procesos (anfitrión `mp-room` + invitado `mp-join`) con sala real
  descubierta y mostrada en la lista; publicación `browser-wasm` Release y AOT `osx-arm64`
  correctas sin diagnósticos ALIS/IL ni trazas `[ALIS-DEBUG]` en Release. En navegador el modo de
  red muestra el aviso de limitación de sockets de escucha y el modo un jugador sigue operativo.

## 2026-12-22 — Selector de facción previo a los menús de campaña

- **Flujo solicitado:** «Un jugador» (`OpenCampaignSelect`) y el icono de misiones o `M` en
  partida (`OpenCampaignSelectFromGame`) muestran primero `GameScreen.FactionSelect` con tres
  estandartes en el orden del juego original: **Espartanos, Egipcios, Persas** (índices internos
  0/2/1 según `FrontEndCatalog.Campaigns`), y al elegir facción se abre el selector de misiones
  existente (`GameScreen.CampaignSelect`) con sus flechas, lista, relato, dificultad y botones
  OK/Volver. `ChooseFaction` conserva la misión preferida del perfil o la actual si pertenece a la
  facción elegida y, si no, selecciona la primera de su cadena.
- **Retorno:** `GoBackFromFrontEnd` distingue si el selector se abrió desde el menú principal
  (vuelve a `MainMenu`) o desde la partida (vuelve a `InGame` con pausa visible); `M` alterna entre
  partida y selector de facción y `ResolveMusicState` mantiene la música de campaña también en
  `FactionSelect`.
- **Arte e interfaz:** `tools/generate_ui_assets.py` añade `make_faction_banners()` con medallones
  procedurales propios y genera `ui_faction_lacedaemonian.bmp`, `ui_faction_egyptian.bmp` y
  `ui_faction_persian.bmp` (280×500, orden de visualización Espartanos/Egipcios/Persas).
  `DrawFactionSelect` dibuja fondo de campaña, marco, placa de título, estandartes con resaltado
  de hover/selección, nombre y subtítulo localizados y botón Volver; soporta clic, `←`/`→`,
  `1`–`3` e `Intro`.
- **Datos y automatización:** cinco claves nuevas EN/ES/FR (`faction.select_title`,
  `faction.select.lacedaemonian`, `faction.select.egyptian`, `faction.select.persian`,
  `faction.back`) hasta **1037 claves idénticas**; `ALIS_RTS_SCREEN=campaign` (y alias
  `faction`/`factions`/`missions`) abre el selector de facción y
  `campaign-missions`/`campaign-select`/`mission-select` abre directamente el de misiones.
- **Pruebas y verificación:** `FrontEndCatalogTests` cubre orden, claves y estandartes;
  `RtsGameStateTests` añade `FactionSelector_ShouldPrecedeCampaignMissionMenuAndReturnSafely` y
  adapta la navegación; suite del sample **459/459** en `net8.0` y `net10.0`, Debug y Release.
  Capturas nativas AOT EN/ES/FR (`campaign` y `campaign-missions`, 1024×768, 1280×720 y
  1920×1080) revisadas sin solapes; publicación `browser-wasm` Release compilada y probada en
  Chrome headless sin errores; AOT `osx-arm64` sin diagnósticos ALIS/IL.

## 2026-12-22 — Icono de aplicación en pixel art con marco de bronce y lambda

- **Rediseño del icono:** se sustituye el icono de casco, escudo y lanzas por una composición
  cuadrada fiel a la referencia aportada: campo negro, marco de bronce biselado y lambda dorada
  grande centrada. Para conservar el estilo pixel art se dibuja en una rejilla lógica de 64×64
  con contorno oscuro, bisel de luz arriba/izquierda y sombra abajo/derecha, y se escala 4× por
  vecino más cercano a 256×256, sin suavizados ni píxeles ajenos.
- **Generación:** `tools/generate_ui_assets.py` (`make_app_icon`) vuelve a generar
  `Assets/Icon/app.bmp` y `Assets/Icon/app.ico` (PNG RGBA 256×256 incrustado); se retiran las
  funciones auxiliares del diseño anterior (`draw_spear` y `draw_app_helmet`). El icono resultante
  se propaga a `ApplicationIcon`, bundle macOS (`app.icns`) y bundle web (`app.ico`/`app.bmp`).
- **Verificación:** `app.bmp` y `app.ico` validados como 256×256 RGBA; revisión visual a 32, 64 y
  256 px y publicación AOT `osx-arm64` + `browser-wasm` correctas.

## 2026-12-22 — Física de juego sobre Alis.Core.Physic

- **Análisis del módulo:** `4_Operation/Physic/src/Alis.Core.Physic.csproj` (Box2D 2D con
  `WorldPhysic`, `Body`, `Fixture`, formas círculo/polígono, filtros por categorías, contactos,
  joints, controladores, broadphase de árbol dinámico, consultas AABB y raycasts) se validó con
  **4681/4681** pruebas en `net8.0` antes de integrarlo; no requirió cambios de API.
- **Sustitución:** se retiraron `Game/Sim/SpatialGrid.cs`, la rejilla `_unitGrid`/`_separationGrid`
  y `ApplySeparation`/`TryPush`; `SimWorld.Physics` usa `SimPhysics`, un adaptador determinista que
  mantiene todos los casos de uso existentes.
- **Cuerpos y estáticos:** unidades vivas como cuerpos dinámicos con círculo de radio 0,32,
  `FixedRotation`, `IgnoreGravity`, velocidad lineal fijada por tick y posición resuelta devuelta a
  `Unit.Pos`; terreno/agua/rocas con fixtures rectangulares fusionados por filas y marco exterior;
  un cuerpo estático por edificio (bloqueante/muro/puerta según definición) y por nodo, actualizado
  al construir, destruir, mejorar, cubrir o agotar nodos. Las trampas siguen sin bloquear.
- **Filtros y mecánicas:** categorías `Cat1`–`Cat8` para jugadores, `Cat9`–`Cat16` para puertas,
  `Cat17`–`Cat21` para agua/tierra/roca/edificio/muro y `Cat22` para el sensor unidad-unidad; se
  preservan cruce de muros por escalas/torres, puertas para dueño/aliados, navegación solo acuática
  de barcos y terreno solo terrestre. `IsLineWalkableFor` usa `WorldPhysic.RayCast` con filtro
  contextual; la adquisición de objetivos y las auras usan `QueryAabb` (las auras solo consultan
  desde proveedores para mantener el presupuesto); un fixture sensor con `OnCollision` aplica el
  empuje suave de hasta 0,03 casillas/unidad/tick sin bloquear pasillos ni puertas.
- **Guardado y determinismo:** `CreateSaveState` y `FromSave` reconstruyen el mundo físico frío en
  el mismo orden de cuerpos (terreno, nodos, edificios, unidades), por lo que el roundtrip de
  `SaveStoreTests` conserva `SimHash` exacto y las 3000 iteraciones de `DeterminismTests` y el
  lockstep multijugador siguen siendo idénticos. En Debug se referencia
  `Alis.Core.Physic.csproj`; en Release/AOT las fuentes de `4_Operation` entran por `Config.props`
  en `Alis`, por lo que la referencia condicional evita `CS0433` por tipos duplicados.
- **Pruebas y verificación:** nuevos `test/Sim/SimPhysicsTests.cs` (4: raycasts de muros/puertas/cruce
  de muros, dominio agua-tierra, separación suave por sensor y sincronización de colisionadores de
  nodos/edificios) y adaptación de `MapGridAndVisibilityTests`/`PerformanceBudgetTests` al
  broadphase de física; sample **459/459** en `net8.0`/`net10.0` Debug y Release, módulo de física
  **4681/4681**, presupuesto de 500 unidades + 200 edificios ≈2,7 ms en Debug. Publicación AOT
  `osx-arm64` sin diagnósticos ALIS/IL con captura nativa de partida y bundle `browser-wasm`
  Release compilado y probado en Chrome headless.

## 2026-12-22 — Estrellas amarillas de experiencia encima de las unidades

- **Indicador visual:** nuevo primitivo `UiTheme.DrawStar`/`DrawStarRow` con estrella pixel-art
  7×7 amarilla (`StarYellow`) y sombra oscura; `HudController.ExperienceStarCount` muestra 1–3
  estrellas según `VeteranLevel` para guerreros veteranos (clases ligera/media/pesada) y 1–6
  según `Level` para héroes; trabajadores, apoyo, asedio y muertos no muestran estrellas.
- **Render:** las estrellas se dibujan siempre encima de las unidades visibles (propias y enemigas
  con visibilidad de niebla) en una pasada independiente de las barras de vida, escaladas con el
  zoom entre 5 y 9 px lógicos; se retira el indicador antiguo de rombos y se conserva el texto de
  nivel del héroe por encima de su fila de estrellas.
- **Pruebas y verificación:** `ExperienceStars_ShouldUseHeroLevelsVeteranRanksAndDrawYellowPixelStars`
  cubre conteos de veteranos/héroes, límites, muertos/nulos y el trazado pixel-art; suite del sample
  **459/459** en `net10.0`; captura nativa Debug revisada en partida con estrellas sobre unidades.

## 2026-12-22 — Asedio, tripulación y bases fortificadas

- **Tripulación utilizable por el jugador:** `CrewCommand` ahora ordena caminar a los trabajadores
  lejanos (`UnitOrder.Crew`) y los incorpora al llegar a la máquina; el clic derecho con
  trabajadores sobre una máquina/arma estacionaria propia tripula, el clic derecho de unidades
  terrestres sobre nave/torre/escalas/carro embarca (`EmbarkCommand`) o monta (`MountCommand`), y
  la tarjeta de órdenes ofrece `Tripular x/y`, `Desembarcar (n)` y `Desmontar (n)`; la ficha de
  selección y el cursor contextual muestran tripulación/plazas y la acción disponible.
- **Escalas de asalto:** las tres escalas (`siege_ladders`, `persian_siege_ladders`,
  `egyptian_siege_ladders`) ganan dos plazas de pasajeros, mantienen un operario y cruzan murallas;
  desembarcan tropas al otro lado (prueba de cruce de muro con dos hoplitas).
- **Bases fortificadas:** las 12 misiones de campaña y las bases de IA de escaramuza incluyen
  anillo de muralla de piedra (27 muros, 26 en islas), puerta y dos trampas frente al acceso sur,
  generados por `SkirmishBuilder.FortifyBase`, `generate_campaigns.py` y `generate_assets.py`; el
  jugador conserva la construcción/reparación de defensas propias.
- **IA:** asigna los trabajadores libres más cercanos (radio 20) a máquinas sin tripulación,
  contabiliza operarios en camino y evita reenviar la orden cada tick; Egipto entrena también
  carro pesado y máquina lanzadora en su taller de asedio.
- **Pruebas y verificación:** nuevas pruebas de caminar a tripular, escalas con dos pasajeros,
  fortificación de campaña/escaramuza y órdenes de jugador; suite del sample **459/459** en
  `net8.0` y `net10.0` (Debug y Release), AOT `osx-arm64` y `browser-wasm` verificados.


## 2026-12-22 — Cinemáticas por campaña y misión con voz y subtítulos EN/ES/FR

- **Guion y datos:** nuevo `Assets/Data/cinematics.json` con 3 prólogos de campaña, 12 secuencias
  de misión (3 planos cada una) y una secuencia de escaramuza: 41 líneas originales traducidas a
  inglés, español y francés (47 claves nuevas en las tres tablas, total **1037 claves**).
  `CinematicCatalog` parsea el JSON con `JsonDocument` (AOT-safe), resuelve prólogos en el primer
  episodio de cada campaña y expone los ids de línea usados para registrar las voces.
- **Cámara y puesta en escena:** `CinematicCamera` resuelve anclas semánticas sobre el mundo vivo
  (`player_hq`, `player_hero`, `player_army`, `enemy_hq`, `enemy_gate`, `enemy_wall`, `enemy_army`,
  `map_overview`, `tile:x:y`), interpola centro/zoom con curvas de aceleración y añade deriva de
  cámara y sacudida decreciente por efecto (`dawn`, `battle`, `storm`, `sea`, `sand`, `smoke`,
  `march`). El HUD de carga (`GameScreen.Loading`) dibuja el mapa en vivo con letterbox, viñeta,
  tinte y partículas procedurales, tarjeta de título, contador de planos, subtítulos con revelado
  progresivo, barra segmentada y botones `Siguiente plano`/`Saltar`.
- **Voz localizada:** `tools/generate_cinematic_audio.py` genera 123 WAV mono 16 kHz (~32 MB) en
  `Assets/Audio/Voice/Cinematics/cine_<id>_<en|es|fr>.wav` con las voces del sistema macOS
  (`Daniel`, `Reed`, `Thomas`), pausas teatrales, tono grave por remuestreo, EQ de pecho,
  compresión, reverb de sala y duración ajustada de cada plano. `AudioCatalog` registra los 123 clips (catálogo total **289**, 206 en el bus de voces) y
  `GameAudio.PlayNarration`/`StopNarration` reproducen la línea activa; `RtsGame` la cambia al
  avanzar de plano, la repite si se pulsa `L` durante la cinemática y detiene la voz al omitir o
  terminar. `LoadingMusicState` reconoce los ids de las 12 misiones y la escaramuza usa la música
  de la facción elegida.
- **Flujo:** `RtsGame` convierte la antigua carga con `CampaignDialogue` en una cinemática
  autoavanzable y controlable (clic/`Intro`/`Espacio` siguiente plano, `Esc`/clic derecho omitir);
  al acabar restaura la cámara en la base propia (`FocusCameraOnHome`, ahora válido para las tres
  facciones) y arranca la batalla. `CampaignDialogue` se conserva para el catálogo de diálogos
  existente y sus pruebas.
- **Pruebas y verificación:** `test/Missions/CinematicTests.cs` (4 casos) cubre catálogo,
  localización/recurso de voces en los tres idiomas, reproducción/prólogo/avance/omisión, anclas e
  interpolación de cámara y helpers de fundido/subtítulo; `GameAudioTests` verifica los 289 clips y
  la narración. Suite del sample **459/459** en `net8.0` y `net10.0` (Debug y Release), AOT
  `osx-arm64` y `browser-wasm` verificados; captura nativa de `loading` revisada en español.

## 2026-12-22 — Estrellas de campaña, mapas especiales y unidades desbloqueables

- **Puntuación de estrellas:** nuevo `Game/Missions/MissionStars.cs` (máximo 3; 0 en derrota,
  proporcional a tareas cumplidas en victoria, 2 con victoria parcial y 3 solo con todas las
  tareas; `ProtectBuilding` cuenta como cumplida si el edificio sobrevive). `MissionRuntime` expone
  `Stars`/`CompletedTasks`/`TotalTasks` y `MissionEndedEvent` los incluye; la siguiente misión de
  una campaña solo se desbloquea con al menos 1 estrella (`MissionCatalog.IsUnlocked(profile, id)`).
- **Perfil y desbloqueos:** `PlayerProfile.MissionBestStars` guarda la mejor nota de 0–3 por misión;
  `ProfileStore` la serializa con el JSON de ALIS (`Alis.Core.Aspect.Data.Json`, AOT-safe), normaliza valores y
  compatibiliza perfiles antiguos (`CompletedMissions` recibe 1 estrella). `CampaignProgress`
  registra victorias sin bajar la mejor nota y calcula los desbloqueos; `CampaignRewardCatalog`
  define por facción un mapa especial, una unidad especial (campaña completada) y una unidad única
  (3 estrellas en las 12 misiones). El reinicio de progreso limpia también las estrellas.
- **Contenido nuevo:** 6 unidades (`spartan_royal_guard`, `spartan_myrmidon`,
  `persian_royal_cavalry`, `persian_savaran`, `egyptian_nile_guard`, `egyptian_royal_medjay`) con
  nombres/descripciones EN/ES/FR, sprites, hojas 6×6 y retratos procedurales propios (total
  **67 unidades**, 140 hojas, 137 retratos, 217 BMP de UI); se entrenan en el cuartel de su facción
  y quedan bloqueadas en simulación/HUD hasta cumplir el requisito. Tres plantillas especiales
  propias (`mission_special_hot_gates.json`, `mission_special_royal_road.json`,
  `mission_special_nile_delta.json`, espejos/rotaciones de mapas propios con clima y nodos
  ajustados) y 52 chunks de terreno nuevos (`special_hot_gates`, `special_royal_road`,
  `special_nile_delta`; total **154 chunks**), seleccionables en Partida personalizada al completar
  la campaña correspondiente (3 mapas especiales, 12 mapas en total).
- **Interfaz y flujo:** `RtsGame` aplica los desbloqueos del perfil al crear/cargar la partida,
  registra la victoria de campaña, guarda el perfil y anuncia mapas/unidades/misiones nuevas;
  `FrontEndCatalog` añade `SpecialMaps`/`AllMaps`; el selector de campaña muestra estrellas y panel
  de recompensas; resultados muestra estrellas, tareas y desbloqueos; el listado de fuerzas del
  cuartel indica unidades bloqueadas y su requisito; Partida personalizada muestra los 12 mapas con
  etiqueta especial/bloqueada. Nuevas claves EN/ES/FR (**1068** claves idénticas).
- **Persistencia/determinismo:** `PlayerState.UnlockedUnits` (solo unidades de recompensa de la
  facción) se aplica a jugadores humanos en partidas locales; las órdenes de entrenamiento de una
  unidad bloqueada se rechazan con `alert.unit_locked`; `SaveState`/`SaveStore` y `SimHash` incluyen
  el conjunto ordenado para roundtrip exacto; en red no se aplican desbloqueos de perfil local.
- **Pruebas y verificación:** nuevo `test/Missions/CampaignStarsTests.cs` (7 casos) y ampliación de
  `ProfileStoreTests`, `FrontEndCatalogTests` y `RtsGameStateTests`; suite del sample **467/467** en
  `net8.0` y `net10.0` (Debug y Release), AOT `osx-arm64` y `browser-wasm` verificados; capturas
  nativas revisadas del selector de campaña (estrellas y recompensas) y de la partida personalizada
  (12 mapas con mapas especiales bloqueados/desbloqueados) y humo web en Chrome headless.

## 2026-12-22 — Migración completa del sample al JSON de ALIS

- **Sin `System.Text.Json`:** eliminado `using System.Text.Json;` de todo el código del sample y de
  sus pruebas. La lectura usa `Alis.Core.Aspect.Data.Json.JsonNativeAot`
  (`ParseJsonToDictionary`/`ParseStringDictionary`) a través de `Game/Core/AlisJson.cs`
  (`JsonDocument`, `JsonElement`, `JsonValueKind`, `JsonProperty`) y `Game/Core/JsonRead.cs`; la
  escritura usa `JsonWriter`/`JsonWriterOptions` del mismo helper AOT-safe (sin reflexión ni
  serializador de `System.Text.Json`). Se conservan comentarios, comas finales, escapes, listas,
  objetos anidados y compatibilidad con los JSON de perfil/guardado/red/datos/misiones/cinemáticas.
- **Archivos migrados:** `Core/JsonRead.cs`, `Core/AlisJson.cs` (nuevo), `Data/GameDataJson.cs`,
  `Missions/CampaignDialogue.cs`, `Missions/CinematicCatalog.cs`,
  `Persistence/ProfileStore.cs`, `Persistence/SaveStore.cs`,
  `Multiplayer/NetworkProtocol.cs` y `test/Core/JsonReadTests.cs`.
- **Verificación:** suite del sample **467/467** en `net8.0`/`net10.0` (Debug y Release), AOT
  `osx-arm64` y `browser-wasm`; documentación actualizada para reflejar el uso obligatorio de
  `Alis.Core.Aspect.Data.Json`.

## 2026-12-22 — Unidades 2,5D en 8 direcciones, fachadas de edificios y HUD fiel al original

- **Unidades direccionales (2D con efecto 3D):** las 67 hojas de unidad pasan de una vista
  frontal/espejada a **6×30** (6 clips × 5 vistas canónicas: sur, sureste, este, noreste y norte).
  `AnimationLibrary.UnitDirection(facing)` convierte el rumbo de simulación en una de las 8
  direcciones (0=S, 1=SE, 2=E, 3=NE, 4=N, 5=NO, 6=O, 7=SO), las occidentales se espejan en
  `ViewSync` y al girar se conserva el frame actual con `SpriteAnimationPlayer.ReplaceClip`. Las
  vistas laterales/diagonales aplican compresión de silueta, inclinación, luz de borde y sombreado
  térmico; la vista norte superpone espalda/capa y yelmo trasero. Afecta a infantería, héroes,
  obreros, caballos, camellos, elefantes, carros, naves, máquinas y pantera.
- **Edificios y terreno:** las 67 hojas de edificio pasan a **4×8** (idle/active × 4 fachadas
  2,5D: frente, espejo, oblicua comprimida y espejo oblicuo con sombreado volumétrico y luz
  lateral); `ViewSync.BuildingFacadeDirection` elige una fachada determinista por posición para
  dar variedad al asentamiento. El terreno se repinta con paleta de tierra/roca apagada, más capas
  de grano, hierba, grietas, vetas de roca, ondas y espuma; el anillo del minimapa se rediseña con
  banda de greca, remaches dorados, medallones cardinales y fondo exterior transparente.
- **Interfaz cercana a la captura original:** `UiTheme` incorpora greca griega (`DrawMeander`),
  esquinas ornamentadas, paneles con doble marco bronce/oro y botones con remaches/bisel; el HUD
  de partida deja de usar bandas opacas a todo lo ancho y pasa a **paneles flotantes translúcidos**:
  objetivos con icono de pergamino, minimapa circular ornamentado sin fondo cuadrado, tira de
  recursos enmarcada, tira lateral de botones del minimapa y rejilla de órdenes 4×3 con marco de
  greca y huecos biselados. El panel de selección se limita a 780 px lógicos en pantallas
  ultra-anchas para no estirarse.
- **Resoluciones y opciones sin roturas:** `MacWindow.SetSize` limita y recentra la ventana dentro
  del escritorio visible (`NSScreen.visibleFrame`), evitando que elegir 2560×1440 en una pantalla
  1920×1080 deje controles fuera; pausa, resultados y diplomacia calculan su alto/posición según
  el área lógica disponible (probado con escala UI 1,3×). Se revisaron capturas reales en las 6
  resoluciones (1024×768, 1280×720, 1366×768, 1600×900, 1920×1080, 2560×1440) de opciones,
  partida personalizada, misiones, pausa, partida demo y HUD, comprobando paneles, minimapa,
  unidades direccionales, edificios, sombras, bordes y marcos.
- **Pruebas y verificación:** `AnimationTests` (mapeo de 8 direcciones, espejo, facades y
  `ReplaceClip`), `ArtScaleTests` (hojas 6×30/4×8 y píxeles distintos por dirección/fachada),
  `ScreenLayoutTests` (las 6 resoluciones, métricas irregulares y escala UI) y resto de la suite:
  **480/480** pruebas en `net8.0`/`net10.0` (Debug y Release), AOT `osx-arm64` y `browser-wasm`.

## 2026-12-22 — Panel de objetivos de campaña ocultable y persistente

- **HUD de partida:** el panel de objetivos de campaña incorpora un botón `panel_hide` en su
  cabecera para ocultarlo cuando el jugador necesite despejar la vista. Al ocultarlo se mantiene
  una pestaña compacta `OBJETIVOS` (`panel_show`) en la esquina superior izquierda para volver a
  mostrarlo con un clic; los avisos/alertas siguen visibles debajo de esa pestaña. El estado se
  expone como `RtsGame.ObjectivesHudVisible` y `ToggleObjectivesHud()` guarda la preferencia en el
  perfil (`PlayerProfile.ShowObjectivesHud`, por defecto `true`, compatible con perfiles antiguos y
  restaurado por `ResetOptions`).
- **Opciones:** nueva fila «Mostrar panel de objetivos» en la pestaña Juego, con el mismo estado
  persistente; al cambiar de perfil o idioma se aplica inmediatamente. Tres claves trilingües
  nuevas (`options.objectives_hud`, `hud.hide_objectives_tip`, `hud.show_objectives_tip`), total
  **1071 claves** EN/ES/FR.
- **Pruebas y verificación:** `RtsGameStateTests.ObjectivesHud_ShouldTogglePersistAndResetVisibility`
  y el roundtrip de `ShowObjectivesHud` en `OptionsAndRemapTests`; suite **481/481** en `net10.0`
  Debug; capturas reales de partida con objetivos visibles/ocultos y de Opciones → Juego revisadas.

## 2026-12-22 — Consejos de partida activables y desactivables en caliente

- **HUD de partida:** nuevo botón de bombilla en la barra superior (`ui_i_tips.bmp`, icono
  procedural original) que alterna `ShowTutorialHints` en caliente; la propia tarjeta de consejo
  incorpora además un botón `panel_hide` para ocultarla al instante. El estado se expone como
  `RtsGame.TutorialHintsVisible` y `ToggleTutorialHints()` guarda la preferencia en el perfil
  (`PlayerProfile.ShowTutorialHints`, por defecto `true`) y reproduce aviso de apertura/cierre.
- **Opciones:** la fila de la pestaña Juego se renombra a «Consejos de partida» (EN «Gameplay
  tips», FR «Conseils de jeu») y sigue el mismo estado persistente; se restauran activados con
  `ResetOptions`. Dos claves nuevas (`hud.hide_tips_tip`, `hud.show_tips_tip`) y 1073 claves
  idénticas EN/ES/FR; la fila superior pasa a nueve iconos de 23 px para encajar el nuevo botón
  sin solaparse con el viento.
- **Pruebas y verificación:** `RtsGameStateTests.TutorialHints_ShouldTogglePersistAndResetVisibility`
  y roundtrip de `ShowTutorialHints` en `OptionsAndRemapTests`; suite **482/482** en `net10.0`
  Debug; capturas reales de partida con consejos visibles/ocultos y de Opciones → Juego revisadas.

## 2026-12-22 — Antorchas de fuego contra edificios y murallas, deterioro y reparación

- **Combate contra estructuras:** toda unidad que ataca un edificio o muralla lanza ahora una
  antorcha de fuego (`AttackEvent.Torch`); el impacto inflige el daño del arma y prende la
  estructura (`Building.IsBurning`, `BurnTime` con `SimConstants.TorchBurnSeconds = 120 s`).
  `ViewSync.AddTorchProjectile` usa el clip `fire` de `fx_world.bmp` con estela de brasas y humo
  (`ParticleEffects.EmitTorchTrail`) e impacto ígneo (`EmitTorchImpact`), y `RtsGame` reproduce
  `hit.building` + `fire.crackle`. Las vistas de edificio muestran fuego y humo mientras arde,
  aunque la salud sea alta.
- **Deterioro gradual y reparación:** `UpdateFires` aplica 1 hp/s (×1,6 en estructuras vulnerables
  al fuego, ×0,5 con lluvia) mientras la estructura siga ardiendo; `UpdateRepair`, `TryAutoRepair`
  y `HandleRepair` aceptan edificios en llamas incluso a salud completa, apagan el fuego al llegar
  el trabajador (`ExtinguishBuilding`) y restauran salud con madera. El estado sigue usando
  `Building.BurnTime` (sin cambios de esquema; guardado y `SimHash` siguen siendo compatibles).
- **Textos y pruebas:** `wiki.guide.defenses.body` actualizado en EN/ES/FR (1073 claves idénticas);
  nuevo `test/Sim/TorchSiegeTests.cs` (5 casos: muro de madera, muro de piedra y edificio con
  antorcha y deterioro; reparación que sofoca y cura; roundtrip de guardado con fuego activo) y
  comprobaciones de `TorchProjectile`/`AddTorchProjectile` en `AnimationTests` y
  `ViewSyncEventsTests`. Suite **487/487** en `net8.0`/`net10.0` Debug y Release; AOT `osx-arm64`
  y `browser-wasm` verificados.

## 2026-12-22 — Cursor contextual con iconos de acción

- **Puntero propio:** el puntero del sistema se oculta cuando el juego dibuja el cursor
  (`ICursorVisibilityPlatform` opcional en `INativePlatform` + `GraphicManager.SetCursorVisible`,
  implementado en macOS/CoreGraphics, Windows/`ShowCursor`, Linux/X11 y web/canvas). `HudController`
  dibuja `ui_cursor_arrow.bmp` o el icono de la acción bajo el ratón y expone `CurrentCursorIcon`.
- **Acciones cubiertas:** el mundo resuelve `axe` al talar árboles, `hunt` al cazar, `attack` al
  señalar enemigos, `repair` en edificios dañados, `build` en obras/colocación, `move` al mover,
  `worker` para asignar tripulación y `mount`/`embark` para transporte; la rejilla 4×3, menús,
  opciones, wiki, overlays y campos de texto adjuntan su icono a cada `Region` de hover. Se añaden
  `ui_i_axe.bmp`, `ui_i_move.bmp`, `ui_i_mount.bmp`, `ui_i_embark.bmp` y `ui_cursor_arrow.bmp`
  (223 BMP de UI, 77 iconos), generados por `tools/generate_ui_assets.py`; sin claves nuevas de
  texto (1073 claves EN/ES/FR) y sin cambios de simulación, guardado ni `SimHash`.
- **Pruebas y verificación:** `RtsGameStateTests.Hud_ShouldResolveContextualCursorIconsOverWorldAndHud`
  y `UiThemeAndHudTests.ContextualCursorIcons_ShouldMapActionsAndExposeArtwork`; suite
  **489/489** en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`.

## 2026-12-22 — Iconos de edificio, correcciones visuales y desbloqueo lógico de construcciones

- **Iconos únicos de construcción:** `tools/generate_ui_assets.py` genera ahora 70 iconos
  32×32 únicos (`ui_i_b_<id>.bmp`) a partir de cada sprite de edificio, con silueta, sombra y
  marco de obsidiana/bronce. La paleta de los ilotas (`DrawBuildGridHud`) deja de usar retratos
  genéricos y muestra estos iconos; el cursor usa el mismo icono único al pasar sobre cada
  construcción. `UiTheme.DrawIconCell` conserva la proporción cuadrada y reserva espacio para la
  etiqueta de coste, evitando iconos deformados.
- **Iconos corregidos:** se rediseñan `gather` (cesta de cosecha con espigas), `sell` (monedas con
  flecha verde de ganancia) y `train` (yelmo con cresta y placa verde), más claros a 32 px; se
  mantienen `axe`, `move`, `mount`, `embark` y el resto de iconos de acción.
- **Desbloqueo lógico:** `SimWorld.IsBuildingUnlocked` comprueba que el edificio prerrequisito
  esté completado (`requiresBuilding`, incluyendo formas mejoradas `palace`, `sanctuary` y
  `palace_of_the_pharaoh`) y que la tecnología esté investigada (`requiresTech`).
  `GetUnlockedBuildings` alimenta la paleta de los ilotas, que solo muestra las construcciones
  disponibles; `RtsGame.IsPlacementValid`, `BeginPlacement`, la IA y las alertas usan el mismo
  predicado. `gamedata.json` define cadenas por facción: economía básica, cuartel/campo de tiro,
  taller, muros de piedra tras cuartel, puertas/trampas tras muro de piedra, asedio tras taller de
  asedio, herrería/arena/gimnasio con tecnologías (`discipline`, `spartiate_mobilization`),
  caballería/astilleros tras edificios previos y edificios avanzados persas/egipcios tras
  tecnologías (`dual_sword_combat`, `aishma`, `spirit_shift`, `improved_balance`,
  `strength_of_the_nile`). La rejilla de investigación filtra tecnologías de la facción y marca
  las que aún requieren otra tecnología.
- **Pruebas y verificación:** nuevos `test/Sim/UnlockProgressionTests.cs` (4 casos),
  `UiThemeAndHudTests.BuildingIcons_ShouldProvideUniqueArtworkForEveryBuildableStructure` y
  `RtsGameStateTests.Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked`;
  suite **495/495** en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`;
  290 BMP de UI (144 iconos, incluidos 67 de edificio).

## 2026-12-22 — Vista previa táctica de mapas en Partida personalizada

- **Datos de vista previa:** `SkirmishBuilder.BuildPreview` reutiliza la colocación determinista
  de `Build` y devuelve `SkirmishPreview` (`SkirmishPreview.cs`) con terreno, nodos, bases
  iniciales por jugador y contadores de madera/oro/comida; no modifica la simulación ni el
  guardado.
- **Interfaz:** `HudController.MapPreview.cs` dibuja el mapa real con colores de terreno, nodos,
  bases numeradas con el color configurado y leyenda de recursos/bases; `DrawCustomGame` muestra
  además tamaño en casillas, descripción y dificultad en un diseño sin solapes. La vista previa se
  cachea por mapa/facciones/rivales y se actualiza al cambiar la configuración.
- **Textos, pruebas y verificación:** 5 claves nuevas EN/ES/FR (1078 idénticas); nuevos
  `test/Missions/MapPreviewTests.cs` (2) y
  `RtsGameStateTests.CustomGame_ShouldRenderTacticalMapPreviewAndRefreshLegend`; suite
  **498/498** en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`;
  captura nativa de `custom` revisada.

## 2026-12-22 — Pantalla completa por defecto y opción Ventana

- **Motor:** nuevo contrato opcional `IWindowModePlatform` (`SetFullscreen`/`IsFullscreen`) y
  `GraphicManager.SetFullscreen`/`IsFullscreen`; implementado en macOS (`toggleFullScreen:` con
  control de transición), Windows (ventana `WS_POPUP` sobre `rcMonitor`), Linux (mensaje EWMH
  `_NET_WM_STATE_FULLSCREEN`) y web (Fullscreen API).
- **Juego:** `PlayerProfile.Windowed` (falso por defecto) y persistencia en `ProfileStore`;
  `RtsGame.ApplyResolutionFromProfile` abre en pantalla completa salvo `Windowed=true`, y
  `ToggleWindowMode` en Opciones → Vídeo → Modo de pantalla alterna y guarda la preferencia. En
  macOS la resolución de ventana se aplica tras completar la salida de pantalla completa.
- **Textos, pruebas y verificación:** 4 claves EN/ES/FR nuevas (1082 idénticas); pruebas de
  persistencia y alternancia en `MultiProfileAndOptionsTests`/`RtsGameStateTests`; suite
  **498/498** en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`;
  verificados arranque por defecto a pantalla completa (3840×2160 framebuffer) y perfil
  `Windowed=true` a 1280×720, con captura nativa de Opciones.

## 2026-12-22 — Unidades de exhibición en Partida personalizada

- **Composición inicial:** cada participante (humano o IA, también en multijugador) recibe además
  de sus trabajadores y soldados un caballo de su facción con jinete, una montura especial con sus
  jinetes (carro de batalla lacedemonio, elefante de guerra persa o carro pesado egipcio, con
  conductor cuando lo requiere) y una máquina de asedio con tripulación (catapulta, ariete persa o
  lanzapiedras).
- **Datos y simulación:** `StartUnitDef` añade `carrierIndex` y `asCrew` (parseados en
  `GameDataJson` y validados en `GameDatabase.ValidateMission`); `SimWorld.Initialize` monta
  jinetes y asigna tripulación tras crear las unidades iniciales, conservando guardado y
  `SimHash`; `SkirmishBuilder.FindUnitSpot` busca en anillos de hasta radio 12 para colocar los
  grupos sin solapes.
- **Pruebas y verificación:** nuevo `test/Missions/SkirmishStartingForcesTests.cs` (4 casos:
  3 facciones + multijugador); suite **502/502** en `net8.0`/`net10.0` Debug y Release, AOT
  `osx-arm64` y `browser-wasm`; 1082 claves EN/ES/FR sin cambios.

## 2026-12-22 — Paleta de construcción con bloqueados visibles

- **Paleta de los ilotas:** `DrawBuildGridHud` y la paleta heredada muestran todo el catálogo
  construible de la facción con sus iconos únicos: primero las construcciones desbloqueadas y
  después las bloqueadas atenuadas con etiqueta `LOCK`, cursor propio y tooltip con edificio o
  tecnología requeridos; las bloqueadas no inician colocación. `CycleBuildPalette` pagina el
  catálogo completo.
- **Pruebas y verificación:** ampliada
  `RtsGameStateTests.Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked`
  para comprobar icono de bloqueado, etiqueta `LOCK` y clic rechazado; suite **502/502** en
  `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`.

## 2026-12-22 — Yacimiento de oro junto a cada base en Partida personalizada

- **Mapas personalizados:** `SkirmishBuilder.EnsureBaseGoldNodes` añade un nodo `gold` propio
  cerca de la base de cada participante (humano o IA, también en multijugador) en la primera
  celda libre más próxima a esa sede que a cualquier otra, sin solapar edificios, muros ni
  unidades; la vista previa táctica refleja los nuevos nodos.
- **IA justa:** `AiDirector.FindOwnGoldNode` elige el depósito más cercano a la sede de la IA y
  descarta los que estén más cerca de otra base, evitando que construya la mina junto a la base
  del jugador; se mantiene el soporte de mapas de campaña con depósitos más lejanos.
- **Pruebas y verificación:** nuevo `test/Missions/SkirmishGoldDistributionTests.cs` (2 casos:
  nodo propio por base en todos los mapas/capacidades y mina de la IA lejos de la base humana);
  suite **504/504** en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`;
  1082 claves EN/ES/FR sin cambios.

## 2026-12-22 — Mapas más grandes, únicos y decorados

- **Layouts propios:** nuevo `tools/map_layouts.py` con **25 layouts deterministas** (24 públicos + 1 campo de pruebas solo Debug) y zonas seguras
  de bases/anclas. Las **12 misiones de campaña** tienen mapa y `mapId` propios: `mountain_pass`,
  `persian_heartlands` y `nile_valley` (56×40) y las nueve misiones `sparta_*`/`persia_*`/`egypt_*`
  (48×40). Los **9 mapas personalizados** dejan de reutilizar plantillas de campaña: cada uno usa
  `mission_custom_*.json` con `mapId` `custom_*` y tamaño propio (Waterway/Thirst 56×40, Six Roads
  48×40, Oasis/Archipelago/Ancient Sign 48×32, Over the River/Lake of War/Eternal Enmity 40×32);
  las **3 plantillas especiales** (`special_hot_gates`, `special_royal_road`, `special_nile_delta`)
  tienen layout propio de 48×32/48×40. `MissionCatalog.CustomTemplates` +
  `FindCustomTemplate`/`FindTemplate`, `GameDatabase.LoadMission` y `FrontEndCatalog.Maps` usan
  plantillas propias; la vista previa táctica y `SkirmishBuilder` trabajan sobre los mapas reales.
- **Más profundidad sin saturar:** ríos con vados, deltas, costas, oasis/pozos, islas con calzadas,
  pasos y crestas; más nodos por mapa (16–22 madera, 4–7 oro y 5–9 caza) colocados de forma
  determinista lejos de edificios, unidades, muros y anclas; `prepare_bases` solo sustituye roca/agua
  por terreno pisable. Las bases opuestas quedan conectadas por tierra transitable en los 25 mapas (24 públicos + 1 de pruebas Debug).
- **Terreno y decoración temática:** `tools/generate_terrain_assets.py` añade transiciones de orilla
  y borde de bosque, sombras fundidas y **12 decoraciones procedurales temáticas por mapa**
  (columnas, escudos, estandartes de facción, braseros, mosaicos, obeliscos, palmeras, altares,
  ánforas, huesos, pecios, juncos, conchas o flores), evitando bases, nodos y anclas. Los chunks se
  escriben como **BMP indexados de 8 bits** (≤256 colores, ~65 KB) para mantener el repositorio y
  el empaquetado ligeros: **748 chunks** para los 25 `mapId` (24 públicos + 1 de pruebas Debug; se eliminan 72 chunks obsoletos de
  `coast`/`desert`/`plain`/`islands`). `generate_assets.py` enriquece además los tiles base de
  hierba, arena, agua, roca y bosque.
- **Textos y datos:** 11 claves `wiki.map.*` nuevas por idioma (**1093 claves EN/ES/FR idénticas**)
  para los `mapId` de campaña; `mission_thermopylae/persia/egypt` regeneradas con sus mapas 56×40.
- **Pruebas y verificación:** nuevo `test/Missions/MapLayoutTests.cs` (3 casos: tamaños/unicidad/
  nodos, existencia de los 748 chunks 256×256 en `assets.pack`, conectividad de bases) y conteos
  actualizados en `GameDataTests`/`CampaignTests`/`CampaignStarsTests`; suite **507/507** en
  `net8.0`/`net10.0` Debug y Release; AOT `osx-arm64` y `browser-wasm` publicados; capturas nativas
  AOT de Partida personalizada (Waterway 56×40 con 8 plazas y preview) y de `sparta_coast` revisadas.

## 2026-12-22 — HUD de partida depurado y confirmaciones antes de salir o abandonar

- **Barra superior limpia:** `HudController.Skin.cs` reduce los nueve accesos rápidos de partida a
  solo los dos que aplican dentro de la batalla: **ayuda** y **silencio/audio** (retrato de héroe
  incluido). Campaña/misiones, opciones, idioma, depuración, registro de eventos, wiki y consejos
  dejan de aparecer en la barra superior; siguen accesibles desde la pausa, Opciones o sus teclas
  (`M`, `F1`, `F2`, `F3`, `F12`).
- **Opciones sin cambios de ventana en partida:** cuando Opciones se abre desde una batalla se
  ocultan resolución, modo de pantalla y la pestaña Red (solo quedan Vídeo/Audio/Juego/Controles),
  se muestra una nota indicando que el modo de pantalla y la resolución se gestionan desde el menú
  principal, y **Restaurar valores** conserva `Resolution`/`Windowed` y no llama a
  `ApplyResolutionFromProfile`.
- **Confirmaciones modales:** nuevo estado `ConfirmDialogVisible` en `RtsGame` (`AskConfirmation`,
  `AcceptConfirmation`, `CancelConfirmation`, `HasUnfinishedBattle`) y `HudController.Confirm.cs`
  que dibuja un panel centrado sobre cualquier pantalla, limpia las regiones inferiores, bloquea
  clic/teclado de fondo y pausa la simulación (también la red). Se pide confirmación con
  Sí/Cancelar (Intro/Esc) antes de: salir del juego (menú/pausa/Esc), abandonar al menú principal,
  reiniciar escenario, cambiar de misión/Campaña, cargar sobre una batalla sin guardar,
  sobrescribir una ranura ocupada, borrar una ranura, borrar un perfil, reiniciar progreso o dejar
  una sala multijugador. Las acciones directas de bajo nivel usan `...Now` internos para no
  duplicar diálogos.
- **Textos, pruebas y verificación:** 34 claves nuevas EN/ES/FR (`confirm.*` y
  `options.in_game_window_note`; **1127 claves idénticas**). Nuevas pruebas en
  `RtsGameStateTests` para abandonar/salir/reiniciar/cambiar misión con cancelación y aceptación,
  render del diálogo, sobrescritura/borrado/carga de ranuras, opciones en partida y reset sin
  cambiar ventana; cursor de barra superior actualizado a ayuda/audio. Suite **512/512** en
  `net8.0`/`net10.0` Debug y Release; AOT `osx-arm64` y `browser-wasm` publicados; captura nativa
  AOT de partida revisada con la barra superior limpia.

## 2026-12-23 — Pulido global de UI: tooltips opacos, sin solapes y textos ajustados

- **Tooltips legibles:** `HudController.DrawTooltip` cambia el fondo translúcido por uno **opaco**
  (`Color(6, 8, 11, 255)`) con borde dorado, filete interior, sombra y relleno de 10 px; envuelve
  el texto a 46 columnas, parte palabras largas en `Wrap` y mantiene la caja dentro del viewport.
- **Menú principal sin título partido:** el emblema y el título (`ANCIENT WARS` / `SPARTA` /
  subtítulo) viven en una **placa opaca propia** con marco, filete y ornamento, situada **debajo**
  de la franja superior (`y = 74`), con `FitText` para los tres idiomas; el emblema de 104×104 y
  los textos ya no cruzan la línea del menú.
- **Sin solapes en HUD y overlays:** el icono de trabajadores ociosos deja la columna lateral del
  minimapa y se coloca encima de ésta; el registro F12 se dibuja a la derecha (sin tapar objetivos
  ni avisos) y antes de pausa/fin; el panel de diplomacia se desplaza para dejar libre la columna
  de objetivos; el consejo tutorial se oculta cuando hay algún overlay modal o de juego (chat,
  diplomacia, registro, diseñador, confirmación); `InkSolid` pasa a alfa 255 para que los paneles
  sólidos no transparenten el fondo.
- **Textos e iconos dentro de su celda:** anchos reales en píxeles para descripciones/notas de
  Opciones, Partida personalizada, Cargar/Guardar, Multijugador (crear/unirse), perfiles y créditos;
  `FitText` en filas de sesiones, mapa de sala, logros de perfil, avisos de estado y ayudas de wiki
  y cinemáticas; los textos de nombres/equipo del diseñador y la pista de Partida personalizada se
  separan del borde; los tooltips de mejora de edificio usan el nombre localizado; la lista de
  salas de Unirse muestra como máximo 5 filas centradas en la selección.
- **Pruebas y verificación:** nuevas pruebas `MainMenu_ShouldRenderUnsplitOpaqueTitleAndOpaqueClampedTooltip`,
  `HudOverlays_ShouldHideTutorialAndAvoidObjectivesColumn` (RtsGameStateTests) y
  `HudController_Wrap_ShouldSplitLongWords` (UiThemeAndHudTests); suite **512/512** en
  `net8.0`/`net10.0` Debug y Release; AOT `osx-arm64` y `browser-wasm` publicados; capturas nativas
  AOT revisadas del menú principal, Partida personalizada ES, diplomacia FR y capturas Debug ES/FR
  de todas las pantallas. Sin cambios en las 1127 claves EN/ES/FR.

## 2026-12-23 — Reentrenamiento pagado y temporizado del equipo

- **Regla de simulación:** cambiar el loadout de una unidad ya entrenada deja de ser gratis.
  `EquipCommand` se sustituye por `RetrainUnitCommand` (`buildingId`, `unitIds`, `unitDefId`,
  `loadout`); `SimWorld.HandleRetrainUnit` exige un edificio propio completo que entrene la clase,
  valida y cobra de forma atómica recursos y stock de botín por copia con
  `UnitDesigner.PlanRetrain`, y bloquea las unidades en `UnitState.Retraining` con temporizador.
  `UpdateRetraining` aplica el loadout solo al terminar; mientras tanto las unidades ignoran
  órdenes y no combaten, pero siguen siendo atacables y pueden morir sin aplicar el cambio.
  `FindRetrainBuilding` prioriza el edificio adecuado (cuartel/escuela para melee, campo de tiro
  para arqueros).
- **Persistencia, red y guardado:** los campos de reentrenamiento (`IsRetraining`,
  `RetrainRemaining`, `RetrainTotal`, `RetrainLoadout`, `RetrainBuildingId`) se guardan en
  `SaveState`/`SaveStore`, se incluyen en `SimHash`, se limpian al morir o ser capturadas y viajan
  por `NetworkProtocol` (`RetrainUnitCommand` reemplaza a `EquipCommand`).
- **Interfaz:** el panel de selección muestra el equipo como filas informativas con su icono y un
  botón **Reentrenar**; el diseñador se abre en modo `DesignerRetraining` con título, pista y coste
  agregado del grupo, y las unidades en entrenamiento muestran estado/progreso en el mundo y una
  rejilla de órdenes reducida. Textos nuevos EN/ES/FR (`cmd.retrain*`, `tip.retrain`,
  `hud.retrain*`, `hud.retraining*`, `state.retraining`, `alert.retrain_*`; 1181 claves).
- **Pruebas:** `RetrainingTests` (4: coste/tiempo/bloqueo, vulnerabilidad y muerte, precio de grupo
  con stock/research, roundtrip de guardado), `UnitDesignerTests` (10), `EconomyTests`,
  `NetworkProtocolTests` y `RtsGameStateTests.Retraining_ShouldOpenDesignerQueuePaidOrderAndRenderProgress`.
- **Verificación:** suite **521/521** en `net8.0`/`net10.0` Debug y Release (incluye las pruebas de
  iconos/animaciones de equipo de la sección siguiente); AOT `osx-arm64` y `browser-wasm`
  publicados; capturas nativas/Debug revisadas del diseñador de reentrenamiento EN/ES/FR.

## 2026-12-23 — Iconos y animaciones propias por arma y equipo

- **Iconos únicos (16):** `generate_ui_assets.py` genera `ui_i_equip_<id>.bmp` (32×32) para cada
  pieza de `gamedata.json` con silueta distintiva (puños, lanzas corta/larga/pesada, espada,
  espadas dobles, hacha de guerra, arcos corto/largo, pelta, aspis, ariete, piedra de catapulta,
  espolón naval, colmillos y ballesta). `UiAssets.EquipmentIcon` los expone y se usan en el panel
  de selección, las filas del diseñador/reentrenamiento, la rejilla de fabricación del taller y
  la wiki (`WikiCatalog.BuildEquipment` usa `equip_<id>` en vez de icono genérico).
- **Animaciones por arma/equipo (16 hojas):** `generate_animation_assets.py` añade
  `e_<id>_sheet.bmp` (6×30, celdas 48×48, 5 vistas canónicas) con dibujo y ataque diferenciados
  por pieza (`game_art.py`: estocadas, tajos, hachazos, arcos con tensado, espadas dobles,
  escudos, ariete, piedra, espolón, colmillos, ballesta). Las 14 unidades militares humanoides se
  generan con hoja de cuerpo sin arma/escudo horneado; `AnimationLibrary.EquipmentSheet`/
  `EquipmentClip`/`UsesEquipmentOverlay` y `ViewSync` crean y sincronizan las capas
  `WeaponOverlay`/`ShieldOverlay` del loadout vivo (dirección, espejo, clip, tinte de golpe y
  limpieza al morir/recapturar).
- **Arte y documentación:** 312 BMP de UI (163 iconos), 165 hojas de animación (67 unidades + 16
  equipos + 6 fauna + 70 edificios + 6 props), docs actualizadas en `03`, `04`, `05`, `09`, `12`, `14` y
  `README`.
- **Pruebas y verificación:** `EquipmentVisualTests` (3: iconos únicos + wiki, hojas 6×30 únicas
  y 14 unidades con overlay), `AnimationTests`/`ImageLoadingTests`/`WikiCatalogTests`; suite
  **521/521** en `net8.0`/`net10.0` Debug y Release; AOT `osx-arm64` y `browser-wasm` publicados;
  capturas revisadas de selección con iconos, diseñador de reentrenamiento EN/ES y wiki de equipo.

## 2026-12-23 — Ratón del sistema oculto y puntero del juego reducido

- **Tamaño del cursor:** en `HudController.Cursor.cs` los iconos contextuales pasan de 30 a 22 px y
  la flecha por defecto `ui_cursor_arrow.bmp` de 28 a 20 px, con hotspot en la punta y sombra
  ajustada; ya no tapan los iconos de equipo.
- **Ocultar el ratón del sistema:** `RtsGame.OnUpdate` fuerza `SetCursorVisible(false)` en cada
  fotograma activo; `MacNativePlatform` añade `NSCursor.hide`/`unhide` junto a
  `CGDisplayHideCursor` y `WinNativePlatform` usa `ShowCursor`, `SetCursor(NULL)` y un guardia
  `WM_SETCURSOR` que devuelve 1 mientras el cursor está oculto (restaura la flecha al salir).
- **Verificación:** suite del sample en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y
  `browser-wasm` publicados; capturas Debug de selección/diseñador/wiki revisadas.

## 2026-12-23 — Fauna de caza por ecosistema con movimiento, huida y escala mejorada

- **Especies y ecosistemas:** nuevo `Game/Sim/AnimalSpecies.cs` con 6 especies nativas —ciervo
  (`deer`), íbice (`ibex`), jabalí (`boar`), gacela (`gazelle`), órix (`oryx`) y avestruz
  (`ostrich`)— y clasificación determinista de las 25 plantillas (24 públicas + 1 de pruebas Debug) por `mapId`, clima y terreno
  (`highlands`, `plains`, `forest`, `desert`, `nile`, `wetlands`, `coast`, `islands`). Cada nodo
  `hunt` recibe una especie nativa y los biomas mezclan al menos dos.
- **Comportamiento:** `Game/Sim/SimWorld.Animals.cs` mueve a los animales cada tick dentro de su
  territorio (`Home`, radio ~6 casillas), con paseo/pastoreo determinista, huida al acercarse un
  trabajador o soldado y acorralamiento a corta distancia; actualizan su celda y ocupación de
  `MapGrid`/`SimPhysics`. `UpdateHunting` persigue y esquila animales en movimiento hasta agotar
  la carne y devolverla al depósito. El estado completo (`Species`, posición, hogar, objetivo,
  temporizador y orientación) entra en `NodeSave`/`SaveStore` y `SimHash`.
- **Arte y escala:** nuevo `tools/animal_art.py` dibuja 6 BMP base de 64×48 y 6 hojas 4×1 de
  zancada/pastoreo (ciervo con astas, íbice con cuernos curvos, jabalí con cerdas y colmillos,
  gacela con franja lateral, órix con cuernos rectos y avestruz de cuello/patas rosadas). En
  `ViewSync` se usan `p_animal_<especie>_sheet.bmp`, espejo según `Facing`, animación más rápida
  al moverse, sombra proporcional y profundidad por `Y`.
- **Pruebas y documentación:** `AnimalEcologyTests` (4: ecosistemas/especies, paseo determinista
  y celdas, caza de presa que huye, guardado con `SimHash`) y `AnimalArtTests` (1: arte único y
  escala); suite del sample **545/545** en `net8.0`/`net10.0` Debug y Release; AOT `osx-arm64` y
  `browser-wasm` publicados; docs `03`, `04`, `05`, `07`, `09`, `14`, `README` actualizadas y
  total de hojas **165** (67 unidades + 16 equipo + 6 fauna + 70 edificios + 6 props).

## 2026-12-23 — Narración cinematográfica épica (voces de narrador de película)

- **Voces:** `generate_cinematic_audio.py` elige por idioma la mejor voz masculina instalada
  (`Daniel` en inglés, `Reed` en español, `Thomas` en francés; con alternativas y reserva
  `Mónica`/`Paulina`), a ~158 palabras/min y con pausas teatrales (`[[slnc]]`) tras frases y
  cláusulas, en lugar de la lectura plana a 170–174 wpm.
- **Post-procesado cinematográfico (Python estándar):** remuestreo de tono ×0,90 (~-1,8
  semitonos y ~11 % más lento), paso alto 68 Hz, realce de pecho 165 Hz (+3,6 dB), EQ de
  presencia 330 Hz/+1,4 dB y 3,1 kHz/-2 dB, aire 6,2 kHz/+1,2 dB, compresor suave, saturación
  cálida y reverb de sala de tres líneas con cola de 0,32 s; normalización a -0,5 dBFS.
- **Assets:** se regeneran los **123 WAV** (`Assets/Audio/Voice/Cinematics/`, 16 kHz mono,
  ~32 MB) y se actualizan las duraciones de los 41 planos en `cinematics.json` para acomodar las
  pausas y el ritmo más pausado; el catálogo sigue en 289 WAV (~54 MB).
- **Documentación y pruebas:** `13-audio.md`, `05-render-2d-y-assets.md`, `02-estado-actual.md`
  y este registro actualizados; suite del sample en `net8.0`/`net10.0` Debug y Release, AOT
  `osx-arm64` y `browser-wasm` publicados.

## 2026-12-23 — Mapa de pruebas solo Debug con roster completo por facción

- **Catálogo Debug/Release:** `MissionCatalog.TestingGroundsId`, la décima entrada condicional de
  `MissionCatalog.CustomTemplates` y `FrontEndCatalog.DebugMaps` (con `CustomMapInfo.IsDebugOnly`)
  añaden `testing_grounds`, visible en Partida personalizada solo al compilar en `Debug` con la
  etiqueta `[DEBUG]`, nota en la vista previa y una decimotercera fila con paso reducido para
  encajar en el panel. En `Release` `DebugMaps` queda vacío, `FindMapByTemplate`/`FindCustomTemplate`/
  `HasTemplate` no lo exponen y `SkirmishBuilder` cae en la plantilla normal.
- **Mapa y arte:** `tools/map_layouts.py` y `tools/generate_campaigns.py` generan
  `mission_testing_grounds.json` (`custom_testing_grounds`, 72×56, 8 plazas, 63 chunks, explanada
  de 29×23 reservada para el campamento y dársena privada para puertos/naves);
  `tools/generate_terrain_assets.py` y las pruebas actualizan el total a **25 layouts / 748 chunks**
  (24 públicos / 685 en Release).
- **Experiencia de pruebas:** con `testing_grounds`, `SkirmishBuilder` coloca todos los edificios y
  unidades de la facción humana elegida (Lacedemonios, Persas o Egipcios), aporta 5000 de
  oro/madera/comida, tripula máquinas y naves, sitúa los barcos en el agua, ofrece un modo libre de
  24 h sin rivales y admite hasta 7 IA. `GameDatabase.ValidateMission` permite unidades navales
  iniciales solo sobre agua (y terrestres solo en tierra) y el desbloqueo Debug concede todas las
  tecnologías y equipos.
- **Pruebas y documentación:** `TestingGroundsTests` (5 casos: disponibilidad Debug/Release, roster
  completo y opciones por facción, sandbox determinista y batalla de 8 plazas),
  `RtsGameStateTests.CustomGame_DebugTestingGrounds_ShouldAllowEveryFaction`,
  `GameDataValidationTests.ValidateMission_ShouldRequireNavalStartsOnWaterAndLandStartsOnLand` y
  conteos condicionales Debug/Release en `FrontEndCatalogTests`, `MapLayoutTests`, `CampaignTests`,
  `CampaignStarsTests` y `SkirmishGoldDistributionTests`; 1181 claves EN/ES/FR; suite del sample
  **545/545** en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm` publicados;
  captura Debug de Partida personalizada revisada con la fila `(8) The Testing Grounds [DEBUG]`.

## 2026-12-23 — Vista previa de mapas detallada y a escala para Partida personalizada

- **Tablero y escala:** `HudController.MapPreview.cs` dibuja el mapa real sobre un tablero con
  rejilla tenue, marco de bronce con remaches y sombra; los mapas públicos comparten una escala
  común (referencia 56×40) para que formas y tamaños sean comparables de un vistazo, mientras el
  campo de pruebas Debug de 72×56 se ajusta al marco. Se añaden reglas cada 4 casillas (mayores
  cada chunk), rejilla de chunks (`SkirmishPreview.ChunkSize`), etiquetas de tamaño y barra de
  escala de 8 casillas.
- **Detalle de terreno y marcadores:** texturas procedurales deterministas por hash para hierba,
  copas de bosque, motas de arena, facetas de roca, oleaje y espuma/arena en costas; nodos de
  madera/oro/caza con símbolos propios (copa/tronco, moneda dorada, presa con astas), bases con
  muralla, almenas, bandera y número (marco dorado para el jugador humano) y leyenda con los
  iconos reales `ui_i_wood/gold/food.bmp`.
- **Textos y pruebas:** nueva clave `custom.map_scale` EN/ES/FR (**1181 claves** idénticas);
  `MapPreviewTests` comprueba `ChunkSize` y la nueva prueba
  `RtsGameStateTests.CustomGame_MapPreview_ShouldRenderTerrainDetailsScaleAndResourceIcons`
  valida tamaño/barra de escala, densidad de rects del terreno y los iconos de leyenda; suite del
  sample **545/545** en `net8.0`/`net10.0` Debug y Release; AOT `osx-arm64` y `browser-wasm`
  publicados; captura Debug de Partida personalizada revisada con el nuevo tablero táctico.

## 2026-12-23 — Murallas conectadas, puertas abatibles y torres de muralla con guarnición

- **Orientación estable y uniones:** `ViewSync.BuildingFacadeDirection` devuelve siempre la fachada
  frontal (0) para que puertas, patios y accesos miren a cámara; las murallas, puertas y torres
  usan hojas de enlace de **4×32** con **16 máscaras de vecinos** (N/E/S/O) y **2 estados**
  (puerta cerrada/abierta o torre inactiva/ocupada), dibujando tramos rectos, esquinas, cruces y
  remates sin huecos. `SimWorld.WallConnectionMask` conecta solo fortificaciones completadas del
  mismo dueño; `AnimationLibrary.FortificationClip`/`UsesFortificationSheet` seleccionan el clip.
- **Puertas a demanda:** nueva propiedad `Building.GateOpen`, comando `ToggleGateCommand`
  (red, guardado y `SimHash`), botón en la tarjeta del edificio y avisos EN/ES/FR. Cerrada, la
  puerta bloquea a los enemigos en pathfinding y física mientras su dueño y aliados pasan;
  abierta retira el fixture estático y deja pasar a todos, mostrando el vano oscuro, rastrillo
  alzado y hojas plegadas en la hoja de animación.
- **Torres de muralla:** tres definiciones nuevas (`watchtower`, `persian_watchtower`,
  `egyptian_watchtower`, 1×1, 4 plazas de guarnición, 8 casillas de alcance, 10 de daño y 1,5 s
  de recarga) se construyen solo sobre un tramo de muralla propio completado, lo sustituyen,
  se completan con un ilota y alojan hasta 4 unidades terrestres o piezas de artillería mediante
  `GarrisonCommand` (clic derecho sobre la torre con unidades seleccionadas o botón de liberar
  guarnición). Las unidades guarnecidas quedan ocultas, inmóviles e invulnerables a órdenes,
  salen de la física y del render, y la torre dispara descargas de flechas a enemigos visibles;
  al liberar o destruir la torre la guarnición reaparece en casillas libres adyacentes. Estado,
  recarga y guarnición se guardan, hashean y serializan en red.
- **Datos, arte y UI:** `gamedata.json` pasa a **70 edificios** (21 construibles lacedemonios),
  28 claves EN/ES/FR nuevas sobre **1181** totales, 70 sprites base de edificio y **70 hojas de
  edificio** (58 estándar 4×8 + 12 de fortificación 4×32); total **165 hojas `*_sheet.bmp`**,
  **312 BMP de UI** y **163 iconos** (3 iconos nuevos de torre). La ficha y tarjeta de edificio
  muestran estado de puerta o guarnición, el cursor contextual indica guarnición sobre torre y la
  wiki añade las etiquetas de torre y puerta abatible.
- **Pruebas y verificación:** `FortificationsTests` (5: máscaras y esquinas, apertura/cierre con
  movimiento, física y guardado, validación y sustitución de muralla, guarnición/descarga/guardado
  y liberación al destruir), `AnimationTests.FortificationClipsShouldCoverEveryMaskAndState`,
  `RtsGameStateTests.FortificationControls_ShouldValidatePlacementToggleGatesAndGarrisonTowers`,
  ampliaciones de `ArtScaleTests`/`NetworkProtocolTests`/`GameDataTests`/`WikiCatalogTests` y
  suite del sample **545/545** en `net8.0`/`net10.0` Debug y Release, con AOT `osx-arm64` y
  `browser-wasm` publicados.

## 2026-12-23 — Voces de selección cortas y personalizadas para las 67 unidades

- **67 voces propias:** `tools/generate_audio_assets.py` añade `generate_unit_voices`/`make_unit_voice`,
  que leen `gamedata.json` y sintetizan una vocalización corta y distinta por unidad en
  `Assets/Audio/Voice/Units/voice_unit_<id>.wav` (22,05 kHz mono 16 bits, pico normalizado 0,60,
  duración **0,19–0,43 s**, 67 archivos únicos, ~0,9 MB). El perfil deriva de facción, clase y rol:
  graves para héroes/pesados, más agudas para ligeros, obreros, sacerdotes y sacerdotisas, y
  llamadas propias para caballos, camellos, elefantes y pantera; asedio y barcos reciben una
  vocalización breve de tripulación.
- **Catálogo y reproducción ocasional:** `AudioCatalog.UnitVoiceIds`/`UnitVoiceId`/`UnitVoiceResource`
  registran los 67 clips `voice.unit.<id>` en el bus `Voices` (ganancia 0,5, *cooldown* 9 s, 1
  instancia); `AudioCatalog` suma **289 clips** (10 música, 3 ambientes, 70 SFX, 206 voces = 83
  cues de unidad + 123 narraciones) y **289 WAV (~54 MB)**. `GameAudio.PlayUnitSelectVoice` impone
  un intervalo global de **2,4 s** (`UnitSelectVoiceGap`), ignora peticiones durante narración y
  cae a la voz de facción si faltara el clip. `RtsGame.PlayUnitSelectVoice` alterna selecciones
  (héroes siempre lo intentan) y se invoca en clic individual, caja, mismo tipo, grupo, trabajador
  ocioso y retrato de héroe, además de mantener el clic corto `select.unit`/`select.hero`; las
  unidades trabajadoras ya no quedan excluidas.
- **Sin saturación:** picos limitados por clip, duraciones mínimas, una sola instancia por voz,
  9 s de *cooldown* por unidad, 2,4 s entre voces de selección, ~50 % de selecciones habladas y
  silencio durante cinemáticas; el volumen sigue pasando por el bus `Voices` y la mezcla del perfil.
- **Pruebas y documentación:** `GameAudioTests` (4 casos: catálogo 289/206, 67 voces únicas
  emparejadas con `gamedata.json` y duración ≤0,5 s en `assets.pack`, intervalo global y supresión
  durante narración); `13-audio.md`, `07-plan-de-pruebas.md`, `02-estado-actual.md`, `05-render-2d-y-assets.md`,
  `09-guia-de-datos.md`, `11-enciclopedia-y-brecha.md`, `15-lanzamiento-v1.md`, `README.md` y este
  registro actualizados; suite del sample **545/545** en `net8.0`/`net10.0` Debug y Release, AOT
  `osx-arm64` y `browser-wasm` publicados.

## 2026-12-23 — HUD en columnas sin solapes y pausa sin cambio rápido de misión

- **Columnas responsivas separadas:** `HudController` calcula límites compartidos
  (`HudObjectivesWidth`, `HudEventLogWidth/X`, `HudPanelsBottom`,
  `TryGetHudTutorialBounds`): objetivos y avisos quedan en la columna izquierda (`x=56`, ancho
  230–306), los consejos en la columna central superior entre ambos (ancho hasta 640, texto
  ajustado y sigue visible cuando el registro F12 está abierto) y el registro de eventos en la
  columna derecha (ancho 300–430). Las notificaciones y el registro recortan texto/filas y se
  detienen por encima de la barra inferior; a 1280×720 y 1024×768 los tres paneles no se solapan
  al abrir/cerrar objetivos, consejos o registro. Los overlays modales (diplomacia, ayuda, pausa,
  diseñador, confirmación) siguen ocultando el consejo.
- **Sin acceso rápido a cambiar de misión:** se elimina el botón «Campaña» de la pausa táctica
  (ahora 8 botones), la tecla `M`/`mission_menu` sale de `KeyBindingCatalog` y del manejo de
  teclas en partida (19 acciones remapeables); se actualizan los consejos y la wiki EN/ES/FR para
  no anunciar `M`.
- **Pruebas y documentación:** `HudOverlays_ShouldKeepObjectivesTutorialAndEventLogSeparated`
  (comprueba límites y ausencia de solapes a 1280×720 y 1024×768, consejo visible junto al
  registro y oculto en diplomacia) y `PauseMenu_ShouldNotOfferQuickMissionSwitching` (pausa sin
  «Campaña» y acción desvinculada); `12-interfaz-original.md`, `02-estado-actual.md`,
  `07-plan-de-pruebas.md`, `11-enciclopedia-y-brecha.md`, `15-lanzamiento-v1.md`, `README.md` y
  este registro actualizados; suite del sample **545/545** en `net8.0`/`net10.0` Debug y Release,
  AOT `osx-arm64` y `browser-wasm` publicados.

## 2026-12-23 — Optimización de render/UI y límite de FPS 30/60/120 seleccionable

- **Punteros OpenGL y texturas compartidas:** `Gl.GetCommand` cachea los delegates nativos por
  generación de resolver (antes cada llamada GL ejecutaba `dlsym` y creaba un nuevo stub de
  marshalling; el perfil real pasó de ~24 FPS a ~60 FPS solo con esta caché). `TextureUploader`
  añade `GetOrCreateSpriteTexture`/`ClearSpriteTextureCache` para compartir una textura GPU por
  recurso entre todas las vistas (unidades, agua, efectos) en lugar de subir una copia por sprite;
  `Sprite.BeginRenderPass`/`EndRenderPass` reutilizan programa, VAO, mezcla y binding de textura en
  pasadas contiguas, y `ViewSync.RefreshSpriteTextures` invalida la caché al cambiar la calidad.
- **Menos trabajo por frame en UI y animación:** `UiRenderer` cachea las localizaciones de los
  samplers (`uFont`/`uImage`) y `GlBufferDataSpan` fija el span sin copiar a `ArrayPool`; `BitmapFont`
  usa una tabla ASCII directa para glifos; `AnimationLibrary` cachea nombres de hoja y clips de
  unidad/edificio/fortificación/ambiente/efecto para no asignar objetos ni concatenar cadenas por
  entidad y frame.
- **Límite de FPS seleccionable:** nuevo `PlayerProfile.FpsLimit` (por defecto **60**, válido
  **30/60/120**) persistido en JSON y normalizado; `GraphicsOptions.FpsLimits`,
  `IsSupportedFpsLimit`, `NormalizeFpsLimit` y `CycleFpsLimit`; `RtsGame.CycleFpsLimit`/
  `ApplyFpsLimit` empujan el valor a `GraphicSetting.TargetFrames` en vivo y Opciones → Vídeo añade
  la fila «Límite de fotogramas» con estado `options.fps_applied` (EN/ES/FR, **1181 claves**).
  `ContextHandler` lee el objetivo en cada frame, usa `Stopwatch` + espera híbrida sueño/giro
  (`ResolveTargetFrameDuration`/`WaitForFrameDeadline`) para sostener 30/60/120 FPS, desactiva
  vsync del driver en macOS mediante `ISwapIntervalPlatform` (`NSOpenGLContext setValues:forParameter:`)
  y limita el bucle web saltando callbacks `requestAnimationFrame` sobrantes.
- **Pruebas y documentación:** `GraphicsOptionsTests.ShouldValidateAndCycleFpsLimits`,
  `AnimationTests.SheetAndClipLookupsShouldReuseCachedInstances`, ampliaciones de
  `ProfileStoreTests` (`FpsLimit` roundtrip/legado/inválido) y `RtsGameStateTests` (Opciones en
  partida y menú principal muestran el límite, `ApplyFpsLimit` actualiza `TargetFrames` y Reset
  vuelve a 60); `04-arquitectura-tecnica.md`, `02-estado-actual.md`, `06-hoja-de-ruta.md`,
  `07-plan-de-pruebas.md`, `11-enciclopedia-y-brecha.md`, `12-interfaz-original.md`,
  `15-lanzamiento-v1.md`, `README.md` y este registro actualizados; suite del sample **545/545**
  en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm` publicados.

## 2026-12-23 — Capturas, tráilers y README con galería completa

- **Captura reproducible en el motor:** `GraphicManager` añade `RecordRawPath`,
  `RecordFrameLimit`, `ExitAfterRecord` y `ProcessRawRecording`, que leen el back buffer
  (`glReadPixels`, RGBA) antes de `SwapBuffers` y lo escriben a un archivo o FIFO; `RtsGame` lo
  activa con `ALIS_RTS_RECORD`/`ALIS_RTS_RECORD_FRAMES` y añade `ALIS_RTS_TRAILER=1` con un guion
  de 60 s (menú principal → selector de facción → campaña → cinemática → base/economía → marcha →
  batalla con refuerzos → flota → diplomacia → registro F12 → ayuda → pausa → batalla final).
  También se añaden `ALIS_RTS_CAMERA=x,y[,zoom]`, `ALIS_RTS_SELECT_UNIT`/
  `ALIS_RTS_SELECT_BUILDING`, pantallas `eventlog`/`help` y resolución de `ALIS_RTS_MISSION`
  mediante `MissionCatalog.FindTemplate` (misiones, personalizadas, especiales y `testing_grounds`
  Debug). Sin cambios en reglas, simulación, `SimHash`, guardado ni red.
- **20 capturas y 3 tráilers:** `screenshoots/` reúne 20 PNG 1280×720 de juego real (menú,
  facción, campaña, cinemática, partida personalizada, Opciones Vídeo/Audio/Controles, wiki,
  guardado, base, economía, marcha, combate, héroe, naval, diplomacia, registro F12, pausa y
  diseñador) con índice en `screenshoots/README.md`; `videos/` contiene
  `ancient_wars_sparta_trailer_15s.mp4`, `_30s.mp4` y `_60s.mp4` (1920×1080, 30 fps, H.264/AAC,
  música `music_war.wav` original) con índice en `videos/README.md`. Todos los documentos de
  `src/docs/`, el README del sample y el README raíz incluyen las capturas y enlaces a los tráilers;
  el README raíz añade una sección completa de Ancient Wars: Sparta con características, contenido
  y galería. Suite del sample **545/545** sin cambios y verificación AOT/web mantenida.

## 2026-12-23 — Campo de pruebas centrado y cámara con márgenes seguros de HUD

- **Mapa de pruebas:** `tools/map_layouts.py` desplaza el campamento de `custom_testing_grounds` de
  `(2,2)` a `(8,8)` (29×23 casillas), su dársena privada de `x=30..39/y=13..24` a
  `x=36..45/y=19..30`, la carretera y la decoración; `base_coords` para `custom_testing_grounds`
  usa `p_main=(8,8)`, `e_main=(60,8)`, `p_base=(12,12)`. `SkirmishBuilder` actualiza
  `TestingCampMinCol/Row=8`, `TestingCampMaxColExclusive=37`, `TestingCampMaxRowExclusive=31`,
  añade `BaseAnchors` con margen de 8 casillas para las 8 bases del mapa de pruebas (también en
  multijugador) y limita las unidades terrestres al campamento y las navales al agua con margen 6.
  `generate_campaigns.py`/`generate_terrain_assets.py` reservan el nuevo campamento, las anclas y
  un anillo de borde de 6 casillas para nodos/decoración; se regeneran
  `mission_testing_grounds.json` y los 63 chunks `custom_testing_grounds` (47 BMP modificados).
- **Sin zonas no jugables por HUD:** `CameraRig` incorpora `SetScreenMargins` y `Clamp` amplía el
  rango de paneo en píxeles lógicos: `RtsGame` fija `TopPlayfieldInset=340` y
  `BottomPlayfieldInset=192` al crear/reajustar la cámara, permitiendo llevar el borde superior del
  mapa hasta `y≥340` (debajo de barra superior, héroes, objetivos/avisos, tutorial y registro F12) y
  el borde inferior hasta `y≤528` (encima de la barra inferior y del botón flotante de holgazanes). Cualquier casilla o unidad puede
  desplazarse con paneo/zoom fuera de las superposiciones del HUD y sigue siendo interactiva.
- **Pruebas y documentación:** `TestingGroundsTests` valida márgenes ≥6 para edificios, unidades y
  nodos humanos del campo de pruebas y ≥4 para las bases del modo de 8 jugadores;
  `CameraRigTests.ShouldClampCenterWhenZoomedIn` valida los márgenes `340/192` (sin cambiar el
  recuento total **561**). `02-estado-actual.md`, `05-render-2d-y-assets.md`,
  `12-interfaz-original.md` y `README.md` actualizados; sin cambios de strings (1181).

## 2026-12-23 — Rediseño de iconos de confirmación (ok, check, cross)

- **De trazo fino a sello:** en `tools/generate_ui_assets.py` los casos `ok`, `check` y `cross` de
  `draw_icon` dejan el check poligonal con línea interior (que se veía como hilo/sombra) y pasan a
  medallones de 32×32 con aro dorado/bronce, remaches, campo oscuro (carmesí/verde/rojo) y glifo
  central grueso con contorno oscuro y brillo biselado. Mantienen sus nombres
  (`ui_i_ok.bmp`, `ui_i_check.bmp`, `ui_i_cross.bmp`) y se usan en diálogos de confirmación,
  botones de aceptar/cancelar, toggles de Opciones y listas.
- **Pruebas y documentos:** `UiThemeAndHudTests` verifica la carga 32×32 de los tres iconos;
  `12-interfaz-original.md` y `05-render-2d-y-assets.md` describen el rediseño. Sin cambios en
  strings (1181 claves) ni en el recuento de pruebas (561).

## 2026-12-23 — Iconos personalizados de mejoras, armas y previews de unidades

- **Iconos de mejoras por facción:** `tools/generate_ui_assets.py` añade `draw_tech_icon` y
  `make_tech_icons`, que generan **14 iconos únicos** `ui_i_tech_<id>.bmp` (forja de hachas, arco
  largo, coraza de bronce, logística, disciplina espartana, movilización espartiata, instrucción
  hoplita, tiro de precisión, combate a dos espadas, Aishma, cambio de espíritu, fuerza del Nilo,
  aliento de fuego y equilibrio mejorado). La rejilla de investigación usa
  `UiAssets.TechIconName(techId)` y la wiki asigna `entry.Icon = "tech_" + id`; los botones de
  mejora de edificio usan el icono `b_<id>` de la construcción destino.
- **Previews de unidades y armas:** `make_unit_previews` genera para las 67 unidades un icono
  32×32 `ui_i_unit_<id>.bmp` (sprite de la unidad con insignia del arma principal, secundaria y
  escudo) y un retrato 96×96 `ui_p_unit_<id>.bmp` con la fila de iconos de su loadout (más un
  acento determinista por unidad para distinguir incluso sprites compartidos como `racer` y
  `persian_horse`). La rejilla de entrenamiento muestra `unit_<id>` en lugar del retrato genérico;
  el diseñador superpone los iconos del loadout activo al retrato; la ficha de selección y el
  taller ya mostraban los iconos `equip_<id>` de las 16 armas/escudos.
- **Wiki y pruebas:** la wiki usa primero `entry.Icon` (unidad `unit_<id>`, edificio `b_<id>`,
  tecnología `tech_<id>`, equipo `equip_<id>`) y el detalle de unidad usa el retrato de carga
  `ui_p_unit_<id>.bmp`; `WikiCatalog.BuildBuilding` emite `b_<id>`. Nuevas pruebas
  `EquipmentVisualTests.EveryTechnologyShouldHaveAUniqueRepresentativeIconAndWikiIcon` y
  `EveryUnitShouldHaveAUniqueTrainingPreviewIconAndLoadoutPortrait` (unicidad/hash de 14 techs, 67
  iconos y 67 retratos) y `RtsGameStateTests.Hud_TrainingAndResearchGrids_ShouldUseCustomUnitAndTechIconArtwork`
  (3 pruebas nuevas; total **561**). Assets: **460 BMP de UI** (244 iconos, 204 retratos); sin
  cambios en strings (1181 claves).

## 2026-12-23 — Paneles y popups opacos para una UI profesional

- **Fin de la transparencia en menús y overlays:** `UiTheme` hace opacos `Ink`, `InkSolid`, `Panel`
  y `PanelLight` (alfa 255) y `DrawPanel`/`DrawButton`/`DrawIconCell` usan rellenos opacos; se
  refuerzan las sombras exteriores y se mantienen los marcos bronce/oro. `HudController` hace
  opacos `PanelFill` y `PanelSolid`, y elimina las alfas parciales de objetivos, avisos, tutorial,
  barra superior, cajas de recursos, ficha de selección, minimapa, tarjetas de héroe, paleta de
  construcción, listas de wiki/opciones/perfiles/guardado y paneles de chat/diplomacia/diseñador.
- **Confirmaciones y popups:** `HudController.Confirm.cs` usa un panel `InkSolid` totalmente opaco
  y un `ModalScrim` oscuro (alfa 230) sobre el fondo, con mensaje sombreado y botones opacos de
  alto contraste; pausa, fin de misión, ayuda, diseñador y diplomacia comparten el mismo scrim
  modal. `DrawPanel` con `solid` y sin `solid` ya nunca transparenta el mundo o el menú de atrás.
- **Pruebas:** `UiThemeAndHudTests` verifica alfa 255 en la paleta y el relleno del panel sólido;
  `RtsGameStateTests.ConfirmationDialogs_ShouldGuardLeavingAndDiscardingBattle` comprueba que el
  popup encola el panel `InkSolid` opaco y el scrim a pantalla completa. Sin cambios de strings
  (1181 claves) ni de recuento (545 pruebas); `12-interfaz-original.md`, `02-estado-actual.md` y
  `README.md` actualizados.

## 2026-12-23 — Voces neuronales fluidas para las cinemáticas

- **TTS neuronal en lugar de `say`:** `tools/generate_cinematic_audio.py` regenera los **123 WAV**
  de narración (41 líneas × EN/ES/FR) con `edge-tts` (voces neuronales de Microsoft Edge) y
  `ffmpeg`, a 24 kHz mono 16 bits, eliminando el remuestreo de tono, la compresión/saturación y la
  reverb que volvían robótica la locución anterior. El casting usa `en-US-ChristopherNeural`
  (narrador), `Guy` (Leónidas), `Andrew` (Jerjes) y `Eric` (Inaros) en inglés, `es-ES-AlvaroNeural`
  en español y `fr-FR-YvesNeural` en francés, con dirección natural de ritmo/tono por hablante.
- **Masterizado y dependencias:** recorte de silencios, eliminación de DC, fundidos breves y
  normalización de pico a 0,91; `tools/requirements-cinematic-voice.txt` fija `edge-tts>=7.4.2` y
  `ffmpeg` se usa para decodificar el MP3 neural. Los 123 WAV (~45 MB) quedan
  versionados y no requieren red en ejecución; `--update-durations` recalcula los 41 planos de
  `cinematics.json`. `13-audio.md`, `02-estado-actual.md`, `05-render-2d-y-assets.md`,
  `06-hoja-de-ruta.md`, `08-riesgos-y-decisiones.md`, `09-guia-de-datos.md`,
  `11-enciclopedia-y-brecha.md`, `docs/README.md` y `README.md` actualizados.

## 2026-12-23 — El cursor solo cambia en partida para acciones de ilotas

- **Sin cambios de cursor en menús ni UI:** `HudController.DrawCursor` ya no lee
  `Region.CursorIcon`; cualquier región de HUD, botón, paleta de construcción, menú, opciones,
  wiki, pausa, chat, diplomacia o overlay mantiene la flecha por defecto
  `ui_cursor_arrow.bmp` aunque el puntero esté encima. Las regiones conservan sus datos de icono
  para tooltips/arte, pero no afectan al puntero.
- **Solo acciones de ilotas en el mundo:** `GetCursorHint` exige al menos un ilota/trabajador
  propio seleccionado y actable. Muestra iconos contextuales únicamente para acciones de
  trabajadores: madera/oro/caza (`axe`, `build`, `hunt`), obra (`build`), reparación (`repair`),
  tripular (`worker`), embarcar (`embark`), mover (`move`) y colocación de edificio (`build`).
  Las selecciones exclusivamente militares no cambian el cursor, y los objetivos enemigos,
  edificios propios en producción, guarnición o montura muestran como máximo su pista de texto con
  la flecha por defecto. `AttackMoveArmed`/`PatrolArmed` tampoco cambian el icono.
- **Pruebas actualizadas:** `RtsGameStateTests.Hud_ShouldResolveContextualCursorIconsOverWorldAndHud`
  cubre ilotas (axe/repair/move), selección militar sin icono, regiones HUD y menú principal con
  flecha por defecto; `Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked`
  comprueba que la paleta de ilotas no altera el cursor. Sin cambios de strings (1181 claves) ni de
  recuento de pruebas (545/545); `12-interfaz-original.md`, `02-estado-actual.md`,
  `05-render-2d-y-assets.md`, `07-plan-de-pruebas.md`, `08-riesgos-y-decisiones.md` y `README.md`
  actualizados.

## 2026-12-23 — Formaciones por rangos, preview orientable y actitud para toda la selección

- **Orden por rango:** `FormationLayouts` añade `FormationRole` (Front, Ranged, Siege, Worker) y
  reordena selecciones mixtas de delante a atrás: cuerpo a cuerpo y animales, arqueros/unidades a
  distancia, artillería/asedio y héroes/ilotas al final. En Línea cada rango ocupa su banda de
  filas (hasta 8 por fila) y en Columna se coloca en ese orden tras el destino. El cálculo usa el
  rango efectivo del loadout (`SimWorld.GetMaxWeaponRange`).
- **Previsualización y orientación:** `MoveCommand.Facing` (serializado en `NetworkProtocol`) y la
  sobrecarga `FormationLayouts.ComputeSlots(..., Vector2 facing)` orientan la formación; las
  unidades giran hacia esa dirección al completar el movimiento mediante
  `Unit.FormationFacing`/`HasFormationFacing` (incluidos en guardado y `SimHash`). En
  `RtsGame`, mantener el botón derecho sobre el suelo inicia `BeginFormationDrag`, actualiza la
  previsualización con `UpdateFormationDrag` y confirma con `CommitFormationDrag`; `HudController`
  dibuja los destinos fantasma, el anclaje y la flecha de orientación.
- **Actitud uniforme:** `RtsGame.IssueStance` envía todas las unidades propias seleccionadas y
  `SimWorld.HandleStance` las resuelve también si están inactivas; los botones de actitud y
  formación de la rejilla se marcan activos solo cuando toda la selección coincide.
- **Pruebas:** 3 en `FormationTests` (rangos línea/columna y orientación), 1 en `OrdersTests`
  (giro al llegar y guardado/`SimHash`), 2 en `RtsGameStateTests` (preview/render/confirmación y
  actitud global) y ampliación de `NetworkProtocolTests` para `MoveCommand.Facing`; total **561**.

## 2026-12-23 — Plazas visibles y carga dinámica en vehículos, animales y asedio

- **Indicador de plazas:** `Unit.SlotCapacity` suma `CrewRequired + TransportCapacity`,
  `OccupiedSlots` cuenta tripulación y pasajeros reales, y `FreeSlots`/`HasSlotIndicator` alimentan
  `HudController.DrawUnitSlotPips`: una fila de cuadraditos sobre cada portador visible con
  amarillo para plazas ocupadas y gris para libres.
- **Mecánicas de carga:** `SimWorld.GetUnitLoadSpeedMultiplier` frena hasta un 18 % a plena carga,
  `GetUnitLoadDamageMultiplier` añade hasta un 20 % de daño con pasajeros y
  `GetUnitLoadCooldownMultiplier` reduce hasta un 15 % la recarga; la embestida suma un 25 % extra
  por carga de pasajeros. Los valores derivan de listas ya guardadas y deterministas.
- **Presentación:** `ViewSync` escala la velocidad de animación (1,25× vacío → 0,75× lleno), el
  tamaño del sprite (hasta +6 %), el tinte cálido, la sombra (hasta +12 %) y el intervalo de
  huellas según `SlotLoadFraction`; los portadores sin plazas no cambian.
- **Pruebas:** `TransportAndSiegeTests.LoadedCarriers_ShouldUseSlotOccupancyAndModifyLoadStats`,
  `ViewSyncEventsTests.ViewSync_ShouldScaleCarrierAnimationAndVisualsWithOccupancy` y
  `RtsGameStateTests.Hud_ShouldDrawOccupiedAndFreeSlotPipsAboveCarriers` (+3; total **561**).
  Strings wiki de asedio/monturas/naval y pista de tripulación actualizadas en EN/ES/FR (1181
  claves sin cambios de recuento).

## 2026-12-23 — Indicador de selección discreto y overlays ocultos bajo menús

- **Anillo de selección profesional:** `UiTheme.Selection` baja a jade translúcido (alfa 190) y se
  añade `SelectionShadow`; `HudController.DrawUnitSelectionRing` dibuja un doble trazo fino con
  sombra, radio reducido y pulso suave. El contorno de edificio seleccionado pasa a 1,5 px con
  sombra y el flash de impacto se atenúa.
- **Capa de menús limpia:** `HudController.IsWorldOverlaySuppressed` evita dibujar overlays de
  mundo cuando pausa, ayuda, confirmación, resultados, diseñador, menú de misiones o diplomacia
  están abiertos; así el scrim y los paneles opacos tapan el campo de batalla sin que se filtren
  anillos verdes, barras, pips, marcadores de orden ni previsualizaciones.
- **Prueba:** `RtsGameStateTests.PauseOverlay_ShouldHideWorldSelectionMarkersAndUseSubtleRing`
  (+1; total **561**). Documentación y recuentos actualizados.

## 2026-12-23 — Terreno pixel-art autotileado, escala de vehículos y fauna visible

- **Terreno con autotiles integrados:** `tools/generate_terrain_assets.py` reemplaza las
  transiciones rectas por suelos de ruido continuo a 2 px (hierba, tierra/arena, bosque y roca)
  con paleta suave y detalles deterministas, y aplica máscaras de 8 vecinos para esquinas
  redondeadas y bordes tramados entre hierba/arena/bosque, playa húmeda y orillas de mar con
  espuma y agua somera (el oleaje profundo conserva el flujo RNG heredado), además de mesetas de
  roca con bisel iluminado, acantilados con estratos, sombra proyectada y pedruscos. Se regeneran
  los **748 chunks** de los 25 layouts.
- **Arietes, carros y monturas a escala coherente:** `draw_ram_frame` pasa a 64×48 y
  `draw_chariot_frame` a 72×56 (caballos completos, carro radiado, tripulación y guadañas);
  `ViewSync.UnitBaseVisualScale` aplica 1,18× a caballos, camellos y corceles también en su sombra;
  se regeneran sprites base, hojas de animación y previews de UI; `ArtScaleTests` y
  `ViewSyncEventsTests` actualizados.
- **Fauna visible y reactiva:** territorio de 13 casillas, paseo de radio 8, huida a 4,8, esperas
  iniciales más cortas, objetivos alcanzables con `IsAnimalPathClear`, desvío ante obstáculos y
  reintento en rincones; nueva prueba
  `AnimalEcologyTests.CampaignAnimalsShouldRoamVisiblyAcrossTheMap` (+1; total **561**).
- **Verificación:** 561/561 en `Debug net8.0`, `Debug net10.0`, `Release net10.0` y
  `Release net8.0`; publicación AOT `osx-arm64` y bundle `browser-wasm` revisados. Documentación,
  recuentos y paridad EN/ES/FR (1181 claves) actualizados.

## 2026-12-23 — Mapas grandes: streaming gráfico, culling y optimización del render

- **Streaming de terreno y costa:** `ViewSync` activa bajo demanda los chunks 8×8 y las
  superposiciones de costa dentro del viewport de `CameraRig` (con margen de prefetch) y libera
  los sprites fuera de cámara; las texturas retiradas pasan por una caché acotada
  (`MaxInactiveTerrainTextures = 48`) que llama a `TextureUploader.ReleaseSpriteTexture` al
  superar el límite. La simulación (`SimWorld`), nodos, edificios, unidades, pedidos, IA, física,
  guardado y `SimHash` permanecen activos para todo el mapa.
- **Culling de mundo y motor:** unidades, edificios, nodos/fauna, cadáveres, proyectiles, efectos,
  partículas, sombras y luces del HUD se filtran por el rectángulo visible; las animaciones de lo
  no visible no se actualizan. `Sprite.Visible` permite al renderizador descartar sprites ocultos
  antes de animar/ordenar/dibujar y `GraphicManager.SortSpritesByDepth` usa una ordenación estable
  O(n log n) por fusión en lugar de inserción O(n²). `TextureUploader` expone el recuento de
  texturas cacheadas y la liberación individual.
- **HUD:** el minimapa cachea los tramos de terreno una vez por mapa y recalcula los tramos de
  niebla cada 0,2 s; overlays de barras, estrellas, auras y luces del mundo pre-descargan entidades
  fuera de pantalla.
- **Pruebas y verificación:** `LargeMapStreamingTests` (2) sobre un mapa de 160×112 validan
  activación/desactivación de chunks, lógica activa fuera de pantalla, streaming de costa y cupo
  de texturas retiradas (+2; total **561**). Paridad EN/ES/FR mantenida (1181 claves).

## 2026-12-23 — Campaña de lanzamiento: 6 tráilers EN/ES con música épica original

- **Spots:** `ancient_wars_sparta_trailer_{15,30,60}s_{en,es}.mp4` (1920×1080, 30 fps,
  H.264/AAC 48 kHz, `+faststart`), 2 por duración y 2 idiomas, con portada, contracartela,
  rótulos localizados, letterbox y llamada a la acción. Cubren las 3 facciones, 12 campañas,
  ciudades amuralladas con todos los edificios de cada facción, murallas completas con puerta y
  torres, las 67 unidades (58 terrestres y 9 navales), batallas terrestres con HUD y navales,
  los 3 idiomas y el multijugador de hasta 4 jugadores.
- **Música original de tráiler:** `tools/generate_trailer_music.py` compone y sintetiza tres cues
  épicos exclusivos (96 BPM, tambores de guerra, cuerdas, metales, coro, risers e impactos) en
  `docs/videos/audio/trailer_epic_{15,30,60}s.wav`; no reutiliza `music_menu.wav` ni el resto de
  la banda sonora del juego.
- **Automatización:** nuevas escenas de captura en `RtsGame` (`ALIS_RTS_CAPTURE=1` +
  `ALIS_RTS_TRAILER_SCENE=ui|city_sparta|city_persia|city_egypt|units_land|units_naval|battle_land|battle_naval`)
  con HUD cinematográfico ocultable (`HideGameplayHud`), construcción de ciudades completas y
  oleadas; tipografía PNG renderizada con `tools/render_trailer_overlays.swift` y montaje con
  `tools/generate_trailers.py` (captura FIFO 2560×1440→1080p, recorte, fundidos, overlays y mezcla).
- **Verificación:** clips fuente capturados de escenas reales, 6 MP4 finales validados con
  `ffprobe` (duraciones 15/30/60 s, 1920×1080, 30 fps, audio estéreo 48 kHz) y muestras de
  fotogramas revisadas; documentación, galería y README actualizados.

## 2026-12-26 — Modo de validación Debug del sample

- **Cobertura total en Debug:** `Game/Core/DebugValidation.cs` ejecuta 15 comprobaciones
  (datos, 25 plantillas de misión, rosters de facciones, recompensas de campaña, localización
  EN/ES/FR con 1246 claves, wiki de 193 entradas, mapas personalizados, campo de pruebas,
  determinismo, roundtrip de guardado, audio de 289 clips, atajos, gráficos, red y
  cinemáticas/diálogos). En `Release` no se exponen el panel ni las acciones.
- **Panel modal (F4 / botón DEBUG del menú):** lista las 15 comprobaciones con detalle en tooltip
  y ofrece acciones reales para desbloquear todo + recursos, revelar el mapa, completar la campaña
  con 3 estrellas, iniciar el campo de pruebas, resolver victoria/derrota, abrir Opciones, Wiki,
  Partida personalizada y Cargar, alternar F3, ciclar calidad/FPS y cerrar. Sustituye la pantalla
  subyacente para evitar solapes de texto/imágenes y bloquea la entrada de mundo.
- **Acciones Debug:** `SimWorld.RevealMapForTesting`/`ForceFinishForTesting`,
  `MissionRuntime.ForceFinishForTesting`, `RtsGame.DebugApplyFullContent`/`DebugRevealMap`/
  `DebugCompleteCampaignProgress`/`DebugStartTestingGrounds`/`DebugFinishBattle(bool)` y
  `RunDebugValidation`; variables `ALIS_RTS_DEBUG_PANEL=1` y `ALIS_RTS_DEBUG_VALIDATE=1`.
- **Verificación:** `DebugValidationTests` (4) + suite completa **563/563** en `Debug` y
  `Release` × `net8.0` y `net10.0`; captura real del panel con `15/15` comprobaciones en verde
  (`ALIS_RTS_DEBUG_VALIDATE=1 ALIS_RTS_SHOT=...`); build Debug sin advertencias nuevas.

## 2026-12-26 — Partículas, sombras y luces totalmente personalizables

- **Pestaña Efectos:** 16 ajustes nuevos persistentes y en vivo (partículas: densidad, tamaño,
  duración, velocidad, opacidad, presupuesto, viento; sombras: opacidad, suavidad, tamaño,
  dirección solar X/Y; luces: intensidad, radio, parpadeo, oscuridad nocturna) junto a los
  interruptores existentes; presets de calidad y reset actualizados.
- **Render:** `ParticleSystem` gana estilo global y presupuesto activo (emisión fraccional
  determinista, escalado de tamaño/vida/velocidad/alfa y tope independiente de la capacidad);
  `ParticleEffects`/`ViewSync` aplican densidad, viento y sombras configurables; las luces HUD y
  la capa nocturna escalan con intensidad/radio/parpadeo/oscuridad.
- **Verificación:** `EffectsOptionsTests` (3), `GraphicsOptionsTests` (+1), `MultiProfileAndOptionsTests`
  (+1), `WorldEffectsTests` (+1); **568/568** pruebas del sample en `Debug`/`Release` × `net8.0`/
  `net10.0`; `Alis.Core.Graphic` Release `netstandard2.0` correcta; captura de la pestaña Efectos
  (`ALIS_RTS_SCREEN=options ALIS_RTS_OPTIONS_TAB=5`) revisada; claves EN/ES/FR: 1246.
