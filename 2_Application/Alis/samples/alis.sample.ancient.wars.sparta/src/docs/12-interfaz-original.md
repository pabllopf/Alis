# 12 — Interfaz fiel al original (clon completo en 2D)

> Fuente de referencia: `original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`,
> atlas de interfaz (pp. 49–65), HUD e iconografía (pp. 7–9, 42–43 y 90–96). Se reproduce la
> **disposición, jerarquía y flujo completos** del original (menús, selectores, botones, acciones,
> estados y detalles) con **arte procedural propio** generado por `tools/generate_ui_assets.py`;
> no se copian píxeles, textos ni nombres ajenos. Las pantallas no fotografiadas en el PDF
> (opciones, guardar/cargar, créditos, sala LAN, chat y diplomacia) siguen el mismo lenguaje
> visual y la descripción funcional documentada (pp. 62–65, 105–108).

<p align="center"><img src="screenshoots/01_main_menu.png" alt="Menú principal con placa de título y perfiles." width="760"><br><sub>Menú principal con placa de título y perfiles.</sub></p>


<p align="center"><img src="screenshoots/02_faction_select.png" alt="Selector de facción." width="760"><br><sub>Selector de facción.</sub></p>


<p align="center"><img src="screenshoots/03_campaign_select.png" alt="Selector de campaña y misiones." width="760"><br><sub>Selector de campaña y misiones.</sub></p>


<p align="center"><img src="screenshoots/05_custom_game_preview.png" alt="Partida personalizada y vista previa táctica." width="760"><br><sub>Partida personalizada y vista previa táctica.</sub></p>


<p align="center"><img src="screenshoots/06_options_video_fps.png" alt="Opciones → Vídeo con calidad, resolución, modo de pantalla y FPS." width="760"><br><sub>Opciones → Vídeo con calidad, resolución, modo de pantalla y FPS.</sub></p>


<p align="center"><img src="screenshoots/07_options_audio.png" alt="Opciones → Audio con mezclador y prueba de sonido." width="760"><br><sub>Opciones → Audio con mezclador y prueba de sonido.</sub></p>


<p align="center"><img src="screenshoots/08_options_controls.png" alt="Opciones → Controles con remap de las 19 acciones." width="760"><br><sub>Opciones → Controles con remap de las 19 acciones.</sub></p>


<p align="center"><img src="screenshoots/09_wiki_units.png" alt="Wiki / Enciclopedia (F2)." width="760"><br><sub>Wiki / Enciclopedia (F2).</sub></p>


<p align="center"><img src="screenshoots/10_save_game.png" alt="Guardar partida en seis ranuras." width="760"><br><sub>Guardar partida en seis ranuras.</sub></p>


<p align="center"><img src="screenshoots/11_gameplay_base.png" alt="HUD de partida en columnas separadas." width="760"><br><sub>HUD de partida en columnas separadas.</sub></p>


<p align="center"><img src="screenshoots/17_gameplay_diplomacy.png" alt="Panel de diplomacia." width="760"><br><sub>Panel de diplomacia.</sub></p>


<p align="center"><img src="screenshoots/18_gameplay_event_log.png" alt="Registro de eventos F12." width="760"><br><sub>Registro de eventos F12.</sub></p>


<p align="center"><img src="screenshoots/19_gameplay_pause_menu.png" alt="Pausa táctica sin cambio rápido de misión." width="760"><br><sub>Pausa táctica sin cambio rápido de misión.</sub></p>


<p align="center"><img src="screenshoots/20_gameplay_unit_designer.png" alt="Diseñador de unidad." width="760"><br><sub>Diseñador de unidad.</sub></p>


## 1. Inventario de pantallas

| Pantalla | Referencia PDF | Implementación | Contenido y acciones |
|---|---|---|---|
| **Menú principal** | p. 50 | `GameScreen.MainMenu` (`HudController.FrontEnd.cs`) | Fondo ilustrado (`ui_bg_main.bmp`), emblema y título localizado, franja de perfil activo sobre el panel lateral, barra superior con idioma/`wiki`/silencio y panel metálico con nueve entradas: Un jugador, Partida personalizada, Multijugador, Cargar partida, Opciones, Jugadores, Wiki / Enciclopedia, Créditos y Salir. |
| **Jugadores / perfiles** | p. 50 (ventana de perfiles) | `ProfilePanelVisible` + `ProfileStore` | Panel modal con lista de perfiles locales (marca `ACTIVE`), campo de texto editable por teclado para crear un perfil nuevo, botones Crear perfil, Usar seleccionado, Eliminar perfil (nunca deja cero perfiles), Reiniciar progreso y Volver; ficha del perfil activo con emblema, misiones completadas, dificultad, idioma y avance de las 12 misiones. Cada identidad archiva su propio perfil en `profiles/`. |
| **Selector de facción** | p. 50 (elección previa a campaña) | `GameScreen.FactionSelect` (`DrawFactionSelect`) | Pantalla completa con marco metálico, título «Elige una facción» y tres estandartes procedurales con medallón, nombre y subtítulo en orden original: **Espartanos, Egipcios, Persas**. Clic o selección con flechas/`1`–`3` y `Intro`; botón Volver al pie. Conserva el retorno al menú principal o a la pausa si se abrió desde partida. |
| **Selector de campaña y misiones** | p. 51 | `GameScreen.CampaignSelect` | Se abre tras elegir facción. Marco metálico exterior, título de campaña con flechas entre Esparta/Persia/Egipto y subtítulo; lista «Select Mission» con estrellas `[***]`/`[**-]`/`[*--]` o bloqueo (≥1 estrella para avanzar), descripción del seleccionado, panel de recompensas (mapa especial, unidad especial y unidad única con estado); vista previa ilustrada; panel de relato desplazable con flechas; selector «Select Difficulty» (IA Fácil/Normal/Difícil) y botones OK/Volver. |
| **Carga / cinemática de misión** | pp. 52–54 | `GameScreen.Loading` + `CinematicDirector`/`CinematicCamera` | Plano cinematográfico sobre el mapa real con barras de cine, viñeta, atmósfera dinámica por efecto (amanecer, tormenta, mar, arena, batalla), título de campaña/misión, contador de planos y controles `Saltar`/`Siguiente plano`. Los planos interpolan anclas semánticas y zoom (base propia, héroe/ejército, base enemiga, puerta/muralla) con fundidos, cámara portátil y sacudida de impacto; subtítulos con revelado progresivo y voz hablada EN/ES/FR de la línea activa. Clic/`Intro`/`Espacio` avanzan, `Esc`/clic derecho omiten; al terminar se restaura la cámara en la base propia y empieza la batalla. |
| **Partida personalizada** | pp. 56–57 | `GameScreen.CustomGame` | Lista de los nueve mapas documentados más tres especiales desbloqueables (`The Hot Gates`, `The Royal Road`, `The Nile Delta`) con formato `(plazas) Nombre` (The Waterway 8, Thirst 8, Six Roads 6, The Oasis 4, The Archipelago 4, The Ancient Sign 4, Over the River 2, The Lake of War 2, The Eternal Enmity 2); en compilación **Debug** añade una fila 13 `(8) The Testing Grounds [DEBUG]` con nota de mapa solo Debug y reduce el paso de fila para que quepa en el panel, permitiendo elegir cualquiera de las tres facciones con todos sus edificios, unidades, tecnologías y equipos. **Vista previa táctica del mapa real** (`SkirmishBuilder.BuildPreview`) con terreno, nodos de madera/oro/comida, bases iniciales numeradas y coloreadas por jugador, leyenda de recursos y bases, tamaño en casillas y descripción; tabla Jugador/Raza/Color/Equipo con fila humana y hasta **siete** filas de IA/plazas (capacidad 2–8 por mapa), celdas cíclicas para raza, color y equipo (1–4) de cada fila, contadores de plazas IA y plazas abiertas, dificultad, Iniciar y Volver. Cada mapa público tiene su propio layout ampliado (40×32–56×40), y el campo de pruebas uno de 72×56 con dársena privada; coloca base y cuartel para todos los participantes y un director de IA por rival; las facciones por oponente se pasan a `SkirmishBuilder` y se guardan en metadatos. Además de los trabajadores y soldados iniciales, cada participante recibe un grupo de exhibición para ver rápidamente las opciones: 1 caballo de su facción con 1 jinete, 1 montura especial con sus jinetes (carro de batalla lacedemonio, elefante de guerra persa o carro pesado egipcio, con conductor si lo requiere) y 1 máquina de asedio con su tripulación (catapulta, ariete persa o lanzapiedras). Cada base recibe además un yacimiento de oro propio cerca de ella (sin solaparse con muros ni edificios) y la IA elige el depósito más cercano a su sede que no esté más cerca de otra base. |
| **Opciones** | pp. 64, 107–108 | `GameScreen.Options` | Cabecera con perfil activo y aviso de guardado automático; cinco pestañas con tarjetas agrupadas y pie de estado (abiertas desde una partida solo se muestran Vídeo/Audio/Juego/Controles, se ocultan resolución, modo de pantalla y la pestaña Red, y Restaurar valores conserva el modo de ventana y la resolución para no cambiar ventanas a mitad de batalla): **Vídeo** (preajuste de calidad, **límite de FPS 30/60/120**, resolución 4:3/16:9 para modo ventana, **modo de pantalla Pantalla completa —por defecto— / Ventana**, calidad de sombras, texturas de terreno/objetos/actores, brillo, contraste, reflejos y refracción del agua, luces dinámicas, huellas/estelas y partículas/clima; ficha de ventana/framebuffer/escala de render), **Audio** (5 volúmenes, 5 silencios por categoría y «Probar audio»), **Juego** (dificultad, idioma, barras de vida, consejos de partida, autoguardado, pausa al perder foco, mostrar/ocultar panel de objetivos, cámara/ratón y escala UI), **Red** (adaptador, puerto y acceso a Multijugador) y **Controles** (remap de 19 acciones). Restaurar valores y Volver; todo persiste en el JSON del perfil y se aplica en vivo al render: contraste (shaders), resolución, sombras, agua, luces, texturas, partículas/huellas y audio; los preajustes actualizan todas las opciones dependientes y editarlas pasa el perfil a `custom`. |
| **Guardar partida** | pp. 64, 108 | `GameScreen.SaveGame` | Accesible desde la pausa táctica; seis ranuras con nombre, misión, tiempo y hash; campo editable por teclado para nombrar la partida, botón Guardar aquí por ranura, Guardar partida para la seleccionada, Eliminar, Volver y aviso de `F5` para guardado rápido. `Intro` guarda y `Esc` vuelve a la pausa; `1`–`6`/flechas seleccionan ranura. |
| **Cargar partida** | pp. 64, 108 | `GameScreen.LoadGame` | Seis ranuras con nombre guardado, misión, tiempo y `SimHash`; botones Cargar/Eliminar deshabilitados en ranuras vacías; ficha lateral con nota, perfil activo y avance; Volver. |
| **Créditos** | pp. 50, 64 | `GameScreen.Credits` | Panel centrado con créditos propios, referencia documental y Volver. |
| **Multijugador en red** | pp. 50, 65 | `GameScreen.Multiplayer` + `LocalLobby` + `NetworkMultiplayerSession` (`Alis.Extension.Network`) | Navegador con tarjetas Crear partida / Unirse a partida; formulario de anfitrión con nombre editable, mapa con flechas y vista previa, **dirección de escucha** editable (`ws://0.0.0.0:47624` por defecto) y Crear sala; pantalla de unión con **dirección del servidor** (`ws://127.0.0.1:47624`), botón Actualizar/Buscar y lista de salas reales sondeadas (nombre, mapa, anfitrión, plazas `humanos/máx.` y estado); sala de hasta **4 jugadores simultáneos** (humanos + IA, según capacidad del mapa), celdas cíclicas de raza/color/equipo 1–4 (invitado solo edita su fila), Listo, Añadir/Quitar IA, Iniciar partida (solo anfitrión con todos listos), chat sincronizado y Salir de la sala. El inicio genera y sincroniza la batalla lockstep; los errores de red se muestran localizados (dirección inválida, sala llena/iniciada/cerrada, conexión cerrada). En `browser-wasm` se informa de que no hay sockets de escucha. |
| **HUD de partida** | pp. 55, 58–60, 92–94 | `HudController.Skin.cs` | Barra superior limpia con retrato de héroe, solo los toggles aplicables en partida (**ayuda** y **silencio/audio**), **indicador de viento** con flecha, pausa/velocidad 1x/2x/4x y contadores de oro/madera/alimento/población/oleada. Las pantallas de campaña, opciones, wiki, idioma, registro y depuración ya no se mezclan en la barra superior: se accede al menú de pausa o a sus teclas (`F1`, `F2`, `F3`, `F12`) y los avisos de salida usan confirmación; **cambiar de misión a mitad de partida ya no tiene acceso rápido** (se quitó el botón «Campaña» de la pausa y la tecla `M`). Columna izquierda con héroes (nivel y salud) y contador de trabajadores ociosos. Los paneles flotantes ocupan **columnas separadas y responsivas sin solaparse**: objetivos y avisos en la columna izquierda (`x=56`, ancho 230–306), consejos de partida en la columna central superior entre objetivos y registro, y registro de eventos F12 en la columna derecha (ancho 300–430); las tres se recalculan al abrir/cerrar y se limitan al alto sobre la barra inferior, de modo que los consejos siguen visibles junto al registro sin pisarse. El panel de objetivos se oculta con su botón y deja una pestaña compacta recuperable conservando los avisos; la elección persiste (`ShowObjectivesHud`) y también se controla desde Opciones → Juego. Los consejos se activan/desactivan desde la propia tarjeta o Opciones → Juego (`ShowTutorialHints`). Barra inferior con **minimapa circular**, trapecio de cámara, seis botones de anillo (inicio de cámara, terreno, colores ejército/aliado-enemigo, chat, diplomacia y ocultar paneles), retrato y ficha de la selección, equipo/experiencia/cola, retratos de grupo con salud, **estrellas amarillas pixel-art encima de las unidades** (1–3 para veteranos, 1–6 para héroes) y **rejilla de órdenes 4×3** (estancias, formaciones, ataque-mover, parar, patrullar, habilidad/arma, entrenar/investigar/fabricar/mejorar/reentrenar, auto-saqueo, paginación). |
| **Chat y diplomacia en partida** | pp. 43, 65 | `HudController.Overlays.cs` | Chat superpuesto con canal Todos/Aliados, historial local, campo de texto por teclado (`Intro` envía, `Esc` cierra). Panel de diplomacia con destinatario cíclico, existencias del jugador y cantidades preparadas de oro/madera/comida (±50) que se transfieren mediante `TransferCommand` en la simulación. |
| **Diseñador de guerreros** | pp. 13, 62 | `HudController.Overlays.cs` | Panel inferior centrado con retrato, atributos, coste/tiempo, filas de equipo principal/secundaria/escudo con su icono único, stock de botín, venta x1/x5, Entrenar y Cancelar. Se reutiliza en **modo reentrenamiento** (`DesignerRetraining`) desde el botón Reentrenar del panel de selección: título y pista propios, coste total del grupo, Confirmar reentrenar y Cancelar. |
| **Ficha de edificio** | p. 63 | `HudController.Skin.cs` | Retrato, vida/construcción, trabajadores con pips amarillos de ocupación, mejora en curso, cola con cancelación, pistas contextuales y órdenes de entrenar/investigar/fabricar/mejorar; **puerta** con botón Abrir/Cerrar y estado visible; **torre de muralla** con guarnición actual/capacidad, alcance/daño y botón Liberar guarnición (las unidades se guían con clic derecho sobre la torre); banderín de punto de reunión dibujado en el mundo. |
| **Héroe y grupo** | pp. 59–61 | `HudController.cs` / `Skin.cs` | Retrato, nivel/experiencia, habilidades pendientes, retratos individuales del grupo con barras de vida, estrellas amarillas pequeñas de experiencia encima de las unidades (visibles siempre, sin depender de la barra de vida), y anillo/destello de selección. |
| **Pausa táctica** | pp. 59, 64 | `HudController.Overlays.cs` | Panel con Reanudar, Guardar partida, Cargar partida, Reiniciar escenario, Opciones, Wiki / Enciclopedia, Menú principal y Salir; aviso `F5` y último estado de guardado. Sin acceso rápido para cambiar de misión. |
| **Wiki / Enciclopedia** | referencia documental | `GameScreen.Wiki` (`HudController.Wiki.cs`) | 7 pestañas (Unidades, Edificios, Tecnologías, Equipo, Facciones, Misiones, Guía), lista desplazable, 193 fichas EN/ES/FR con retrato o icono único de equipo, estadísticas, requisitos, recompensas y texto con desplazamiento; teclado y ratón; acceso desde menú, pausa, HUD o F2. |
| **Ayuda, registro F12 y depuración** | pp. 9, 43 | `HudController.Overlays.cs` | Ayuda con controles y consejos, registro de eventos clicable con salto a posición en la columna derecha (ancho responsivo, sin solapar objetivos ni consejos) y panel de depuración. |
| **Fin de misión** | p. 64 (resultados) | `HudController.Overlays.cs` | Panel de victoria/derrota con motivo, tiempo, objetivos completados y botones Jugar de nuevo / Menú principal (`Intro` también reinicia). |

## 2. Fidelidad visual

- **Resolución adaptable:** el juego abre por defecto en **pantalla completa** (salvo que el perfil tenga `Windowed=true`, ajustable en Opciones → Vídeo → Modo de pantalla); la resolución guardada o `ALIS_RTS_RESOLUTION` (entre 1024×768, 1280×720, 1366×768, 1600×900, 1920×1080 y 2560×1440) se aplica en modo ventana. Las pantallas frontales usan un lienzo lógico 1280×720 centrado con bandas de letterbox en ventanas de otra relación de aspecto; la partida ocupa toda la ventana con HUD, cámara, mundo y puntero en coordenadas lógicas (escala UI aplicada); en macOS la ventana se limita y centra dentro del escritorio visible para que cambiar a una resolución mayor que la pantalla no deje controles fuera. El HUD usa paneles flotantes enmarcados (sin bandas opacas a todo lo ancho), minimapa circular con anillo ornamentado, rejilla de órdenes con marco griego y paneles de selección con ancho máximo en pantallas ultra-anchas; pausa/ayuda/diplomacia/resultados se ajustan al alto lógico disponible (incluida escala UI 1,3×). El panel de Vídeo muestra ventana real, framebuffer (HiDPI) y escala de render.
- **Paleta:** acero azul-gris `#2a333b`/`#677784`, piedra oscura `#0a0c0f`/`#191b1f`, bronce `#85693f`, oro `#e0b862`, pergamino `#e6dcc6`, rojo y verde de facción, selección verde brillante.
- **Marcos:** paneles con borde exterior oscuro, filo metálico superior, sombra inferior, remaches dorados y greca decorativa (`UiTheme.DrawPanel`, `DrawOrnament`).
- **Botones:** biselados con brillo superior, sombra inferior, estado activo ámbar y texto con sombra; botones de icono con celda oscura y marco de bronce/acero; campos de texto con cursor `_`.
- **Cursor contextual (solo acciones de ilotas en partida):** el juego oculta el puntero del sistema mediante `ICursorVisibilityPlatform`/`GraphicManager.SetCursorVisible` (macOS, Windows, Linux X11 y web) y dibuja su propio puntero (`HudController.Cursor.cs`). En **menús, opciones, wiki, pausa, overlays, botones del HUD, paleta de construcción y cualquier interacción con la UI** el cursor es siempre la flecha por defecto `ui_cursor_arrow.bmp`: `DrawCursor` ignora `Region.CursorIcon` y no cambia el puntero al pasar por encima. Durante la partida sólo cambia cuando hay **ilotas/trabajadores propios seleccionados** y el puntero está sobre el mundo para una acción suya: `axe` al talar, `hunt` al cazar, `build` al construir o señalar un yacimiento de oro, `repair` al reparar, `worker` al tripular máquinas, `embark` al embarcar, `move` al desplazarse y `build` durante la colocación de un edificio; las selecciones militares, los enemigos o el terreno sin ilotas mantienen la flecha. La paleta de construcciones de los ilotas conserva sus iconos únicos por edificio (`ui_i_b_<id>.bmp`) como arte de botón, sin afectar al cursor.
- **Iconos e ilustraciones:** **460 BMP propios** en `Assets/Sprites/UI/ui_*.bmp`: **244 iconos 32×32** con supermuestreo 4× (recursos, órdenes, estancias, sistema, `keys`, `faction`, `tech`, `guide`, `chat`, `diplomacy`, `home`, `map`, `color`, `panel_hide`, `panel_show`, `wind`, `network`, `profile`, `team`, `tips`, `axe`, `move`, `mount`, `embark`, **14 iconos únicos de tecnología** `tech_<id>`, **67 iconos de unidad** `unit_<id>` para entrenamiento con insignia de arma/escudo, **70 iconos únicos de edificio** `b_<id>` y **16 iconos únicos de equipo** `equip_<id>`), `ui_cursor_arrow.bmp` (puntero transparente con hotspot arriba-izquierda), **204 retratos 96×96** (137 base con fondo/rayos/marco metálico + 67 `ui_p_unit_<id>.bmp` con la carga de armas/escudos), 5 fondos (menú, campaña, 3 cargas), **3 estandartes de facción 280×500** (`ui_faction_lacedaemonian.bmp`, `ui_faction_egyptian.bmp`, `ui_faction_persian.bmp`) con medallón procedural, emblema, anillo de minimapa y `ui_light_glow.bmp` (halo de luces dinámicas). Los sprites se dibujan con `Image.LoadFromStream`, corregido para leer desde `pixelDataOffset`.
- **Iconos personalizados de mejoras, armas y unidades (2026-12-23):** cada tecnología tiene su icono propio (`ui_i_tech_<id>.bmp`, 14 únicos: forja de hachas, arco largo, coraza de bronce, logística, disciplina espartana, movilización, instrucción hoplita, tiro de precisión, combate a dos espadas, Aishma, cambio de espíritu, fuerza del Nilo, aliento de fuego y equilibrio mejorado), usado en la rejilla de investigación y en la wiki. Las 16 piezas de equipo (armas y escudos) conservan sus iconos `equip_<id>`, visibles al fabricar, en el diseñador, en la ficha de selección y en la wiki. Cada una de las 67 unidades tiene un **preview de entrenamiento** `ui_i_unit_<id>.bmp` (sprite de la unidad + insignias de su arma principal, secundaria y escudo) y un **retrato de carga** `ui_p_unit_<id>.bmp` 96×96 con la fila de iconos de su loadout; el diseñador muestra además los iconos del loadout activo sobre el retrato. La wiki usa primero el icono personalizado de cada entrada (unidad, edificio `b_<id>`, tecnología, equipo) y el detalle de unidad muestra el retrato de carga con sus armas.
- **Render:** `UiBatch` con capas de imagen (`BackgroundImage` e `Image`) y `UiRenderer` con shader y caché de texturas; `BitmapFontData` cubre **141 glifos** (acentos franceses, `œŒ`, apóstrofo `’` y `°`).
- **Mundo (pixel-art refinado):** unidades de 48×48 px (elefantes 64×64; arietes y naves pesadas 56×48) con contorno, sombreado, escudos con emblema de facción, armaduras/escudos/máscaras divinas y héroes con capa; edificios de 32/64/96/128 px con arquitectura griega, persa y egipcia detallada (columnas, azulejos, pilonos, esfinges, palmeras, fraguas, oasis, rediles, puertos); props y efectos redibujados. Anillo verde elíptico pulsante, destello de golpe, barras de vida con salud verde→amarillo→rojo, estrellas amarillas pixel-art de nivel/veteranía con sombra encima de las unidades, banderín rojo/dorado de reunión, sombras suaves y partículas procedurales.
- **Minimapa:** mapa circular con terreno opcional, niebla desconocida/explorada, nodos, edificios, unidades, colores por ejército o aliado/enemigo, pings de alertas, trapecio de cámara y botones de anillo.
- **Diálogos y estados:** `UiTheme.DrawPortrait` colorea salud (verde >60 %, ámbar >30 %, rojo), pips amarillos de trabajadores en edificios, selección de habilidad de héroe, tooltips con costes/requisitos y cola cancelable.

### 2.1 Mejoras de legibilidad y jerarquía (2026-12-21)

Revisión de todas las pantallas frente a las capturas de referencia del PDF (pp. 49–64) para que
ningún texto se salga de su panel ni se superponga con el marco, el friso griego, el HUD o los
avisos:

- **Cabecera segura:** todas las pantallas enmarcadas usan `DrawScreenTitle` (placa oscura con
  filete bronceada) en la banda superior libre por encima del friso; los pies de ayuda, estado y
  botones quedan por encima del friso inferior (`y <= 652` en el lienzo lógico 1280×720).
- **Texto que nunca desborda:** `UiTheme.FitText` recorta cualquier etiqueta con `...` según el
  ancho real del botón; `DrawButton` lo aplica a todos los botones (incluidos iconos) y
  `DrawTextInput` muestra la cola del campo para mantener visible el cursor. Las descripciones se
  envuelven con `Wrap` y las líneas largas de opciones, perfil, guardado, wiki y HUD usan
  `FitText` dentro de su celda.
- **Selector de facción:** tres estandartes centrados sobre el fondo de campaña con medallón,
  nombre y subtítulo en placa translúcida, resaltado de selección/hover y Volver al pie, sin
  solapes en 16:9 ni 4:3 y en EN/ES/FR.
- **Campaña y partida personalizada:** selector de campaña con estrellas por misión, panel de
  recompensas de campaña y desbloqueos, título/placa, subtítulo en la
  cabecera del panel de misiones, lista y relato dentro de sus paneles con barra de scroll
  interior, y botones Aceptar/Volver separados del friso. En Partida personalizada se reorganizó
  la tabla de jugadores, los controles de rivales/plazas y el resumen para que los textos largos
  (especialmente en francés) no se salgan de la tabla ni del pie; la vista previa táctica muestra
  la forma y el tamaño real del mapa a escala común (texturas de terreno, rejilla de chunks,
  reglas, espuma costera, barra de escala de 8 casillas, nodos de madera/oro/comida con iconos
  reales y bases con muralla/número coloreadas), actualizándose al cambiar de mapa o de rivales.
- **Opciones, carga/guardado y créditos:** pestañas y tarjetas sin solaparse con el friso;
  información de ventana/framebuffer con la nota de resolución en dos líneas dentro de su caja;
  ranuras de guardado con etiqueta y título separados; créditos centrados verticalmente en una
  tarjeta ajustada a su contenido con Volver justo debajo.
- **Multijugador y wiki:** título de sala dentro de la franja libre, tabla de sala con hasta 4
  plazas sin invadir los botones, chat con entrada y notas dentro del panel, y wiki con 19 filas
  visibles, 22 líneas de detalle y pie (ayuda + historial + Volver) sobre el friso inferior.
- **Diálogos de confirmación:** `RtsGame` mantiene una confirmación modal (`ConfirmDialogVisible`, `AskConfirmation`, `AcceptConfirmation`, `CancelConfirmation`) dibujada por `HudController.Confirm.cs` sobre cualquier pantalla; bloquea clics/teclado de fondo, pausa la simulación y exige Sí/Cancelar (o Intro/Esc) antes de salir del juego, abandonar la batalla, reiniciar escenario, cambiar de misión, cargar sobre una batalla en curso, sobrescribir/borrar una ranura, borrar un perfil, reiniciar progreso o abandonar una sala multijugador. El popup usa panel totalmente opaco (`InkSolid` alfa 255), scrim oscuro reforzado (`ModalScrim` alfa 230), título dorado, mensaje con sombra y botones opacos de alto contraste.
- **HUD de partida:** inspirado directamente en la captura del original: marcos de bronce/oro con
  greca (meandro griego), botones con remaches y bisel, panel de objetivos flotante con icono de
  pergamino, minimapa circular ornamentado con puntos cardinales, rejilla de órdenes 4×3 con marco
  de greca, tira de recursos enmarcada y paneles flotantes **opacos** con contraste alto para que
  el campo de batalla y las superposiciones no transparenten los textos.
  El panel de selección/información se limita a 780 px lógicos (con columna de grupo dinámica) para
  no estirarse en ultra-ancho; los títulos de retrato se centran y ajustan; las instrucciones de
  «sin selección» se muestran completas; la columna lateral de minimapa cabe con margen; el aviso
  tutorial se envuelve en dos líneas; y pausa, ayuda, diseñador, chat y diplomacia se colocan dentro
  del área jugable con alto dinámico sobre el HUD inferior sin taparlo.
- **Verificación visual:** capturas nativas de todas las pantallas en EN/ES/FR a 1280×720 y de
  partida/pausa/diseñador a 1024×768 y 1920×1080; prueba web en Chrome headless a 900×600,
  1920×1080 y 1280×720 a DPR 2× con selección de edificio, ayuda F1 y clics escalados. Suite del
  sample: **561/561** en `net8.0`/`net10.0` Debug y Release (incluye `UiTheme_FitText_ShouldTruncateToAvailableWidth`).

### 2.2 Pulido visual y tooltips opacos (2026-12-23)

- **Tooltips opacos y acotados:** `DrawTooltip` pinta un panel opaco (`#06080b` alfa 255) con borde
  dorado, sombra y relleno de 10 px; parte palabras largas, ajusta el ancho a 46 columnas y
  recoloca la caja (derecha/izquierda y arriba/abajo) para no salir del viewport. `InkSolid` usa
  alfa 255 en los paneles sólidos.
- **Título del menú principal:** emblema y título se dibujan dentro de una placa opaca con marco
  propio **bajo la franja superior** (`y = 74`), sin que la línea del menú los corte; los tres
  textos usan `FitText` y se mantienen en EN/ES/FR.
- **Solapes eliminados:** el acceso a trabajadores ociosos se mueve sobre el minimapa (ya no pisa
  la columna de iconos del anillo); el registro F12 se ancla a la derecha y se oculta el consejo
  tutorial mientras hay chat, diplomacia, registro, diseñador o confirmación; el panel de
  diplomacia deja libre la columna de objetivos/avisos; la lista de salas de Unirse limita a 5
  filas centradas en la selección; los textos de notas, descripciones, filas de lobby, perfil,
  guardado y Partida personalizada se ajustan con el ancho real en píxeles o `FitText` (incluida
  la pista de la tabla de jugadores y los nombres de mejora localizados en tooltips).

### 2.2.1 Paneles y popups opacos (2026-12-23)

- **Sin transparencia en menús superpuestos:** `UiTheme.Ink`, `InkSolid`, `Panel` y `PanelLight`
  pasan a alfa 255; `UiTheme.DrawPanel` pinta siempre el fondo opaco con sombra exterior y marco
  de bronce/oro, y `DrawButton`/`DrawIconCell` usan rellenos opacos (255) con estados hover/activo
  diferenciados por color y no por transparencia.
- **HUD y overlays legibles:** `PanelFill` y `PanelSolid` pasan a alfa 255; objetivos, avisos,
  tutorial, barra superior, cajas de recursos, ficha de selección, minimapa, tarjetas de héroe,
  paleta de construcción, registro de eventos, pausa, fin de misión, ayuda, diseñador, chat,
  diplomacia, wiki, perfiles, opciones, carga/guardado y partida personalizada usan fondos
  opacos. Los scrims modales se unifican en `ModalScrim` (alfa 230) para separar claramente el
  popup del campo de batalla o del menú subyacente; el texto de confirmación lleva sombra.
- **Pruebas:** `UiThemeAndHudTests` comprueba que `Ink`, `InkSolid`, `Panel` y `PanelLight` son
  opacos (alfa 255) y que el panel sólido se encola con ese relleno; `RtsGameStateTests` verifica
  al construir el diálogo de confirmación que existe el panel `InkSolid` opaco y el scrim oscuro
  a pantalla completa. Sin cambios en strings (1181 claves); la suite queda en **561** pruebas.

### 2.2.1.1 Cámara con márgenes seguros de HUD y campo de pruebas centrado (2026-12-23)

- **Sin zonas no jugables en los bordes:** `CameraRig.SetScreenMargins` y `Clamp` amplían el rango de paneo para que el borde superior del mapa pueda desplazarse hasta `340 px` por debajo del borde superior de la pantalla (barra superior, columna de héroes, objetivos/avisos, tutorial y registro F12) y el borde inferior hasta `192 px` por encima del borde (barra inferior más el botón flotante de holgazanes). `RtsGame` configura `TopPlayfieldInset=340` y `BottomPlayfieldInset=192` al crear/reajustar la cámara, de modo que cualquier casilla del mapa puede llevarse con paneo/zoom a una zona libre de HUD y ser seleccionada o usada.
- **Campo de pruebas:** el campamento de 29×23 casillas se desplaza desde `(2,2)` a `(8,8)` (margen de 8 casillas al borde superior/izquierdo y holguras amplias al resto), al igual que su dársena privada (`x=36..45`, `y=19..30`), carretera y decoración; `SkirmishBuilder` usa `TestingCampMinCol/Row=8`, límite exclusivo `37×31` y anclas de base a 8 casillas de todos los bordes (`BaseAnchors`). Los nodos de recursos del campo de pruebas y las anclas de escaramuza quedan reservados con al menos 6 casillas de margen, y `mission_testing_grounds.json` + los 63 chunks de `custom_testing_grounds` se regeneran con el nuevo layout.
- **Pruebas:** `TestingGroundsTests` verifica que edificios, unidades y nodos humanos quedan a ≥6 casillas de los bordes y las bases del modo completo a ≥4; `CameraRigTests.ShouldClampCenterWhenZoomedIn` comprueba que con márgenes `340/192` el borde superior llega a `y≥340` y el inferior a `y≤528`. Sin cambios de strings (1181) ni de recuento (561).

### 2.2.1.2 Formaciones por rangos, preview orientable y actitud para toda la selección (2026-12-23)

- **Orden lógico de selecciones mixtas:** `FormationLayouts` define `FormationRole` y clasifica por
  rango efectivo (arma/equipo actual): cuerpo a cuerpo y animales (incluidas monturas y bestias)
  ocupan la fila delantera; detrás quedan arqueros y unidades a distancia; después la artillería y
  las armas de asedio; y al final los ilotas/trabajadores. En Línea cada rango forma su propia banda
  de filas (máximo 8 por fila, con envoltura) y en Columna se ordena de delante a atrás.
- **Previsualización con clic derecho mantenido:** al pulsar el botón derecho sobre el suelo con
  unidades seleccionadas se guarda el punto de anclaje y se dibuja sobre el terreno un marcador por
  unidad destino, el centro de anclaje y una flecha de orientación. Mover el ratón mientras se
  mantiene pulsado gira la formación (vector desde el anclaje al puntero); al soltar se emite un
  único `MoveCommand` con `Facing`, de modo que la formación queda orientada hacia el combate y las
  unidades miran en esa dirección al llegar. `MoveCommand.Facing` viaja por `NetworkProtocol` para
  mantener el lockstep determinista. La previsualización se cancela al abrir overlays o al salir de
  partida.
- **Actitud de combate uniforme:** `IssueStance` deja de filtrar solo unidades militares y
  `HandleStance` resuelve también unidades inactivas seleccionadas; cambiar Agresiva/Defensiva/
  Mantener/Pasiva afecta por igual a todas las unidades propias seleccionadas. Los botones de
  actitud y formación de la rejilla de órdenes se marcan activos solo si toda la selección comparte
  el valor.
- **Pruebas:** `FormationTests` (orden por rangos en línea y columna, orientación explícita),
  `OrdersTests` (giro al llegar y roundtrip de guardado con `Facing`), `RtsGameStateTests`
  (previsualización/render/confirmación orientada y actitud aplicada a toda la selección) y
  `NetworkProtocolTests` (`MoveCommand.Facing`). Total **561**.

### 2.2.1.3 Plazas visibles y carga dinámica en portadores (2026-12-23)

- **Cuadraditos de plazas:** encima de cada vehículo, animal, nave o arma de asedio visible se
  dibuja una fila de cuadrados pequeños: uno por plaza de tripulación/pasajeros, en amarillo si está
  ocupada y en gris si está libre (`Unit.SlotCapacity`, `OccupiedSlots`, `FreeSlots`;
  `HudController.DrawUnitSlotPips`). La fila se mantiene aunque la unidad esté a vida completa y no
  seleccionada, y se centra sobre la barra de vida o sobre el sprite.
- **Efecto de la carga en el juego:** `SimWorld.GetUnitLoadSpeedMultiplier` reduce la velocidad de
  movimiento hasta un 18 % con la carga completa; `GetUnitLoadDamageMultiplier` añade hasta un 20 %
  de daño con pasajeros embarcados y `GetUnitLoadCooldownMultiplier` reduce hasta un 15 % el
  enfriamiento de ataque; la embestida suma un 25 % extra por carga de pasajeros.
- **Diferenciación visual:** `ViewSync` escala la velocidad de animación de los portadores
  (1,25× vacío → 0,75× lleno), su tamaño (hasta +6 %), aplica un tinte cálido progresivo, ensancha
  su sombra hasta un 12 % y espacia las huellas de marcha; los portadores sin plazas mantienen su
  comportamiento habitual.
- **Pruebas:** `TransportAndSiegeTests.LoadedCarriers_ShouldUseSlotOccupancyAndModifyLoadStats`
  (ocupación, modificadores y velocidad real en movimiento), `ViewSyncEventsTests` (animación,
  escala y sombra al montar) y `RtsGameStateTests.Hud_ShouldDrawOccupiedAndFreeSlotPipsAboveCarriers`
  (conteo y colores de pips). Total **561**.

### 2.2.1.4 Indicador de selección discreto y overlays ocultos bajo menús (2026-12-23)

- **Anillo de selección refinado:** el círculo verde plano y muy saturado se sustituye por un doble
  trazo de baja intensidad (`DrawUnitSelectionRing`: sombra oscura de 2,6 px y línea jade de 1,25 px
  con alfa 190), de menor radio y pulso más suave; los edificios seleccionados usan un contorno de
  1,5 px con sombra exterior y los enemigos mantienen un rojo apagado. El resaltado de impacto
  también reduce grosor y opacidad.
- **Menús que tapan el mundo:** `HudController.IsWorldOverlaySuppressed` omite por completo
  `DrawWorldOverlays` cuando están abiertos pausa, ayuda, confirmación, resultados, diseñador,
  menú de misiones o diplomacia; el scrim modal y el panel opaco quedan limpios, sin anillos,
  barras de vida, pips, marcadores de orden ni fantasmas de colocación asomando por debajo. El
  cursor vuelve a la flecha por defecto al estar suprimido el mundo.
- **Pruebas:** `RtsGameStateTests.PauseOverlay_ShouldHideWorldSelectionMarkersAndUseSubtleRing`
  comprueba el alfa reducido, la presencia de ambos trazos en juego y la ausencia total de líneas
  de selección con la pausa abierta. Total **561**.

### 2.2.2 Iconos de confirmación rediseñados (2026-12-23)

- **Sellos heráldicos coherentes:** `ok` (oro), `check` (verde) y `cross` (rojo) dejan de ser
  trazos con una línea interior fina que parecía un hilo/sombra y pasan a ser **medallones
  circulares** con aro dorado/bronce, campo oscuro, remaches y glifo central grueso con bisel y
  brillo. Encajan con la paleta piedra/bronce/oro/carmesí de `help`, `gold`, `lock` y los iconos
  de recurso, y se leen con claridad sobre botones, toggles de Opciones y diálogos de confirmación
  (`ConfirmDialog` usa `ok` y `back`; los toggles usan `check`/`cross`).
- **Pruebas:** `UiThemeAndHudTests.UiAssets_ShouldLoadCacheAndRejectMissingArt` comprueba que
  `ok`, `check` y `cross` cargan como imágenes 32×32 del pack. Sin cambios de strings (1181) ni
  de recuento (561).

### 2.3 Reentrenamiento pagado y temporizado (2026-12-23)

- **Equipo de solo lectura:** el panel de selección muestra principal, secundaria y escudo como
  filas informativas (sin cicladores `<` `>`); las unidades diseñables con el mismo tipo muestran
  un botón **Reentrenar** que abre el diseñador en modo reentrenamiento.
- **Diseñador de reentrenamiento:** título, pista, coste/tiempo agregado del grupo, stock de botín
  y estado vacío/insuficiente; al confirmar emite `RetrainUnitCommand` con el edificio propio que
  entrena la clase (cuartel para melee, campo de tiro para arqueros), cobra recursos y stock de
  forma atómica y bloquea las unidades en `UnitState.Retraining`.
- **HUD durante el reentrenamiento:** las unidades en training muestran barra de progreso en el
  mundo, ficha de estado con tiempo restante y rejilla de órdenes reducida; ignoran órdenes,
  permanecen atacables y, si mueren, no aplican el loadout.
- **Pruebas:** `RetrainingTests` (4), `UnitDesignerTests` (10), `EconomyTests`,
  `NetworkProtocolTests`, `RtsGameStateTests.Retraining_ShouldOpenDesignerQueuePaidOrderAndRenderProgress`;
  capturas Debug EN/ES/FR del diseñador de reentrenamiento y de la selección con botón Reentrenar.

## 2.4 Iconos y animaciones por equipo (2026-12-23)

- **Iconos únicos:** `generate_ui_assets.py` genera `ui_i_equip_<id>.bmp` (32×32) para las 16
  piezas de equipo con silueta y color propios (`UiAssets.EquipmentIcon`). Se dibujan en las filas
  de equipo del panel de selección (16 px), en el diseñador y el reentrenamiento (18 px junto al
  nombre y stock), en la rejilla del taller (`equip_<id>`) y en la lista/detalle de la wiki
  (`WikiCatalog` usa `equip_<id>` en lugar del icono genérico arma/escudo).
- **Armas y escudos animados:** `generate_animation_assets.py` exporta 16 hojas `e_<id>_sheet.bmp`
  (6×30, celdas 48×48) con clips propios por arma/escudo; las 14 unidades militares humanoides
  tienen la hoja de cuerpo sin arma/escudo horneados y `ViewSync` dibuja y sincroniza las capas
  `WeaponOverlay`/`ShieldOverlay` del loadout vivo (dirección, espejo, tinte de golpe y frame de
  ataque). Armaduras y herramientas de obreros/apoyo conservan su arte horneado.
- **Pruebas:** `EquipmentVisualTests` (5) verifica iconos 32×32 únicos de equipo, hojas 6×30 únicas, las 14
  unidades con overlay; capturas Debug revisadas de selección, diseñador de reentrenamiento EN/ES
  y wiki de equipo EN.

## 2.5 Puntero del sistema oculto y cursor reducido (2026-12-23)

- **Cursor del juego más pequeño:** los iconos contextuales se dibujan a 22 px (antes 30) con
  sombra de 1 px y el puntero por defecto `ui_cursor_arrow.bmp` a 20 px (antes 28), manteniendo el
  hotspot en la punta de la flecha. El dibujo se hace centrado en el puntero o con el hotspot
  superior izquierdo, sin tapar los iconos de equipo ni la rejilla de órdenes.
- **Sólo acciones de ilotas durante la partida (2026-12-23):** el puntero ignora por completo los
  iconos de región/hover de menús y UI; sólo cambia en el mundo de juego con ilotas/trabajadores
  propios seleccionados para sus acciones (talar, cazar, oro, construir, reparar, tripular,
  embarcar o mover). Sin ilotas seleccionados, con unidades militares o sobre cualquier botón,
  panel o menú siempre se dibuja la flecha por defecto.
- **Ratón del sistema oculto:** `RtsGame.OnUpdate` llama a `GraphicManager.SetCursorVisible(false)`
  en cada fotograma mientras la aplicación está activa (y lo restaura a `true` en `OnExit`). En
  macOS `MacNativePlatform` combina `CGDisplayHideCursor` con `NSCursor.hide`/`unhide`; en Windows
  `WinNativePlatform` usa el contador de `ShowCursor`, fija `SetCursor(NULL)` y responde a
  `WM_SETCURSOR` devolviendo 1 mientras el cursor está oculto, restableciendo la flecha estándar
  al mostrarlo. Web/Linux conservan sus implementaciones nativas existentes.
- **Pruebas y verificación:** compilación y suite del sample en `net8.0`/`net10.0` Debug y Release,
  AOT `osx-arm64` y `browser-wasm`; capturas Debug revisadas sin cursor del sistema superpuesto.

## 3. Navegación y automatización

- Inicio normal: `MainMenu` (salvo `ALIS_RTS_DEMO=1` o captura sin pantalla explícita, que entran directo a partida).
- Flujo: Menú → Un jugador → Selector de facción → Selector de campaña/misiones → OK → Carga → Partida; Menú → Partida personalizada → Iniciar → Carga → Partida; Menú → Multijugador → Crear/Unirse → Sala → Iniciar → Carga → Partida. Cambiar de misión a mitad de partida ya no tiene acceso rápido en la pausa ni con `M`; para salir de la batalla se usa Menú principal (con confirmación) y desde allí se elige otra misión.
- `Esc` en partida abre Pausa táctica; en pantallas frontales vuelve atrás; en el panel de jugadores cierra; en chat cierra el chat; en multijugador vuelve al navegador o al menú. En campos de texto (perfil, guardar, nombre de sala, chat) las teclas imprimibles editan el campo, `Intro` confirma/envía y `Esc` cancela.
- `L` cicla idioma EN→ES→FR y persiste; `N` silencia/activa todo; `F1`/`F3`/`F12` en partida; **`F2`** abre/cierra la wiki; **`F5`** guardado rápido; `1`–`6` y flechas seleccionan ranura en Guardar.
- Capturas automatizadas: `ALIS_RTS_SCREEN=main|profile|faction|campaign|campaign-missions|loading|custom|options|load|save|credits|multiplayer|mp-create|mp-join|mp-room|game|pause|designer|retrain-designer|wiki|chat|diplomacy|hidden|eventlog|help` (`faction`/`campaign`/`factions`/`missions` abren el selector de facción; `campaign-missions`/`campaign-select`/`mission-select` abren directamente el de misiones) con `ALIS_RTS_SHOT`, `ALIS_RTS_SHOT_FRAME`, `ALIS_RTS_LANG`, `ALIS_RTS_MISSION`, `ALIS_RTS_RESOLUTION=WxH`, `ALIS_RTS_OPTIONS_TAB=0..4`, `ALIS_RTS_WIKI_CAT=0..6`, `ALIS_RTS_WIKI_ENTRY=<índice>`, `ALIS_RTS_NO_AUDIO=1`, `ALIS_RTS_CAMERA=x,y[,zoom]`, `ALIS_RTS_SELECT_UNIT=<defId>`, `ALIS_RTS_SELECT_BUILDING=<defId>`, `ALIS_RTS_TRAILER=1`, `ALIS_RTS_RECORD=/ruta/raw.rgba`, `ALIS_RTS_RECORD_FRAMES=1800`, y para los spots de marketing `ALIS_RTS_CAPTURE=1` + `ALIS_RTS_TRAILER_SCENE=ui|city_sparta|city_persia|city_egypt|units_land|units_naval|battle_land|battle_naval` (ventana 1280×720, 30 fps, perfil temporal y HUD cinematográfico ocultable). Las 20 capturas están en `screenshoots/` y los **9 tráilers** (6 spots EN/ES + 3 originales) en `videos/`.
- Pruebas: `FrontEndCatalogTests`, `CampaignDialogueTests`, `WikiCatalogTests`, `ImageLoadingTests`, `UiBatchTests` (incluye `Transform`), `ProfileStoreTests`, `MultiProfileAndOptionsTests`, `SaveMetadataUiTests`, `LocalLobbyTests`, `NetworkProtocolTests`, `NetworkAddressTests`, `NetworkMultiplayerSessionTests`, `NetworkLockstepMatchTests`, `NetworkSessionRobustnessTests`, `NetworkSessionBranchTests`, `TextInputBufferTests`, `TransferResourcesTests`, `GameAudioTests`, `ParticlesAndShadowsTests` (sombras/agua), `ScreenLayoutTests`, `GraphicsOptionsTests`, `TextureQualityTests`, `ArtScaleTests`, `AnimationTests`, `MapLayoutTests`, `TestingGroundsTests`, `RtsGameStateTests` (navegación, opciones en partida, HUD compacto, confirmaciones, campo de pruebas Debug y reentrenamiento), `RetrainingTests`, `EquipmentVisualTests` y el resto (**561/561** en `net8.0` y `net10.0`). Módulos: Network **1151/1151**, Translator 180/180, Dialogue 151/151, Audio 693/693 y `WorldEffectsTests` 9/9; motor: `Alis.Test` 1010/1014, `Alis.Core.Ecs.Test` 3191/3191 y `Alis.Core.Graphic.Test` 1583/2196 (613 omitidas).

## 4. Órdenes de asedio, tripulación y transporte (2026-12-22)

- **Tripular máquinas:** con trabajadores seleccionados, el clic derecho sobre una máquina o arma
  estacionaria propia (catapulta, ariete, torre, escalas, ballesta, arco/escudo fijo, carro) emite
  `CrewCommand`; los trabajadores lejanos caminan hasta ella (`UnitOrder.Crew`) y se incorporan al
  llegar. Con la máquina seleccionada, la tarjeta de órdenes muestra `Tripular x/y` y asigna los
  trabajadores libres más cercanos; la ficha de selección indica tripulación y plazas.
- **Embarcar, montar y desembarcar:** con unidades terrestres seleccionadas, el clic derecho sobre
  una nave, torre de asedio, escalas o carro propios emite `EmbarkCommand`; sobre un animal,
  `MountCommand`. La tarjeta de órdenes de un transporte o montura con ocupantes ofrece
  `Desembarcar (n)` / `Desmontar (n)` (`DisembarkCommand`/`DismountCommand`).
- **Escalas de asalto:** cada escalera lleva un operario y dos plazas de ascenso; cruza murallas y
  permite desembarcar tropas al otro lado. Sin operario queda inerte y capturable.
- **Bases fortificadas:** las doce misiones y las bases de la IA en escaramuzas nacen con anillo de
  muralla de piedra, puerta y dos trampas frente al acceso sur; la puerta deja pasar al dueño y
  aliados y bloquea al resto. Las murallas de madera siguen siendo vulnerables al fuego. El
  jugador puede construir y reparar sus propias murallas, puertas, trampas y armas fijas.


## 5. Cinemáticas de campaña y misión (2026-12-22)

- **Cobertura:** las **12 misiones** tienen una cinemática de tres planos (`cinematics.json`),
  cada una con narración propia; los **3 prólogos de campaña** se anteponen al primer episodio de
  cada cadena (Termópilas, Persia, Egipto) y la **escaramuza** tiene una introducción de dos
  planos. En total 41 líneas traducidas y locutadas en inglés, español y francés.
- **Fotografía:** cada plano declara ancla inicial/final (`map_overview`, `player_hq`,
  `player_hero`, `player_army`, `enemy_hq`, `enemy_gate`, `enemy_wall`, `enemy_army`, `tile:x:y`),
  zoom inicial/final, duración, curva de aceleración y efecto atmosférico. `CinematicCamera`
  resuelve las anclas contra el mundo vivo (edificios, héroes, ejércitos y lados aliado/enemigo),
  interpola centro y zoom con suavizado, añade deriva de cámara y sacudida decreciente en planos
  de batalla/tormenta; la vista nunca sale del mapa gracias al recorte de `CameraRig`.
- **Lenguaje audiovisual:** barras superior/inferior, viñeta por bandas, tinte y partículas
  procedurales (lluvia/astillas/ascuas/polvo) según el efecto, tarjeta de título al abrir la
  secuencia, fundidos de entrada/salida entre planos, barra de progreso segmentada por planos,
  estandarte de facción, nombre del hablante y subtítulo con revelado progresivo.
- **Audio y accesibilidad:** cada línea reproduce su WAV localizado (`cine_<id>_<lang>.wav`) en el
  bus de voces; cambiar el idioma con `L` durante la cinemática actualiza subtítulo y repite la
  locución en el nuevo idioma. El texto completo de cada línea permanece en pantalla el tiempo
  suficiente para leerse.
- **Controles:** clic, `Intro` o `Espacio` avanzan al siguiente plano; `Esc`, clic derecho o el
  botón `Saltar` cierran la cinemática y entran en la batalla; al finalizar el último plano la
  batalla comienza automáticamente.
- **Pruebas y captura:** `CinematicTests` valida catálogo, 41 líneas en tres idiomas, recursos de
  audio, subtítulos, avance/omisión y anclas/interpolación de cámara; captura nativa de
  `loading` revisada en español con mapa en vivo, barras, título y subtítulo.
