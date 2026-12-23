# 04 — Arquitectura técnica

> Describe cómo está construido el juego **hoy** y cómo debe crecer para las fases 4–6. Los
> archivos citados están bajo `src/Game/` con espacio de nombres
> `Alis.Sample.Ancient.Wars.Sparta.Game.*`.

<p align="center"><img src="screenshoots/11_gameplay_base.png" alt="Render 2D de la base y HUD inmediato sobre el mundo simulado." width="760"><br><sub>Render 2D de la base y HUD inmediato sobre el mundo simulado.</sub></p>


<p align="center"><img src="screenshoots/18_gameplay_event_log.png" alt="Registro de eventos F12 en su columna derecha sin solapes." width="760"><br><sub>Registro de eventos F12 en su columna derecha sin solapes.</sub></p>


## 1. Principios

1. **La simulación es C# puro.** `Game/Sim`, `Game/Ai` y `Game/Missions` no usan OpenGL ni el ECS
   (solo `System.Numerics`; la capa de datos usa el JSON de ALIS
   `Alis.Core.Aspect.Data.Json` mediante `AlisJson`/`JsonRead`, sin `System.Text.Json` ni reflexión). Se ejecuta en headless en microsegundos por tick y se prueba sin ventana.
2. **Tick fijo de 30 Hz determinista.** `SimWorld.Step()` avanza 1/30 s. `RtsGame.OnUpdate` acumula
   tiempo real y ejecuta 0..16 ticks por fotograma según la velocidad (1×/2×/4×), con pausa.
   Un solo hilo, orden de iteración estable (listas + ids), RNG xorshift con semilla fija
   (`MissionSeed = 20261220`), sin `DateTime`/`Random` del sistema en la simulación. `SimHash`
   (FNV-1a sobre tick, RNG, jugadores, unidades, edificios, nodos y cadáveres) permite comparar
   ejecuciones.
3. **Comandos como datos, eventos como salida.** El jugador y la IA generan objetos `SimCommand`
   que se aplican al inicio del tick; la simulación emite `SimEvent` que la presentación y las
   misiones consumen. La UI nunca muta el estado de simulación directamente.
4. **Un único componente guionado.** `RtsGame` es el único componente con lógica en la escena. Las
   unidades y edificios son `GameObject` con `Transform` + `Sprite` (vistas “tontas”) creados,
   movidos y borrados por `ViewSync`. Motivo: el reparto de eventos de teclado y el ciclo de vida
   del ECS recorren todas las entidades con `Info` y todos sus componentes; con cientos de
   unidades eso es caro y no determinista. Además, las entidades creadas en tiempo de ejecución no
   reciben inyección de `Context` automáticamente.
5. **Presentación desacoplada por fases del frame.** `OnUpdate` (input → simulación → eventos →
   HUD.Update) y `OnBeforeDraw` (fuera del `Scene.Update`, donde el ECS permite cambios
   estructurales inmediatos: sincronizar vistas, cámara y construir el `UiBatch`). Después
   `GraphicManager.OnDraw` pinta escena y overlay.
6. **Datos validados.** `GameDatabase.LoadDefault()` lee recursos embebidos; `Validate()` y
   `ValidateMission()` devuelven listas de errores. Los tests comprueban los datos reales y que los
   errores se detectan.

## 2. Capas y carpetas

```text
Game/
├─ RtsGame.cs                # Director: IOnUpdate, IOnBeforeDraw, IOnPressKey/Hold/Release, IHasContext<Context>
├─ Core/SimHash.cs           # Hash FNV-1a del estado
├─ Localization/
│  ├─ Loc.cs                # Fachada sobre Alis.Extension.Language.Translator (strings-en/es/fr.json, EN por defecto)
│  ├─ LocalizedText.cs      # Valor { en, es, fr } o clave traducible (LocalizedText.FromKey) para datos y UI
├─ Data/
│  ├─ Definitions.cs         # POCOs: FactionDef, EquipmentDef, TechDef, BuildingDef, UnitDef, MissionDef…
│  └─ GameDatabase.cs        # Carga JSON embebido, índices por id, Validate(), ValidateMission()
├─ Sim/
│  ├─ SimTypes.cs            # Enums (ResourceKind, Stance, Formation, UnitState, UnitOrder, AlertKind, ObjectiveState), Loadout, Rng, SimMath, SimConstants
│  ├─ SimEntities.cs         # Unit, Building, ResourceNode, Corpse, PlayerState, QueueItem
│  ├─ SimCommands.cs         # 16 comandos
│  ├─ SimEvents.cs           # 14 eventos
│  ├─ MapGrid.cs             # Terreno, ocupación (edificios + nodos), walkability, snap de celdas, línea transitable, validación de huella
│  ├─ SimWorld.cs            # Estado, inicialización, Step(), recursos, almacenes, cálculo de daño, armadura, auras
│  ├─ SimWorld.Commands.cs   # ApplyCommands + handlers + SpawnUnit/SpawnBuilding + CompleteBuilding + FindSpotNear…
│  ├─ SimWorld.Movement.cs   # RequestMoveTo, ProcessPathQueue, MoveAlongPath (velocidades), Arrived, OnUnitArrived
│  ├─ SimPhysics.cs          # Adaptador sobre Alis.Core.Physic: WorldPhysic, cuerpos/fixtures, filtros, raycasts, AABB y sensor de separación
│  ├─ SimWorld.Economy.cs    # UpdateEconomy (tala, obra, granja/mina, colas), Finish* , UpdateUpkeepAndStarvation
│  └─ SimWorld.Combat.cs     # UpdateCombat, Engage/UpdateEngagement, ExecuteAttack, GrantHeroXp, FindAutoTarget, KillUnit, DestroyBuilding, CleanupDead
├─ Ai/
│  ├─ Pathfinder.cs          # A* 8-dir (sin cortar esquinas, octil), cola con presupuesto, snap de inicio/meta, contadores
│  ├─ FormationLayouts.cs    # Slots de línea/columna/libre
│  └─ AiDirector.cs          # Ingresos, entrenamiento, oleadas
├─ Missions/
│  ├─ MissionRuntime.cs      # Objetivos, recompensas, Finish()
│  ├─ CampaignDialogue.cs    # Árboles de diálogo de campaña sobre Alis.Extension.Language.Dialogue
│  ├─ CinematicCatalog.cs    # Catálogo data-driven de prólogos, 12 misiones y escaramuza (JSON AOT-safe)
│  └─ CinematicDirector.cs   # Reproducción de planos, subtítulos, voces, avance/omisión
├─ Audio/                    # AudioCatalog (289 clips propios) + GameAudio (música adaptativa, SFX, voces y narración)
└─ Presentation/
   ├─ CameraRig.cs           # Centro/zoom, ScreenToSim/SimToScreen, ZoomAt, Clamp, Apply al GameObject cámara
   ├─ CinematicCamera.cs     # Anclas semánticas, interpolación de centro/zoom, deriva y sacudida de planos
   ├─ ViewSync.cs            # Vistas animadas: terreno, agua, nodos, unidades, edificios, cadáveres, flechas, efectos y adjuntos; encola sombras y partículas
   ├─ ParticleEffects.cs     # Emisores de polvo, humo, chispas, madera, hojas, sangre, agua y magia sobre el módulo Graphic
   ├─ Animation/SpriteAnimation.cs # Clips de hojas, reproductor y atlas fx_world
   ├─ SelectionState.cs      # Unidades seleccionadas + edificio seleccionado, Prune(), OwnUnits/OwnUnitIds
   ├─ HudFrame.cs            # Snapshot por frame para el HUD
   └─ UiBatch/UiTheme/UiAssets/FrontEndCatalog y HudController.* # interfaz completa con arte propio (menús, perfiles, opciones, guardado, multijugador, HUD, chat, cinemáticas y diplomacia)
```

Dependencias permitidas: `Presentation → Sim/Data/Core` (lectura de estado, comandos); `Sim → Data/Core`;
`RtsGame → todo`. La simulación **no** conoce `Presentation`, `RtsGame`, ECS ni GL.

## 3. Flujo de ejecución por frame

```text
RtsGame.OnUpdate (SceneManager.OnUpdate → Scene.Update):
  1. Inicialización perezosa (una vez): carga DB y misión, crea cámara y ViewSync, StartMission().
  2. dt = clamp(TimeManager.DeltaTime, 1/60 … 0,1); fps suavizado.
  3. UpdatePointer(): Context.Pointer (normalizado) → píxeles lógicos → _pointerSim con CameraRig.
  4. ProcessPressedKeys(): cola de OnPressKey → HandleKey (Esc, pausa, velocidad, estancias, formaciones…).
  5. HandleCameraInput(): WASD/flechas (OnHoldKey), arrastre botón central, rueda (zoom anclado),
     arrastre en minimapa.
  6. HandleMouse(): clic/arrastre HUD (regiones de HudController) o mundo (caja, clic simple/doble),
     colocación de edificios, atacar-mover, clic derecho contextual → comandos.
  7. StepSimulation(): acumulador += dt * Speed; mientras ≥ 1/30 → World.Step() (máx. 16).
  8. DrainSimEvents(): Alert → notificación/SFX; Attack → proyectil o impacto + SFX; bajas,
     obras, tecnología, oleada, objetivos y fin de misión → SFX y calor de combate.
  9. PruneTransientState(): quita muertos de la selección, valida el edificio en colocación.
 10. _hud.Update(world, dt): expira notificaciones, estima tasas de ingresos cada 0,5 s.
 11. UpdateAudio(dt): AudioEngine.Update + MusicDirector.Update; calor de combate, banda
     calma/tensa/guerra, estado musical según pantalla, ambiente por misión y vida del mundo
     (trabajo/martilleo/fuego visibles).
 12. UpdateDebug(): texto de F3 (cada 0,2 s). Demo/auto-captura si hay variables de entorno.
 13. _heldNow.Clear().

RtsGame.OnBeforeDraw (SceneManager.OnBeforeDraw, fuera de Scene.Update):
  1. _views.Sync(_lastRealDt): crea/actualiza/borra sprites animados por hojas (unidades con vista
     canónica de 8 direcciones + espejo, edificios con fachada 2,5D determinista, agua, nodos),
     avanza flechas/efectos transitorios, adjunta estados/auras/humo/fuego, sincroniza efectos de
     golpe/trabajo con el frame de impacto, emite partículas (pasos, trabajo, daño, estados,
     clima/eventos) y encola sombras + partículas en `Context.WorldEffects`.
  2. Camera.Apply(_cameraEntity): Transform y Camera.Resolution = viewport / zoom.
  3. _hud.Build(Context.Ui, frame): overlays de mundo (anillo de selección pulsante, destello de
     golpe, barras, niebla) + paneles + overlays modales + tooltips; reconstruye regiones clicables.

GraphicManager.OnDraw (4_Operation/Graphic):
  1. platform.PollEvents(); UpdatePointerState(); reparto de teclas (OnPress/OnHold/OnRelease) → RtsGame.
  2. RenderScene(): sprites ordenados por Depth (SortSpritesByDepth) + colliders si Debug;
     `WorldEffectsRenderer` dibuja las sombras por lotes entre los sprites de fondo (`Depth < 0`) y
     los de primer plano (`Depth >= 0`), dibuja las partículas después de todos los sprites y
     `GraphicManager` vacía `Context.WorldEffects`.
  3. RenderUiOverlay(): UiRenderer dibuja solid + texto del UiBatch (y lo vacía).
  4. Captura de fotograma si está pedida; SwapBuffers.
```

### 3.1 Exportación Web (`browser-wasm`)

La plataforma web es una capa fina sobre el mismo ECS y la misma simulación; el juego no contiene
ramas de navegador salvo la persistencia y el título:

- **Perfil de compilación:** `src/Alis.Sample.Ancient.Wars.Sparta.csproj` detecta
  `RuntimeIdentifier=browser-wasm` y sustituye el AOT nativo por Mono WebAssembly + Emscripten
  (`PublishAot=false`, `WasmBuildNative=true`, `EmccFlags` con ES3/WebGL2 —y
  `GL_ENABLE_GET_PROC_ADDRESS` solo en .NET 10 porque el Emscripten 3.1.34 de .NET 8 ya lo trae por
  defecto— y `EmccExtraLDFlags` con `-lGL -lopenal`, `WasmMainJSPath`/`WasmMainHTMLPath` en
  `src/web/`). Los `NativeFileReference` aportan `native/alis_web.c` y los stubs `emscripten.c`,
  `libEGL.c` y `openal32.c` para que el recolector de P/Invoke del runtime genere las tablas;
  `.config/Config.props` evita que el SDK web de .NET 8 fuerce `OutputType=Exe` en las bibliotecas
  referenciadas. El resto de RIDs no entra en este bloque y conserva su AOT y backend de escritorio.
- **Host:** `src/web/index.html` (canvas adaptable al viewport del navegador, pantalla de carga y
  overlay de errores),
  `src/web/main.js` (carga `dotnet.js`, `withModuleConfig({ canvas })`,
  `runMain(getConfig().mainAssemblyName, queryArgs)` compatible con .NET 8/10 y foco) y
  `src/web/native/alis_web.c` (`EM_JS` para consola, título, icono, pantalla completa/pointer lock,
  `localStorage` y eventos HTML5). El bundle publicado (`AppBundle/`) contiene `index.html`,
  `main.js`, `_framework/`, `app.ico` y `app.bmp`; se sirve por HTTP(s), nunca `file://`.
- **Bucle:** `ContextHandler` comprueba `OperatingSystem.IsBrowser()` y llama a
  `Emscripten.SetMainLoopArg` con un callback `[UnmanagedCallersOnly]` y un `GCHandle` al handler.
  Cada `requestAnimationFrame` ejecuta un frame (`RunFrame`) salvo que el límite de FPS configurado
  (`GraphicSetting.TargetFrames`, 30/60/120) pida saltar ese callback por llegar demasiado pronto;
  al terminar la partida cancela el bucle y ejecuta `OnStop`/`OnExit` una sola vez. No hay
  `Thread.Sleep` ni bucle bloqueante: el runtime JavaScript/Mono devuelve el control al navegador
  entre frames.
- **Entrada:** `WebAssemblyPlatform` registra callbacks mediante punteros `[UnmanagedCallersOnly]`
  (evitando `Marshal.GetFunctionPointerForDelegate`, que falla en wasm) y conserva la instancia
  actual en `s_current`. `alis_web.c` registra los listeners de Emscripten sobre `#canvas`/ventana,
  convierte coordenadas CSS del canvas a píxeles lógicos del juego, mantiene los flags de
  modificadores (`getModifierFlags` → `IModifierKeySource`, expuesto en `PointerState`), traduce
  botones y acumula la rueda; `PollEvents` latching y `ConsumeMouseWheel` entregan un único delta
  por frame aunque el ECS consulte la plataforma varias veces. Foco, blur, resize, cierre y
  gamepads quedan conectados por el mismo puente.
- **Resolución web y entrada:** `#canvas` ocupa todo el viewport (`100vw×100vh`); en cada
  `GetWindowMetrics`/resize, `alis_web.c` redimensiona el *backing store* a
  `innerWidth×innerHeight × min(devicePixelRatio, 2)`, ajusta el CSS al tamaño de la ventana y
  `WebAssemblyPlatform` publica esas dimensiones lógicas/físicas. Así el framebuffer GL coincide
  con el canvas real en pantallas Retina (antes el buffer 1280×720 se dibujaba con un viewport 2×
  y se veía ampliado/recortado), el layout del front-end y de partida se recalcula al cambiar la
  ventana y `to_logical_x/y` traduce los clics sin desfases; el perfil de resolución no fuerza un
  tamaño mayor que el navegador.
- **Render WebGL2:** `GraphicManager.CreateNativePlatform()` devuelve `WebAssemblyPlatform` bajo
  `browserwasm`/`webassembly`/`browser`; `GraphicManager` usa la ruta del icono servida por el host
  en navegador. `Gl.WebGLMode` se activa al crear el contexto y `Gl.ShaderSource` llama a
  `AdaptShaderForWebGL` (mueve `#version` a la primera línea, lo cambia a `#version 300 es` e
  inyecta `highp float/int` si faltan); `Sprite` y `BoxCollider` emiten directamente GLSL ES 3.00,
  y `Sprite.InitializeSharedResources` enlaza el programa antes de fijar `glUniform1i` para evitar
  el `GL_INVALID_OPERATION` (0x502) del primer frame.
- **Audio:** `Player.CheckOs()` elige `BrowserPlayer` en navegador. Todos los reproductores comparten
  un único dispositivo/contexto OpenAL (creado bajo lock y activado con `alcMakeContextCurrent`),
  cada voz posee su `source`/`buffer` y los libera en `Stop`; `Playing` consulta
  `alGetSourcei(AL_SOURCE_STATE)`; `Pause`/`Resume` usan `alSourcePause`/`alSourcePlay` y `PlayLoop`
  fija `AL_LOOPING`. La ganancia se aplica con `alisSetSourceGain(uint, int)` (acotada a 0..100 en
  C) en `browserwasm`, porque el intérprete fue incapaz de enlazar correctamente un P/Invoke de
  `alSourcef` con `float`; en escritorio se mantiene `alSourcef` y el evento inmediato de fin de
  reproducción que esperan las pruebas nativas. El primer gesto del usuario es necesario para que
  el navegador permita el `AudioContext`.
- **Persistencia:** `PersistentStorage` centraliza el acceso a archivos: en escritorio delega en
  `System.IO.File`/`Directory` y en navegador llama a `alisStorageGet/Set/Remove/Keys`, que usan
  `window.localStorage` con prefijo `alis:` y devuelven cadenas alojadas con `malloc` liberadas por
  `alisStorageFree`. `ProfileStore` usa `/alis/AncientWarsSparta/profile.json` como ruta web por
  defecto y tanto él como `SaveStore` y los perfiles múltiples leen/escriben a través de la
  abstracción. El resto de la serialización usa el JSON de ALIS (`Alis.Core.Aspect.Data.Json` y el árbol/escritor
  `AlisJson`), sin `System.Text.Json` ni reflexión para no romper AOT en escritorio.

## 4. Sistemas de simulación (orden dentro de `SimWorld.Step`)

| # | Sistema | Dónde | Qué hace |
|---|---|---|---|
| 1 | Comandos | `SimWorld.Commands.cs` | `ApplyCommands()` despacha los comandos encolados; valida propiedad, costes, cola, población, equipo… |
| 2 | Pathfinding | `SimWorld.Movement.cs`, `Pathfinder.cs` | `Pathfinder.ProcessQueue(PathBudgetPerTick=24, …)`; crea `unit.Path` o marca `DirectMove`; si falla, cancela la orden. |
| 3 | Movimiento y física | `SimWorld.Movement.cs`, `SimPhysics.cs` | `PrevPos = Pos`; fija la velocidad lineal de cada cuerpo en `WorldPhysic.Step(1/30)` para seguir waypoints o la recta; el solver resuelve colisiones con estáticos y el sensor aplica separación suave; `OnUnitArrived` pasa a Gathering/Building/Salvaging/Working o vuelve a Idle. |
| 4 | IA | `AiDirector.cs` | Ingresos, entrenamiento (cada 2,5 s), temporizador de oleadas; encola `MoveCommand` con atacar-mover. |
| 5 | Economía | `SimWorld.Economy.cs` | Tala (0,8/s × multiplicador, carga 10), descarga en dropoff, obra (progreso/vida), trabajadores en granjas/minas (+0,95/+0,55 por trabajador), colas de unidades/tecnología/fabricación, saqueo (1,5 s) y auto-saqueo. |
| 6 | Combate | `SimWorld.Combat.cs` | Temporizadores; adquisición; persecución con estancia/leash; ataque (cuerpo a cuerpo o a distancia) con daño, eventos, XP; retaliación pasiva; muerte → cadáver; edificio destruido → rejilla libre. |
| 7 | Limpieza | `SimWorld.Combat.cs` | Elimina muertos, edificios destruidos, cadáveres caducados y nodos agotados. |
| 8 | Mantenimiento | `SimWorld.Economy.cs` | Consumo de alimento por unidad; hambruna tras 6 s (2 %/s hasta el 10 %). |
| 9 | Misión | `MissionRuntime.Tick` | Evalúa objetivos pendientes, concede recompensas, decide victoria/derrota; al final `Ended/Victory`. |

Tras terminar la misión, `Step()` sigue aplicando comandos y limpiando, pero no avanza sistemas.

### 4.1 Cinemáticas (`CinematicCatalog`, `CinematicDirector`, `CinematicCamera`)

- **Datos:** `src/Assets/Data/cinematics.json` (AOT-safe con `Alis.Core.Aspect.Data.Json`) contiene 3 secuencias
  de campaña, 12 de misión y 1 de escaramuza; cada plano declara `id`, `speaker`, `text`,
  `from`/`to`, `zoomFrom`/`zoomTo`, `duration`, `easing` y `effect`. Las claves de hablante/texto
  viven en las tres tablas `strings-{en,es,fr}.json`; los clips de voz se derivan por convención
  (`Audio/Voice/Cinematics/cine_<id>_<lang>.wav`).
- **Reproducción:** `CinematicDirector` avanza planos por tiempo real, admite `Advance`/`Skip`,
  expone hablante/texto/clip localizados y se reinicia por misión; para el primer episodio de cada
  campaña antepone el prólogo de campaña. `RtsGame` lo conduce desde `GameScreen.Loading`
  (también en `ALIS_RTS_SCREEN=loading`), reproduce la narración con `GameAudio.PlayNarration`,
  repite la locución si cambia el idioma y llama a `FocusCameraOnHome` al entrar en batalla.
- **Cámara:** `CinematicCamera.Evaluate/Apply` resuelve anclas semánticas contra el mundo real
  (`player_hq`, `player_hero`, `player_army`, `enemy_hq`, `enemy_gate`, `enemy_wall`, `enemy_army`,
  `map_overview`, `tile:x:y`) y aplica interpolación con curvas de aceleración, deriva de cámara,
  sacudida por efecto y límites de `CameraRig`. El HUD de carga dibuja letterbox, viñeta,
  atmósfera procedural, subtítulos con revelado progresivo y botones `Siguiente`/`Saltar` sobre el
  mapa vivo; `ViewSync`/cámara siguen sincronizados aunque la simulación esté detenida.
- **Pruebas:** `test/Missions/CinematicTests.cs` (catálogo/recursos en 3 idiomas, avance y
  localización de voces, anclas/interpolación de cámara, helpers de subtítulo/fundido).

### 4.2 Física y colisiones (`Alis.Core.Physic`)

- **Módulo:** `Game/Sim/SimPhysics.cs` envuelve `Alis.Core.Physic.Dynamics.WorldPhysic` (mundo Box2D
  2D sin gravedad) y es la única capa de física de juego; `Game/Sim/SpatialGrid.cs` y
  `ApplySeparation` se retiraron del sample.
- **Unidades:** un cuerpo dinámico por unidad viva, círculo de radio 0,32 con densidad 1 y rotación
  fija (`FixedRotation`, `IgnoreGravity`). `BeginMovement` sincroniza teleportes/estado, actualiza
  filtros y pone la velocidad a cero; `MoveAlongPath` fija la velocidad deseada y `Step` escribe
  la posición resuelta de vuelta en `Unit.Pos`. Las unidades trabajando/construyendo, inmóviles,
  embarcadas, tripulantes o muertas no generan cuerpos activos.
- **Estáticos:** un cuerpo de terreno con fixtures rectangulares fusionados por filas para agua,
  tierra y roca (más un marco exterior), un cuerpo por edificio (bloqueante, muro o puerta según
  `BuildingDef`) y uno por nodo vivo. Se actualizan al construir, destruir, mejorar, cubrir o agotar
  nodos; las trampas no bloquean y los edificios en obra bloquean igual que los terminados.
- **Filtrado por categorías:** jugadores 0–7 (`Cat1`–`Cat8`), puertas por dueño (`Cat9`–`Cat16`),
  agua/tierra/roca/edificio/muro (`Cat17`–`Cat21`) y sensor unidad-unidad (`Cat22`). Las
  categorías y máscaras reproducen las reglas de `MapGrid`: barcos solo en agua, tierra solo en
  tierra, muros infranqueables salvo `CanCrossWalls`, puertas permeables para dueño/aliados y
  bloqueantes para enemigos (abiertas no tienen fixture y dejan pasar a todos), torres sólidas y
  nodos/edificios sólidos para todos; las unidades guarnecidas en torres no generan cuerpo.
- **Separación suave:** cada unidad lleva además un fixture sensor con `OnCollision` que devuelve
  `false` (sin bloqueo del solver) y aplica una velocidad de empuje de hasta 0,03 casillas por
  tick a cada miembro del par, respetando el orden determinista de ids. Así las unidades pueden
  atravesarse en pasillos y puertas como antes, sin atascos, mientras los estáticos siguen siendo
  sólidos.
- **Raycasts y consultas:** `IsLineWalkableFor` lanza un `WorldPhysic.RayCast` contra los estáticos
  con el filtro del dueño/naval/muros; `SimPhysics.QueryUnits` usa `QueryAabb` sobre el broadphase
  para adquisición de objetivos y auras (solo proveedores de aura consultan, optimización F4-92).
- **Guardado y determinismo:** `CreateSaveState` y `FromSave` reconstruyen el mundo físico desde
  cero con el mismo orden de cuerpos (terreno, nodos, edificios, unidades), eliminando contactos
  e impulsos cacheados; el roundtrip mantiene `SimHash` exacto y el replay de 3000 ticks es
  determinista.
- **Animaciones:** `AnimationLibrary`/`SpriteAnimationPlayer` reproducen hojas 6×30 por unidad y **16 hojas de overlay de equipo** (`e_<id>_sheet.bmp`) que `ViewSync` compone sobre las 14 unidades militares humanoides según su loadout, además de edificios, props y `fx_world.bmp`.
- **Simulación de fauna:** `AnimalSpecies` define 6 especies nativas y `SimWorld.Animals.cs` actualiza cada tick su paseo territorial, huida/acorralamiento, ocupación de celda y física; los nodos `hunt` guardan `Species`, `Center`, `Home`, `MoveTarget`, `IdleTimer` y `Facing` en `NodeSave`/`SaveStore` y `SimHash`; `ViewSync` elige `p_animal_<especie>_sheet.bmp`, lo espeja según `Facing` y ajusta sombra/altura. `UpdateHunting` persigue y esquila animales en movimiento.
- **Rendimiento:** el presupuesto de 500 unidades + 200 edificios sigue ≤ 4 ms/tick (medido ~2,7 ms
  en Debug en la suite `PerformanceBudgetTests`).
- **Proyectiles:** el daño es **instantáneo** en el tick del ataque; el proyectil visual de las armas
  a distancia vuela solo en presentación (0,08–0,45 s).

## 5. Comandos y eventos

### 5.1 Comandos actuales (`SimCommands.cs`)

`MoveCommand` (destino, `AttackMove`, `Formation`), `AttackCommand` (targetId), `StopCommand`,
`GatherCommand` (nodeId), `BuildCommand` (buildingId), `SalvageCommand` (corpseId),
`AssignWorkerCommand` (buildingId), `PlaceBuildingCommand` (defId, col, row), `TrainUnitCommand`
(buildingId, unitDefId), `ResearchCommand` (buildingId, techId), `CraftCommand` (buildingId,
equipmentId), `RetrainUnitCommand` (buildingId, unitIds, unitDefId, loadout), `StanceCommand`, `FormationCommand`,
`HeroAbilityCommand` (unitId), `RallyCommand` (buildingId, destino). Todos llevan `PlayerId`.

`RetrainUnitCommand` sustituye al antiguo `EquipCommand`: valida que el edificio pertenezca al
jugador, esté completo y entrene la clase; cobra recursos y stock de botín por cada unidad
(`UnitDesigner.PlanRetrain`) de forma atómica; pasa las unidades a `UnitState.Retraining` con
temporizador, las bloquea para órdenes/combate y las mantiene atacables; al completar
`UpdateRetraining` aplica el loadout. Los campos de reentrenamiento se guardan, hashean (`SimHash`)
y viajan por red.

Los comandos inválidos del jugador humano generan `AlertEvent` (recurso insuficiente, cola llena,
sin arco, población, máximo de héroe/edificio…).

### 5.2 Comandos previstos (Fase 4+)

| Comando | Uso |
|---|---|
| `RepairCommand` | Trabajador repara edificio/máquina dañada. |
| `ToggleAutoRepairCommand` / `ToggleAutoLootCommand` | Automatismos de trabajadores (el auto-saqueo ya existe como preferencia del jugador en `PlayerState.AutoSalvage`). |
| `HuntCommand` | Trabajadores cazan un nodo de caza. |
| `CrewCommand` | Asignar operarios a una máquina de asedio o barco; los trabajadores lejanos caminan hasta ella (`UnitOrder.Crew`) y se incorporan al llegar. |
| `MountCommand` / `DismountCommand` | Guerrero sube/baja de un animal. |
| `EmbarkCommand` / `DisembarkCommand` / `DismountCommand` / `MountCommand` | Embarque en naves/torres/escalas/carros, desembarco, montura y abordaje naval. |
| `ChooseHeroSkillCommand` / `ReviveHeroCommand` | Habilidades de héroe al subir de nivel y revivir. |
| `SetRallyPointCommand` ya es `RallyCommand`; `PatrolCommand` | Patrulla entre dos puntos. |
| `QueueOrderCommand` (o `Shift` en `MoveCommand`) | Cola de órdenes con Shift. |
| `UseAbilityCommand` | Habilidades de unidades de apoyo (curar, cegar, tienda, pantera…). |

### 5.3 Eventos actuales (`SimEvents.cs`)

`UnitSpawnedEvent`, `UnitDiedEvent`, `BuildingPlacedEvent`, `BuildingCompletedEvent`,
`BuildingDestroyedEvent`, `AttackEvent` (atacante, dueño, origen/destino, `Ranged`, daño, `Killed`,
objetivo edificio/héroe, `DamageType`), `CorpseSpawnedEvent`, `CorpseRemovedEvent`,
`EquipmentUnlockedEvent`, `TechResearchedEvent`, `AlertEvent` (clave + argumentos; `Text` se
resuelve en el idioma activo, severidad, posición opcional), `WaveEvent`, `ObjectiveEvent`,
`MissionEndedEvent` (clave de motivo traducible).

Previstos: `ProjectileImpactEvent`/`AreaDamageEvent`, `StatusAppliedEvent` (veneno, ceguera,
quemadura, curación), `ShipBoardedEvent`, `CaptureEvent` (máquinas/animales/barcos),
`HeroLevelUpEvent`/`SkillChosenEvent`, `TriggerFiredEvent`, `DialogueEvent` (texto y retrato).

## 6. Datos

- **`Assets/Data/gamedata.json`** → `GameDatabase`. `GameDataJson` + `JsonRead` lo parsean con
  un árbol tipado sobre `Alis.Core.Aspect.Data.Json.JsonNativeAot` (`Game/Core/AlisJson.cs`:
  propiedades insensibles a mayúsculas, comentarios y comas finales tolerados) y construyen los
  POCOs; nunca se usa `System.Text.Json` ni `JsonSerializer` reflexivo. Validación e índices en memoria;
  ver esquema completo en `09-guia-de-datos.md`.
- **`Assets/Data/mission_*.json`** → `MissionDef` con el mismo parser AOT-safe.
  `ValidateMission()` cubre mapa (dimensiones, filas, caracteres), nodos, jugadores,
  edificios/unidades iniciales, objetivos (con texto trilingüe o clave), triggers y bloque `ai`.
- **`Assets/Data/cinematics.json`** → `CinematicCatalog`: secuencias `campaigns`/`missions` /
  `skirmish` con planos (`id`, `speaker`, `text`, anclas, zoom, duración, easing y efecto). Los
  textos se resuelven con `Loc`; los clips de voz viven en `Assets/Audio/Voice/Cinematics/`.
- **`Assets/Data/strings-en.json`**, **`strings-es.json`** y **`strings-fr.json`** → tablas planas
  de 1181 claves idénticas cargadas por `Loc` mediante `JsonTranslationProvider` (AOT-safe con
  `JsonNativeAot` de `Alis.Core.Aspect.Data.Json`) dentro de `Alis.Extension.Language.Translator`. Los textos de datos y misión son
  `LocalizedText` (`{ "en": …, "es": …, "fr": … }`); los textos de código, misiones, mapas,
  escaramuza y diálogo usan `LocalizedText.FromKey(clave)`. Los tres idiomas se validan en
  `GameDatabase`/`LocTests`.
- **Catálogo de mapas Debug/Release:** `FrontEndCatalog.DebugMaps` y la entrada extra de
  `MissionCatalog.CustomTemplates` (`testing_grounds`, `mission_testing_grounds.json`) solo se
  compilan en `DEBUG`; Partida personalizada los muestra con `[DEBUG]` y `SkirmishBuilder` coloca
  todos los edificios/unidades de la facción elegida con recursos de prueba. En `Release` el
  catálogo conserva 12 mapas personalizados públicos y `HasTemplate("testing_grounds")` es falso.
- **`Assets/Data/campaign_dialogues.json`** → historias de diálogo (`lacedaemonian`, `persian`,
  `egyptian`, `skirmish`) con nodos, hablante, texto, opciones y `next` (otro nodo o `end`). El
  módulo reutilizable `Alis.Extension.Language.Dialogue` aporta `DialogManager.SetTextResolver`,
  `CurrentText`, `GetAvailableOptionTexts`, `DialogOption.NextDialogId` y `Reset`; el sample lo
  usa en `Game/Missions/CampaignDialogue.cs` y en la pantalla de carga.
- **Assets y datos** → `assets.pack` generado por el target del `.csproj` e incrustado por el
  generador de recursos; `AssetRegistry` resuelve los nombres (`gamedata.json`, misiones, strings,
  iconos…) desde el pack. Los JSON se excluyen de `None` para no duplicarlos como recursos.
- **Render de mapas grandes:** `ViewSync.SetCameraView(CameraRig)` acota el trabajo gráfico al
  viewport de simulación; `SyncTerrain` y `SyncWater` crean/reciclan chunks y overlays de costa
  visibles, las entidades fuera de cámara no actualizan animaciones/efectos y
  `TextureUploader.ReleaseSpriteTexture` devuelve texturas de chunks lejanos a la GPU. El estado
  lógico (unidades, edificios, nodos, IA, física, pedidos, guardado y `SimHash`) nunca depende del
  streaming gráfico. `Sprite.Visible` y la ordenación estable O(n log n) en `GraphicManager`
  reducen el coste de los sprites activos; el HUD cachea los tramos del minimapa.
- **Perfil de usuario** (`ProfileStore`): lectura/escritura con el JSON de ALIS
  (`Alis.Core.Aspect.Data.Json` + `AlisJson`; formato JSON indentado, nombres de propiedad
  estables, normalización al cargar).
- **Física:** el módulo reutilizable `Alis.Core.Physic` (`4_Operation/Physic/src`) aporta el motor
  Box2D 2D (cuerpos, fixtures, árbol dinámico, contactos, joints, controllers, consultas AABB y
  raycasts, 4681/4681 pruebas). El sample lo usa mediante `Game/Sim/SimPhysics.cs`; en Debug se
  referencia `Alis.Core.Physic.csproj` y en Release/AOT las fuentes de `4_Operation` ya entran por
  `Config.props` en `Alis`, por lo que la referencia condicional evita el `CS0433` por tipos
  duplicados.
- **Audio:** el módulo reutilizable `Alis.Core.Audio` (`4_Operation/Audio/src`) añade
  `AudioMixer` (buses maestro/música/ambiente/efectos/voces), `AudioClip`/`AudioLibrary`,
  `AudioEngine` (pool de `IPlayer` inyectable, cooldowns, límites/prioridad, atenuación posicional,
  handles y refresco de bucles) y `MusicDirector` (transiciones solapadas con reintento). El sample
  los envuelve en `Game/Audio/AudioCatalog.cs` (289 clips propios) y `GameAudio.cs`, actualizados
  cada fotograma desde `RtsGame.UpdateAudio` (música adaptativa por calor de combate, ambiente por
  misión, SFX/voces/eventos y opciones persistentes). No usa reflexión; ver `13-audio.md`.

### 6.1 Compatibilidad AOT (requisito obligatorio)

El juego debe ser compatible con compilación **Ahead-of-Time** (`PublishAot`, `SelfContained`,
`IlcDisableReflection`). Reglas para cualquier cambio futuro:

1. **Sin serialización reflexiva ni `System.Text.Json`.** Prohibidos `using System.Text.Json`,
   `JsonSerializer`, `Newtonsoft.Json`, `BinaryFormatter`, `XmlSerializer` o serializadores que
   resuelvan metadatos por reflexión. Los JSON se leen con el JSON de ALIS
   (`Alis.Core.Aspect.Data.Json.JsonNativeAot`) y se escriben con el escritor AOT-safe del sample
   (`Game/Core/AlisJson.cs`), con helpers en `Game/Core/JsonRead.cs` y `Game/Data/GameDataJson.cs`.
2. **Sin reflexión dinámica.** No usar `Type.GetType`, `Assembly.Load/GetManifestResource*`,
   `Activator.CreateInstance`, `MakeGenericType`, `MethodInfo.Invoke`, `dynamic`,
   `Expression.Compile` ni `RuntimeHelpers` no soportados por AOT. Los recursos se leen del
   `assets.pack` con `AssetRegistry` (el generador produce el cargador estático).
3. **Analizadores activos y en cero.** El `.csproj` del juego fija
   `RunAnalyzersDuringBuild=true` y `EnableAotAnalyzer=true`; los diagnósticos ALIS (`ALIS001`–
   `ALIS010`; p. ej. `ALIS007` para serializadores reflexivos) y los avisos/errores `IL` de .NET
   son errores de build.
4. **Publicación nativa verificada.** Comando de referencia (macOS Apple Silicon):
   `dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64`
   y arranque del binario `publish/Alis.Sample.Ancient.Wars.Sparta` con captura `ALIS_RTS_SHOT`.
5. **Motor:** las rutas de motor usadas por el juego también respetan AOT (sin `MakeGenericType`/
   `Activator` en el registro de componentes; `Enum.GetValues<TEnum>()` en plataformas modernas;
   bloques `unsafe` permitidos en el proyecto agregado para el interop COM generado de
   `WindowsPlayer`).

## 7. Presentación y puente con el motor

- **Escena:** `Program.cs` crea el `VideoGame` con resolución inicial 1280×720, fondo `(10,14,20)`,
  sin gravedad ni física debug, y una escena «Batalla» con un único `GameObject` «RtsGame» que
  lleva el componente `RtsGame`. `RtsGame.ApplyResolutionFromProfile` aplica el modo guardado:
  pantalla completa por defecto (`PlayerProfile.Windowed=false`) con
  `GraphicManager.SetFullscreen(true)` o ventana redimensionable con la resolución del perfil;
  en macOS la salida de pantalla completa espera a que AppKit termine la transición antes de
  restaurar el tamaño de ventana.
- **Cámara:** `CameraRig` mantiene `CenterX/CenterY` en coordenadas de simulación y `Zoom`. En
  `Apply()` escribe el `Transform` de la cámara (Y invertida: `MapHeight − CenterY`) y
  `Camera.Resolution = (ViewportWidth/Zoom, ViewportHeight/Zoom)`. `32 × zoom` px lógicos por tile.
- **Escala de sprites:** `ViewSync.SpriteScale = 1.0`; el arte de 32 px ocupa un tile. El motor
  coloca los sprites con `ndcOffset = 2·(pos − camPos)/(res/ppm)` y `ndcScale = (tamaño/ppm·escala)/(res/ppm)`
  (ver `05-render-2d-y-assets.md`).
- **HUD y pantallas:** `HudController.Build(ui, frame)` escribe en `Context.Ui` (`UiBatch`:
  `Rect`, `Panel`, `Outline`, `Line`, `Text`, `BackgroundImage`, `Image`) y reconstruye
  `_regions` (rect + callback + tooltip). `HudController` se reparte en parciales
  (`FrontEnd`, `Skin`, `Overlays`) con `UiTheme`/`UiAssets`/`FrontEndCatalog`. Añade ventanas de
  perfiles múltiples (`ProfileStore` con archivo por identidad), guardado con nombre
  (`GameScreen.SaveGame`), opciones de cinco pestañas, multijugador en red (`LocalLobby`, `NetworkProtocol` y `NetworkMultiplayerSession` sobre `Alis.Extension.Network`), chat y
  diplomacia (`TransferCommand`), entrada de texto `TextInputBuffer`, minimapa con trapecio y
  botones de anillo, viento, pips de trabajadores, estrellas amarillas pixel-art de experiencia sobre unidades (`UiTheme.DrawStarRow`) y banderín de reunión. `UiRenderer` dibuja
  fondos, sólidos/líneas, retratos/iconos y texto (con caché de texturas) y limpia el batch.
  `RtsGame.Screen` decide entre pantallas frontales y partida; `ALIS_RTS_SCREEN` permite capturar
  cada pantalla (ver `12-interfaz-original.md`).
- **Eventos de teclado:** `IOnPressKey`/`IOnHoldKey`/`IOnReleaseKey` en `RtsGame`. Las teclas
  pulsadas se encolan y se procesan en el siguiente `OnUpdate`; las mantenidas se usan para paneo.
  **Limitación:** `KeyEventInfo` no incluye modificadores (Shift/Ctrl/Alt); para selección aditiva,
  grupos y Alt-vidas habrá que ampliar el motor (`KeyEventInfo.Modifiers` o consultar la plataforma).

## 8. Rendimiento

Presupuestos objetivo:

| Métrica | Objetivo | Notas |
|---|---|---|
| Simulación | ≤ 4 ms/tick a 500 unidades + 200 edificios | Medir con escenario headless; perfilado por sistema. |
| Pathfinding | ≤ 1 ms/tick de media | Presupuesto 24 peticiones/tick; A* hasta 3000 expansiones; caché de línea recta. |
| Render | 30/60/120 FPS seleccionables (hasta 300 unidades y zoom bajo) | Límite preciso con `Stopwatch` y espera híbrida; estado GL compartido en pasadas contiguas de sprites, texturas de sprites compartidas por recurso y UI en lotes (sólidos/texto/imágenes). |
| Memoria | Sin asignaciones por tick en el bucle caliente | Evitar LINQ/`new` en `UpdateCombat/Movement/Economy` (hoy hay `List` temporales en algunos handlers y `GetAuraMultiplier` recorre todas las unidades por ataque). |

Optimizaciones aplicadas en el bucle de render y presentación: `Gl.GetCommand` resuelve cada
puntero OpenGL una sola vez por generación de resolver (antes cada llamada hacía `dlsym` y creaba
un delegate nuevo); `TextureUploader.GetOrCreateSpriteTexture` comparte texturas de sprites por
recurso (las hojas de unidades/agua ya no se suben una vez por vista); `Sprite.BeginRenderPass`/
`EndRenderPass` reutilizan programa, VAO, mezcla y binding de textura en pasadas contiguas;
`UiRenderer` cachea las localizaciones de sampler y `BitmapFont` usa una tabla ASCII directa;
`AnimationLibrary` cachea nombres de hoja y clips para no asignar por entidad y frame; y
`ViewSync.RefreshSpriteTextures` libera la caché compartida al cambiar la calidad de textura.
`ContextHandler` lee `GraphicSetting.TargetFrames` en cada frame y espera con `Stopwatch` +
sueño corto + giro fino (`ResolveTargetFrameDuration`/`WaitForFrameDeadline`) para sostener 30, 60
o 120 FPS; en macOS desactiva el vsync del contexto (`ISwapIntervalPlatform`) para que el límite
del juego controle el ritmo, y en web salta callbacks rAF sobrantes. Siguen como puntos conocidos
`GetAuraMultiplier` (ya cacheado por tick en F4-92), la creación de listas en algunos handlers de
comandos y los chunks de terreno como hasta 35 sprites por mapa (un `Tilemap`/instancing sería más
eficiente).

## 9. Guardado y carga (Fase 5)

No existe todavía. Diseño propuesto:

- `SaveGame` (JSON versionado) con: `version`, `missionId`, `seed`, `rngState`, `tick`, `time`,
  estado de cada `PlayerState` (recursos, totales, tecnologías, equipo, mods), lista de `Unit`
  (definición, dueño, pos, hp, loadout, orden, estado, carry, xp/nivel, buffs, timers relevantes),
  `Building` (def, dueño, col/row, hp, complete, progreso, cola, trabajadores, rally, nodo de oro),
  nodos (cantidad, cubierto), cadáveres, objetivos (estado, progreso), triggers disparados, IA
  (temporizadores, índice de composición, oleada), y estado de selección/colocación opcional.
- Cargar = reconstruir `SimWorld` sin ejecutar `Initialize` genérico: nuevo constructor/factoría
  `SimWorld.FromSave(database, mission, save)` que rellena todo y reconstruye `MapGrid`/pathfinder.
- Las vistas se regeneran desde cero con `ViewSync.Bind`.
- Prueba de ida y vuelta: guardar en el tick N, recargar y comparar `SimHash` y la evolución de
  M ticks adicionales contra la partida original.
- Persistencia de perfil/opciones: JSON en directorio de datos del usuario (progreso de campaña,
  volumen, calidad, teclas).

## 10. IA y pathfinding (diseño y extensión)

- **Pathfinder:** A* sobre rejilla con coste 1 / √2, sin cortar esquinas, heurística octil,
  snapping de inicio y meta a la celda transitable más cercana, presupuesto por tick y
  `Cancel(entityId)`. Para grupos grandes (≥ 30 unidades) y oleadas se prevé **flow field** hacia
  el destino común; para barcos, una segunda capa de navegación (solo celdas de agua) y
  `MapGrid` con coste por tipo de terreno.
- **Formaciones:** `FormationLayouts.ComputeSlots(units, destination, formation)`; se aplica en
  `HandleMove` y se usa al reanudar tras un atacar-mover. En Fase 4: orientación según la dirección
  de avance (ya se hace), ancho configurable y formación de arqueros detrás de infantería.
- **IA de misión:** ver `03-diseno-juego.md` §10. La IA futura debe tomar decisiones usando solo
  comandos (nunca mutar estado), lo que garantiza que un jugador controlado por IA sea
  indistinguible de uno humano en la simulación. La IA económica asigna los trabajadores libres más
  cercanos (hasta 20 casillas) a sus máquinas sin tripulación y evita reenviar órdenes a operarios
  que ya caminan hacia ella.
- **Fortificaciones:** las misiones de campaña y las bases enemigas de escaramuza añaden anillo de
  muralla de piedra, puerta y dos trampas (`SkirmishBuilder.FortifyBase` y los generadores
  `generate_campaigns.py`/`generate_assets.py`); `Pathfinder` y `SimPhysics` aplican las reglas de
  muro/puerta por dueño y alianza. Las escalas y torres de asedio cruzan murallas (`CanCrossWalls`)
  y las escalas transportan hasta dos pasajeros además de su operario.
- **Triggers:** sistema de misión ampliado (`TriggerDef`: condiciones `time`, `areaEntered`,
  `unitKilled`, `buildingDestroyed`, `objectiveState`; acciones `spawnWave`, `message`, `reward`,
  `addObjective`, `completeObjective`, `endMission`). Evaluación determinista una vez por tick.

## 11. Extensiones de motor necesarias o recomendadas

| Necesidad del juego | Estado en el motor | Propuesta |
|---|---|---|
| Ratón (posición, botones, rueda) | ✅ `PointerState` en `Context.Pointer` | — |
| Overlay UI y texto | ✅ `UiBatch`/`UiRenderer`/`BitmapFont` | — |
| Orden por profundidad | ✅ `Sprite.Depth` + `SortSpritesByDepth` | — |
| Captura de fotograma | ✅ `CaptureFramePath`/`WriteBmp` | — |
| Modificadores de teclado (Shift/Ctrl/Alt) | ⬜ | Añadir modificadores a `KeyEventInfo` y al sondeo de la plataforma. |
| Atajos con dígitos y teclado numérico | 🟡 (`allKeys` ampliado a D0–D9, F1–F4, flechas, Tab, +/−) | Verificar mapeo de dígitos en macOS/Windows/Linux. |
| Subrects de textura / atlas / `Tint` | ✅ UV por frame (`Sprite.SetUvRect`/`SetSheetFrame`, shader `uvOffset`/`uvScale`) y tinte multiplicativo por shader (`Sprite.Tint`/`TintR,G,B,A`, uniforme `tint`) | — |
| Animaciones por frames eficientes | ✅ Hojas UV con `AnimationLibrary`/`SpriteAnimationPlayer` y `ViewSync` (165 hojas procedurales) | Sin recarga de texturas por frame (el atlas se sube una vez); `Animator` del motor sigue disponible para otros usos. |
| `Tilemap` / render de terreno más rápido | ⬜ (hasta 35 sprites de chunk por mapa) | Opcional si 300+ unidades o mapas 96×96 lo exigen. |
| Partículas/decals 2D | ✅ `Alis.Core.Graphic.Effects`: `ParticleSystem`, `WorldEffectsBatch`, `WorldEffectsRenderer` (formas procedurales, sombras suaves y lotes GL) | — |
| Audio | ✅ `Alis.Core.Audio`: `AudioMixer`, `AudioLibrary`, `AudioEngine`, `MusicDirector`; 693 pruebas | `IPlayer` por procesos como backend actual (pool de hasta 28 voces en el sample) |
| Niebla de guerra | ✅ `VisibilityGrid` en simulación + overlay de niebla en `HudController` (sin cambios de motor) | — |
| Resolución adaptable, pantalla completa y ventana redimensionable | ✅ `GraphicManager` expone `WindowWidth/Height`, `FramebufferWidth/Height`, `ViewportChangeSerial`, `ResizeWindow`, `SetFullscreen`/`IsFullscreen` e implementa `IWindowModePlatform` opcional en macOS (`toggleFullScreen:`), Windows (estilo `WS_POPUP` sobre el monitor), Linux X11 (EWMH `_NET_WM_STATE_FULLSCREEN`) y web (`requestFullscreen`); `MacWindow.SetSize`/`RefreshSize` leen `setContentSize:` y el `frame` de la vista; `UiBatch.Transform(scale, offsetX, offsetY)` | El sample añade `ScreenLayout`/`ScreenLayoutCalculator` (lienzo 1280×720 con letterbox en front-end y viewport lógico con escala UI en partida), `CameraRig.SetViewportSize` y conversión de puntero a coordenadas lógicas; arranca en pantalla completa salvo `PlayerProfile.Windowed=true` (Opciones → Vídeo → Modo de pantalla). |
| Opciones gráficas aplicadas al render | ✅ contraste global en shaders (`Sprite.GlobalContrast`, `WorldEffectsRenderer.GlobalContrast`); `TextureUploader.ResourceScaleProvider` + `Downscale` para calibrar texturas por nombre de recurso; `Sprite.InvalidateTexture`/`ViewSync.RefreshSpriteTextures` recargan texturas al cambiar calidad | El sample conecta calidad de sombras, reflejos/refracción del agua, luces dinámicas, huellas y partículas en `ViewSync`/`HudController`; los preajustes y la UI viven en `GraphicsOptions`/`HudController.FrontEnd.cs`. |
| `StartupHook` de `Alis.Core.Graphic.Test` | 🟡 la suite exige `--settings` vacío en macOS (el `StartupHook` heredado falla con el runsettings por defecto) | Ejecutar con `dotnet test 4_Operation/Graphic/test/Alis.Core.Graphic.Test.csproj -f net8.0 --settings /tmp/empty.runsettings`; revisar el hook en otra tarea. |

## 12. Convenciones de código y pruebas

- C# 13, `Nullable disable`, espacios de nombres con bloques, comentarios XML en lo público,
  nombres de archivo = tipo principal. Licencia GPLv3 en la cabecera.
- Documentación de los tipos y métodos relevantes; los comentarios de mecánicas viven en este
  `docs/` y en `README.md`.
- Pruebas xUnit en el proyecto hermano `test/` (no dentro de `src/`): `Should<Resultado>When<Condición>`,
  sin `Thread.Sleep`/`DateTime.Now`, `[Theory]`/`[InlineData]` para fronteras, un comportamiento por
  prueba. Los tests de simulación usan `TestWorld.FlatMission()`, `TestWorld.Create()`,
  `TestWorld.AddUnit()`, `TestWorld.Run()`/`RunUntil()` y `TestWorld.Database()`.
- Cada nuevo comando/sistema debe traer al menos: prueba unitaria del sistema, prueba de
  integración headless cuando cruce varios sistemas y, si toca datos, validación en
  `GameDataTests`.
