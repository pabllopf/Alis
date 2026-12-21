# 12 — Interfaz fiel al original (clon visual en 2D)

> Fuente de referencia: `original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`,
> atlas de interfaz (pp. 49–65) e iconografía/HUD (pp. 90–96). Se reproduce la **esencia visual**
> (disposición, marcos de piedra y acero, botones biselados, dorado, retratos, rejilla de órdenes,
> minimapa circular, tipografía y flujo de pantallas) con **arte procedural propio** generado por
> `tools/generate_ui_assets.py`; no se copian píxeles, textos ni nombres ajenos. Las pantallas no
> fotografiadas en el PDF (opciones, carga, créditos, multijugador) siguen el mismo lenguaje visual
> y la descripción funcional documentada (pp. 62–65 y 105–108).

## 1. Inventario de pantallas

| Pantalla | Referencia PDF | Implementación | Contenido y acciones |
|---|---|---|---|
| **Menú principal** | p. 50 | `GameScreen.MainMenu` (`HudController.FrontEnd.cs`) | Fondo ilustrado (`ui_bg_main.bmp`), emblema y título localizado («Alis: Wars of the Aegean» / «Alis: Guerras del Egeo» / «Alis : Les Guerres de l’Égée»), perfil activo, barra lateral de botones (Un jugador, Partida personalizada, Multijugador, Perfil, Cargar partida, Opciones, **Wiki / Enciclopedia**, Créditos, Salir) y selector de idioma `EN / ES / FR`. |
| **Perfil** | p. 50 (ventana de perfiles) | `ProfilePanelVisible` | Panel superpuesto con nombre de perfil, progreso de campaña (misiones completadas), dificultad e idioma; reinicio de progreso y volver. |
| **Selector de campaña y misiones** | p. 51 | `GameScreen.CampaignSelect` | Fondo de templo oscuro (`ui_bg_campaign.bmp`), marco metálico exterior, título de campaña con flechas para cambiar entre Esparta/Persia/Egipto, lista «Select Mission» con episodio jugable seleccionado, vista previa ilustrada, relato con panel desplazable y flechas, selector «Select Difficulty» (IA Fácil/Normal/Difícil) y botones OK/Volver. |
| **Carga / introducción de misión** | pp. 52–54 | `GameScreen.Loading` | Ilustración a pantalla completa por facción (`ui_loading_thermopylae/persia/egypt.bmp`), panel de diálogo narrativo (`CampaignDialogue` sobre `Alis.Extension.Language.Dialogue`) con hablante y texto traducidos, opciones clicables (`Continuar`/`A las armas`/`Comenzar batalla` según idioma), título de misión, emblema, barra de progreso; clic/`Intro`/`Espacio` eligen opción y `Esc` omite el diálogo. |
| **Partida personalizada** | pp. 56–57 | `GameScreen.CustomGame` | Lista de los nueve mapas documentados (The Waterway, Thirst, Six Roads, The Oasis, The Archipelago, The Ancient Sign, Over the River, The Lake of War, The Eternal Enmity) con plazas, vista previa y descripción; tabla Jugador/Raza/Color/Equipo (filas interactivas), dificultad, Iniciar y Volver. |
| **Opciones** | pp. 64, 107 | `GameScreen.Options` | Pestañas Vídeo/Audio/Juego/Controles; calidad gráfica, brillo y velocidad de cámara aplicados; **Audio** con volumen general/música/ambiente/efectos/voces, silencio general y por categoría y botón «Probar audio»; dificultad, idioma, barras de vida siempre visibles; lista de controles; restaurar valores y volver. Persiste en el perfil JSON. |
| **Cargar partida** | pp. 64, 108 | `GameScreen.LoadGame` | Seis ranuras con Load/Delete (deshabilitadas mientras el guardado de partidas F5-01 no exista), nota informativa y Volver. |
| **Créditos** | pp. 50, 64 | `GameScreen.Credits` | Panel centrado con créditos propios, mención a la referencia documental y Volver. |
| **Multijugador (sala)** | pp. 50, 65 | `GameScreen.Multiplayer` | Disposición documentada de sala: lista de hasta seis jugadores, chat, Crear/Unirse (deshabilitados hasta post-1.0) y Volver. |
| **HUD de partida** | pp. 55, 58–60, 92–94 | `HudController.Skin.cs` | Barra superior con retrato de héroe, accesos rápidos (misiones, opciones, idioma, ayuda, depuración, registro, silencio de audio, **wiki**), controles de pausa/velocidad 1x/2x/4x y contadores de oro/madera/alimento/población/oleada. Columna izquierda con retratos de héroes y contador de ociosos. Objetivos y avisos con rombos de color y salto al evento. Barra inferior con **minimapa circular** enmarcado, retrato del seleccionado, panel de estadísticas/equipo/experiencia/cola, retratos de grupo y **rejilla de órdenes 4×3** con iconos propios, costes, tooltips, estados y paginación. |
| **Diseñador de guerreros** | pp. 13, 62 | `HudController.Overlays.cs` | Panel inferior centrado con retrato de la unidad, atributos, coste/tiempo, tres filas de equipo (principal/secundaria/escudo) con flechas, stock de botín y venta x1/x5, Entrenar y Cancelar. |
| **Ficha de edificio** | p. 63 | `HudController.Skin.cs` | Retrato del edificio, vida/construcción, trabajadores, mejora en curso, cola con cancelación, pistas contextuales y órdenes de entrenar/investigar/fabricar/mejorar en la rejilla. |
| **Héroe y grupo** | pp. 59–61 | `HudController.Skin.cs` | Retrato, nivel/experiencia, habilidad con recarga, elección de habilidades pendientes, retratos individuales del grupo con barras de vida y selección directa. |
| **Pausa táctica** | pp. 59, 64 | `HudController.Overlays.cs` | Superposición oscura con panel metálico: Reanudar, Opciones, Campaña, **Wiki / Enciclopedia**, Cargar partida, Menú principal y Salir. |
| **Wiki / Enciclopedia** | referencia documental (catálogo completo) | `GameScreen.Wiki` (`HudController.Wiki.cs`, `GenerateWiki`) | Pantalla completa con 7 pestañas (Unidades, Edificios, Tecnologías, Equipo, Facciones, Misiones, Guía), lista desplazable con miniaturas y contador, ficha con retrato 96×96 o icono, nombre/subtítulo, descripción, costes, estadísticas, habilidades, requisitos, recompensas y texto envuelto con desplazamiento. 184 entradas generadas desde los JSON y `strings-{en,es,fr}.json` en EN/ES/FR; teclado (flechas, RePág/AvPág, Inicio/Fin, F2/Esc), ratón (pestañas, filas, rueda, Volver) y acceso desde menú, pausa, HUD o F2. |
| **Ayuda, registro F12 y depuración** | pp. 9, 43 | `HudController.Overlays.cs` | Ayuda con controles y consejos, registro de eventos clicable con salto a posición y panel de depuración. |
| **Fin de misión** | p. 64 (resultados) | `HudController.Overlays.cs` | Panel de victoria/derrota con motivo, tiempo, objetivos completados y botones Jugar de nuevo / Menú principal (Intro también reinicia). |

## 2. Fidelidad visual

- **Paleta:** acero azul-gris `#2a333b`/`#677784`, piedra oscura `#0a0c0f`/`#191b1f`, bronce `#85693f`, oro `#e0b862`, pergamino `#e6dcc6`, rojo y verde de facción, selección verde brillante.
- **Marcos:** paneles con borde exterior oscuro, filo metálico superior, sombra inferior, remaches dorados y greca decorativa (`UiTheme.DrawPanel`, `DrawOrnament`, `DrawScreenFrame`).
- **Botones:** biselados con brillo superior, sombra inferior, estado activo ámbar y texto con sombra; botones de icono con celda oscura y marco de bronce/acero.
- **Iconos e ilustraciones:** 196 BMP propios en `Assets/Sprites/UI/ui_*.bmp`: 61 iconos 32×32 con supermuestreo 4× (recursos, órdenes, estancias, equipo, sistema, `keys`, `faction`, `tech`, `guide`), 128 retratos 96×96 con fondo/rayos/marco metálico, 5 fondos (menú, campaña, 3 cargas), emblema rediseñado y anillo de minimapa. Los sprites se dibujan con `Image.LoadFromStream`, corregido para leer desde `pixelDataOffset` (sin el desplazamiento de 5 px por fila).
- **Render:** el motor amplió `UiBatch` con capas de imagen (`BackgroundImage` e `Image`) y `UiRenderer` con shader y caché de texturas; las imágenes se dibujan antes de la geometría sólida (fondos) o entre líneas y texto (retratos/iconos). `BitmapFontData` amplía la fuente embebida a **141 glifos** (acentos franceses, `œŒ`, apóstrofo `’` y `°`) para que los textos EN/ES/FR no muestren `?`.
- **Selección en mundo:** anillo verde elíptico pulsante bajo unidades seleccionadas, destello de golpe sobre la unidad herida y barras de vida con opción «mostrar siempre». Las vistas del mundo usan hojas animadas propias (`14-animaciones.md`).

## 3. Navegación y automatización

- Inicio normal: `MainMenu` (salvo `ALIS_RTS_DEMO=1` o captura sin pantalla explícita, que entran directo a partida).
- Flujo: Menú → Un jugador → Campaña → OK → Carga → Partida; Menú → Partida personalizada → Iniciar → Carga → Partida; `M` o icono de misiones en partida abre la campaña y Volver regresa a la pausa.
- `Esc` en partida abre Pausa táctica; en pantallas frontales vuelve atrás (o sale desde el menú principal).
- `L` cicla el idioma inglés → español → francés en cualquier pantalla y persiste el perfil; `N` silencia/activa todo el audio; `F1`/`F3`/`F12` funcionan en partida; **F2** abre/cierra la wiki y `Esc` vuelve a la pantalla anterior (en partida deja la pausa abierta).
- Capturas automatizadas por pantalla: `ALIS_RTS_SCREEN=main|profile|campaign|loading|custom|options|load|credits|multiplayer|game|pause|designer|wiki` junto con `ALIS_RTS_SHOT`, `ALIS_RTS_SHOT_FRAME`, `ALIS_RTS_LANG`, `ALIS_RTS_MISSION`, `ALIS_RTS_OPTIONS_TAB`, `ALIS_RTS_WIKI_CAT=0..6`, `ALIS_RTS_WIKI_ENTRY=<índice>` y `ALIS_RTS_NO_AUDIO=1`. La interfaz está conectada al audio original descrito en `13-audio.md` (clics, confirmaciones, cancelaciones, pestañas, deslizadores y avisos).
- Pruebas: `FrontEndCatalogTests` (campañas, mapas, dificultad), `CampaignDialogueTests` (diálogos trilingües, opciones y `NextDialogId`), `WikiCatalogTests` (cobertura de las 184 entradas, textos EN/ES/FR, iconos/retratos y resolución de objetivos/IA), `ImageLoadingTests` (offset de píxeles BMP y carga de iconos), `UiBatchTests` (comandos de imagen y glifos franceses), `ProfileStoreTests`, `GameAudioTests`, `ParticlesAndShadowsTests` (partículas/sombras), `AnimationTests` y el resto de la suite (**259/259** en `net8.0` y `net10.0`).
