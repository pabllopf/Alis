# Ancient Wars: Sparta — sample RTS 2D de gestión en tiempo real

Sample oficial del motor **Alis** que implementa un RTS 2D de gestión y combate ambientado en la
Antigüedad, inspirado en las mecánicas de *Ancient Wars: Sparta* pero con facciones, nombres,
textos, mapas, arte y música/efectos **100 % originales** (Lacedemonios contra Persas en el
desfiladero de las Termópilas). El juego está traducido al **inglés (por defecto), español y francés**
y el código, los identificadores, los nombres de assets y los comentarios están en inglés; esta guía
y `docs/` están en español.

> Proyecto: `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj`
> Pruebas: `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj`
> **Plan completo y vivo del juego (2D): [`docs/README.md`](docs/README.md)** — ahí se lleva el detalle
> de lo hecho, lo que falta y el estado por fase. La **brecha frente a la Enciclopedia documental
> del original y el orden de siguientes pasos** están en
> [`docs/11-enciclopedia-y-brecha.md`](docs/11-enciclopedia-y-brecha.md). Todo el juego vive dentro
> del sample; el motor solo recibió un pequeño conjunto de mejoras descritas más abajo (Fase 0).

---

## Galería y tráilers

Tráilers de juego reales (campaña, economía, asedio/naval, combate y paneles de interfaz) en
[`docs/videos/`](docs/videos/):

| Tráiler | Duración | Resumen |
|---|---|---|
| [`ancient_wars_sparta_trailer_15s_en.mp4`](docs/videos/ancient_wars_sparta_trailer_15s_en.mp4) · [`_es.mp4`](docs/videos/ancient_wars_sparta_trailer_15s_es.mp4) | 15 s | Spot promocional EN/ES: ciudades amuralladas, facciones, 67 unidades, combate terrestre/naval, idiomas y 4p online. |
| [`ancient_wars_sparta_trailer_30s_en.mp4`](docs/videos/ancient_wars_sparta_trailer_30s_en.mp4) · [`_es.mp4`](docs/videos/ancient_wars_sparta_trailer_30s_es.mp4) | 30 s | Reveal EN/ES: facciones, 12 campañas, las 3 capitales amuralladas, unidades, batallas, idiomas y multijugador 4p. |
| [`ancient_wars_sparta_trailer_60s_en.mp4`](docs/videos/ancient_wars_sparta_trailer_60s_en.mp4) · [`_es.mp4`](docs/videos/ancient_wars_sparta_trailer_60s_es.mp4) | 60 s | Tráiler épico completo EN/ES con banda sonora original exclusiva y todos los pilares del juego. |
| [`ancient_wars_sparta_trailer_15s.mp4`](docs/videos/ancient_wars_sparta_trailer_15s.mp4) · [`_30s`](docs/videos/ancient_wars_sparta_trailer_30s.mp4) · [`_60s`](docs/videos/ancient_wars_sparta_trailer_60s.mp4) | 15/30/60 s | Tráilers originales de documentación del recorrido de juego. |

Los 6 spots localizados usan una **banda sonora épica original creada sólo para los tráilers**
(`docs/videos/audio/trailer_epic_{15,30,60}s.wav`, sintetizada por `tools/generate_trailer_music.py`),
tipografía cinematográfica (`tools/render_trailer_overlays.swift`) y captura automatizada de escenas
(`tools/generate_trailers.py`).

Las 20 capturas de juego están en [`docs/screenshoots/`](docs/screenshoots/) (galería completa en
[`docs/screenshoots/README.md`](docs/screenshoots/README.md)). Muestra:

| | |
|---|---|
| <img src="docs/screenshoots/01_main_menu.png" alt="Menú principal" width="420"> | <img src="docs/screenshoots/06_options_video_fps.png" alt="Opciones Vídeo con límite de FPS" width="420"> |
| <img src="docs/screenshoots/11_gameplay_base.png" alt="Base y HUD de partida" width="420"> | <img src="docs/screenshoots/14_gameplay_combat.png" alt="Combate en tiempo real" width="420"> |
| <img src="docs/screenshoots/16_gameplay_naval.png" alt="Flota y costa" width="420"> | <img src="docs/screenshoots/20_gameplay_unit_designer.png" alt="Diseñador de unidad" width="420"> |

### Todo lo que incluye el juego

- **3 facciones jugables** con catálogo propio: Lacedemonios, Persas y Egipcios.
- **67 unidades, 70 edificios, 16 equipos y 14 tecnologías** data-driven: obreros, infantería,
  arqueros, caballería, héroes con habilidades, unidades de apoyo, animales de guerra, máquinas de
  asedio, armas estacionarias y flotas (barcos ligeros, birremes, trirremes y transportes).
- **12 misiones de campaña** (4 por facción), **9 mapas personalizados**, **3 mapas especiales** y
  **1 campo de pruebas solo Debug**; escaramuza configurable de 0–8 plazas con equipos, colores,
  razas y dificultad.
- **Economía completa:** oro, madera y alimento; recolección, granjas, minas, almacenes, población,
  mantenimiento, construcción, colas cancelables, investigación, fabricación con botín, talleres,
  reparación, auto-saqueo/auto-reparación y caza con fauna que huye.
- **Diseñador de unidad y reentrenamiento pagado:** loadout de arma/escudo, coste y tiempo
  variables, stock de botín, equipo visible en sprites y reentrenamiento con coste/tiempo.
- **Combate y fortificaciones:** estancias, formaciones, ataque-mover, patrulla, preferencia de
  arma, curación, daño en área, estados, veteranos, héroes revivibles, murallas conectadas con
  16 máscaras, puertas abatibles, torres de muralla con guarnición y descarga de flechas, trampas,
  antorchas incendiarias, clima lluvia/nieve/polvo y ciclo día-noche.
- **Naval y transporte:** embarque/desembarque, tripulación de máquinas, captura de barcos,
  monturas y carros de guerra con conductores.
- **Multijugador en red** para hasta 4 jugadores sobre `Alis.Extension.Network`: lobby real por
  WebSocket, anfitrión/invitado, salas, chat y combate lockstep determinista con `SimHash`.
- **Guardado/carga JSON v1** en 6 ranuras, guardado rápido `F5`, perfiles múltiples, progreso de
  campaña con estrellas y archivo por identidad.
- **Opciones completas y persistentes:** Vídeo (calidad, **límite de FPS 30/60/120**, resolución,
  pantalla completa/ventana, sombras, texturas, brillo/contraste, agua, luces, huellas, partículas),
  Audio (5 volúmenes, 5 silencios y prueba), Juego (dificultad, idioma, barras de vida, consejos,
  panel de objetivos, autoguardado, pausa al perder foco, cámara y escala UI) y Controles (remap de
  19 acciones).
- **Presentación propia:** arte procedural 2D (67 unidades con arietes 64×48, carros 72×56 y
  monturas a 1,18×, 70 edificios, 165 hojas de animación, 748 chunks de terreno pixel-art con
  autotiles, esquinas redondeadas, acantilados y orillas integradas, 460 BMP de interfaz, 204
  retratos y 244 iconos), fauna que deambula y huye por el mapa, **streaming gráfico por viewport
  con culling de chunks/costas/entidades y caché acotada de texturas para mapas grandes** (la
  lógica del mapa completo sigue activa), partículas/sombras,
  minimapa circular, HUD en columnas sin solapes, wiki/enciclopedia de 193 entradas y
  **289 WAV originales** (música adaptativa, ambientes, SFX, voces de selección por unidad y
  narración de cinemáticas EN/ES/FR).
- **3 idiomas** (inglés, español y francés) con 1181 claves idénticas, y **561/561 pruebas** del
  sample en `net8.0`/`net10.0` más verificación AOT `osx-arm64` y web `browser-wasm`.

---

## 1. Cómo ejecutarlo

```bash
# Desde la raíz del repositorio
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0

# O compilando y lanzando el ejecutable
dotnet build 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0
dotnet 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll
```

Requisitos: .NET 8 o .NET 10 y OpenGL 3.3 (macOS, Windows o Linux); la exportación web usa un
navegador con WebGL2 y se sirve por HTTP. En macOS se ejecuta desde la terminal y abre una ventana
Cocoa redimensionable (por defecto 1280×720). El tamaño se toma del
perfil guardado o de `ALIS_RTS_RESOLUTION`; las pantallas frontales conservan un lienzo lógico
1280×720 centrado con bandas de letterbox y la partida reescala HUD, cámara y mundo a la ventana.

### Pruebas

```bash
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0
```

### Requisito AOT

El juego debe ser compatible con compilación **Ahead-of-Time** (`PublishAot`) y publicarse sin
errores de los analizadores ALIS (`ALIS001`–`ALIS010`) ni del analizador AOT de .NET. El proyecto
del sample activa `RunAnalyzersDuringBuild=true` y `EnableAotAnalyzer=true`; los datos, misiones,
textos y perfil se leen/escriben con el JSON de ALIS (`Alis.Core.Aspect.Data.Json.JsonNativeAot`
y el árbol/escritor AOT-safe `AlisJson`; nunca `using System.Text.Json` ni `JsonSerializer`
reflexivo) y los recursos se resuelven desde `assets.pack` con `AssetRegistry`. Comprobación:

```bash
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64
# El binario nativo queda en src/bin/Release/net10.0/osx-arm64/publish/ y debe arrancar y capturar:
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/aot.bmp ALIS_RTS_SHOT_FRAME=50 bin/Release/net10.0/osx-arm64/publish/Alis.Sample.Ancient.Wars.Sparta
```

El proyecto `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj` (dado de alta en `alis.slnx`) contiene **561 pruebas**:
reglas y validación de datos/misiones, lectura JSON AOT-safe, localización (EN/ES/FR), diálogos de
campaña, misión embebida, pathfinding, física de juego sobre `Alis.Core.Physic`, economía, combate,
auras/estadísticas, estados, niebla y cuadrícula, IA, determinismo, cámara, UI/HUD inmediato,
selección, lobby, opciones/persistencia, navegación de menús/wiki y presupuesto de rendimiento.
Los cambios de motor tienen sus propias pruebas en `2_Application/Alis/test`,
`4_Operation/Graphic/test` (`GlWebGLModeTests`), `4_Operation/Physic/test` (**4681/4681**),
`4_Operation/Audio/test` (`BrowserPlayerLoopSemanticsTests`) y el propio sample (`PersistentStorageTests`).

### Exportación Web (`browser-wasm`)

El sample se publica como aplicación WebAssembly con Mono (`browser-wasm`) y las bibliotecas
Emscripten de WebGL2 (`libGL`/`libEGL`) y OpenAL. No se requiere Emscripten instalado aparte: el
workload de .NET lo aporta.

```bash
# Publicar en Release (el bundle usa net10.0; Debug y net8.0 también están soportados)
dotnet restore 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -p:Configuration=Release -r browser-wasm --force
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r browser-wasm --no-restore

# El bundle queda en src/bin/Release/net10.0/browser-wasm/AppBundle/ (index.html, main.js,
# _framework/, app.ico y app.bmp). Servirlo siempre por HTTP, no con file://:
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Release/net10.0/browser-wasm/AppBundle
python3 -m http.server 8765
# Abrir http://127.0.0.1:8765/index.html en Chrome/Firefox con WebGL2
```

El perfil de compilación web vive en `src/Alis.Sample.Ancient.Wars.Sparta.csproj`: sobreescribe los
ajustes AOT nativos solo cuando `RuntimeIdentifier=browser-wasm`, activa `WasmBuildNative`, pasa
los flags de Emscripten para WebGL2/ES3 (`-sFULL_ES3=1 -sMAX_WEBGL_VERSION=2 -sMIN_WEBGL_VERSION=2`
y `-sGL_ENABLE_GET_PROC_ADDRESS=1` en .NET 10; el Emscripten 3.1.34 de .NET 8 ya expone
`glGetProcAddress` por defecto), enlaza `-lGL -lopenal` y despliega los archivos de `src/web/`
(`index.html`, `main.js` y el puente nativo `native/alis_web.c` con los stubs `emscripten.c`,
`libEGL.c` y `openal32.c`). Los builds de Windows, Linux y macOS conservan intactos su AOT y su
backend de escritorio.

Arquitectura y decisiones de la exportación web:

- **Bucle de fotogramas no bloqueante:** `ContextHandler` detecta `OperatingSystem.IsBrowser()` y
  conduce el juego con `emscripten_set_main_loop_arg`; no se usa `Thread.Sleep` en `browserwasm`.
- **Entrada:** callbacks `[UnmanagedCallersOnly]` en `WebAssemblyPlatform` registrados por
  `EmscriptenWeb`; traducen coordenadas CSS→canvas, teclas, modificadores, botones, rueda
  (con consumo por fotograma) y foco/pausa/cierre de ventana. `alis_web.c` evita
  `Marshal.GetFunctionPointerForDelegate`, que no es viable en el runtime wasm.
- **Gráficos:** `GraphicManager.CreateNativePlatform()` elige `WebAssemblyPlatform`;
  `Gl.WebGLMode` y `Gl.AdaptShaderForWebGL` convierten los shaders GLSL 330/150 en GLSL ES 3.00
  (`#version 300 es` en la primera línea y precisión `highp`), y `Sprite`/`BoxCollider` generan
  los suyos para WebGL2. La captura a BMP sigue disponible desde el render.
- **Ventana, resolución y puntero:** `index.html` hace que `#canvas` ocupe `100vw×100vh` y
  `alis_web.c` sincroniza el *backing store* con `window.innerWidth/innerHeight × devicePixelRatio`
  (limitado a 2×) mediante `syncCanvasToViewport`, `getViewportWidth/Height` y
  `getCanvasPixelWidth/Height`. `WebAssemblyPlatform.GetWindowMetrics` devuelve esas métricas CSS
  y físicas, por lo que el viewport GL, `ScreenLayout` (letterbox 1280×720 en front-end y viewport
  dinámico en partida) y los clics/rueda a coordenadas lógicas se mantienen alineados en DPR 1×/2×,
  redimensionado y pantalla completa; los presets de resolución del perfil no fuerzan un canvas más
  grande que la ventana del navegador.
- **Audio:** `Player.CheckOs()` usa `BrowserPlayer` en navegador; comparte un único dispositivo y
  contexto OpenAL, crea y libera *source*/*buffer* por voz, soporta pausa/reanudación, bucle,
  volumen y consulta de estado real. La ganancia usa el puente entero `alisSetSourceGain` para
  esquivar las limitaciones de P/Invoke de punto flotante del intérprete. El navegador exige una
  primera interacción del usuario para desbloquear el `AudioContext`.
- **Persistencia:** `PersistentStorage` conserva los archivos normales en escritorio y en
  navegador mapea las rutas lógicas (`ProfileStore`, `SaveStore`, perfiles múltiples y 6 plazas)
  a `window.localStorage` con prefijo `alis:`; el perfil web por defecto es
  `/alis/AncientWarsSparta/profile.json` y las claves sobreviven a recargas y `F5`.
- **Debug y Release:** `Debug` mantiene el desbloqueo de contenido y las trazas `[ALIS-DEBUG]`
  también en web; `Release` mantiene la progresión y la economía normales sin trazas.
  La UI, los créditos (`ALIS Engine - https://www.alisengine.com`) y el título `Ancient Wars: Sparta`
  son los mismos en todas las plataformas.

Pruebas nuevas para el soporte web: `GlWebGLModeTests` (5 casos, adaptación de shaders),
`BrowserPlayerLoopSemanticsTests` (2 casos, limpieza y pausa de voces) y `PersistentStorageTests`
(3 casos, rama de escritorio) además de la validación en navegador headless (render WebGL2 de menú,
partida y wiki, entrada, audio, `localStorage` y `F5`) en `net10.0` y `net8.0`. `main.js` llama a
`runtime.runMain(config.mainAssemblyName, queryArgs)` para funcionar con la API de `dotnet.js` de
ambos TFMs.

### Automatización visual (opcional)

| Variable | Efecto |
|---|---|
| `ALIS_RTS_SHOT=/ruta/frame.bmp` | Al llegar el fotograma indicado captura el framebuffer (back buffer) a BMP y sale. |
| `ALIS_RTS_SHOT_FRAME=120` | Fotograma en el que se captura (por defecto 90). |
| `ALIS_RTS_DEMO=1` | Ejecuta un guion de demostración (recolecta madera, construye granja y cuartel, entrena un ilota, envía a los soldados al desfiladero a 4× de velocidad). |
| `ALIS_RTS_LANG=en\|es\|fr` | Idioma inicial del juego (inglés por defecto). También se cambia en caliente con los botones `EN`/`ES`/`FR` de la barra superior o con la tecla `L` (ciclo inglés → español → francés); se guarda en el perfil. |
| `ALIS_RTS_MISSION=<id>` | Misión o plantilla inicial: `thermopylae`, `persia`, `egypt`, cualquiera de las 12 misiones, las 9 personalizadas, las 3 especiales o (solo Debug) `testing_grounds`. |
| `ALIS_RTS_SAVE_DIR=/ruta` | Directorio alternativo para las 6 plazas de guardado JSON. |
| `ALIS_RTS_PROFILE=/ruta/profile.json` | Ruta alternativa del perfil persistente (por defecto en datos de usuario). |
| `ALIS_RTS_RESOLUTION=1024x768\|1280x720\|1366x768\|1600x900\|1920x1080\|2560x1440` | Fuerza el tamaño de la ventana al arrancar sin modificar el perfil; útil para comprobar distintas resoluciones y relaciones de aspecto. |
| `ALIS_RTS_SCREEN=main\|profile\|faction\|campaign\|campaign-missions\|loading\|custom\|options\|load\|save\|credits\|multiplayer\|mp-create\|mp-join\|mp-room\|game\|pause\|designer\|wiki\|chat\|diplomacy\|hidden\|eventlog\|help` | Pantalla inicial para capturas/validación de interfaces (incluye perfiles, selector de facción (`faction`/`campaign` y alias `factions`/`missions`), selector de misiones directo (`campaign-missions`/`campaign-select`/`mission-select`), guardado, multijugador en red (`mp-create`, `mp-join` y `mp-room`, que abre una sala anfitriona real en el puerto 47624), chat, diplomacia, HUD oculto y wiki). Sin ella, el juego arranca en el menú principal (o directo en partida con `ALIS_RTS_DEMO`/`ALIS_RTS_SHOT`). |
| `ALIS_RTS_OPTIONS_TAB=0\|1\|2\|3\|4\|5` | Pestaña inicial de Opciones con `ALIS_RTS_SCREEN=options` (`0` Vídeo, `1` Audio, `2` Juego, `3` Red, `4` Controles, `5` Efectos). |
| `ALIS_RTS_WIKI_CAT=0..6` · `ALIS_RTS_WIKI_ENTRY=<índice>` | Capítulo y entrada iniciales con `ALIS_RTS_SCREEN=wiki` (Unidades, Edificios, Tecnologías, Equipo, Facciones, Misiones, Guía). |
| `ALIS_RTS_NO_AUDIO=1` | Desactiva música, ambientes, SFX y voces (no crea reproductores); útil para capturas deterministas. |
| `ALIS_RTS_DEBUG_PANEL=1` | Abre al arrancar el panel de validación Debug (solo compilación `Debug`; también se abre/cierra con `F4` o el botón `DEBUG` del menú principal). |
| `ALIS_RTS_DEBUG_VALIDATE=1` | Abre el panel de validación Debug y ejecuta sus 15 comprobaciones al arrancar (solo compilación `Debug`); útil para capturas y verificación automática. |
| `ALIS_RTS_CAMERA=x,y[,zoom]` | Encuadre inicial de cámara en coordenadas de simulación (y zoom opcional) para capturas reproducibles. |
| `ALIS_RTS_SELECT_UNIT=<defId>` · `ALIS_RTS_SELECT_BUILDING=<defId>` | Selecciona al inicio la primera unidad o edificio propios con ese id para capturar paneles de selección. |
| `ALIS_RTS_TRAILER=1` | Ejecuta el guion de tráiler de 60 s (menús → cinemática → economía → marcha → combate → naval → paneles). |
| `ALIS_RTS_RECORD=/ruta/raw.rgba` · `ALIS_RTS_RECORD_FRAMES=1800` | Graba cada fotograma renderizado como RGBA crudo (archivo o FIFO) y sale al alcanzar el número de fotogramas; usado con ffmpeg para generar los tráilers de `docs/videos/`. |

Ejemplo para generar una captura de la batalla del desfiladero:

```bash
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/thermopylae.bmp ALIS_RTS_SHOT_FRAME=226 \
  dotnet 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll
```

---

## 1.5 Wiki / Enciclopedia (F2)

Pulsa **F2** en cualquier pantalla (o abre **Wiki / Enciclopedia** desde el menú principal, la pausa
o el botón de libro del HUD) para consultar 7 capítulos trilingües EN/ES/FR con 193 entradas generadas
desde los datos del juego: **Unidades** (67), **Edificios** (70 incluidas las 3 torres de muralla), **Tecnologías** (14), **Equipo**
(16), **Facciones** (3), **Misiones** (12) y **Guía** (11). Cada ficha muestra retrato 96×96 o icono,
descripción, costes/tiempos, estadísticas, armas/escudo, habilidades, requisitos, bonus de facción,
fuerzas iniciales, objetivos con recompensa, composición y oleadas de la IA.

- Teclado: flechas arriba/abajo eligen entrada; izquierda/derecha cambian capítulo; RePág/AvPág,
  Inicio/Fin desplazan la ficha; `L` cambia idioma; `F2` o `Esc` cierran.
- Ratón: pestañas de capítulo, filas de la lista, rueda para desplazar y botón Volver.
- Al abrirla desde una partida la simulación queda pausada; al cerrarla se vuelve a la pausa táctica.

---

## 2. Cómo se juega

### Objetivo de la misión «La Garganta de las Termópilas»

- **Principal:** destruye el palacio persa (**Tachara**) al este del desfiladero.
- **Principal:** no pierdas tu **Acrópolis** (si cae, derrota).
- **Secundario:** recauda 250 de oro → recompensa +120 alimento y +60 madera.
- El ejército persa envía oleadas crecientes cada ~55 s desde su campamento.

### Recursos y economía

| Recurso | Cómo se obtiene |
|---|---|
| **Oro** | Construye una **Mina de oro** sobre un yacimiento dorado (1×1, 3 plazas) y asígnale ilotas. |
| **Madera** | Los ilotas talan árboles, cargan hasta 10 y descargan en la Acrópolis o en almacenes. |
| **Alimento** | Granjas (2 plazas, +0,95/s por trabajador) y el botín de la caza no existe en esta versión. |
| **Mantenimiento** | Cada unidad consume alimento por minuto. Si el alimento llega a 0 durante más de 6 s, todas las unidades pierden vida progresivamente hasta el 10 % (no mueren por hambre). |

Los edificios productivos solo funcionan con trabajadores dentro: selecciona ilotas y haz clic
derecho sobre una granja o mina terminada para asignarlos. La capacidad de almacenamiento es 200
por recurso + 200 de la Acrópolis + 150 por almacén.

### Edificios lacedemonios

| Edificio | Coste | Función |
|---|---|---|
| Acrópolis | inicial | Entrena ilotas, a Leónidas y flautistas; almacén y punto de descarga; +25 de población. |
| Almacén | 40 madera | +150 de capacidad y punto de descarga. |
| Granja | 50 madera | Hasta 2 ilotas producen alimento. |
| Mina de oro | 60 madera | Solo sobre yacimiento; hasta 3 ilotas producen oro. |
| Cuartel | 70 madera + 20 oro | Entrena psiloi, periecos y hoplitas con arma cuerpo a cuerpo. |
| Campo de tiro | 70 madera + 20 oro | Entrena las mismas clases como arqueros (requiere un arco disponible). |
| Taller | 90 madera + 40 oro | Investiga tecnologías y fabrica equipo. |
| Taller de asedio | 100 madera + 50 oro | Construye arietes. |

Al colocar un edificio, el ilota inactivo más cercano (a menos de 14 casillas) acude automáticamente
a construirlo; puedes acelerar la obra con más ilotas haciendo clic derecho sobre ella.

### Unidades

- **Ilota** (trabajador): recolecta, construye, ocupa granjas/minas y saquea cadáveres.
- **Psilo** (ligero), **Perieco** (medio), **Hoplita** (pesado): cada clase tiene su arma y escudo
  predeterminados; el edificio donde se entrenan decide el arma principal (cuerpo a cuerpo o arco).
- **Leónidas** (héroe, único): gana experiencia y niveles (+30 vida y +10 % daño por nivel) y tiene
  la habilidad **¡Arenga!**: +30 % de daño a los soldados aliados en 6 casillas durante 10 s
  (recarga 45 s).
- **Flautista** (apoyo, se entrena en la Acrópolis): aura de +20 % de daño a soldados aliados en
  5,5 casillas.
- **Ariete** (asedio): lento y resistente; daño ×3,5 contra edificios y casi nulo contra unidades.

### Equipo, tecnología y botín

- **3 ranuras:** arma principal, arma secundaria y escudo. El arco como arma principal impide
  llevar escudo. En combate la unidad elige el arma adecuada según la distancia.
- **Tipos de daño** (roca-papel-tijera): cortante > ligera; perforante > media; contundente > pesada.
- **Armadura:** reduce el daño un porcentaje (base + escudo + tecnología, tope 75 %).
- **Investigar y fabricar:** en el Taller investigas tecnologías (Forja de hachas, Arco largo,
  Coraza de bronce, Logística, Disciplina). Una vez investigada, una pieza de equipo se **fabrica
  una sola vez** y queda disponible para todo el ejército. Las piezas básicas (lanza corta, espada,
  lanza, arco, pelta, aspis) están disponibles desde el inicio.
- **Reentrenamiento pagado y temporizado:** las unidades entrenadas no cambian de equipo gratis.
  El panel de selección muestra el equipo en solo lectura con su icono y un botón **Reentrenar** que abre el
  diseñador en modo reentrenamiento: requiere un edificio propio completado que entrene la clase,
  cobra recursos y stock de botín por cada unidad del grupo (todo o nada) y las bloquea durante el
  tiempo de entrenamiento. Mientras reentrenan permanecen inmóviles, ignoran órdenes y no combaten,
  pero siguen siendo atacables y pueden morir; el nuevo loadout solo se aplica al terminar.
- **Iconos y animaciones por equipo:** las 16 armas y escudos tienen icono 32×32 único
  (`ui_i_equip_<id>.bmp`) en selección, diseñador, taller y wiki, y hoja de animación 6×30 propia
  (`e_<id>_sheet.bmp`) compuesta sobre las unidades militares humanoides según el loadout.
- **Fauna de caza por ecosistema:** seis especies nativas (ciervo, íbice, jabalí, gacela, órix y
  avestruz) con sprites 64×48 y hojas de 4 frames propias; pasean por su territorio, huyen de los
  cazadores, se acorralan y se esquilan para obtener alimento. La especie se elige por bioma
  (`highlands`, `plains`, `desert`, `nile`, `wetlands`, `coast`, `islands`, `forest`).
- **Campo de pruebas solo Debug:** Partida personalizada añade en compilación `Debug` el mapa
  `The Testing Grounds [DEBUG]` (72×56, 8 plazas) con cualquier facción jugable; coloca todos sus
  edificios y unidades, tripula máquinas/naves, deja los barcos en el agua, da 5000 de cada recurso
  y, con el desbloqueo Debug, todas las tecnologías y equipos. Sin rivales ofrece un modo libre de
  24 h; en `Release` la plantilla y la fila desaparecen del catálogo.
- **Panel de validación Debug (solo compilación `Debug`):** `F4` o el botón `DEBUG` del menú
  principal abre un panel modal con **15 comprobaciones** en vivo (catálogo de datos, 25
  plantillas de misión, rosters de las 3 facciones, recompensas de campaña, paridad
  EN/ES/FR de 1246 claves, enciclopedia de 193 entradas, mapas personalizados, campo de pruebas,
  determinismo de simulación, roundtrip de guardado, catálogo de audio de 289 clips, atajos,
  opciones gráficas, protocolo de red y cinemáticas/diálogos) y acciones rápidas para desbloquear
  contenido y recursos, revelar el mapa, completar la campaña con 3 estrellas, iniciar el campo de
  pruebas, resolver victoria/derrota, abrir cualquier pantalla (Opciones, Wiki, Partida
  personalizada, Cargar), alternar F3, ciclar calidad/FPS y cerrar. `ALIS_RTS_DEBUG_PANEL=1` y
  `ALIS_RTS_DEBUG_VALIDATE=1` abren/ejecutan el panel al arrancar. En `Release` no existe.
- **Botín de guerra:** al morir una unidad militar deja un cadáver con su equipo. Un ilota puede
  saquearlo (clic derecho sobre el cadáver) y el equipo que aún no tengas se desbloquea gratis. El
  botón **Auto-saqueo** hace que los ilotas inactivos recojan cadáveres cercanos solos.

### Combate

- **Estancias** (Q/E/R/F): Agresiva (persigue sin límite), Defensiva (persigue hasta 6 casillas de
  su ancla), Mantener posición (no persigue) y Pasiva (solo responde si la atacan).
- **Formaciones** (Z/X/C): Línea (fila ancha), Columna (fila india detrás del destino) y Libre.
- **Atacar-mover (A):** el siguiente clic izquierdo envía al grupo a ese punto atacando todo lo que
  encuentre. **Alto (S)** detiene las órdenes.
- Punto de reunión: con un edificio propio seleccionado, clic derecho en el suelo.

### Controles

| Entrada | Acción |
|---|---|
| Clic izquierdo | Seleccionar unidad o edificio (los enemigos se inspeccionan). |
| Arrastrar botón izquierdo | Caja de selección de unidades propias. |
| Doble clic | Selecciona todas las unidades propias del mismo tipo visibles en pantalla. |
| Clic derecho | Orden contextual: mover, atacar, talar, construir, asignar trabajador, saquear o punto de reunión. |
| Rueda | Zoom anclado al cursor. |
| WASD / flechas / botón central | Mover cámara. |
| Minimapa | Clic o arrastrar para mover la cámara. |
| `A` / `S` | Atacar-mover / alto. |
| `Q` `E` `R` `F` | Estancias: agresiva, defensiva, mantener, pasiva. |
| `Z` `X` `C` | Formaciones: línea, columna, libre. |
| `V` | Alterna preferencia de arma: automática, principal o secundaria. |
| `Ctrl+1–9` / `1–9` | Asignar / seleccionar grupo (con `Mayús` para añadir; barra de grupos clicable). |
| `Mayús` / `Ctrl` + clic | Selección aditiva/alternar y seleccionar mismo tipo; `Alt` muestra barras de vida de todo. |
| `Tab` | Ciclar y enfocar trabajadores ociosos. |
| `Esc` | Pausa táctica (reanudar, guardar/cargar, opciones, wiki, menú principal, salir). |
| Menú principal | Un jugador (campaña), Partida personalizada, Multijugador en red (anfitrión/invitado por WebSocket con `Alis.Extension.Network`, hasta 4 jugadores), Perfil, Cargar, Opciones, Créditos y Salir; selector de idioma `EN / ES / FR`. |
| Selector de facción | Tres estandartes ilustrados en el orden original (Espartanos, Egipcios, Persas) con medallón y subtítulo; clic o `1`–`3` eligen facción y abren el selector de misiones; flechas `←`/`→` cambian el resaltado y Volver regresa al menú o a la pausa. |
| Selector de campaña y misiones | Flechas de campaña (Lacedemonios/Persas/Egipcios), lista de misiones, vista previa, relato con flechas de desplazamiento, dificultad IA y OK/Volver. |
| Carga | Ilustración y diálogo narrativo de la campaña con hablante y opciones; clic, `Intro` o `Espacio` elige la opción (o avanza el diálogo) y `Esc` entra directamente en la batalla. |
| Partida personalizada | Nueve mapas documentados con su capacidad original (Waterway 8, Thirst 8, Six Roads 6, Oasis/Archipelago/Ancient Sign 4, Over the River/Lake of War/Eternal Enmity 2), tres especiales desbloqueables y, solo en Debug, el campo de pruebas `[DEBUG]` (8 plazas, todos los edificios/unidades/opciones de la facción elegida), vista previa táctica detallada a escala (terreno texturizado, rejilla de chunks, reglas, barra de 8 casillas, nodos con iconos y bases con muralla/número), tabla Jugador/Raza/Color/Equipo con fila humana y hasta siete filas de IA/plazas según el mapa, contadores de rivales IA y plazas abiertas, equipos 1–4, dificultad, Iniciar/Volver. |
| Opciones | Pestañas Vídeo/Audio/Juego/Red/Controles/**Efectos** en tarjetas agrupadas: calidad (preajustes que activan todos los efectos), **límite de FPS 30/60/120**, resolución para modo ventana, **modo de pantalla Pantalla completa (por defecto) / Ventana**, sombras, texturas de terreno/objetos/actores, brillo, contraste, reflejos y refracción del agua, luces dinámicas, huellas, partículas, volúmenes y silencios, cámara/escala UI, red, remap y **16 ajustes de partículas/sombras/luces** (densidad, tamaño, duración, velocidad, opacidad, límite, viento de partículas; opacidad, suavidad, tamaño y dirección solar de sombras; intensidad, radio, parpadeo y oscuridad nocturna de luces). Todo se aplica en vivo y se guarda en el perfil. |
| `N` | Silenciar / activar todo el audio (también botón de altavoz en la barra superior del HUD). |
| `Espacio` / `P` / `T` | Pausa / velocidad 1×, 2×, 4×. |
| `L` | Ciclar el idioma inglés → español → francés (también botones `EN`/`ES`/`FR` en la barra superior y en el menú). |
| `F1` / `F3` | Ayuda / información de depuración (FPS, tick, SimHash, IA…). |
| `F4` | Panel de validación Debug (solo compilación `Debug`; `Esc` o clic fuera lo cierra). |
| `Esc` | Cancelar colocación, modo atacar-mover o selección. |
| `Intro` | Reiniciar la misión tras victoria o derrota. |

---

## 2.1 Interfaz clonada del original

La interfaz reproduce la esencia visual del original con **arte procedural propio** (sin copiar
píxeles ni textos ajenos): menú principal con perfil y barra lateral, selector de facción con
tres estandartes y medallones, selector de campaña/misiones con ilustración, relato desplazable y
dificultad, carga narrativa por facción, partida personalizada
con los nueve mapas documentados, tres especiales y el campo de pruebas solo Debug, opciones persistentes, cargar, créditos, sala multijugador, HUD
con minimapa circular, retrato/estadísticas/equipo/experiencia, retratos de grupo y rejilla de
órdenes 4×3, diseñador de unidad inferior (también en modo reentrenamiento), pausa táctica, ayuda, registro F12 y resultados.
Detalle completo, correspondencia con el PDF y capturas en [`docs/12-interfaz-original.md`](docs/12-interfaz-original.md).

## 2.2 Audio original y mezclador

El juego tiene **banda sonora adaptativa, ambientes, 70 efectos, 83 voces de unidad (16 de facción/héroe y 67 selecciones personalizadas) y 123
narraciones de cinemática EN/ES/FR** (289 WAV, ~68 MB: 166 sintetizados con
`tools/generate_audio_assets.py` y 123 con `tools/generate_cinematic_audio.py` usando voces
neuronales `edge-tts` a 24 kHz). El módulo
`Alis.Core.Audio` se amplió con piezas reutilizables: `AudioMixer` (buses maestro/música/ambiente/
efectos/voces con volumen y *mute*), `AudioClip`/`AudioLibrary` (catálogo con *cooldown*, límite de
instancias y prioridad), `AudioEngine` (pool de voces, atenuación posicional, robo por prioridad y
limpieza) y `MusicDirector` (estados musicales con solape). El sample los integra con
`Game/Audio/AudioCatalog.cs` y `Game/Audio/GameAudio.cs`: música de menú/campaña/carga por
facción/calma/tensión/guerra/victoria/derrota según el calor de combate, ambientes por misión
(costa, desierto, Nilo), SFX de selección/órdenes/economía/combate/avisos, voces de facción y
sonidos de actividad visible. La pestaña **Audio** de Opciones, la tecla `N`, el botón de la barra
superior y el perfil JSON controlan la mezcla. Detalle en [`docs/13-audio.md`](docs/13-audio.md).

## 2.3 Animaciones procedurales

Todas las unidades, edificios, herramientas, props, agua y efectos tienen animación por hojas de
frames propia: `Sprite` del motor admite región UV (`SetSheetFrame`) y el sample usa
`AnimationLibrary`/`SpriteAnimationPlayer` + `ViewSync` para elegir clip según el estado. Las
unidades tienen hojas 6×30 (6 clips × 5 vistas canónicas) (`idle`, `walk`, `attack`, `work`, `death`, `cast`); los edificios 4×8 (2 clips × 4 fachadas 2,5D)
(`idle`, `active`: estandartes, antorchas, humo, forja, cultivos, oasis, flechas…); la obra,
props, agua y flechas usan hojas 4×1; y `fx_world.bmp` (4×24) contiene golpes, herramientas,
impactos, humo, fuego, estados, auras, fardos, piedra, orbe y restos navales. 165 hojas y atlas de 24 efectos generados por
`tools/generate_animation_assets.py`. Detalle en [`docs/14-animaciones.md`](docs/14-animaciones.md).

## 2.4 Traducción y diálogos de campaña

El sample usa dos módulos genéricos de `1_Presentation/Extension/Language`:

- **Translator** (`Alis.Extension.Language.Translator`): `JsonTranslationProvider` importa tablas
  planas `{"clave":"texto"}` de forma AOT-safe con `JsonNativeAot` de `Alis.Core.Aspect.Data.Json` y expone CRUD/consulta;
  `TranslationManager` añade `GetKeys(código)` y `HasLanguage(código)`. El sample carga
  `strings-en.json`, `strings-es.json` y `strings-fr.json` (1181 claves idénticas) con inglés como
  reserva; `Loc` es una fachada sobre el manager y `LocalizedText` acepta `{ en, es, fr }` o
  `LocalizedText.FromKey(...)` para que los textos de código, misiones, mapa y escaramuza vivan en
  las tablas.
- **Dialogue** (`Alis.Extension.Language.Dialogue`): `DialogManager` admite un resolvedor de texto
  (`SetTextResolver`, `ResolveText`, `CurrentText`, `GetAvailableOptionTexts`) y cada
  `DialogOption` puede declarar `NextDialogId` (otro nodo o `"end"` para cerrar), con `Reset()`
  para limpiar el diálogo activo. `Game/Missions/CampaignDialogue.cs` carga
  `Assets/Data/campaign_dialogues.json` (historias `lacedaemonian`, `persian`, `egyptian` y
  `skirmish`), resuelve hablante/texto/opciones en el idioma activo y se conserva para el catálogo
  de diálogos existente. Las **cinemáticas de carga** usan `Assets/Data/cinematics.json` +
  `CinematicCatalog`/`CinematicDirector`/`CinematicCamera`: 41 líneas trilingües (3 prólogos de
  campaña, 36 de misión y 2 de escaramuza), 123 WAV de narración hablada EN/ES/FR, subtítulos y
  planos con cambio de encuadre/zoom sobre el mapa real antes de cada batalla.

## 2.5 Partículas y sombras procedurales (módulo gráfico)

El módulo `Alis.Core.Graphic` (carpeta `4_Operation/Graphic/src/Effects/`) incorpora un sistema
reutilizable de partículas y sombras 2D sin texturas adicionales ni reflexión:

- **`ParticleSystem` / `ParticleEmitter` / `Particle`**: simulación determinista con RNG xorshift
  propio (semilla fija), hasta 2048 partículas, velocidad/aceleración/arrastre exponencial,
  rotación/velocidad angular, tamaño y color interpolados entre inicio y fin, capacidad limitada,
  borrado de expiradas y `Clear()` que reinicia el flujo aleatorio. `ParticleShape` elige
  `Soft`, `Spark`, `Smoke`, `Debris` o `Ring`.
- **`WorldEffectsBatch`**: cola por fotograma (`Context.WorldEffects`) para sombras suaves
  (`Shadow`: posición, tamaño, rotación, opacidad, suavidad y color) y partículas. El sample la
  rellena en `ViewSync.Sync` y `GraphicManager.RenderScene` la vacía tras dibujar.
- **`WorldEffectsRenderer`**: shaders GL 330 propios. Las sombras se dibujan por lotes entre los
  sprites de fondo (`Depth < 0`: terreno/agua) y los sprites de primer plano (`Depth >= 0`); las
  partículas se dibujan en un solo lote después de los sprites. Incluye constructores de vértices
  puros (`BuildShadowVertexData` / `BuildParticleVertexData`) para pruebas sin OpenGL.
- **Uso en el juego (`Game/Presentation/ParticleEffects.cs` + `ViewSync`)**:
  - sombras bajo unidades, edificios, nodos y cadáveres visibles;
  - polvo de pasos, estelas de barcos, virutas de madera, hojas y chispas doradas al recolectar;
  - impactos cuerpo a cuerpo y a distancia (chispas, sangre, polvo, cascotes), estelas de flechas,
    impactos de área de fuego/piedra con anillos expansivos y embers;
  - humo y brasas continuos en edificios dañados/ardiendo, polvo de obra/mejora/derrumbe,
    muertes (polvo, sangre, salpicaduras navales y estallido dorado de héroes);
  - partículas temáticas de estados (veneno, quemadura, ceguera, rotura de armadura, regeneración,
    bonificación) y de habilidades de héroe/apoyo (aura, curación, fuego, veneno).
- **Opciones aplicadas al render:** el contraste global entra como uniforme en los shaders de
  `Sprite` y `WorldEffectsRenderer`; `ViewSync` multiplica/atenúa o desactiva sombras según
  `ShadowsQuality`, oculta los reflejos o anima la refracción del agua, y `HudController` dibuja
  halos de luz (`ui_light_glow.bmp`) solo si `DynamicLights` está activo. Huellas y partículas se
  apagan en sus emisores.
- **Pruebas:** `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` (8 casos) y
  `test/Presentation/ParticlesAndShadowsTests.cs` (7 casos de integración con `ViewSync`).

---

## 2.6 Interfaz completa replicada del original

Todas las pantallas del atlas de interfaz del PDF (pp. 49–65 y 90–96) están implementadas con arte
procedural propio y navegación real:

- **Menú principal y Jugadores:** panel de nueve accesos y ventana modal de perfiles locales
  (`ProfileStore` archiva cada identidad, con crear por teclado, cambiar, eliminar, reiniciar
  progreso y ficha de avance).
- **Facción, campaña y carga:** selector de facción con estandartes Espartanos/Egipcios/Persas y
  medallones propios; al elegir uno se abre el selector con flechas de campaña, lista de misiones
  con estrellas 0–3 y bloqueo por ≥1 estrella, panel de recompensas de campaña, descripción, vista
  previa, relato con desplazamiento, dificultad y OK/Volver;
  carga narrativa con diálogo y opciones traducidas.
- **Partida personalizada:** nueve mapas documentados con plazas `(8) The Waterway`… más tres mapas
  especiales (`The Hot Gates`, `The Royal Road`, `The Nile Delta`) bloqueados hasta completar su
  campaña y, solo en Debug, `(8) The Testing Grounds [DEBUG]` con todos los edificios/unidades/
  opciones de la facción elegida, vista previa y tabla
  Jugador/Raza/Color/Equipo con fila humana y filas IA cíclicas, contadores de IA/plazas abiertas y
  dificultad; facciones por oponente pasan a `SkirmishBuilder` y al guardado.
- **Opciones:** pestañas Vídeo/Audio/Juego/Red/Controles con cabecera de perfil, tarjetas por
  sección y pie de estado/ayuda; resolución (6 tamaños 4:3 y 16:9), sombras, texturas de
  terreno/objetos/actores, reflejos, refracción, luces dinámicas, huellas/partículas, contraste,
  cámara/ratón, adaptador/puerto y remap de 19 teclas. Todo persiste en `PlayerProfile` y se aplica
  al instante en el render: resolución (redimensiona la ventana), contraste (shaders), calidad de
  sombras, agua, luces, texturas (reescalado de texturas subidas), partículas/huellas y audio.
- **Guardar/cargar:** pantalla de guardado con seis ranuras y nombre editable (`GameScreen.SaveGame`),
  eliminar, `F5` rápido y pausa con Guardar/Reiniciar; la carga muestra nombre, misión, tiempo y
  `SimHash`.
- **Multijugador en red (`Alis.Extension.Network`):** navegador Crear/Unirse, formulario de
  anfitrión con nombre de sala, mapa y dirección de escucha (`ws://0.0.0.0:<puerto>` por defecto),
  buscador de salas por dirección del servidor (`ws://127.0.0.1:<puerto>` por defecto) que sondea
  el servidor real, sala de hasta **4 jugadores simultáneos** (humanos + plazas IA) con
  raza/color/equipo 1–4, IA añadible/retirable, Listo, chat, inicio sincronizado de la batalla,
  chat de partida Todos/Aliados, salida y desconexión detectadas. El anfitrión ejecuta
  `NetworkServerManager` y los invitados `NetworkClientManager`; el combate usa **lockstep
  determinista** por lotes de comandos (`NetworkMultiplayerSession`, protocolo JSON AOT-safe), con
  base y cuartel para cada participante, objetivos por equipo y hasta 4 mundos simulados en
  paralelo. El módulo de red añade sesiones genéricas (`JoinSessionAsync`, `LeaveSessionAsync`,
  `BroadcastToSessionAsync`, `GetSessionPlayers`, `NetworkPayloadMessage`), envíos serializados,
  detección de desconexión y resolución de hosts. En `browser-wasm` el multijugador de red muestra
  un aviso honesto (los sockets de escucha no existen en el navegador) sin afectar al modo un
  jugador.
- **HUD y mundo:** indicador de viento, minimapa circular con trapecio de cámara, terreno opcional,
  modo de color ejército/aliado-enemigo y seis botones de anillo (cámara principal, terreno,
  colores, chat, diplomacia, ocultar paneles), tripulación/embarque desde la tarjeta de órdenes,
  pips amarillos de trabajadores, estrellas amarillas
  pixel-art encima de las unidades (rango de veterano 1–3 o nivel de héroe 1–6), banderín de
  reunión, chat Todos/Aliados y diplomacia con transferencia real de recursos mediante
  `TransferCommand`.
- **Entrada de texto:** `TextInputBuffer` AOT-safe para nombres de perfil/guardado y chat de sala o
  partida.

Pruebas nuevas de red y UI: `Multiplayer/NetworkProtocolTests` (4), `NetworkAddressTests` (2
métodos/10 casos), `NetworkMultiplayerSessionTests` (3), `NetworkLockstepMatchTests` (1),
`NetworkSessionRobustnessTests` (1), `NetworkSessionBranchTests` (1), `LocalLobbyTests` (4),
`LocalLobbyEdgeTests` (1), ampliación de `CampaignTests` (3 casos multi-humano y 8 asientos) y
`RtsGameStateTests` (2 casos de sala real anfitrión/invitado); el módulo
`Alis.Extension.Network` añade sus propias pruebas (1151/1151: sesiones, difusión por sesión,
desconexión automática, payload genérico, fragmentación, concurrencia y host resoluble). Capturas
automatizadas de todas las pantallas con `ALIS_RTS_SCREEN=...`, incluidas `multiplayer`,
`mp-create`, `mp-join` (sondeo real entre dos procesos) y `mp-room` (ver
`docs/12-interfaz-original.md`).

---

## 2.6.1 Pase de arte pixel-art (unidades, animales, edificios y props)

- **Escala legible y fiel al original 3D:** las **67 unidades** usan lienzos de 48×48 px con pies
  anclados a media tile (elefantes y elefante de guerra 64×64; arietes 64×48; carros 72×56; naves
  pesadas 56×48; caballos, camellos y corceles a 1,18×); los
  **70 edificios** llenan exactamente su huella (32/64/96/128 px) y los props ganan presencia
  (árbol 48×56, oro/caza 48×40, obra 64×64). El renderizador vive en `tools/game_art.py` y
  mantiene el pipeline determinista de `generate_assets.py` / `generate_animation_assets.py`.
- **Unidades y animales:** contornos de 1 px, sombreado por materiales, hoplitas con corintio y
  cresta roja, escudos con lambda/sol/ankh, spartiatas, héroes con capa y oro, sacerdotes con
  máscaras de Horus/Anubis/Bastet, obreros con hacha/pico/azada, arqueros con carcaj, caballos
  con brida/Manta y variantes blindadas, camellos con albarda, elefantes con colmillos y torre de
  guerra, pantera negra con collar dorado, carros 72×56 con caballos completos, ariete 64×48 con
  ruedas grandes, tejado y testa de bronce, catapultas, torres, ballestas, escalas, armas
  estacionarias y 9 clases de nave con remos, ram y
  velas de facción.
- **Edificios:** Acrópolis/Palacio, Tachara y Casa/Palacio del Faraón con columnatas, terrazas,
  frontones, azulejos, pilonos, jeroglíficos, disco alado, esfinges, obeliscos y estanques; 3×3
  militares, campos de tiro, talleres, puerto/astillero/establos; 2×2 granjas, rediles, oasis,
  tienda de sanador, templos de fuego, templo egipcio, oráculo, forja y fundición; 1×1 minas,
  refinería, tamiz de oro, murallas, puertas, trampas y obelisco con variantes por facción.
- **Props, efectos, retratos y carga:** árbol frondoso, yacimiento con vetas, íbice, ruinas,
  cadáver, obra con andamio y herramientas, flecha detallada y atlas `fx_world.bmp` redibujado;
  retratos 96×96 y pantallas de carga regenerados desde los nuevos sprites. `ArtScaleTests` (3
  casos) garantiza escala, celdas de hojas y huellas de edificios.

---

## 2.7 Resolución adaptable y opciones gráficas reales

- **Sistema de coordenadas lógico:** `ScreenLayoutCalculator` (en `Game/Presentation/ScreenLayout.cs`)
  calcula escala y offsets. Las pantallas frontales usan un lienzo fijo 1280×720 centrado con
  letterbox; la partida ocupa toda la ventana con un viewport lógico derivado de la altura y de
  `Profile.UiScale` (mínimo legible 1000×620 lógico). `RtsGame` aplica la transformación con
  `UiBatch.Transform(scale, offsetX, offsetY)`, ajusta la cámara con `CameraRig.SetViewportSize` y
  convierte el puntero de ventana a coordenadas lógicas con `ScreenLayout.ToLogical`.
- **Métricas reales de ventana:** `GraphicManager` consulta `GetWindowMetrics`, expone
  `WindowWidth/Height`, `FramebufferWidth/Height` y `ViewportChangeSerial`, actualiza el viewport GL
  y ofrece `ResizeWindow`. En macOS `MacWindow.SetSize` usa `setContentSize:` y `RefreshSize` lee el
  `frame` real de la vista para detectar redimensionados manuales y pantallas Retina.
- **Opciones conectadas al render:** contraste global en los shaders de `Sprite` y
  `WorldEffectsRenderer`; `TextureUploader.ResourceScaleProvider` + `Downscale` reducen las texturas
  subidas según la calidad de terreno/objetos/actores (con recarga bajo demanda vía
  `Sprite.InvalidateTexture`/`ViewSync.RefreshSpriteTextures`); sombras, reflejos/refracción del
  agua, luces dinámicas, huellas y partículas gobiernan el render real; los preajustes aplican el
  conjunto completo. El panel de Vídeo muestra ventana, framebuffer y escala de render actuales,
  y permite elegir el **límite de FPS (30/60/120)** que `ContextHandler` aplica en vivo con pacing
  preciso (`Stopwatch`, espera híbrida y vsync del driver desactivado en macOS). El render comparte
  texturas de sprites por recurso, reutiliza estado GL en pasadas contiguas y cachea punteros
  OpenGL, samplers/glifos y clips de animación para sostener 60/120 FPS sin asignaciones por
  entidad.
- **Pruebas de motor:** `GraphicManagerViewportTests` (métricas, redimensionado y fallback),
  `TextureUploader.Downscale`, `UiBatch.Transform`, `WorldEffectsRenderer.GlobalContrast` y las
  suites del motor (`Alis.Test`, `Alis.Core.Ecs.Test`, `Alis.Core.Graphic.Test`).

---

## 3. Arquitectura

```
alis.sample.ancient.wars.sparta/
├─ src/                          # Proyecto de juego (Alis.Sample.Ancient.Wars.Sparta)
│  ├─ Program.cs                 # Solo compone ajustes del motor y la escena con RtsGame.
│  ├─ Assets/
│  │  ├─ Data/gamedata.json      # Facciones, edificios, unidades, equipo y tecnologías (textos {en, es, fr}).
│  │  ├─ Data/strings-{en,es,fr}.json  # Textos de UI, avisos, ayuda, wiki, opciones y multijugador (1181 claves idénticas).
│  │  ├─ Audio/{Music,Ambience,Sfx,Voice}/  # 289 WAV originales (música, ambientes, 70 SFX, 206 voces; 123 son narración de cinemática).
│  │  ├─ Sprites/{units,buildings,props,fx}/ # BMP base + 165 hojas *_sheet.bmp / fx_world.bmp de animación (67 unidades, 70 edificios, props, fauna, obra, agua, flechas y 24 efectos).
│  │  ├─ Data/mission_thermopylae.json  # Mapa, nodos, jugadores, objetivos y configuración de IA.
│  │  ├─ Data/mission_testing_grounds.json # Campo de pruebas solo Debug (72×56, 8 plazas).
│  │  ├─ Data/campaign_dialogues.json  # Árboles de diálogo de las 3 campañas y de la escaramuza.
│  │  ├─ Data/cinematics.json          # 3 prólogos de campaña + 12 cinemáticas de misión + escaramuza (41 planos).
│  │  ├─ Sprites/…               # BMP 32bpp originales generados por tools/generate_assets.py.
│  │  └─ font/ · Icon/           # Fuente heredada del motor e icono de la app.
│  ├─ Game/
│  │  ├─ RtsGame.cs              # Único componente con lógica: input, ticks, eventos, cámara y HUD.
│  │  ├─ Core/SimHash.cs         # Hash FNV-1a estable del estado para pruebas de determinismo.
│  │  ├─ Core/AlisJson.cs        # Árbol JSON y escritor AOT-safe sobre Alis.Core.Aspect.Data.Json.
│  │  ├─ Core/JsonRead.cs        # Helpers de lectura JSON AOT-safe.
│  │  ├─ Core/TextInputBuffer.cs # Campo de texto por teclado para perfiles, guardado y chat.
│  │  ├─ Localization/           # Loc sobre Alis.Extension.Language.Translator (EN/ES/FR) y LocalizedText ({en, es, fr} o clave).
│  │  ├─ Data/                   # POCOs + GameDataJson (parser AOT-safe) + GameDatabase.
│  │  ├─ Sim/                    # Simulación C# pura, sin dependencias de OpenGL/ECS (incluye TransferCommand).
│  │  │  ├─ SimWorld*.cs         # Núcleo, comandos, movimiento, economía, combate.
│  │  │  ├─ SimPhysics.cs        # Adaptador determinista sobre Alis.Core.Physic: cuerpos, estáticos, filtros, consultas, raycasts y separación suave.
│  │  │  ├─ MapGrid.cs           # Rejilla de terreno, huellas y nodos.
│  │  │  └─ SimCommands/SimEvents/SimEntities/SimTypes.cs
│  │  ├─ Ai/                     # Pathfinder A* con presupuesto, formaciones, AiDirector.
│  │  ├─ Missions/MissionRuntime.cs  # Objetivos, recompensas, victoria/derrota.
│  │  ├─ Multiplayer/              # LocalLobby (modelo de sala), NetworkProtocol (DTO/codec JSON), NetworkAddress y NetworkMultiplayerSession (anfitrión/invitado y lockstep).
│  │  ├─ Audio/                  # AudioCatalog (289 clips) y GameAudio (mezclador, música adaptativa, SFX/voces/narración).
│  │  ├─ Missions/CampaignDialogue.cs  # Diálogos de campaña sobre Alis.Extension.Language.Dialogue.
│  │  ├─ Missions/CinematicCatalog.cs / CinematicDirector.cs  # Cinemáticas data-driven y reproducción de planos.
│  │  └─ Presentation/           # CameraRig, CinematicCamera, ViewSync (vistas animadas/efectos), Selection, HudController,
│  │                             # Animation/SpriteAnimation.cs, FrontEndCatalog, UiTheme/UiAssets.
│  ├─ docs/                      # Plan completo y vivo del juego 2D + original_game/ (manual PDF).
│  └─ tools/generate_assets.py   # Genera mapa, misión y sprites; generate_ui_assets.py, generate_audio_assets.py y generate_animation_assets.py.
└─ test/                         # Proyecto xUnit (Alis.Sample.Ancient.Wars.Sparta.Test, net8.0 + net10.0).
```

El módulo gráfico del motor (`4_Operation/Graphic/src`) incluye `Ui/` (UI inmediata, fuente bitmap
de 141 glifos) y `Effects/` (`ParticleSystem.cs`, `WorldEffectsBatch.cs`,
`WorldEffectsRenderer.cs`). `GraphicManager` consulta `Context.WorldEffects` en cada fotograma.

Módulos reutilizables usados por el sample (fuera de `samples/`):

- `1_Presentation/Extension/Language/Translator/src/Alis.Extension.Language.Translator.csproj`
  (proveedor JSON plano + manager de traducciones).
- `1_Presentation/Extension/Language/Dialogue/src/Alis.Extension.Language.Dialogue.csproj`
  (máquina de diálogos + resolvedor de textos y transiciones).
- `1_Presentation/Extension/Network/src/Alis.Extension.Network.csproj`
  (servidor/cliente WebSocket, sesiones genéricas, mensajería por sesión y payload AOT-safe).
- `4_Operation/Physic/src/Alis.Core.Physic.csproj`
  (mundo Box2D 2D con cuerpos estáticos/dinámicos, fixtures, filtros, contactos, consultas AABB y
  raycasts; en Debug se referencia como proyecto y en Release/AOT sus fuentes entran por
  `Config.props` en el ensamblado `Alis`, evitando tipos duplicados).

### Principios

1. **Simulación ≠ presentación.** `Game/Sim` es C# puro (solo `System.Numerics`; la capa de datos usa
   el JSON de ALIS (`Alis.Core.Aspect.Data.Json`) sin reflexión). Se prueba en headless y no conoce OpenGL ni el ECS.
2. **Tick fijo de 30 Hz.** `RtsGame.OnUpdate` acumula el tiempo real y ejecuta 0..N ticks por
   fotograma según la velocidad (1×/2×/4×). La presentación interpola la fase de animación con el
   estado del tick.
3. **Determinismo.** Un único hilo, orden de iteración estable (listas + ids), RNG xorshift con
   semilla fija (`MissionSeed`), sin `DateTime` ni `Random` del sistema dentro de la simulación.
   `SimHash.ComputeHex(world)` permite comparar dos ejecuciones (probado con 3000 ticks de la misión
   real, incluida la IA).
4. **Un solo componente guionado.** Las unidades no llevan `IOnUpdate`: son `Transform + Sprite`
   gestionados por `ViewSync` (crear/mover/borrar). Así el reparto de eventos de teclado y el ciclo
   de vida del ECS no recorren cientos de entidades por fotograma.
5. **Datos JSON validados.** `GameDatabase.LoadDefault()` carga los recursos embebidos y
   `Validate()` / `ValidateMission()` devuelven la lista de errores; los tests comprueban que los
   datos reales son coherentes y que los errores se detectan.
6. **Presentación desacoplada.** `RtsGame.OnUpdate` hace input → simulación → eventos;
   `RtsGame.OnBeforeDraw` (fuera del ciclo `Scene.Update`, donde el ECS permite cambios
   estructurales inmediatos) sincroniza vistas, cámara y HUD antes de que `GraphicManager` pinte la
   escena y el overlay.

### Flujo por fotograma

```
OnUpdate:  pointer + teclas → clics HUD/mundo → comandos → ticks fijos → eventos (alertas,
           proyectiles, escombros) → poda de selección → HUD.Update (tasas, avisos) → debug
OnBeforeDraw: ViewSync.Sync → Camera.Apply → HudController.Build (UiBatch) → auto-shot opcional
GraphicManager.OnDraw: sondea eventos (ratón/teclado) → RenderScene (sprites ordenados por
           Sprite.Depth) → RenderUiOverlay (UiBatch) → captura opcional → SwapBuffers
```

### Simulación: sistemas en orden de tick

1. **Comandos** (`Move`, `AttackMove`, `Attack`, `Stop`, `Gather`, `Build`, `Salvage`,
   `AssignWorker`, `PlaceBuilding`, `TrainUnit`, `Research`, `Craft`, `Equip`, `Stance`,
   `Formation`, `HeroAbility`, `Rally`).
2. **Pathfinding** con presupuesto (24 peticiones/tick) y A* 8 direcciones sin cortar esquinas;
   los trayectos cortos y despejados se resuelven en línea recta.
3. **Movimiento:** waypoints y llegada mediante la velocidad lineal de cuerpos dinámicos de
   `Alis.Core.Physic`; colisión sólida con estáticos (terreno, agua, edificios, muros y puertas),
   separación suave unidad-unidad por sensor (máx. 0,03 casillas/unidad/tick) y orientación.
4. **IA** (`AiDirector`): ingreso guionizado, entrenamiento continuo en el cuartel persa y oleadas
   por temporizador hacia la Acrópolis.
5. **Economía** (`SimWorld.Economy`): tala y descarga, construcción, asignación a granjas/minas,
   colas de producción/investigación/fabricación, botín y auto-saqueo.
6. **Combate** (`SimWorld.Combat`): adquisición de objetivos según estancia, persecución con
   leash, ataque cuerpo a cuerpo o a distancia, daño por tipo/armadura/buffs, aura del flautista,
   XP y niveles del héroe, muerte y cadáveres.
7. **Limpieza** de muertos, escombros y nodos agotados.
8. **Mantenimiento y hambruna**.
9. **Misión** (`MissionRuntime`): evalúa objetivos, recompensas y victoria/derrota.

### Añadir contenido

Todo el contenido es datos:

- **Edificio, unidad, arma, escudo o tecnología:** añade una entrada en `Assets/Data/gamedata.json`
  (los campos son los de `Game/Data/Definitions.cs`). `Validate()` avisa de referencias rotas.
  Añade un BMP con el nombre esperado (`b_<id>.bmp` para edificios, `u_…` para unidades) en
  `Assets/Sprites/…` o amplía `tools/generate_assets.py` y reejecútalo.
- **Misión nueva:** crea otro JSON con la misma forma que `mission_thermopylae.json` (rejilla de 48×40
  con `8×8` tiles por chunk, nodos, jugadores, edificios/unidades iniciales, objetivos y `ai`),
  incrusta el recurso en el `.csproj`, añade un test que llame a `ValidateMission()` y cárgalo desde
  `RtsGame`.
- **Facción jugable nueva (Egipcios, Fase 4):** define su facción, edificios `buildable`, unidades y
  tecnología; el HUD y la simulación ya filtran por `faction` y `owner`.

### Herramientas de assets

`tools/generate_assets.py` (Python 3, sin dependencias) regenera de forma determinista los mapas
base y las misiones `mission_thermopylae.json`, `mission_persia.json` y `mission_egypt.json` (con
textos `{ en, es, fr }`) y todos los BMP base (edificios, unidades, props, obra, escombros, cadáver
y flecha, 32 bits BGRA estándar). `tools/generate_campaigns.py` genera las 9 misiones adicionales
(también trilingües), 9 plantillas personalizadas, 3 especiales y la de pruebas solo Debug;
`tools/generate_terrain_assets.py` los 748 chunks de terreno de los 25 layouts (más de 600 en
cualquier caso), `tools/generate_trailer_music.py` la banda sonora original de los tráilers y
`tools/generate_trailers.py` + `tools/render_trailer_overlays.swift` los 6 spots EN/ES,
`tools/generate_animation_assets.py` las hojas animadas, `tools/generate_ui_assets.py` fondos,
retratos e iconos, y `tools/generate_audio_assets.py` los 166 WAV base; `tools/generate_cinematic_audio.py`
genera las 123 narraciones de cinemática con voces neuronales `edge-tts` (24 kHz, requiere
`pip install -r tools/requirements-cinematic-voice.txt`, `ffmpeg` y red solo al regenerar).
Ejecutar desde la carpeta del sample:

```bash
python3 tools/generate_assets.py
python3 tools/generate_campaigns.py
python3 tools/generate_terrain_assets.py
```

---

## 4. Cambios de motor de la Fase 0

| Cambio | Archivos | Pruebas |
|---|---|---|
| **Estado del puntero** (`PointerState`, posiciones normalizadas, flancos de botón, rueda) refrescado cada fotograma desde la plataforma y expuesto en `Context.Pointer`. | `2_Application/Alis/src/Core/Ecs/Systems/Input/PointerState.cs`, `.../Graphic/GraphicManager.cs`, `.../Scope/Context.cs` | `PointerStateTests`, `GraphicManagerPointerTests` |
| **Ratón en macOS**: `GetMouseState` devuelve coordenadas relativas a la ventana con origen arriba-izquierda; se atienden eventos de arrastre y botón central. | `4_Operation/Graphic/src/Platforms/Osx/MacNativePlatform.cs` | (cubierto por compilación; la suite del proyecto Graphic no arranca en este entorno por un problema previo de su `StartupHook`) |
| **Overlay UI inmediato**: `UiBatch` (rects, paneles, contornos, líneas, texto multilínea con alineación y sombra), `BitmapFont` (atlas 1-bit embebido de 115 glifos con acentos y `¿¡`), `UiRenderer` (shaders GL 3.3, un draw call sólido y otro de texto) y `UiRenderer.BuildVertexData` para pruebas sin GL. | `4_Operation/Graphic/src/Ui/{UiBatch,BitmapFont,BitmapFontData,UiRenderer}.cs`, `Image.FromRgba`, `GraphicManager.RenderUiOverlay` | `test/Ui/UiBatchTests.cs` |
| **Orden por profundidad**: los sprites se dibujan de menor a mayor `Sprite.Depth` con orden estable (antes se ignoraba `Depth`). | `GraphicManager.RenderSprites` / `SortSpritesByDepth` | `GraphicManagerOverlaySupportTests` |
| **Culling de sprites**: la comprobación de visibilidad usa el semiextenso real de la cámara (antes descartaba la mitad exterior de la pantalla). | `2_Application/Alis/src/Core/Ecs/Components/Render/Sprite.cs` | `SpriteCoverageTest`, `SpriteEnhancedCoverageTests` actualizados |
| **Captura de fotograma** a BMP (`CaptureFramePath`, `Request` vía propiedades + `GraphicManager.WriteBmp`). | `GraphicManager.cs` | `GraphicManagerOverlaySupportTests`, `tools` + `ALIS_RTS_SHOT` |
| **Teclas adicionales** sondeadas: dígitos, flechas, F1–F4, Tab, `+`/`-`. | `GraphicManager.allKeys` | — |
| **Ventana redimensionable y métricas reales**: `WindowWidth/Height`, `FramebufferWidth/Height`, `ViewportChangeSerial`, `ResizeWindow`, viewport GL y `MacWindow.SetSize`/`RefreshSize`. | `GraphicManager.cs`, `Platforms/Osx/{MacNativePlatform,MacWindow,ObjectiveCInterop}.cs` | `GraphicManagerViewportTests` |
| **Canvas lógico transformable**: `UiBatch.Transform(scale, offsetX, offsetY)`; `ScreenLayout`/`CameraRig.SetViewportSize` en el sample. | `UiBatch.cs`, sample `ScreenLayout.cs`, `CameraRig.cs` | `UiBatchTests`, `ScreenLayoutTests` |
| **Calidad gráfica real**: contraste en shaders (`Sprite.GlobalContrast`, `WorldEffectsRenderer.GlobalContrast`), `TextureUploader.ResourceScaleProvider`/`Downscale` y recarga de texturas. | `Sprite.cs`, `WorldEffectsRenderer.cs`, `TextureUploader.cs`, `ViewSync.cs` | `TextureQualityTests`, `GraphicsOptionsTests`, `ParticlesAndShadowsTests` |

Convención de coordenadas del sample: 1 tile = 1 unidad de mundo de la simulación (Y hacia abajo).
La cámara del motor usa `Camera.Resolution = viewport / zoom`; en pantalla un tile mide `32 × zoom`
píxeles lógicos (`CameraRig`). El sprite de arte mide 32 px = 1 tile.

---

## 5. Estado del plan (Fases 0–5)

> Resumen rápido. El **plan vivo completo** (tareas, casillas y lo que falta) está en
> [`docs/06-hoja-de-ruta.md`](docs/06-hoja-de-ruta.md); el índice en [`docs/README.md`](docs/README.md).

- **Fase 0 — Habilitadores del motor:** ✅ completada (ratón, overlay UI/texto, validación de zoom,
  orden por profundidad, culling, captura, esqueleto y proyecto de test).
- **Fase 1 — Núcleo de simulación headless:** ✅ completada (datos + validación, mundo, comandos,
  eventos, pathfinding, movimiento, economía, construcción, producción, investigación/forja/equipo,
  combate, estancias, formaciones, héroes, aura, asedio, botín, mantenimiento/hambruna, objetivos,
  determinismo).
- **Fase 2 — Primer vertical slice jugable:** ✅ completada (mapa por chunks, cámara RTS con zoom
  anclado, selección por clic/caja/doble clic, HUD completo con minimapa, panel de selección,
  tarjeta de comandos, tooltips, notificaciones, colocación con fantasma y validación, pausa y
  velocidades, IA básica, victoria/derrota, reinicio).
- **Fase 3 — Combate y ejército:** ✅ completada (3 clases, 3 ranuras de equipo, investigación +
  fabricación única + equipar, botín, estancias, formaciones, Leónidas con XP/niveles/Arenga,
  flautista con aura, ariete, flechas visuales, barras de vida, feedback de daño y muerte).
- **Fase 4 — Contenido, facciones y campaña:** 🟡 parcial. Persas existe como facción enemiga con
  roster y campamento, pero sin economía de trabajadores (ingreso guionizado). **Pendiente:**
  facción jugable de Egipcios completa, unidades de apoyo adicionales, monturas, naval, 3–5 misiones
  de campaña con selección de misión y progreso persistente, escaramuzas configurables.
- **Fase 5 — Guardado, pulido y release:** ✅ completada (guardado/carga JSON v1, opciones/remap/escala UI, equilibrio con telemetría, clima/fuego, CI/AOT; ver `docs/15-lanzamiento-v1.md`) — texto histórico: pendiente (guardado/carga de partida, equilibrio fino
  con telemetría, accesibilidad y empaquetado multiplataforma; audio y animaciones por frames ya
  están implementados).

### Limitaciones conocidas de esta versión

- Una sola misión y una sola facción jugable.
- Las animaciones son hojas de frames pixel-art procedurales (sin huesos ni subframes); el audio
  combina música adaptativa, ambientes, SFX, 83 cues formantes de unidad (16 de facción/héroe y 67
  voces de selección personalizadas) y narración hablada de
  cinemáticas en EN/ES/FR con subtítulos.
- **Cinemáticas locutadas y subtituladas (2026-12-22):** nuevo sistema `cinematics.json` +
  `CinematicCatalog`/`CinematicDirector`/`CinematicCamera` con 3 prólogos de campaña, 12
  cinemáticas de misión y una de escaramuza (41 planos y 41 líneas originales EN/ES/FR); cámara
  sobre el mapa real con anclas semánticas, paneos, zoom, fundidos, letterbox, atmósfera procedural
  y subtítulos progresivos; 123 WAV de voz hablada (Daniel/Mónica/Thomas, 16 kHz) registrados en
  `AudioCatalog` y reproducción/omisión con clic/`Intro`/`Espacio`/`Esc`; suite **504/504**,
  AOT `osx-arm64` y `browser-wasm`, captura nativa de `loading` revisada en español.
- **Antorchas contra edificios y murallas (2026-12-22):** toda unidad que ataca una estructura lanza
  una antorcha de fuego (`AttackEvent.Torch`, proyectil animado con `fire` de `fx_world.bmp` y estela
  de brasas/humo); la estructura arde hasta 120 s y pierde salud poco a poco (1 hp/s, ×1,6 en muros
  vulnerables al fuego, ×0,5 con lluvia) hasta que un trabajador la repara, sofocando las llamas y
  recuperando salud con madera. `ViewSync` muestra fuego/humo mientras arde aunque tenga salud alta;
  el estado usa `Building.BurnTime` sin cambiar el esquema de guardado ni `SimHash`; nuevo
  `TorchSiegeTests` (5 casos) y wiki de defensas actualizada en EN/ES/FR; suite **504/504** en
  `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`.
- **Cursor contextual con iconos de acción (2026-12-22):** el puntero nativo se oculta mientras el
  juego dibuja `ui_cursor_arrow.bmp` o el icono de la acción bajo el ratón (`HudController.Cursor.cs`,
  `CurrentCursorIcon`): `axe` al talar, `hunt` al cazar, `attack` al atacar, `repair` al reparar,
  `build` al construir, `move` al mover, `worker` para tripular, `mount`/`embark` para transporte,
  además de los iconos de estancias, formaciones, habilidades, entrenamiento, investigación,
  fabricación, venta, chat, wiki, opciones y menús. `ICursorVisibilityPlatform` y
  `GraphicManager.SetCursorVisible` soportan macOS, Windows, Linux X11 y web. Nuevos iconos
  `ui_i_axe.bmp`, `ui_i_move.bmp`, `ui_i_mount.bmp`, `ui_i_embark.bmp` y `ui_cursor_arrow.bmp`
  (290 BMP de UI, 144 iconos); pruebas en `RtsGameStateTests` y `UiThemeAndHudTests`; suite
  **504/504** en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`.
- **Indicador de selección discreto y oculto bajo menús (2026-12-23):** el anillo de selección
  usa doble trazo tenue con sombra y pulso suave; con pausa, ayuda, confirmación, resultados,
  diseñador, menú de misiones o diplomacia abiertos no se dibujan overlays de mundo (anillos,
  barras, pips, marcadores de orden, fantasmas de colocación), de modo que el menú tapa el campo
  de batalla por completo. Prueba en `RtsGameStateTests`.
- **Formaciones por rangos, preview orientable y actitud global (2026-12-23):** las selecciones
  mixtas se ordenan por rango en Línea/Columna (cuerpo a cuerpo y animales delante, arqueros y
  distancia, artillería/asedio y héroes/ilotas al final). Mantener el clic derecho en el suelo
  muestra los destinos fantasma y permite orientar la formación con el ratón antes de soltar
  (`MoveCommand.Facing` también en red y guardado); las unidades giran hacia esa dirección al
  llegar. Cambiar la actitud de combate afecta a todas las unidades seleccionadas y los botones de
  actitud/formación reflejan la selección completa. Pruebas en `FormationTests`, `OrdersTests`,
  `NetworkProtocolTests` y `RtsGameStateTests`.
- **Plazas visibles y carga dinámica (2026-12-23):** cada vehículo, animal, nave o arma de asedio
  muestra encima un cuadrado por plaza (amarillo ocupada, gris libre). La ocupación frena el
  movimiento (hasta -18 %), añade daño con pasajeros (hasta +20 %), acelera la recarga (hasta -15 %)
  y refuerza embestidas; `ViewSync` cambia velocidad de animación, escala, tinte, sombra y huellas
  según la carga. Pruebas en `TransportAndSiegeTests`, `ViewSyncEventsTests` y `RtsGameStateTests`.
- **Campo de pruebas centrado y bordes jugables (2026-12-23):** el campamento de
  `custom_testing_grounds` pasa a `(8,8)` (29×23 casillas) con dársena en `x=36..45`, `y=19..30`,
  anclas de base a 8 casillas de los bordes y nodos reservados a ≥6 casillas (misión y 63 chunks
  regenerados). La cámara añade
  `SetScreenMargins`/`TopPlayfieldInset=340` y `BottomPlayfieldInset=192` para panear los bordes
  del mapa fuera de la barra superior, héroes, objetivos, avisos, barra inferior y botón flotante
  de holgazanes, eliminando zonas no jugables. Pruebas en `TestingGroundsTests` y
  `CameraRigTests`.
- **Iconos de confirmación rediseñados (2026-12-23):** `ok` (oro), `check` (verde) y `cross`
  (rojo) pasan de trazos con línea interior a sellos circulares con aro dorado/bronce, remaches,
  campo oscuro y glifo biselado, coherentes con los medallones del juego y legibles en botones de
  aceptar/cancelar, toggles y diálogos de confirmación. Prueba de carga 32×32 en
  `UiThemeAndHudTests`.
- **Iconos personalizados de mejoras, armas y unidades (2026-12-23):** `tools/generate_ui_assets.py`
  crea 14 iconos únicos de tecnología (`ui_i_tech_<id>.bmp`), 67 previews de entrenamiento
  (`ui_i_unit_<id>.bmp`) que combinan el sprite de cada unidad con las insignias de su arma/escudo
  y 67 retratos de carga (`ui_p_unit_<id>.bmp`) con la fila de iconos del equipamiento. Las
  rejillas de investigación, entrenamiento y mejora de edificio, el diseñador (loadout activo sobre
  el retrato), la ficha de selección y la wiki usan estos iconos personalizados; la wiki muestra
  `unit_<id>`, `b_<id>`, `tech_<id>` y `equip_<id>` en listas y detalle. Assets: **460 BMP de UI**
  (244 iconos, 204 retratos); pruebas en `EquipmentVisualTests` y `RtsGameStateTests` (total
  **561**).
- **Paneles y popups opacos (2026-12-23):** `UiTheme` pasa a fondos opacos (alfa 255) en paneles,
  botones, celdas de icono, listas y overlays; `HudController` elimina las alfas parciales de HUD,
  objetivos, avisos, tutorial, selección, wiki, opciones, perfiles, guardado, chat y diplomacia.
  Confirmaciones, pausa, ayuda, resultados, diseñador y diplomacia comparten un scrim modal oscuro
  (`ModalScrim` alfa 230) y el popup de Sí/Cancelar usa panel `InkSolid` opaco con mensaje
  sombreado y botones de alto contraste. Pruebas de opacidad en `UiThemeAndHudTests` y
  `RtsGameStateTests`.
- **Voces neuronales de campaña (2026-12-23):** `tools/generate_cinematic_audio.py` usa
  `edge-tts` y `ffmpeg` para regenerar los 123 WAV de las cinemáticas (41 líneas × EN/ES/FR) a
  24 kHz mono 16 bits con voces neuronales fluidas: narrador y personajes con casting por hablante
  en inglés (`Christopher`, `Guy`, `Andrew`, `Eric`) y dirección natural de ritmo/tono en español
  (`Álvaro`) y francés (`Yves`), sin remuestreo de tono, saturación ni reverb artificial. Se
  recortan silencios, se aplican fundidos breves y normalización de pico; `--update-durations`
  ajusta los 41 planos de `cinematics.json`. `tools/requirements-cinematic-voice.txt` documenta la
  dependencia; los WAV quedan versionados y no requieren red en ejecución.
- **Cursor restringido a acciones de ilotas (2026-12-23):** en menús, opciones, wiki, pausa,
  overlays, HUD, botones y paleta de construcción el puntero es siempre la flecha por defecto
  `ui_cursor_arrow.bmp`; `HudController.DrawCursor` ignora `Region.CursorIcon`. Durante la partida
  solo cambia cuando hay ilotas/trabajadores propios seleccionados y el puntero está sobre el mundo
  para una acción suya: hacha al talar, arco al cazar, construir/reparar, oro, tripular, embarcar,
  mover o colocar edificio. Las selecciones militares o los objetivos enemigos mantienen la flecha.
  Pruebas actualizadas en `RtsGameStateTests` (cursor y paleta de construcción).
- **Iconos de construcción y desbloqueo lógico (2026-12-22):** 70 iconos 32×32 únicos de edificio
  (`ui_i_b_<id>.bmp`) para la paleta de los ilotas y el cursor; se corrigen iconos poco legibles
  (`gather` pasa a cesta de cosecha, `sell` a monedas con flecha verde y `train` a yelmo con
  cresta) y se mantiene la proporción cuadrada en `UiTheme.DrawIconCell`. Las construcciones se
  desbloquean progresivamente con `SimWorld.IsBuildingUnlocked`/`GetUnlockedBuildings`: exigen
  edificio prerrequisito completado (`barracks`, `workshop`, `stone_wall`, `siege_workshop`,
  `palace`, `sanctuary`, `palace_of_the_pharaoh`, etc.) y/o tecnología investigada
  (`discipline`, `spartiate_mobilization`, `dual_sword_combat`, `aishma`, `spirit_shift`,
  `improved_balance`, `strength_of_the_nile`); la paleta de los ilotas muestra todas las
  construcciones con su icono, primero las desbloqueadas y luego las bloqueadas atenuadas con
  `LOCK` y sus requisitos (sin clic), y la paginación recorre el catálogo completo. La IA y la validación de colocación comparten el predicado y la investigación
  filtra tecnologías de facción con bloqueo por prerequisito. Nuevos
  `UnlockProgressionTests` (4), prueba de unicidad de iconos y prueba de la paleta de los ilotas
  que refleja iconos y desbloqueos; **504/504** pruebas, 290 BMP de UI y 144 iconos.
- **Mina de oro justa junto a cada base en Partida personalizada (2026-12-22):** cada
  participante (humano o IA, también en multijugador y en todos los mapas) recibe un yacimiento
  de oro propio cerca de su base, colocado en una celda libre más próxima a esa sede que a
  cualquier otra y sin solapar edificios, muros ni unidades (`SkirmishBuilder.EnsureBaseGoldNodes`).
  La IA económica elige el depósito más cercano a su propia sede y descarta los que estén más
  cerca de otra base (`AiDirector.FindOwnGoldNode`), evitando construir su mina junto a la del
  jugador. Nuevas pruebas `SkirmishGoldDistributionTests` (2); suite **504/504** en
  `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`; 1082 claves EN/ES/FR sin
  cambios.
- **Unidades de exhibición en Partida personalizada (2026-12-22):** cada participante (humano o
  IA, también en multijugador) empieza con un caballo de su facción con jinete montado, una
  montura especial con sus jinetes (carro de batalla lacedemonio, elefante de guerra persa o
  carro pesado egipcio, con conductor cuando lo requiere) y una máquina de asedio con tripulación
  (catapulta, ariete persa o lanzapiedras). `StartUnitDef` añade `carrierIndex`/`asCrew`
  (`GameDataJson`/`GameDatabase.ValidateMission`), `SimWorld.Initialize` enlaza pasajeros y
  operarios al mundo y `SkirmishBuilder` amplía la búsqueda de posiciones hasta 12 anillos.
  Nuevas pruebas `SkirmishStartingForcesTests` (4); suite **504/504** en `net8.0`/`net10.0` Debug
  y Release, AOT `osx-arm64` y `browser-wasm`; 1082 claves EN/ES/FR sin cambios.
- **Pantalla completa por defecto y opción Ventana (2026-12-22):** el juego abre en pantalla
  completa salvo que el perfil tenga `Windowed=true` (Opciones → Vídeo → Modo de pantalla:
  Pantalla completa / Ventana, persistido en `profile.json`; los perfiles existentes sin el campo
  también abren en pantalla completa). Nuevo contrato opcional `IWindowModePlatform` +
  `GraphicManager.SetFullscreen/IsFullscreen`: macOS usa `toggleFullScreen:` y espera la transición
  para restaurar el tamaño ventana; Windows aplica `WS_POPUP` sobre el monitor actual; Linux envía
  EWMH `_NET_WM_STATE_FULLSCREEN`; web llama a la Fullscreen API. La resolución guardada se aplica
  al entrar en modo ventana. Nuevas claves EN/ES/FR (`options.display_mode`,
  `options.display_fullscreen`, `options.display_windowed`, `options.display_mode_applied`;
  1082 claves idénticas); suite **504/504** en `net8.0`/`net10.0` Debug y Release, AOT
  `osx-arm64` (arranque nativo por defecto a 3840×2160 framebuffer) y `browser-wasm`.
- **Vista previa táctica de Partida personalizada (2026-12-22):** la pantalla de configuración
  muestra el mapa real (`SkirmishBuilder.BuildPreview` → `SkirmishPreview`): forma del terreno,
  nodos de madera/oro/comida con contadores, bases iniciales de cada jugador coloreadas y
  numeradas, tamaño en casillas y leyenda de recursos/bases; se actualiza al cambiar mapa,
  facciones o número de rivales. Nuevas claves EN/ES/FR (`custom.map_size`,
  `custom.resources_title`, `custom.bases_title`, `custom.resource_summary`, `custom.base_you`;
  1082 claves idénticas) y pruebas `MapPreviewTests` (2) +
  `RtsGameStateTests.CustomGame_ShouldRenderTacticalMapPreviewAndRefreshLegend`; **504/504**
  pruebas en `net8.0`/`net10.0` Debug y Release, AOT `osx-arm64` y `browser-wasm`.
- **Vista previa de mapas detallada y a escala (2026-12-23):** `HudController.MapPreview.cs`
  sustituye los bloques planos por un tablero táctico con texturas procedurales deterministas
  (hierba, copas de bosque, motas de arena, facetas de roca, oleaje y espuma en costas), rejilla
  de chunks, reglas cada 4/8 casillas, barra de escala de 8 casillas, etiquetas de tamaño,
  marcadores con forma propia para madera/oro/caza, bases con muralla/bandera/número (marco dorado
  para el jugador humano) e iconos reales de recursos en la leyenda. Todos los mapas públicos usan
  la misma escala para comparar su forma y tamaño real; el campo de pruebas 72×56 se ajusta al
  marco. `SkirmishPreview` expone `ChunkSize`; nueva clave `custom.map_scale` (1181 claves) y
  prueba `RtsGameStateTests.CustomGame_MapPreview_ShouldRenderTerrainDetailsScaleAndResourceIcons`
  (+ `MapPreviewTests` actualizado).
- **Estrellas de campaña y recompensas (2026-12-22):** sistema de 0–3 estrellas por misión según tareas cumplidas (`MissionStars`), mejor nota persistente por misión, desbloqueo de la siguiente misión con al menos 1 estrella; cada campaña completada desbloquea un mapa especial y una unidad especial, y las 12 misiones con 3 estrellas desbloquean una unidad única por facción. Incluye 6 unidades nuevas con sprites/hojas/retratos procedurales, 3 plantillas especiales con chunks propios, bloqueo real en simulación/HUD, selector de campaña con estrellas y recompensas, resultados con desglose y notificaciones, y `CampaignStarsTests` (7 pruebas; suite **504/504**).
- **Asedio y bases fortificadas (2026-12-22):** tripulación desde el HUD y por clic derecho (los trabajadores caminan hasta la máquina), embarque/montura y desembarque contextuales, escalas de asalto con dos plazas que cruzan murallas, bases enemigas de las 12 misiones y escaramuzas con anillo de muralla de piedra, puerta y dos trampas, y asignación de tripulación por la IA (Egipto entrena también carro pesado y lanzapiedras); suite **504/504** en `net8.0`/`net10.0` Debug y Release, AOT y web.
- **Física de juego sobre `Alis.Core.Physic` (2026-12-22):** se elimina el `SpatialGrid` y la separación manual del sample y se integra el módulo 4_Operation/Physic: mundo Box2D sin gravedad con cuerpos dinámicos circulares para unidades, colisionadores estáticos fusionados para agua/terreno/rocas, edificios, muros, puertas y nodos, filtrado por categorías (dueño, naval, cruzar muros, puertas aliadas), raycasts para línea transitable, consultas AABB para objetivos/auras y sensor de separación suave. Guardado/carga reconstruye un estado frío idéntico y mantiene el roundtrip exacto de `SimHash`; verificado con **504/504** pruebas del sample, **4681/4681** del módulo de física, AOT `osx-arm64` y `browser-wasm`.
- **Selector de facción (2026-12-22):** nuevo paso previo a los menús de campaña; tres estandartes procedurales originales `ui_faction_{lacedaemonian,egyptian,persian}.bmp` en orden Espartanos/Egipcios/Persas, medallón y subtítulo, clic y teclado (`←`/`→`, `1`–`3`, `Intro`), retorno seguro al menú o a la pausa; `ALIS_RTS_SCREEN=campaign` abre el selector de facción y `campaign-missions` el de misiones. Verificado con capturas nativas EN/ES/FR y 504/504 pruebas del sample.
- **Multijugador en red (2026-12-21):** integración de `Alis.Extension.Network` en el sample (referencia de proyecto, módulo genérico ampliado y probado); salas reales WebSocket anfitrión/invitado de hasta 4 jugadores, sondeo de salas, sincronización de lobby/chat/Listo/equipos, inicio de batalla y lockstep determinista de 30 Hz con chat Todos/Aliados y desconexión segura. Verificado con capturas nativas de `multiplayer`, `mp-create`, `mp-join` (dos procesos) y `mp-room`, y con 504/504 pruebas del sample + 1151/1151 del módulo de red.
- **v1.0 (2026-12-21):** guardado/carga real en 6 plazas JSON versionadas con roundtrip exacto de `SimHash`; 12 misiones (4 por facción), 5 mapas propios, escaramuza configurable de 0–8 jugadores según la capacidad del mapa, IA económica/adaptativa para las 3 facciones, remap de 19 acciones, escala UI, tutorial, autoguardado y clima/fuego; después se completó `F6-01` con multijugador en red de hasta 4 jugadores sobre `Alis.Extension.Network`. Quedan sólo `F6-02`…`F6-04` (editor, más contenido y mods). Manual, checklist y empaquetado en `docs/15-lanzamiento-v1.md`.
- Los trabajadores no atacan ni huyen: solo recolectan, construyen y saquean.
- El jugador enemigo no construye ni gestiona trabajadores; su economía es un goteo guionizado.
- El culling de sprites del motor es deliberadamente conservador (dibuja algunos sprites fuera de
  pantalla y confía en el recorte de OpenGL).
- Los analizadores ALIS/AOT están activos en el proyecto del juego; cualquier `JsonSerializer`
  reflexivo o API de reflexión incompatible rompe el build a propósito (ver sección de requisito AOT).


---

## Resumen v1.0 (2026-12-21)

- **Contenido:** 3 facciones, 16 equipos, 14 tecnologías, 70 edificios, 67 unidades, 12 misiones
  (4 por facción) en 5 mapas propios, 1181 claves trilingües EN/ES/FR y diálogos de campaña con el módulo Dialogue.
- **Sistemas:** tripulación/captura, monturas/transporte, armas estacionarias, murallas/puertas/
  trampas, naval/costas, IA económica por defecto y adaptativa para las 3 facciones, escaramuza
  0–8 jugadores según mapa (hasta 7 rivales IA/plazas), guardado/carga JSON v1 con nombre (6 plazas), perfiles locales múltiples,
  opciones completas (Vídeo/Audio/Juego/Red/Controles), multijugador en red por WebSocket para hasta 4 jugadores, chat,
  diplomacia con transferencia de recursos, clima y propagación de fuego, tinte de sprites, física
  de juego sobre `Alis.Core.Physic` (cuerpos dinámicos/estáticos, filtros, consultas y raycasts),
  caché de auras y presupuesto de rendimiento (500 unidades + 200 edificios ≤ 4 ms/tick).
- **Adaptabilidad y gráficos:** ventana redimensionable con resolución persistente y 6 tamaños
  4:3/16:9, layout lógico con letterbox en front-end y viewport dinámico en partida, puntero
  convertido a coordenadas lógicas, contraste/calidad de sombras/texturas/agua/luces/huellas/
  partículas conectados al render y panel de Opciones reorganizado en tarjetas con información de
  pantalla.
- **Arte pixel-art:** 67 unidades detalladas (48/56/64 px), 70 edificios por facción y huella, props y efectos redibujados, retratos/carga actualizados y `ArtScaleTests` de regresión.
- **Pruebas:** 561/561 del sample en `net8.0` y `net10.0`, 1151/1151 de `Alis.Extension.Network`, 4681/4681 de `Alis.Core.Physic`, 180/180 de `Alis.Extension.Language.Translator`, 151/151 de `Alis.Extension.Language.Dialogue`, 693/693 de `Alis.Core.Audio`, UV/tinte,
  `UiBatch.Scale`/`Transform`, viewport y calidad de texturas en el motor; AOT `osx-arm64` verificada y CI multiplataforma añadida.
- **Exportación Web:** bundle `browser-wasm` (WebGL2, OpenAL, `localStorage`) con `index.html`/`main.js`
  y puente `src/web/native/alis_web.c`; menú, partida, wiki, entrada, audio, guardado y F5 verificados
  en Chrome headless; los builds de escritorio conservan AOT y backend normal.
- **Pendiente post-1.0:** editor de mapas/misiones, más contenido y mods (`F6-02`…`F6-04`; `F6-01` multijugador en red completado).
