# 13 — Audio: banda sonora, SFX, voces y mezclador

> Referencias del PDF original: **pp. 39–40** (música, voces, efectos, ambientación e índice del
> álbum), **pp. 98–104** (mezcla y configuración, combate y destrucción, ambiente/economía/avisos,
> locución y música adaptativa) y **pp. 107–108** (opciones). No se copia ningún audio, voz, texto
> hablado ni partitura del original: todo el material se sintetiza desde cero.

## 1. Qué pide el original y cómo se cubre

| Fuente documental | Original | Nuestra implementación |
|---|---|---|
| p. 100 §98 | Canales independientes de voces, música y ambiente/efectos; opción de silenciar categorías. | `AudioMixer` con buses `Master`, `Music`, `Ambience`, `Effects` y `Voices`; volumen y *mute* independientes por bus, persistidos en el perfil. |
| p. 104 §102 | Música adaptativa que cambia según la acción de la partida. | `MusicDirector` + intensidad de combate en `RtsGame`: estados `calm` → `tense` → `war` con histéresis, más `menu`, `campaign`, `loading.*`, `victory` y `defeat`. |
| p. 39 §37 | Bandas de música, voces (órdenes, respuestas, narración) y efectos de combate/actividad/destrucción. | 10 pistas originales, 3 ambientes, 70 efectos y 16 locuciones de facción sintetizadas con formantes (no lingüísticas). |
| pp. 101–102 §99–100 | Choques de metal, armas de tiro/asedio, impactos, colapso, trabajo (talar, minar, cultivar), edificación y avisos. | Catálogo posicional con atenuación, *cooldowns*, límite de instancias y robo por prioridad; sonidos de trabajo y martilleo periódicos en el mundo visible. |
| pp. 98, 102 | Avisos/objetivos momentáneos, señales de minimapa, color y lectura sonora. | `alert.*`, `objective.complete`, `minimap.ping`, `wave.horn` y voces de confirmación/ataque por facción. |
| pp. 107–108 | Pantalla de opciones con audio. | Pestaña **Audio** de `GameScreen.Options` con 5 deslizadores, 5 interruptores de silencio, prueba de audio y persistencia JSON. |

## 2. Módulo reutilizable `Alis.Core.Audio`

El módulo de motor (`4_Operation/Audio/src`) conserva `IPlayer`/`Player` y los reproductores por
plataforma (proceso `afplay` en macOS, MCI/WASAPI en Windows, reproductor Unix en Linux, navegador),
y añade una fachada reutilizable por cualquier juego:

- **`AudioMixer`**: buses maestro/música/ambiente/efectos/voces, volúmenes 0..1, *mute* por bus,
  volumen efectivo (`master × bus` o 0 si hay silencio), `Configure(...)` atómico y evento `Changed`.
- **`AudioClip`**: metadatos inmutables de un clip (id, recurso, bus, bucle, ganancia base,
  *cooldown*, máximo de instancias, prioridad).
- **`AudioLibrary`**: catálogo case-insensitive con registro, búsqueda y rechazo de duplicados.
- **`AudioEngine`** (implementa `IDisposable`):
  - pool de voces sobre `IPlayer` con fábrica inyectable para pruebas;
  - `Play`/`PlayAt` (atenuación posicional suave `smoothstep` y radio máximo) y `StartLoop`;
  - handles para parar voces concretas (`StopHandle`), por clip (`Stop`), por bus o todas;
  - *cooldown* por clip, límite de instancias y robo de la voz de menor prioridad cuando se llena
    el pool (las pistas de música/ambiente tienen prioridad 90–100);
  - volumen efectivo calculado por bus y refresco de bucles (`RefreshLoopVolumes`) al cambiar el
    mezclador sin reiniciar los efectos cortos;
  - tolerancia a fallos de reproductores y liberación de voces terminadas en `Update(dt)`.
- **`MusicDirector`**: máquina de estados musical reutilizable; mapea estados lógicos a clips en
  bucle y hace transición con solape (`overlapSeconds`, por defecto 0.75 s) deteniendo el bucle
  saliente por su *handle*. Reintenta con espera de 1,5 s si un estado falla o se interrumpe.
- Pruebas nuevas en `4_Operation/Audio/test/AudioEngineTests.cs`: **10 pruebas** de mezclador,
  catálogo, *cooldowns*, límites/robo de voces, muting, paradas, atenuación posicional, fallos y
  director musical. Además `Players/BrowserPlayerLoopSemanticsTests.cs` añade **2 pruebas** de la
  limpieza de *source*/*buffer* y pausa de `BrowserPlayer` en navegador. Suite del módulo:
  **693/693** en `net8.0` (las 681 previas siguen en verde). El backend de navegador
  (`BrowserPlayer`) comparte un único dispositivo/contexto OpenAL, libera recursos en `Stop`,
  consulta `AL_SOURCE_STATE` para `Playing`, soporta pausa/reanudación/bucle/volumen y usa el
  puente entero `alisSetSourceGain` en `browserwasm` (en escritorio conserva `alSourcef`). El
  `AudioContext` del navegador se activa tras el primer gesto del usuario.

## 3. Integración en el juego

### 3.1 Catálogo y fachada

- `Game/Audio/AudioCatalog.cs`: **99 clips** — 10 pistas (`music.*`), 3 ambientes (`amb.*`),
  70 efectos (`Audio/Sfx`) y 16 voces (`voice.*`). Cada clip declara bus, ganancia base, *cooldown*,
  máximo de instancias y prioridad. Utilidades: `LoadingMusicState(missionId)`,
  `AmbienceForMission(missionId)` (`thermopylae→amb.coast`, `persia→amb.desert`,
  `egypt→amb.nile`) y `VoiceSuffix(factionIndex)` (`spartan`/`persian`/`egyptian`).
- `Game/Audio/GameAudio.cs`: crea `AudioEngine` (pool de 28 voces) + `MusicDirector`, aplica el
  perfil con `ApplyProfile`, gestiona el bucle de ambiente, expone `PlayUi`, `PlayAt`,
  `PlayAck`/`PlaySelectVoice`/`PlayAttackVoice` y se libera en `Dispose`.
- `RtsGame` posee la fachada (`RtsGame.Audio`), la actualiza cada fotograma y la destruye en
  `ExitGame`/`OnExit`.

### 3.2 Música adaptativa

| Estado | Pantalla / situación | Clip |
|---|---|---|
| `menu` | Menú principal, perfil, créditos, cargar/multijugador | `music.menu` |
| `campaign` | Selector de campaña, partida personalizada, opciones de menú | `music.campaign` |
| `loading.thermopylae` / `.persia` / `.egypt` | Carga narrativa según misión | `music.loading.sparta/persia/egypt` |
| `calm` | Partida con poca presión de combate | `music.calm` |
| `tense` | Calor de combate medio (`≥ 0,28`; vuelve a calma `< 0,16`) | `music.tense` |
| `war` | Combate intenso (`≥ 0,62`; baja a tensa `< 0,46`) | `music.war` |
| `victory` / `defeat` | Fin de misión | `music.victory` / `music.defeat` |

El **calor de combate** (`_combatHeat`) sube con ataques, muertes, destrucciones, oleadas y
enemigos cerca de edificios propios (consulta cada 0,5 s) y baja ~0,03/s; el cambio de banda usa
histéresis para evitar oscilaciones. Las opciones abiertas desde la pausa conservan el estado de
la partida. En pausa/menú de pausa se detiene el ambiente y no se procesan eventos de simulación
(no suenan SFX de juego); la música continúa y los clics de interfaz siguen respondiendo.

### 3.3 Ambiente y vida del mundo

- Ambiente en bucle por misión (`amb_coast` olas/viento/gaviotas; `amb_desert` viento seco/arena;
  `amb_nile` río/aves/flauta lejana) y en menú/créditos (`amb_coast`).
- Cada ~1,15 s, si hay actividad visible cerca de la cámara, se reproduce un sonido atenuado:
  martilleo de obra en construcción, tala/mina/granja de trabajadores, o crepitar de fuego en
  edificios propios gravemente dañados (`fire.crackle`).

### 3.4 Eventos de simulación → audio

| Evento (`DrainSimEvents`) | Audio |
|---|---|
| `AttackEvent` cuerpo a cuerpo | `sword.clash1..3`, `sword.hit`, `spear.hit`, `shield.block` o `hit.building` según daño/objetivo |
| `AttackEvent` a distancia | `arrow.shot` en origen + `arrow.hit` en destino |
| `UnitSpawnedEvent` (cola, jugador) | `train.complete` |
| `UnitDiedEvent` | `unit.death1/2`; `hero.death` si era héroe |
| `BuildingPlacedEvent` (obra) | `build.place` |
| `BuildingCompletedEvent` | `build.complete` |
| `BuildingDestroyedEvent` | `building.destroyed` |
| `TechResearchedEvent` / `EquipmentUnlockedEvent` | `research.complete` / `craft.complete` (si `crafted`) |
| `WaveEvent` | `wave.horn` + subida de calor |
| `ObjectiveEvent` | `objective.complete` / `alert.danger` |
| `CorpseRemovedEvent` (saqueado) | `salvage` |
| `MissionEndedEvent` | `objective.complete` o `alert.danger`; música de victoria/derrota |
| `AlertEvent` | `alert.danger`, `alert.warning` o `alert.info` (posicional si tiene posición) |

### 3.5 Interfaz, órdenes y voces

- **Selección:** clic/doble clic/caja/grupo/retratos de héroe y grupo/minimapa/notificaciones/F12
  emiten `select.unit`, `select.building`, `select.hero`, `select.enemy` o `minimap.ping`; las
  selecciones de unidades no trabajadoras incluyen vocalización de facción (`voice.<facción>.select`).
- **Órdenes:** movimiento (`order.move`, `order.queue` con Shift), ataque (`order.attack`), patrullar
  (`order.patrol`), alto (`order.stop`), estancias/formaciones/arma (`order.stance`,
  `order.formation`, `order.weapon`), recolección/construcción/reparación/asignación/reunión
  (`order.gather`, `order.build`, `order.rally`) y confirmaciones de entrenamiento/investigación/
  fabricación/venta/mejora/cancelación (`train.*`, `research.*`, `craft.*`, `sell.loot`).
  Las órdenes a unidades propias reproducen confirmaciones de facción (`PlayAck`, variantes
  alternas y de héroe/trabajador) y los ataques usan `voice.<facción>.attack`.
- **Habilidades:** `ability.hero` / `ability.support`; héroe caído `hero.death`; resurrección
  `revive.hero` (al completarse como `train.complete`).
- **Navegación:** todas las acciones de `RtsGame` reproducen `ui.click`, `ui.open`, `ui.close`,
  `ui.tab`, `ui.toggle`, `ui.confirm`, `ui.cancel`, `ui.slider` o `ui.error` según corresponda,
  incluidas pestañas, deslizadores, scroll del relato, pausa, ayuda, F12 y diseñador.
- **Voces sintéticas:** 16 cues no lingüísticos (5 espartanos, 4 persas, 4 egipcios, 3 de héroe)
  hechos con tabla de armónicos moldeada por formantes vocálicos (`ah`, `eh`, `oh`, `ee`) y
  variación de tono; funcionan en los tres idiomas sin depender de TTS ni de voces externas.

### 3.6 Opciones de audio y perfil

`PlayerProfile` persiste en JSON (AOT-safe con `JsonDocument`/`Utf8JsonWriter`):

- `MasterVolume` (0,9 por defecto), `MusicVolume` (0,8), `AmbienceVolume` (0,75),
  `SfxVolume` (0,8), `VoicesVolume` (0,85), todos en `[0, 1]`.
- `Muted` (maestro) y `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted`.
- Perfiles antiguos sin estos campos cargan con los valores por defecto; valores fuera de rango se
  normalizan. `ResetOptions` restaura todos los valores.
- Pestaña **Audio** (`options` / `ALIS_RTS_OPTIONS_TAB=1`): 5 deslizadores, 5 interruptores
  On/Off, botón **Probar audio** y nota informativa; todo cambio se aplica al instante y se guarda.
- Tecla **N** (menú y partida) y botón de altavoz en la barra superior del HUD alternan el silencio
  maestro; el icono cambia entre `ui_i_sound.bmp` y `ui_i_mute.bmp`.
- Clips nuevos de interfaz: `ui_i_sound.bmp`, `ui_i_mute.bmp` y `ui_i_audio.bmp` (208 BMP de UI en
  total); textos ampliados actualmente a **956 claves** EN/ES/FR.

## 4. Arte sonoro original

Generado de forma determinista por `tools/generate_audio_assets.py` (Python estándar, sin
dependencias):

- **Síntesis:** cuerdas pulsadas Karplus-Strong (lira/cítara), tablas de onda aditivas para
  cuernos, trompas, aulos doble caña, flautas, coros y bajos; tambores de membrana con caída de
  tono y ruido filtrado; percusión de ruido; campanas y metales inarmónicos; voces por formantes.
- **Composición:** 10 pistas propias en modos dórico/frigio con melodías originales (menú 22,9 s,
  campaña 20,9 s, cargas de Esparta/Persia/Egipto 10/9,2/10,9 s, calma 21,3 s, tensión 18,5 s,
  guerra 14,5 s, victoria 12 s, derrota 14,5 s), 3 ambientes de 22 s con bucle sin costura
  (plegado con fundido), 70 efectos y 16 voces.
- **Formato:** WAV PCM 16 bits a 22.050 Hz; música y ambientes en estéreo, SFX/voces en mono.
  Total **99 archivos / ~20,6 MB** en `Assets/Audio/{Music,Ambience,Sfx,Voice}`.
- Los bucles musicales se escriben con mezcla circular (las colas envuelven al inicio) y los
  ambientes se pliegan con fundido igual-potencia para evitar clics en el punto de unión.
- El script acepta un prefijo para regenerar solo una parte (`python3 tools/generate_audio_assets.py music_`).

## 5. Variables de automatización y validación

| Variable | Efecto |
|---|---|
| `ALIS_RTS_NO_AUDIO=1` | Desactiva la fachada de audio (no crea reproductores ni procesos); útil para capturas deterministas. |
| `ALIS_RTS_OPTIONS_TAB=0..4` | Pestaña inicial de Opciones al usar `ALIS_RTS_SCREEN=options` (0 = Vídeo, 1 = Audio, 2 = Juego, 3 = Red, 4 = Controles). |
| `ALIS_RTS_SCREEN=...` / `ALIS_RTS_SHOT` | Capturas por pantalla existentes; con audio activo el proceso termina limpiamente y detiene sus `afplay`. |

Validación realizada:

- **Sample:** **418/418** pruebas en `net8.0` y `net10.0` (en el cierre del audio eran 199; hoy incluye
  localización trilingüe, diálogos y glifos franceses). `LocTests` exige paridad de las 956 claves.
- **Motor de audio:** 693/693 pruebas en `net8.0` (+10 de `AudioEngineTests` y +2 de
  `BrowserPlayerLoopSemanticsTests`).
- **Compilación:** sin errores `ALIS`/AOT en `Alis.Core.Audio` y en el sample.
- **Web:** `browserwasm` crea `BrowserPlayer`; música/SFX/ambientes se reproducen en Chrome
  headless (con el aviso esperado de `AudioContext` antes del primer gesto) sin errores OpenAL/MONO
  y se detienen al salir.
- **Capturas revisadas:** pestaña Audio de Opciones y menú principal en inglés, español y francés.
- **AOT:** `dotnet publish -c Release -f net10.0 -r osx-arm64` correcto (binario ~26 MB) y
  arranque nativo con capturas de `main` y `options` (pestaña Audio) con audio activado, sin
  excepciones ni procesos `afplay` residuales tras salir.
- **Prueba real de reproducción:** con el juego en marcha se observaron dos procesos `afplay`
  simultáneos (música de menú y ambiente costero) con los volúmenes efectivos calculados
  (`-v 0.45` y `-v 0.38`), y se detuvieron al salir limpiamente.

## 6. Límites y siguientes pasos

- Las voces son locuciones no lingüísticas sintéticas; no hay doblaje hablado EN/ES/FR de narración
  ni frases largas (se mantiene el texto trilingüe en pantalla).
- El backend por procesos (`afplay`/MCI) es el existente del motor; el motor ya abstrae el pool y
  el mezclador, por lo que un backend nativo de mezcla podría sustituirlo sin cambiar el juego.
- Pendiente de otros sistemas: sonidos de clima/fuego más ricos ligados a mecánicas futuras
  (asedio/naval/monturas/armas estacionarias), más variantes musicales por facción y mezcla
  posicional estéreo real cuando el backend lo permita.
