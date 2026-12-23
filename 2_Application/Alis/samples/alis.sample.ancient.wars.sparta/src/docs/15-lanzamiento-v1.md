# 15 — Lanzamiento v1.0: manual, release y deuda post-1.0

> **Fecha:** 2026-12-21 · **Estado:** v1.0 del sample completada (98/101 tareas; las 3 restantes son
> `F6-02`…`F6-04`, post-1.0; `F6-01` multijugador en red completado) · **Pruebas:** 561/561 sample (`net8.0` y `net10.0`), 1151/1151 `Alis.Extension.Network`, 4681/4681 `Alis.Core.Physic`, 180/180 Translator, 151/151 Dialogue, 693/693 audio,
> UV/tinte/contraste de `Sprite`, viewport y `UiBatch.Transform` en el motor · **Wiki trilingüe:** 7 capítulos,
> 193 entradas EN/ES/FR, F2/menú/pausa/HUD; 460 BMP de UI, 748 chunks de terreno, 165 hojas de animación y 141 glifos de fuente.
> **Arte:** pase pixel-art con 67 unidades de 48/56/64 px, 70 edificios detallados por facción y props/efectos redibujados (`tools/game_art.py`, `ArtScaleTests`).

<p align="center"><img src="screenshoots/01_main_menu.png" alt="Menú principal de Ancient Wars: Sparta" width="760"><br><sub>Ancient Wars: Sparta — menú principal.</sub></p>

<p align="center"><img src="screenshoots/14_gameplay_combat.png" alt="Combate en tiempo real" width="760"><br><sub>Combate en tiempo real con HUD completo.</sub></p>



---

### Tráilers y galería de capturas

- **Tráilers** en [`videos/`](videos/README.md): **campaña de lanzamiento con 6 spots
  localizados EN/ES** de `15 s`, `30 s` y `60 s`
  ([`15 s EN`](videos/ancient_wars_sparta_trailer_15s_en.mp4) · [`15 s ES`](videos/ancient_wars_sparta_trailer_15s_es.mp4) ·
  [`30 s EN`](videos/ancient_wars_sparta_trailer_30s_en.mp4) · [`30 s ES`](videos/ancient_wars_sparta_trailer_30s_es.mp4) ·
  [`60 s EN`](videos/ancient_wars_sparta_trailer_60s_en.mp4) · [`60 s ES`](videos/ancient_wars_sparta_trailer_60s_es.mp4))
  con **banda sonora épica original exclusiva** (`videos/audio/`), además de los 3 tráilers
  originales de documentación (`15/30/60 s`). Todos en 1920×1080, 30 fps, H.264/AAC `+faststart`.
- **20 capturas de juego real** en [`screenshoots/`](screenshoots/README.md)
  (menú, facción, campaña, cinemática, partida personalizada, opciones, wiki, guardado, partida,
  economía, marcha, combate, héroe, naval, diplomacia, registro F12, pausa y diseñador).

---

## 1. Manual resumido

### 1.1 Arranque

```bash
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0
```

Requisitos: .NET 8 o 10 y OpenGL 3.3 en macOS, Windows o Linux. El ejecutable lleva icono propio
(`Assets/Icon/app.ico`), datos y assets incrustados en `assets.pack` y perfil en el directorio de
datos del usuario (`ALIS_RTS_PROFILE` lo cambia; `ALIS_RTS_SAVE_DIR` cambia las partidas).

El tamaño de ventana se guarda en el perfil (6 resoluciones entre 1024×768 y 2560×1440) y puede
forzarse al arrancar con `ALIS_RTS_RESOLUTION=WxH`; las pantallas frontales mantienen 1280×720 con
letterbox y la partida adapta HUD, cámara, mundo y puntero a la ventana.

Variables de automatización principales: `ALIS_RTS_SCREEN=main|profile|faction|campaign|campaign-missions|loading|custom|options|load|credits|multiplayer|game|pause|designer|wiki` (`faction`/`campaign` abren el selector de facción; `campaign-missions` el de misiones),
`ALIS_RTS_RESOLUTION=1024x768|1280x720|1366x768|1600x900|1920x1080|2560x1440`, `ALIS_RTS_OPTIONS_TAB=0..4`, `ALIS_RTS_WIKI_CAT=0..6`, `ALIS_RTS_WIKI_ENTRY=<índice>`, `ALIS_RTS_MISSION=<id>`,
`ALIS_RTS_LANG=en|es|fr`, `ALIS_RTS_PROFILE`, `ALIS_RTS_SHOT`, `ALIS_RTS_SHOT_FRAME`, `ALIS_RTS_DEMO=1`, `ALIS_RTS_NO_AUDIO=1`.

### 1.2 Modos de juego

- **Campañas:** 3 cadenas independientes (Lacedemonios, Persas, Egipcios) de **4 misiones** cada una
  (12 en total), cada una con su mapa propio (56×40 o 48×40): desfiladero, corazón persa, valle del Nilo, costas, desiertos, llanuras e islas. La primera
  misión está disponible; cada victoria desbloquea la siguiente y se guarda en el perfil. Un
  jugador elige primero la facción (Espartanos, Egipcios o Persas) y luego el selector de
  campaña/misiones muestra bloqueo (`[Locked]`/`[Bloqueada]`) y completadas (`[OK]`).
- **Escaramuza (Custom Game):** elige mapa (9 mapas documentados, 3 especiales y, solo en
  compilación Debug, el campo de pruebas de 72×56; los públicos con plantilla, tamaño y decoración
  propios: 40×32–56×40), facción,
  dificultad (fácil/normal/difícil), **número de rivales IA (0 a capacidad−1, hasta 7)** y
  **plazas abiertas** respetando la capacidad original de cada mapa: 8 plazas en Waterway y
  Thirst, 6 en Six Roads, 4 en Oasis/Archipelago/Ancient Sign y 2 en Over the River/Lake of
  War/Eternal Enmity. La tabla muestra fila humana y hasta siete filas de IA/plazas con raza,
  color y equipo (1–4). Con 0 rivales se juega un escenario de resistencia de dos minutos (o un
  modo libre de 24 h en el campo de pruebas); con
  1–7 IA se genera una misión validada al vuelo (`SkirmishBuilder`), con base y cuartel para cada
  jugador y un director de IA por oponente. En Debug, el campo de pruebas sustituye la base mínima
  por todos los edificios y unidades de la facción elegida, con tripulación y naves, recursos
  abundantes y todas las tecnologías/equipos desbloqueados.
- **Cargar:** 6 plazas JSON versionadas; muestra misión, tiempo y `SimHash`. En pausa táctica se
  guarda en la primera plaza libre (o en la 1 si están llenas); opcionalmente se autoguarda en la
  plaza 6 al ganar (`Opciones → Juego → Autoguardado`).
- **Multijugador en red:** sala WebSocket real sobre `Alis.Extension.Network` para hasta **4 jugadores** (anfitrión/invitados + IA): dirección de escucha/servidor editable, sondeo de salas, lobby/Listo/equipos/chat sincronizados, inicio de batalla con misión multijugador validada y lockstep determinista de comandos; chat de partida Todos/Aliados y desconexión detectada. En navegador se avisa de la limitación de sockets de escucha.

### 1.3 Controles por defecto (todos reasignables en `Opciones → Controles`)

| Acción | Tecla | Acción | Tecla |
|---|---|---|---|
| Pausa | `Espacio` | Velocidad 1×/2×/4× | `T` |
| Idioma ES/EN | `L` | Silenciar audio | `N` |
| Atacar en movimiento | `A` | Patrullar | `P` |
| Detener | `S` | Cambiar arma | `V` |
| Siguiente trabajador ocioso | `Tab` | Misiones | `M` |
| Actitud agresiva/defensiva/mantener/pasiva | `Q`/`E`/`H`/`F` | Formación línea/columna/libre | `Z`/`X`/`C` |
| Ayuda | `F1` | Depuración | `F3` |
| Registro de eventos | `F12` | Wiki / Enciclopedia | `F2` |
| Cancelar | `Esc` | | |

Cada acción recorre las teclas libres (A–Z, Espacio, Tab, F1–F12) sin duplicados; el perfil se
normaliza al cargar. Cámara con `WASD`/flechas y botón central/rueda; selección con clic,
arrastrar, `Shift`/`Ctrl` + clic/doble clic, grupos `Ctrl+1–9` / `1–9`; `Alt` muestra barras de
salud; clic derecho da órdenes contextuales; `Shift+clic derecho` encadena destinos.

### 1.4 Facciones, edificios y unidades

- **Lacedemonios:** Acrópolis→Palacio, Almacén, Granero, Granja (3 plazas), Mina, Cuartel, Campo de
  tiro, Taller, Forja, Arena, Gimnasio, Taller de asedio→Taller de máquinas, Establos, Oráculo,
  Puerto (costa), murallas de madera/piedra, puerta y trampas. Unidades: Ilota, Psilo, Espartiata
  (`spartiate`), Hoplita, Flautista, Misterio, Leónidas, Caballo, Carro, Carro de batalla, Ariete,
  Catapulta, Torre de asedio, Escalas, Escudo/Arco estacionarios, Barcaza, Birreme y Trirreme.
- **Persas:** Tachara, Cuartel persa, Redil, Refinería, Sala de trazado (barcos/ariete en costa),
  Armería, Hornos de fundición, Stud, Corral de camellos→Granja de animales de guerra, Escuela de
  guerra, Salón ritual, Choza del sanador, Templo, Altar de fuego→Santuario, Casa de guerra,
  murallas/puerta/trampas. Unidades: Esclavo, Kara, Noble, Inmortal, Jerjes, Sanador, Acólito de
  fuego, Caballo persa, Racer, Racer blindado, Camello, Elefante, Elefante de guerra, Ballesta,
  Ariete, Escalas/Escudo/Arco estacionarios, Barcaza, Nave ligera y Nave pesada persas.
- **Egipcios:** Casa del Faraón→Palacio del Faraón, Almacenes de madera/alimento, Oasis (4), Tamiz
  de oro (4), Casa de armas, Casa del conocimiento, Cobertizo de caballos, Templo, Cuartel, Campo
  de tiro, Campamento de asalto, Taller de asedio, Astillero, Obelisco, murallas/puerta/trampas.
  Unidades: Nubio, Mighty Nadsez, Guardia del Faraón, Inaros, Arquero egipcio, Horus, Anubis, Bast,
  Pantera, Caballo egipcio, Carro de batalla pesado, Ariete, Máquina lanzadora, Escalas/Escudo/Arco
  estacionarios, Barcaza, Nave ligera y Nave pesada egipcias.
- **Tecnologías:** 14 en total, incluidas las 9 documentadas con nombre propio (Movilización
  espartiata, Instrucción hoplita, Tiro de precisión, Combate a dos espadas, Aishma, Cambio de
  espíritu, Fuerza del Nilo, Aliento de fuego, Equilibrio mejorado), con requisitos y efectos
  propios (armadura, daño cuerpo a cuerpo/a distancia/asedio, velocidad, visión, habilidades,
  construcción y mantenimiento).
- **Auras y equipo:** Santuario cura y potencia aliados; Obelisco ralentiza enemigos. 16 equipos en
  familias asta/espada/proyectil/escudo/hacha/asedio; armas a dos manos incompatibles con escudo;
  diseñador de 3 ranuras con coste/tiempo variable y botín.

### 1.5 Sistemas avanzados

- **Tripulación y captura:** las máquinas (`crewRequired`: ariete 2, catapulta 2, torre 2, máquina
  lanzadora 2, ballesta/escalas/estacionarias 1) necesitan operarios asignados con
  `CrewCommand` (soldados/obreros cerca). Sin tripulación quedan inertes y un atacante puede
  **capturarlas**; si mueren los operarios la máquina queda vacía. Las naves requieren al menos un
  ocupante para moverse. Los animales heridos sin jinete pueden capturarse con obreros.
- **Monturas y transporte:** `MountCommand`/`DismountCommand` para caballos/racer/camellos/
  elefantes; `EmbarkCommand`/`DisembarkCommand` para carros, torres, barcazas y naves; los
  pasajeros quedan ocultos y se mueven con el transporte; al morir el transporte mueren sus
  ocupantes y tripulación. Los elefantes estallan al morir (daño en área).
- **Armas estacionarias y asedio:** velocidad nula, necesitan operario; la ballesta consume 1 de
  madera por disparo; catapulta/máquina lanzadora disparan piedras con daño en área (la egipcia
  puede herir aliados); torre/escamas cruzan murallas.
- **Murallas, puertas y trampas:** muros de madera (vulnerables al fuego, arden y propagan el
  incendio a favor del viento) y piedra bloquean el paso; las puertas sólo dejan pasar a su dueño;
  las trampas dañan al enemigo que pisa su celda y se consumen.
- **Naval:** barcazas/naves se mueven sólo por agua (`~`), se construyen en Puerto/Astillero
  costeros (Persia desde `sala_de_trazado` cerca de la costa), embarcan/desembarcan en la orilla,
  tienen armas de ram/repeto y sufren abordo/captura si quedan vacías.
- **Clima:** `clear/rain/snow/dust` (lluvia/nieve/polvo reducen ligeramente la velocidad terrestre
  y la lluvia aminora el fuego), viento direccional para incendios y overlay determinista de
  lluvia/nieve/polvo/mareo + ciclo día-noche visual.

### 1.6 Guardado, opciones y accesibilidad

- **Guardado/carga:** formato JSON v1 con metadatos y estado completo; el roundtrip reproduce
  exactamente `SimHash` y la evolución posterior (incluidas IA, colas, pathfinding y visibilidad).
- **Opciones:** Vídeo (calidad, **límite de FPS 30/60/120**, resolución para ventana, **modo de pantalla Pantalla completa por
  defecto / Ventana**, brillo, velocidad de cámara, escala UI 0,8–1,3×), Audio (5
  volúmenes + 5 silencios + prueba), Juego (dificultad, idioma, barras de vida, consejos de
  tutorial, autoguardado, pausa al perder foco), Controles (remap de 19 acciones).
- **Tutorial:** consejos contextuales durante los primeros 110 s (desactivables).
- **Wiki / Enciclopedia (`GameScreen.Wiki`):** 7 capítulos (Unidades, Edificios, Tecnologías,
  Equipo, Facciones, Misiones, Guía) con 193 entradas generadas desde los JSON y las tablas
  trilingües: descripciones, costes/tiempos, estadísticas, armas/escudos, habilidades y efectos,
  requisitos, bonus de facción, fuerzas iniciales, objetivos con recompensas, composición/oleadas
  de la IA y 11 guías de sistemas. Lista desplazable con miniaturas, ficha con retrato 96×96 o
  icono, desplazamiento del detalle, navegación por teclado/ratón y acceso desde el menú
  principal, la pausa, el HUD o `F2`.

---

## 2. Checklist de criterios v1.0 (`F5-10`)

| Criterio de `00-vision-y-alcance.md` / plan | Evidencia | Estado |
|---|---|---|
| 3 facciones jugables con catálogo propio completo | 3 facciones, 16 equipos, 14 tecnologías, 70 edificios, 67 unidades; validación y pruebas | ✅ |
| Mínimo 3–5 misiones por facción y mapas propios | 4 por facción = 12 misiones en 12 mapas únicos + 12 plantillas personalizadas/especiales públicas (+1 de pruebas solo Debug) con decoración temática | ✅ |
| Economía, trabajadores, almacenes, diseñador, botín, colas, reparación, investigación/fabricación | Sim + `EconomyTests`, `UnitDesignerTests`, `StorageTests`, `UpgradeTests`, `QueueAndFeedbackTests` | ✅ |
| Combate, estancias, formaciones, veteranos, héroes, apoyo, estados/área | Sim + `CombatTests`, `SupportAbilityTests`, `HeroSkillTests`, `VeterancyTests`, `ReviveHeroTests` | ✅ |
| Asedio con tripulación/captura, estacionarias, muros/puertas/trampas, monturas y naval | `SimWorld.Transport`, `SimWorld.Weather`, `TransportAndSiegeTests` | ✅ |
| IA económica por defecto, militar adaptativa, retirada, apoyo/asedio, 3 facciones | `AiDirector`, `AiAdaptiveTests`, `BalanceTelemetryTests` | ✅ |
| Escaramuza configurable 0–8 jugadores según mapa y progresión de campañas | `SkirmishBuilder`, `MissionCatalog`, `CampaignTests` | ✅ |
| Guardado/carga, opciones persistentes, remap, escala UI, tutorial, autoguardado | `SaveStore`/`SaveState`, `ProfileStore`, `OptionsAndRemapTests`, `SaveStoreTests` | ✅ |
| Audio y animaciones completos | 289 WAV/693 pruebas audio; 165 hojas de animación y atlas de 24 efectos | ✅ |
| Wiki / enciclopedia completa y trilingüe | `WikiCatalog` + `GameScreen.Wiki`: 7 capítulos, 193 entradas, retratos/iconos y pruebas `WikiCatalogTests` | ✅ |
| Interfaz trilingüe EN/ES/FR con paridad | 1181 claves EN/ES/FR, `LocTests`, `CampaignDialogueTests` | ✅ |
| Presupuesto de rendimiento 500 unidades + 200 edificios ≤4 ms y límite 30/60/120 FPS | `PerformanceBudgetTests` (física `Alis.Core.Physic` + caché de auras), `GraphicsOptionsTests` y pacing preciso de `ContextHandler` | ✅ |
| AOT nativo sin diagnósticos ALIS/IL | `dotnet publish -c Release -f net10.0 -r osx-arm64` + arranque/captura | ✅ |
| CI multiplataforma net8/net10 + AOT | `.github/workflows/[ALIS][SAMPLE][ANCIENT_WARS][CI].yml` | ✅ |
| Documentación viva y manual | `docs/00`…`15`, README del sample y del plan | ✅ |
| Post-1.0: multijugador en red, editor, más contenido, mods | `F6-01` completado; `F6-02`…`F6-04` pendientes | 🟡 parcial |

---

## 3. Telemetría de equilibrio (`F5-03`)

`Game/Balance/BalanceTelemetry.cs` ofrece `RunMission(db, missionId, seconds, seed)` y
`RunMirror(db, templateMissionId, faction, difficulty, seconds, seed)`, que ejecutan la simulación
headless (IA vs IA con `SkirmishBuilder`/`AiConfig` para ambos bandos) y devuelven `BalanceReport`
con tiempo, fin/victoria, composición dominante, bajas y recursos por jugador. `ToCsv()` produce
una línea estable con cabecera:

```
scenario,seconds,ended,victory,p0_dominant,p0_losses,p0_gold_wood_food,p1_dominant,p1_losses,p1_gold_wood_food
```

Las pruebas `BalanceTelemetryTests` ejecutan `thermopylae` y espejos de las tres facciones con
semilla fija y comprueban reproducibilidad bit a bit de la línea CSV; cualquier ajuste de
costes/tiempos debe compararse con esta herramienta antes de cambiarse.

---

## 4. Empaquetado, CI y AOT (`F5-08`)

```bash
# Pruebas en ambos TFMs
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0

# Publicación nativa (macOS arm64; usar linux-x64/win-x64 en sus SO)
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64

# Publicación web (WebGL2 + OpenAL + localStorage); servir AppBundle por HTTP
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r browser-wasm
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Release/net10.0/browser-wasm/AppBundle
python3 -m http.server 8765   # abrir http://127.0.0.1:8765/index.html en Chrome/Firefox con WebGL2

# Humo nativo con captura
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_NO_AUDIO=1 ALIS_RTS_SHOT=/tmp/alis_v1.bmp ALIS_RTS_SHOT_FRAME=120 \
  bin/Release/net10.0/osx-arm64/publish/Alis.Sample.Ancient.Wars.Sparta
```

- Icono de app/`.app` corregido a `Assets/Icon/app.ico` (ApplicationIcon y bundle macOS).
- Exportación web: el bundle `AppBundle/` (`index.html`, `main.js`, `_framework/`, `app.ico`,
  `app.bmp`) usa WebGL2 y OpenAL vía Emscripten, guarda perfiles/partidas en `window.localStorage`
  y se sirve por HTTP; la UI y las capturas internas a BMP son las mismas. El perfil
  `browser-wasm` solo actúa con ese RID, de modo que los builds nativos mantienen su AOT intacta.
- Workflow CI: matriz `ubuntu/windows/macos` × `net8.0/net10.0` y publicación AOT
  `linux-x64`, `win-x64`, `osx-arm64`, con comprobación de analizadores ALIS como error.
- Log conocido e inocuo en macOS: `OpenGL error tras flushBuffer: 0x502` al redimensionar/cerrar
  ventana; no afecta al render ni a las capturas.
- Deuda de motor no bloqueante: `Alis.Core.Graphic.Test` tiene un `StartupHook` roto (suite ajena
  al sample); se recomienda repararlo en una tarea de motor independiente.

---

## 5. Deuda post-1.0 (`F6`)

1. **F6-01 Multijugador en red — ✅ completado:** salas WebSocket reales con `Alis.Extension.Network`
   para hasta 4 jugadores, mensajes genéricos de sesión y `NetworkPayloadMessage`, lobby/chat
   sincronizados, misiones multijugador por equipos y lockstep determinista de comandos con
   `SimHash`; pruebas de loopback con 4 mundos, desconexión y capturas nativas.
2. **F6-02 Editor de mapas/misiones:** pintar terreno/nodos/edificios y exportar JSON validado con
   `GameDatabase.ValidateMission`; los generadores actuales sirven de base.
3. **F6-03 Más contenido:** ampliar las cadenas hacia las 26 posiciones documentadas (9/8/9) y
   facciones/unidades opcionales manteniendo paridad EN/ES/FR y assets procedurales.
4. **F6-04 Mods:** externalizar datos/JSON fuera del `assets.pack` con carga validada y rutas de
   usuario, sin romper AOT (JSON de ALIS `Alis.Core.Aspect.Data.Json`, sin reflexión).
