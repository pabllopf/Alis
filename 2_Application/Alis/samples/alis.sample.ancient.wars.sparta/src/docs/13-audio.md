# 13 — Audio: banda sonora, SFX, voces y mezclador

> Referencias del PDF original: **pp. 39–40** (música, voces, efectos, ambientación e índice del
> álbum), **pp. 98–104** (mezcla y configuración, combate y destrucción, ambiente/economía/avisos,
> locución y música adaptativa) y **pp. 107–108** (opciones). No se copia ningún audio, voz, texto
> hablado ni partitura del original: todo el material se sintetiza desde cero.

<p align="center"><img src="screenshoots/07_options_audio.png" alt="Opciones → Audio: cinco volúmenes, silencios por categoría y prueba." width="760"><br><sub>Opciones → Audio: cinco volúmenes, silencios por categoría y prueba.</sub></p>


## 1. Qué pide el original y cómo se cubre

| Fuente documental | Original | Nuestra implementación |
|---|---|---|
| p. 100 §98 | Canales independientes de voces, música y ambiente/efectos; opción de silenciar categorías. | `AudioMixer` con buses `Master`, `Music`, `Ambience`, `Effects` y `Voices`; volumen y *mute* independientes por bus, persistidos en el perfil. |
| p. 104 §102 | Música adaptativa que cambia según la acción de la partida. | `MusicDirector` + intensidad de combate en `RtsGame`: estados `calm` → `tense` → `war` con histéresis, más `menu`, `campaign`, `loading.*`, `victory` y `defeat`. |
| p. 39 §37 | Bandas de música, voces (órdenes, respuestas, narración) y efectos de combate/actividad/destrucción. | 10 pistas originales, 3 ambientes, 70 efectos, 83 locuciones de facción y selección sintetizadas con formantes y **123 narraciones habladas con voces neuronales de cinemática EN/ES/FR**. |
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

- `Game/Audio/AudioCatalog.cs`: **289 clips** — 10 pistas (`music.*`), 3 ambientes (`amb.*`),
  70 efectos (`Audio/Sfx`), 83 voces de unidad (`voice.*`) y 123 narraciones neurales de cinemática
  (`cinematic.<línea>.<en|es|fr>`). Cada clip declara bus, ganancia base, *cooldown*, máximo de
  instancias y prioridad. Utilidades: `LoadingMusicState(missionId)`,
  `LoadingMusicStateForCampaign(factionIndex)`, `AmbienceForMission(missionId)`
  (`thermopylae→amb.coast`, `persia→amb.desert`, `egypt→amb.nile`) y
  `VoiceSuffix(factionIndex)` (`spartan`/`persian`/`egyptian`) y `UnitVoiceIds`/`UnitVoiceId`/
  `UnitVoiceResource` para las 67 voces personalizadas `voice.unit.<id>`.
- `Game/Audio/GameAudio.cs`: crea `AudioEngine` (pool de 28 voces) + `MusicDirector`, aplica el
  perfil con `ApplyProfile`, gestiona el bucle de ambiente y la narración activa (`PlayNarration`,
  `StopNarration`, `IsNarrationPlaying`), expone `PlayUi`, `PlayAt`,
  `PlayAck`/`PlaySelectVoice`/`PlayUnitSelectVoice`/`PlayAttackVoice` y se libera en `Dispose`.
  `PlayUnitSelectVoice` elige `voice.unit.<id>`, respeta un intervalo global de **2,4 s**
  (`GameAudio.UnitSelectVoiceGap`), un *cooldown* de 9 s por unidad, una sola instancia por clip y
  no suena si hay una narración cinematográfica activa.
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

### 3.2.1 Banda sonora de tráiler (exclusiva)

`tools/generate_trailer_music.py` sintetiza desde cero tres *cues* épicos de **15, 30 y 60 s**
(96 BPM, tambores de guerra, cuerdas graves, metales, coro, risers e impactos) para la campaña de
marketing, versionados aparte en `docs/videos/audio/trailer_epic_{15,30,60}s.wav`. No se cargan en
partida ni sustituyen a `music_menu.wav` ni al resto de la banda sonora del juego.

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
  selecciones de unidades propias incluyen de forma ocasional su **voz corta personalizada**
  `voice.unit.<id>`: `RtsGame.PlayUnitSelectVoice` alterna las selecciones (los héroes siempre lo
  intentan), de modo que aproximadamente una de cada dos selecciones habla, y `GameAudio` impone
  el intervalo global de 2,4 s y el *cooldown* de 9 s por unidad para que nunca sature. También se
  usa al seleccionar por caja, mismo tipo, grupo, trabajador ocioso y retrato de héroe; el sonido
  corto de interfaz sigue sonando siempre. Las unidades trabajadoras también tienen voz propia.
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
- **Voces sintéticas de unidad:** 83 cues no lingüísticos (5 espartanos, 4 persas, 4 egipcios,
  3 de héroe y **67 voces de selección personalizadas**, una por definición de `gamedata.json`)
  hechos con tabla de armónicos moldeada por formantes vocálicos (`ah`, `eh`, `oh`, `ee`, `oo`,
  `ae`) y variación de tono; son independientes del idioma. Las 67 voces propias viven en
  `Assets/Audio/Voice/Units/voice_unit_<id>.wav` (22,05 kHz mono, normalizadas a pico 0,60, entre
  **0,19 y 0,43 s**), con perfil distinto por facción/clase/rol: graves para héroes y pesados,
  más agudas para ligeros, obreros, sacerdotes y sacerdotisas, y llamadas breves propias para
  caballos, camellos, elefantes y pantera; las tripulaciones de asedio y barcos reciben una
  vocalización corta de tripulación. Se generan de forma determinista en
  `tools/generate_audio_assets.py` (`generate_unit_voices`/`make_unit_voice`).
- **Narración de cinemática:** 123 clips hablados con voces neuronales (41 líneas × 3 idiomas) en
  `Voice/Cinematics/` a 24 kHz; el texto equivalente se muestra siempre como subtítulo traducido y
  se cambia en caliente con `L` (`en`/`es`/`fr`).

### 3.6 Cinemáticas y narración localizada

- **Fuente:** `src/Assets/Data/cinematics.json` define 41 líneas (3 prólogos de campaña, 36 líneas
  de las 12 misiones y 2 de escaramuza), agrupadas en 41 planos con cámara, subtítulo y clave de
  texto. Cada línea tiene su versión hablada en inglés, español y francés en
  `Assets/Audio/Voice/Cinematics/cine_<id>_<en|es|fr>.wav` (**123 WAV PCM mono 16 bits a 24 kHz,
  ~45 MB**).
- **Generación:** `tools/generate_cinematic_audio.py` usa `edge-tts` (voces neuronales de Microsoft
  Edge) y `ffmpeg`; instalar la dependencia con `pip install -r tools/requirements-cinematic-voice.txt`
  y disponer de red solo al regenerar. El casting por hablante elige voces naturales: en inglés
  `en-US-ChristopherNeural` (narrador), `Guy` (Leónidas), `Andrew` (Jerjes) y `Eric` (Inaros); en
  español `es-ES-AlvaroNeural`; en francés `fr-FR-YvesNeural`, con dirección de ritmo y tono suave
  (`-6..-9 %`, `-2..-5 Hz`) por personaje. Se eliminan silencios y DC, se aplican fundidos cortos y
  normalización de pico a 0,91 sin remuestreo de tono, saturación ni reverb artificial, para
  conservar la prosodia y los formantes neuronales fluidos. `--update-durations` ajusta las
  duraciones de los 41 planos (`cinematics.json`). Los WAV resultantes se versionan en el repo; no
  se necesita TTS ni red en tiempo de ejecución.
- **Reproducción:** `RtsGame` inicia el clip de la línea activa con `GameAudio.PlayNarration`
  al entrar en cada plano, detiene el anterior al avanzar u omitir y lo reproduce de nuevo si se
  cambia el idioma con `L` durante la cinemática. Los subtítulos se resuelven con `Loc.T` y se
  revelan progresivamente sobre el mapa.

### 3.7 Opciones de audio y perfil

`PlayerProfile` persiste en JSON (AOT-safe con el JSON de ALIS `Alis.Core.Aspect.Data.Json`):

- `MasterVolume` (0,9 por defecto), `MusicVolume` (0,8), `AmbienceVolume` (0,75),
  `SfxVolume` (0,8), `VoicesVolume` (0,85), todos en `[0, 1]`.
- `Muted` (maestro) y `MusicMuted`, `AmbienceMuted`, `SfxMuted`, `VoicesMuted`.
- Perfiles antiguos sin estos campos cargan con los valores por defecto; valores fuera de rango se
  normalizan. `ResetOptions` restaura todos los valores.
- Pestaña **Audio** (`options` / `ALIS_RTS_OPTIONS_TAB=1`): 5 deslizadores, 5 interruptores
  On/Off, botón **Probar audio** y nota informativa; todo cambio se aplica al instante y se guarda.
- Tecla **N** (menú y partida) y botón de altavoz en la barra superior del HUD alternan el silencio
  maestro; el icono cambia entre `ui_i_sound.bmp` y `ui_i_mute.bmp`.
- Clips nuevos de interfaz: `ui_i_sound.bmp`, `ui_i_mute.bmp` y `ui_i_audio.bmp` (460 BMP de UI en
  total); textos ampliados actualmente a **1181 claves** EN/ES/FR.

## 4. Arte sonoro original

El catálogo base (166 WAV) se genera de forma determinista con `tools/generate_audio_assets.py`
(Python estándar, sin dependencias); la narración de cinemáticas (123 WAV) se genera con
`tools/generate_cinematic_audio.py` usando las voces neuronales de `edge-tts`, `ffmpeg` y un
masterizado limpio de recorte de silencios, fundidos y normalización de pico:

- **Síntesis:** cuerdas pulsadas Karplus-Strong (lira/cítara), tablas de onda aditivas para
  cuernos, trompas, aulos doble caña, flautas, coros y bajos; tambores de membrana con caída de
  tono y ruido filtrado; percusión de ruido; campanas y metales inarmónicos; voces por formantes.
- **Composición:** 10 pistas propias en modos dórico/frigio con melodías originales (menú 22,9 s,
  campaña 20,9 s, cargas de Esparta/Persia/Egipto 10/9,2/10,9 s, calma 21,3 s, tensión 18,5 s,
  guerra 14,5 s, victoria 12 s, derrota 14,5 s), 3 ambientes de 22 s con bucle sin costura
  (plegado con fundido), 70 efectos, 83 locuciones formantes de unidad (16 de facción/héroe y 67
  selecciones cortas personalizadas) y 123 narraciones de cinemática.
- **Formato:** WAV PCM 16 bits; el catálogo base usa 22.050 Hz (música/ambientes en estéreo,
  SFX/voces en mono) y la narración usa 24 kHz mono. Total **289 archivos / ~68 MB** en
  `Assets/Audio/{Music,Ambience,Sfx,Voice}` (incluye `Voice/Cinematics/`).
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

- **Sample:** **561/561** pruebas en `net8.0` y `net10.0` (en el cierre del audio eran 199; hoy incluye
  localización trilingüe, diálogos y glifos franceses). `LocTests` exige paridad de las 1181 claves.
- **Motor de audio:** 693/693 pruebas en `net8.0` (+10 de `AudioEngineTests` y +2 de
  `BrowserPlayerLoopSemanticsTests`).
- **Compilación:** sin errores `ALIS`/AOT en `Alis.Core.Audio` y en el sample.
- **Web:** `browserwasm` crea `BrowserPlayer`; música/SFX/ambientes se reproducen en Chrome
  headless (con el aviso esperado de `AudioContext` antes del primer gesto) sin errores OpenAL/MONO
  y se detienen al salir.
- **Capturas revisadas:** pestaña Audio de Opciones, menú principal y pantalla de cinemática en
  inglés, español y francés; la cinemática muestra mapa en vivo, planos con cámara, subtítulos y
  voz localizada.
- **AOT:** `dotnet publish -c Release -f net10.0 -r osx-arm64` correcto y arranque nativo con
  capturas de `main`, `options` (pestaña Audio) y `loading` con audio activado, sin excepciones ni
  procesos `afplay` residuales tras salir.
- **Prueba real de reproducción:** con el juego en marcha se observaron dos procesos `afplay`
  simultáneos (música de menú y ambiente costero) con los volúmenes efectivos calculados
  (`-v 0.45` y `-v 0.38`), y se detuvieron al salir limpiamente.

## 6. Límites y siguientes pasos

- Las confirmaciones de unidad siguen siendo locuciones formantes no lingüísticas; la narración
  de las cinemáticas sí está hablada con voces neuronales y subtitulada en EN/ES/FR. Regenerar esos
  WAV requiere `edge-tts`, `ffmpeg` y conexión (los archivos actuales están versionados y son
  offline en ejecución).
- El backend por procesos (`afplay`/MCI) es el existente del motor; el motor ya abstrae el pool y
  el mezclador, por lo que un backend nativo de mezcla podría sustituirlo sin cambiar el juego.
- Pendiente de otros sistemas: sonidos de clima/fuego más ricos ligados a mecánicas futuras,
  más variantes musicales por facción y mezcla posicional estéreo real cuando el backend lo permita.
