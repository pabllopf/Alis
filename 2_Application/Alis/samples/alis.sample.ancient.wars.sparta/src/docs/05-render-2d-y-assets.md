# 05 — Render 2D y assets

El juego es **2D cenital ortográfico sobre rejilla de tiles**. Todo lo visible son sprites
(`Transform + Sprite` del ECS de Alis) más el overlay inmediato `UiBatch`. No hay modelos, altura
ni iluminación 3D.

<p align="center"><img src="screenshoots/05_custom_game_preview.png" alt="Vista previa táctica del mapa con terreno, recursos y bases." width="760"><br><sub>Vista previa táctica del mapa con terreno, recursos y bases.</sub></p>


<p align="center"><img src="screenshoots/15_gameplay_hero_battle.png" alt="Héroe y tropas en combate con animaciones procedurales." width="760"><br><sub>Héroe y tropas en combate con animaciones procedurales.</sub></p>


## 1. Sistema de coordenadas y cámara

| Concepto | Valor |
|---|---|
| Unidad de simulación | 1 tile = 1 unidad de mundo. Origen arriba-izquierda, **Y hacia abajo** (como la rejilla). |
| Mundo del motor | X igual; **Y invertida**: `engineY = MapHeight − simY`. |
| Arte | 32 px por tile de terreno. Unidades de 48×48 px (pies a media tile; elefantes 64×64, arietes 64×48, carros 72×56, naves pesadas 56×48); edificios de 32/64/96/128 px según huella. Escala base 1.0 y 1,18× para caballos/camellos/corceles (`ViewSync.UnitBaseVisualScale`). |
| Cámara | Centro `(CenterX, CenterY)` en coordenadas de simulación y `Zoom ∈ [0,6 … 2,6]` (defecto 1,25; la misión arranca a 1,6 sobre la Acrópolis). |
| Píxeles por tile | `32 × Zoom` lógicos. A zoom 1 el arte se ve 1:1; a 2 se ve al doble. |
| Vista visible | `ViewportWidth / (32·Zoom)` × `ViewportHeight / (32·Zoom)` tiles. A 1280×720 y zoom 1,25 → 32 × 18 tiles. |
| `Camera.Resolution` | `(ViewportWidth / Zoom, ViewportHeight / Zoom)`; el motor dibuja `32 px` de arte como `32·Zoom` px lógicos. |
| Zoom anclado | `ZoomAt(sx, sy, delta)`: el punto de simulación bajo el cursor no se mueve. |
| Límites | Si la vista es menor que el mapa, el centro se limita a `[halfW, MapW−halfW]`; si es mayor, se centra. |
| Paneo | WASD/flechas (15/Zoom tiles/s), arrastre con botón central (delta del puntero / píxeles por tile), clic/arrastre en minimapa. |

Conversiones (`CameraRig`): `ScreenToSim(sx, sy) = centro + (sx − vw/2, sy − vh/2) / (32·Zoom)`;
`SimToScreen` es la inversa.

## 2. Capas y orden de dibujado

El motor ordena los sprites por `Sprite.Depth` ascendente con orden estable (menor profundidad se dibuja
antes). Convención actual:

| Capa | `Depth` | Ejemplos |
|---|---|---|
| Terreno | `-100000 + índice` | 748 chunks de 8×8 tiles (256×256 px) |
| Cadáveres | `int(y·100) − 3` | `p_corpse.bmp` |
| Escombros | `int(y·100) − 4` | `p_rubble.bmp` |
| Nodos y props | `int((fila+0,98)·100)` | `p_tree.bmp`, `p_gold.bmp` |
| Unidades | `int(simY·100)` | sprites `u_*.bmp` |
| Edificios | `int((fila + alto)·100) − 1` | sprite de obra o `b_<id>.bmp` |
| Proyectiles | `60000` | `p_arrow.bmp` |
| Overlay UI (barras, selección, caja, fantasma, HUD, tooltips) | encima de todo | `UiBatch` tras la escena |

Regla de Y-sort: una unidad por debajo (mayor `simY`) se dibuja después (encima) que una que
esté por encima; los edificios usan su borde inferior para que una unidad en su lado cercano lo
tape y una en el lado lejano quede detrás. El overlay dibuja las barras de vida/obra y los anillos
de selección, de modo que no hace falta duplicar sprites para el feedback.

## 3. Mapa, terreno y props

- **Formato de mapa:** `MissionDef.Map` = `width`, `height`, `tileSize` (32), `chunkSize` (8) y
  `tiles` (una cadena por fila). Símbolos: `.` hierba, `,` tierra/arena (camino), `f` suelo de
  bosque, `#` roca (bloquea), `~` agua (bloquea salvo barcos en Fase 4). Cada mapa tiene su propio
  `mapId` y tamaño (40×32, 48×32, 48×40, 56×40 o 72×56 para el campo de pruebas solo Debug; la
  misión inicial es 56×40).
- **Chunks y decoración por mapa:** `tools/map_layouts.py` define los **25 layouts únicos**
  (12 campaña + 9 personalizados + 3 especiales + 1 campo de pruebas solo Debug) y los nodos
  deterministas; `generate_assets.py` (`mountain_pass`, `persian_heartlands`, `nile_valley`) y
  `generate_campaigns.py` (otras 21 misiones/plantillas + la de pruebas Debug) escriben los JSON.
  `tools/generate_terrain_assets.py` recorre las misiones y
  genera `chunk_{mapId}_r{fila}_c{col}.bmp` (**748 chunks**; 20–35 por mapa y 63 para el campo de
  pruebas): pinta cada tile con ruido continuo de 2 px y paleta suave (hierba, tierra/arena,
  bosque y roca), añade autotiles por máscara de 8 vecinos con esquinas redondeadas y bordes
  tramados entre suelos, playa húmeda y orillas con espuma/agua somera (conservando el oleaje del
  mar profundo), acantilados con estratos, sombra proyectada y pedruscos, y coloca **12
  decoraciones procedurales temáticas** por mapa
  (columnas, escudos, estandartes de facción, braseros, mosaicos, obeliscos, palmeras, altares,
  ánforas, armas, huesos, pecios, juncos, conchas o flores) evitando bases, unidades, nodos y
  anclas de escaramuza; el campo de pruebas reserva su explanada de 29×23 casillas desde `(8,8)` (a 8 casillas del borde) con dársena en `x=36..45`, `y=19..30`, sin decoración en el campamento ni en los márgenes de borde.
  Los chunks obsoletos se eliminan automáticamente. Cada chunk mide 8×8 tiles (256×256 BMP
  indexado de 8 bits, paleta ≤256 colores, ~65 KB) y los
  bordes parciales de mapas que no son múltiplo de 8 quedan transparentes fuera del mapa; el
  `mapId` viaja en el JSON de misión y `ViewSync` usa `ceil(width/chunk)` × `ceil(height/chunk)`.
- **Streaming de terreno para mapas grandes:** aunque los `MissionDef.Map` pueden declarar
  rejillas arbitrariamente grandes (el generador produce los chunks necesarios), `ViewSync` solo
  instancia los chunks 8×8 dentro del rectángulo visible de `CameraRig` más 1 chunk de margen.
  Al salir de cámara el sprite se elimina y la textura permanece en una caché acotada
  (`MaxInactiveTerrainTextures`, 48 por defecto) hasta liberarse con
  `TextureUploader.ReleaseSpriteTexture`; las superposiciones animadas de costa y las vistas de
  unidades/edificios/nodos/cadáveres/escombros se transmiten con el mismo rectángulo. La simulación no se trocea:
  toda la lógica del mapa sigue activa y solo cambia qué se dibuja/actualiza.
- **Props y nodos:** árbol (`p_tree.bmp`), yacimiento de oro (`p_gold.bmp`), obra en construcción
  (`p_construction.bmp`, 64×64 estirado a la huella), escombros (`p_rubble.bmp`), cadáver
  (`p_corpse.bmp`), flecha (`p_arrow.bmp`).
- **Cómo pintar un mapa nuevo:** añadir una función de layout en `tools/map_layouts.py` (o reutilizar
  una existente), darle entrada en `LAYOUTS`, generar el JSON de misión con `generate_assets.py` /
  `generate_campaigns.py` y ejecutar `generate_terrain_assets.py`; las anclas de escaramuza y las
  zonas de base se reservan para que los nodos y la decoración no bloqueen la partida. Alternativa
  futura: editor de mapas 2D.
- **Agua y barcos (Fase 4):** el agua ya es un tile; para naval se necesitará un `MapGrid` con
  transitabilidad por dominio (tierra/agua) y sprites de barco con Y-sort sobre el agua.
- **Animación de agua:** las celdas de agua en costa reciben un overlay animado (`p_water_sheet.bmp`,
  4 frames de ondas/brillos); los chunks de terreno siguen estáticos (se descartan frames por chunk
  por coste).

## 4. Unidades y edificios

### 4.1 Estado actual

- **Unidades:** sprites pixel-art de 48×48 px (`u_<id>.bmp`, pies a y=40 para conservar el anclaje
  de media tile; elefantes y elefantes de guerra 64×64; arietes 64×48; carros de batalla 72×56;
  naves pesadas 56×48; pantera 48×48). Cada unidad usa una hoja **6×30** (`u_<id>_sheet.bmp`) con celdas del tamaño exacto de su
  sprite base: 6 clips (`idle`, `walk`, `attack`, `work`, `death`, `cast`) × 5 vistas canónicas
  (sur, sureste, este, noreste y norte). `ViewSync` calcula la dirección de 8 rumbos con
  `AnimationLibrary.UnitDirection(facing)`, selecciona la fila canónica y espeja horizontalmente
  (`scale.X = -1`) las vistas suroeste/oeste/noroeste. Las vistas laterales/diagonales comprimen la
  silueta, inclinan la parte superior hacia el rumbo y añaden luz de borde; la vista norte superpone
  capa/espalda y yelmo trasero; al girar se conserva el frame con `ReplaceClip`.
- **Edificios:** sprite `b_<id>.bmp` del tamaño exacto de su huella (1×1 → 32×32; 2×2 → 64×64;
  3×3 → 96×96; 4×4 → 128×128) centrado en la huella. La hoja **4×8** añade 4 fachadas 2,5D por
  clip `idle`/`active`: frente, espejo, oblicua comprimida y espejo oblicuo, con sombreado
  volumétrico superior-izquierdo e iluminación lateral; `ViewSync.BuildingFacadeDirection` elige una
  fachada determinista por celda. Mientras está en obra se muestra `p_construction.bmp` (64×64)
  escalado a la huella (escala `0,5·w × 0,5·h`); al completarse se sustituye el componente `Sprite`
  por la hoja del edificio y se restaura la escala 1:1. Los destruidos dejan escombros
  (`p_rubble.bmp`) y desaparecen.
- **Proyectiles:** `p_arrow.bmp` (16×6 px) rota hacia su dirección de vuelo y avanza en línea recta
  durante 0,08–0,45 s; las flechas llevan plumas, astil y punta metálica.
- **Colores por bando:** cada facción tiene su propio BMP y paleta (Lacedemonios rojo/bronce/oro;
  Persas azul/oro; Egipcios crema/oro/azul) con emblemas pintados en escudos, estandartes y
  estandartes de edificio; el contraste global se aplica por shader.

### 4.2 Objetivo 2D (Fase 4–5)

- **Direcciones:** implementadas **8 direcciones** para todas las unidades mediante 5 vistas
  canónicas renderizadas (S, SE, E, NE, N) y espejo de las occidentales (SO, O, NO), con
  iluminación de borde y espalda para la vista norte. La rotación de sprites sigue disponible para
  proyectiles y efectos. Los edificios usan 4 fachadas 2,5D (espejo/oblicuidad/volumen) para
  acompañar la lectura tridimensional sin pasar a un motor 3D.
- **Animaciones por frames:** implementadas en F4-81 y ampliadas a dirección mediante hojas y UV de
  `Sprite` (`docs/14-animaciones.md`): unidades 6×30, edificios 4×8, obra, props, agua, flecha y
  efectos `fx_world.bmp` 4×24 redibujados. Los sprites BMP sueltos se usan además para retratos de
  UI, escombros y cadáveres; el tinte por shader ya está integrado.
- **Silueta y legibilidad:** cada clase se lee por silueta y paleta (pelta/escudo redondo con
  emblema, lanza larga, arco recurvo, cresta del héroe, máscaras de Horus/Anubis/Bastet, cetros con
  gema, elefantes con torre de guerra, naves con ram de bronce y velas de facción). Tamaño mínimo
  de unidad 48×48 px; carros 72×56, elefantes 64×64, arietes 64×48, naves pesadas 56×48 y los
  edificios principales ocupan 4×4 tiles.
- **Efectos visuales 2D:** destellos de golpe (rectángulo/estrella breve sobre el objetivo), arcos
  de ataque cuerpo a cuerpo (sprite o línea en overlay), números de daño opcionales, aura del
  flautista (círculo tenue en overlay), círculo de Arenga, humo de obra, polvo al caminar, sangre
  estilizada o chispas al morir, salpicaduras de agua, olas en la orilla, trayectoria parabólica de
  piedras de catapulta (`offsetY = −h·4t(1−t)`), flechas de fuego, nubes de veneno (círculo verde),
  destello de curación. Todo con `UiBatch` (rects/líneas) o sprites temporales de `ViewSync`.
- **Retratos 2D:** imágenes de 96×96 px (`ui_p_*.bmp`) con fondo, rayos, sombra y marco metálico
  para el panel de selección, grupo, diseñador, HUD y wiki (un retrato por unidad/héroe/edificio).
  El panel de selección y la ficha ya los muestran en v1.0.
- **Iconos de comandos, mejoras, unidades y edificios:** **244 iconos 32×32** (`ui_i_*.bmp`)
  redibujados con supermuestreo 4× y contorno/sombra para recursos, órdenes, estancias,
  formaciones, sistema y wiki; incluye `axe`, `move`, `mount` y `embark` para el cursor
  contextual, `ui_cursor_arrow.bmp`, **14 iconos únicos de tecnología** (`ui_i_tech_<id>.bmp`)
  para la rejilla de investigación y la wiki, **67 previews de entrenamiento** (`ui_i_unit_<id>.bmp`)
  con la unidad y las insignias de sus armas/escudo, **70 iconos únicos de edificio**
  (`ui_i_b_<id>.bmp`) generados desde cada sprite de construcción y **16 iconos únicos de equipo**
  (`ui_i_equip_<id>.bmp`) con silueta propia por arma/escudo (lanza corta/larga/pesada, espada,
  espadas dobles, hacha, arcos, escudos, ariete, piedra, espolón, colmillos, ballesta, puños).
  Además se generan **67 retratos de carga** `ui_p_unit_<id>.bmp` 96×96 con la fila de iconos del
  armamento; el entrenamiento, diseñador, taller, selección y wiki los usan para identificar cada
  unidad de un vistazo. Los iconos de confirmación `ok`/`check`/`cross` se rediseñan como sellos
  circulares con aro dorado, campo oscuro y glifo biselado para eliminar el aspecto de hilo/sombra
  y alinearlos con los medallones del juego. `UiTheme.DrawIconCell` conserva la relación cuadrada
  de los iconos.

### 4.3 Estado del arte de juego v1.0

| Categoría | Estado |
|---|---|
| Unidades | ✅ **67/67** con arte pixel-art propio: infantería y obreros de las 3 facciones, héroes, sacerdotes/máscaras egipcias, ariete, pantera, caballos, camellos, elefantes, carros, máquinas de asedio, armas estacionarias y 9 clases de barco. |
| Edificios | ✅ **70/70** con arquitectura distinta por facción y tipo: centros 4×4 (Acrópolis/Palacio, Tachara, Casa/Palacio del Faraón), 3×3 militares/talleres/puertos/establos, 2×2 granjas/rediles/oasis/templos/forjas, 1×1 minas/murallas/puertas/torres de muralla/trampas/obelisco. |
| Props y efectos | ✅ árbol 48×56, oro/caza 48×40, obra 64×64, **6 especies de fauna** 64×48 con hoja 4×1 (`p_animal_*`, `tools/animal_art.py`), escombros, cadáver, flecha 16×6 y atlas `fx_world.bmp` 4×24 redibujado con la nueva paleta. |
| Retratos e iconos | ✅ **460 BMP** de UI: 244 iconos 32×32, `ui_cursor_arrow.bmp` para el puntero contextual, 204 retratos 96×96 generados desde los nuevos sprites (ajuste 72 px), 3 estandartes de facción 280×500, fondos/carga actualizados y `ui_light_glow.bmp`. |
| Animaciones | ✅ **165 hojas** de animación con celdas adaptadas al sprite (48/56/64 px) y efectos de vida en edificios. |

> **Recursos extra presentes:** `src/Assets/Sprites/` contiene carpetas de otro estilo/juego
> (`UI/`, `Enemys/`, `Town/`, `Dungeons/`, `Items/`, `NPCs/`, `Pets/`, `Places/`, `Players/`,
> `Projectiles/`, `Company/`, `Lights/`, ~580 BMP) y `src/Assets/Sounds/{Effect,Extra,MainMenu,PauseMenu}`.
> No están referenciados por código ni datos. Antes de la Fase 4 hay que decidir si se reutilizan
> como base de UI/iconos/efectos (revisando estilo y licencia) o se retiran del sample. Quedan
> listados en la tabla de riesgos y decisión D-07.

## 5. HUD 2D y pantallas

- **Sistema:** `UiBatch` con coordenadas en píxeles lógicos, origen arriba-izquierda. Primitivas:
  `Rect`, `Panel(fill+borde)`, `Outline`, `Line`, `Text` (fuente bitmap 6 px de avance por
  carácter, altura 13/14 px, escalas enteras, alineación izquierda/centro/derecha, sombra,
  multilínea). Paleta: paneles azul-gris oscuro, borde bronce, dorado para títulos/énfasis, texto
  crema, verde/ámbar/rojo para estados, rojo lacedemonio y azul persa para bando.
- **Layout actual (1280×720):** barra superior 32 px; panel de objetivos (304 px de ancho) arriba a
  la izquierda; notificaciones (286 px) arriba a la derecha; barra inferior 152 px con minimapa
  (132 px), panel de selección (hasta ~834 px) y tarjeta de comandos (282 px); overlays modales
  (ayuda, depuración, pausa, fin de misión).
- **Regiones clicables:** cada botón/panel registra rect + callback + tooltip durante `Build`; el
  clic se resuelve en el `OnUpdate` siguiente (regiones del último frame construido).
- **Pantallas pendientes:** título con fondo, selección de campaña/misión (mapa de progreso),
  configuración de escaramuza, carga, opciones (audio, vídeo, teclas), pausa con menú, resultados
  con estadísticas, ayuda por pestañas. Todas se construirán con el mismo `UiBatch` (o una capa
  `Screen` que lo use) sin tocar GL.
- **Internacionalización:** hecha en F4-66 y ampliada a tres idiomas. Los textos de UI, avisos,
  ayuda, tooltips y wiki están en `Assets/Data/strings-{en,es,fr}.json` (1181 claves idénticas en los
  tres) y se resuelven con `Loc.T(clave, args)` sobre el módulo
  `Alis.Extension.Language.Translator` (`JsonTranslationProvider` + `TranslationManager`); los
  textos de datos y misión son `LocalizedText` (`{ "en": …, "es": …, "fr": … }`) o
  `LocalizedText.FromKey(clave)` para misiones, mapas, escaramuza y código. Inglés por defecto y
  reserva; cambio en caliente con botones `EN`/`ES`/`FR`, tecla `L` (ciclo) o variable
  `ALIS_RTS_LANG`; el idioma se persiste en el perfil. Los diálogos narrativos usan
  `Alis.Extension.Language.Dialogue` y `campaign_dialogues.json`.

## 6. Niebla de guerra 2D (Fase 4)

- **Simulación:** `VisibilityGrid` por jugador (matriz `width×height` de bytes con
  `Unknown/Explored/Visible`). Cada tick (o cada 6 ticks) se limpia lo visible y se marcan discos
  de radio `sight` para unidades y edificios del jugador. Salida: `byte[,]` consultable por
  `SimWorld` (adquisición de objetivos) y por la presentación.
- **Render del mundo:** opción A: rectángulos negros (alpha 230) y grises (alpha 130) por celda en
  `UiBatch` solo en las celdas visibles en pantalla (coste bajo con recorte a la vista); opción B:
  sprite negro por chunk regenerado. La opción A no requiere assets ni cambios de motor.
  Alternativa: textura de máscara generada en CPU (`Image.FromRgba`) y un shader 2D que multiplique
  → más eficiente, requiere extensión de motor.
- **Visibilidad de entidades:** `ViewSync` oculta (borra o desactiva) las vistas de unidades y
  edificios enemigos en celdas no visibles; las estructuras en zona explorada se muestran
  atenuadas/recuerdo. Minimapa: terreno no explorado en negro; enemigos solo en zonas visibles.
- **Unidades que atraviesan la niebla:** Misterios, Sanadores con halcón, etc., amplían visión;
  edificios como el Oráculo/atalaya podrían aportar visión extra.

## 7. Pipeline de assets

- **Formato:** BMP sin comprimir de 32 bits (BGRA con canal alfa, filas de abajo arriba). El motor
  (`Image.LoadFromStream`) admite BMP 24/32 bits, RLE8/RLE4 y paleta. Los sprites actuales se
  generan como BMP 32bpp estándar. **Corrección v1.0:** el decodificador hace `Seek(pixelDataOffset)`
  antes de leer píxeles (antes leía 20 bytes de cabecera como si fueran píxeles y desplazaba cada
  fila 5 px a la derecha, con el trozo cortado reapareciendo a la izquierda en sprites, iconos,
  retratos y chunks); cubierto por `ImageLoadingTests.LoadShouldNotShiftRowsWhenHeaderHasExtraBytes`
  y `ImagePixelOffsetTests.Load_ShouldReadPixelsStartingAtDeclaredOffset`.
- **Carga:** los archivos de `Assets/` se empaquetan en `obj/assets.pack` al compilar y se embeben;
  `Sprite` carga la textura perezosamente la primera vez que se dibuja (`Image.LoadImageFromResources`).
  Se identifican por nombre de archivo (`u_hoplite.bmp`, `b_tachara.bmp`…), sin rutas.
- **Convenciones de nombre:** `chunk_{mapId}_r<fila>_c<col>.bmp` (terreno), `b_<defId>.bmp` (edificios),
  `u_<defId>.bmp` (unidades), `p_<nombre>.bmp` (props/efectos: `p_tree`, `p_gold`, `p_construction`,
  `p_rubble`, `p_corpse`, `p_arrow`). Los nuevos assets deben seguir `<prefijo>_<id>.bmp` y ser
  referenciados desde datos (campo `sprite` de `UnitDef`, convención `b_<id>` para edificios).
- **Generador `tools/generate_animation_assets.py`:** importa la paleta, las utilidades de
  `generate_assets.py` y el renderizador `tools/game_art.py`; genera de forma determinista las
  **165 hojas de animación (~185 MB en BMP antes de comprimir en `assets.pack`)**:
  67 de unidades (6×30 con 5 vistas canónicas/espejo a 8 direcciones, celdas de 48×48, ariete
  64×48, carros 72×56, elefantes 64×64, naves 48/56×48), 16 de overlay de equipo `e_*_sheet.bmp` (6×30 de
  48×48, armas/escudos), 70 de edificios: 58 estándar 4×8 (4 fachadas 2,5D) y 12 hojas de
  fortificación 4×32 (16 máscaras de vecinos × 2 estados) con celdas 32×32, `p_construction_sheet`
  (64×64) y props/agua/flecha
  (`p_tree` 48×56, `p_gold` 48×40, `p_water`/`p_arrow`, 4×1), **6 BMP + 6 hojas 4×1 de fauna**
  (`p_animal_<especie>.bmp` / `p_animal_<especie>_sheet.bmp`, 64×48, `tools/animal_art.py`) más el
  atlas redibujado `Assets/Sprites/fx/fx_world.bmp` (24 filas × 4 frames de 32×32).
- **Generadores `tools/map_layouts.py`, `generate_assets.py`, `generate_campaigns.py` y
  `generate_terrain_assets.py`:** Python 3 sin dependencias. `map_layouts.py` contiene los 25
  layouts únicos, zonas seguras de bases y colocación determinista de nodos; `generate_assets.py`
  conserva la mini-librería RGBA (`Img`: rect, disc, ellipse, line, poly, save_bmp), las 3
  misiones iniciales (`thermopylae`, `persia`, `egypt`) y delega el arte en `game_art.py` y
  `animal_art.py` (**67 unidades**, **70 edificios**, **7 props** base y **6 especies de fauna**);
  `generate_campaigns.py` genera las otras
  9 misiones de campaña, 9 plantillas personalizadas, 3 especiales y la plantilla de pruebas solo
  Debug (`mission_testing_grounds.json`); `generate_terrain_assets.py`
  pinta los **748 chunks** con autotiles de terreno, iluminación de rocas y decoración temática;
  `generate_trailer_music.py`, `render_trailer_overlays.swift` y `generate_trailers.py`
  producen la banda sonora original, los rótulos y los 6 spots promocionales EN/ES.
  Todos son deterministas
  (semillas fijas) y reproducen los nombres ingleses de assets, ids y datos. Al añadir arte
  procedural, ampliar el script correspondiente y sus pruebas.
- **Fuentes:** el HUD usa el `BitmapFont` embebido en el motor (glifos 7×13, **141 caracteres**:
  ASCII, acentos españoles y franceses, `ñÑ¿¡`, ligaduras `œŒ`, apóstrofo tipográfico `’` y `°`);
  `BitmapFontData` se amplió para que el francés se dibuje sin signos de sustitución. El archivo
  `Assets/font/mono.bmp` heredado del motor ya no lo usa el juego (se puede mantener por
  compatibilidad o retirar).
- **Audio:** **289 WAV originales (~68 MB) en `Assets/Audio/{Music,Ambience,Sfx,Voice}`**
  (166 del catálogo base + 123 narraciones de cinemática EN/ES/FR en `Voice/Cinematics`, 24 kHz),
  con voces neuronales `edge-tts` en estas últimas,
  generados por `tools/generate_audio_assets.py` (WAV PCM 16 bits 22.050 Hz; estéreo para música y
  ambientes, mono para SFX/voces) y cargados vía `AssetRegistry` por `Alis.Core.Audio`. El juego
  usa `Game/Audio/GameAudio.cs` + `AudioCatalog.cs`; los WAV heredados de `Assets/Sounds/` siguen
  sin usar. Detalle en `13-audio.md`.

## 8. Rendimiento visual y limitaciones conocidas

- Un `glDrawArrays` por sprite (sin instancing ni atlas): cientos de sprites por frame son
  asumibles en GPU, pero conviene reducir el arte de gran tamaño (chunks de 256×256) a un tilemap o
  atlas si se sube a mapas 96×96+.
- El culling del motor es conservador (dibuja sprites fuera de pantalla); `Sprite.Render` aun así
  recorta. Se corrigió el semiextenso para no perder sprites en los bordes.
- Las texturas de sprites se comparten por recurso en `TextureUploader.GetOrCreateSpriteTexture`
  (una sola subida GPU por hoja/recurso, liberada al cambiar la calidad o cerrar el mundo) y
  `Sprite.BeginRenderPass`/`EndRenderPass` reutilizan programa, VAO, mezcla y binding de textura en
  pasadas contiguas; los punteros OpenGL se cachean en `Gl.GetCommand` y los clips/nombres de hoja
  en `AnimationLibrary`. Queda como límite conocido el dibujo de un `glDrawElements` por sprite
  (sin instancing ni atlas de todas las hojas) y el culling conservador del motor.
- Captura de fotograma (`CaptureFramePath`): lee el back buffer con `glReadPixels` y escribe BMP;
  en pantallas Retina la captura sale con el tamaño real del framebuffer (p. ej. 2560×1440). Es una
  herramienta de QA/documentación.
- Animaciones fluidas y partículas densas quedan para Fase 4–5; el arte actual es funcional pero
  deliberadamente sencillo.


---

## 7.1 Partículas y sombras procedurales (módulo `Alis.Core.Graphic`)

El motor incorpora en `4_Operation/Graphic/src/Effects/` un sistema reutilizable de efectos 2D
sin nuevas texturas:

- **`ParticleSystem` + `ParticleEmitter`**: simulación determinista con xorshift y semilla fija,
  hasta 2048 partículas, velocidad/aceleración/arrastre exponencial, rotación/velocidad angular,
  tamaño/color interpolados, capacidad limitada y `Clear()` que reinicia el flujo. Formas:
  `Soft`, `Spark`, `Smoke`, `Debris` y `Ring`.
- **`WorldEffectsBatch` (`Context.WorldEffects`)**: cola por fotograma con `Shadow` (centro,
  ancho/alto en unidades de mundo, rotación, color, opacidad, `Softness` y `Depth`) y `ParticleEffect`.
- **`WorldEffectsRenderer`**: shaders GL 330 para sombras elípticas suaves y partículas; una llamada
  por lote de sombras y otra para todas las partículas, sin reflexión ni recursos externos. Las
  sombras se dibujan entre los sprites de fondo (`Depth < 0`: terreno/agua) y los de primer plano;
  las partículas, encima de los sprites. Expone `BuildShadowVertexData` y
  `BuildParticleVertexData` para pruebas sin GL.
- **Integración en el sample:** `ViewSync` encola sombras de unidades, edificios, nodos y cadáveres
  visibles; `ParticleEffects` define emisores de polvo de pasos, estelas de barcos, virutas/hierba/
  oro al recolectar, impactos (chispas, sangre, polvo, cascotes), flechas, áreas de fuego/piedra,
  humo/brasas de edificios dañados, derrumbes, muertes, estados y habilidades. Todo es presentación:
  no toca `SimHash` ni el determinismo de la simulación. `GlobalContrast` se aplica como uniforme
  en ambos shaders; la calidad de sombras (`low` las omite, `medium` las suaviza) y los interruptores
  de reflejos/refracción del agua, luces dinámicas, huellas y partículas se aplican en el render.
- **Pruebas:** `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` (9) y
  `test/Presentation/ParticlesAndShadowsTests.cs` (7) en el sample.

---

## 7.2 Interfaz completa y assets de UI

La interfaz se dibuja con `UiBatch`/`UiRenderer` usando **460 BMP propios** en
`Assets/Sprites/UI/ui_*.bmp`: 244 iconos 32×32 supermuestreados 4× (se añadieron `chat`,
`diplomacy`, `home`, `map`, `color`, `panel_hide`, `panel_show`, `wind`, `network`, `profile`,
`team`, `axe`, `move`, `mount` y `embark`), `ui_cursor_arrow.bmp` para el puntero contextual, 204 retratos 96×96, 3 estandartes de facción 280×500 (`ui_faction_lacedaemonian.bmp`,
`ui_faction_egyptian.bmp` y `ui_faction_persian.bmp` con medallón y ornamento procedural), fondos
de menú/campaña/carga, emblema, anillo de minimapa y `ui_light_glow.bmp` (halo suave para luces
dinámicas). Las nuevas pantallas y superposiciones
(perfiles, guardar con nombre, opciones de cinco pestañas, multijugador en red, chat, diplomacia,
pausa ampliada, minimapa con trapecio y botones de anillo) están documentadas en
`12-interfaz-original.md`.

---

## 7.3 Resolución adaptable y opciones gráficas

- **Lienzo lógico y viewport:** `ScreenLayout`/`ScreenLayoutCalculator` (en el sample) convierten
  tamaño de ventana ↔ coordenadas lógicas. En pantallas frontales el diseño 1280×720 se centra con
  bandas de letterbox (`OffsetX/OffsetY`); en partida el viewport lógico se deriva de la altura y de
  `Profile.UiScale` con mínimos legibles (1000×620). `RtsGame` aplica `UiBatch.Transform` al lote del
  HUD, llama a `CameraRig.SetViewportSize` y mapea el puntero con `ScreenLayout.ToLogical`.
- **Ventana real:** `GraphicManager` lee métricas de ventana y framebuffer (`GetWindowMetrics`),
  incrementa `ViewportChangeSerial`, actualiza `GlViewport` y permite `ResizeWindow`; en macOS
  `MacWindow.SetSize` usa `setContentSize:` y `RefreshSize` consulta el `frame` real de la vista
  (detecta redimensionados manuales y escalado Retina).
- **Efectos conectados a opciones:** contraste global (`Sprite.GlobalContrast`,
  `WorldEffectsRenderer.GlobalContrast`), calidad de sombras, reflejos/refracción del agua
  (`ViewSync`), luces dinámicas (`HudController.DrawDynamicLights` con `ui_light_glow.bmp`),
  huellas/partículas (`ParticleEffects`) y calidad de texturas (`TextureUploader.Downscale` con
  `ResourceScaleProvider` por prefijo `chunk_`/agua, `u_`, `b_`/`p_`/efectos) con recarga bajo
  demanda mediante `Sprite.InvalidateTexture`/`ViewSync.RefreshSpriteTextures`. Los preajustes
  `high`/`medium`/`low` de `GraphicsOptions` fijan todas las opciones dependientes y el perfil
  conserva `custom` si se edita una por separado.

---

## 7.4 Pase de arte pixel-art de unidades, animales, edificios y props

El arte de juego se rediseñó en `tools/game_art.py` manteniendo el pipeline determinista y sin
dependencias externas, pero sustituyendo los sprites planos de 32×32 por pixel-art con contorno,
volumen y materiales:

- **Escala y anclaje:** unidades humanoides 48×48 (pies a y=40, +0,5 tile del centro para conservar
  la selección y las barras de vida; estas se elevaron a `0,74` del tile sobre el centro);
  elefantes/elefante de guerra 64×64; arietes 64×48; carros 72×56; naves pesadas 56×48; caballos,
  camellos, máquinas y armas estacionarias 48×48 (caballos, camellos y corceles se dibujan a 1,18×
  en `ViewSync.UnitBaseVisualScale`). Los edificios mantienen exactamente la huella simulada
  (32/64/96/128 px) y los props ganan presencia: árbol 48×56, oro y caza 48×40, obra 64×64.
- **Unidades:** soldados con armadura musculada o escamas, escudos redondos con lambda/sol/ankh,
  yelmos corintios con cresta ondeante, tiaras/coronas persas, nemes rayado egipcio, máscaras de
  Horus (halcón), Anubis (chacal) y Bastet (gata), lanzas, espadas, arcos recurvos con carcaj,
  cetros con gema y efectos de casteo. Obreros con hacha/pico/azada; héroes con capa larga, oro y
  emblemas; animación 6×30 completa (incluida la fila `cast`, antes tapada por `death`).
- **Animales y máquinas:** caballos con brida/manta/musculatura y variantes blindadas; camellos con
  albarda y borlas; elefantes con colmillos, arnés y torre de guerra con arqueros; pantera negra con
  collar de oro; carros 72×56 con caballos completos, rueda radiada y tripulación; ariete 64×48
  con ruedas grandes, tejado, escudos, tripulación y testa de bronce; catapultas, torres de asedio,
  ballestas, escalas y escudos/bow estacionarios; naves
  (barcaza, birreme, trirreme, ligera/pesada) con ram de bronce, remos, velas rayadas/emblema y
  estandarte.
- **Edificios:** Acrópolis/Palacio griego con columnata, frontón, tejado de teja y estatuas; Tachara
  persa con terraza, escalinata, columnas con capitel de toros, azulejos azules/dorados y disco
  alado; Casa/Palacio del Faraón con pilonos en talud, jeroglíficos, disco alado, esfinges,
  obeliscos, estanque de lotos y palmeras; 3×3 militares, campos de tiro, talleres, puertos,
  astilleros y establos con detalles únicos; 2×2 granjas, rediles, oasis, tiendas de sanador,
  templos de fuego, templo egipcio, oráculo griego, forja y fundición; 1×1 minas/refinerías/tamiz
  de oro, murallas, puertas, trampas y obelisco con variantes por facción.
- **Props y efectos:** árbol frondoso con raíces y olivas, yacimiento con vetas brillantes, íbice
  con astas, ruinas con vigas carbonizadas, cadáver con escudo/lanza, obra con andamio, lona, polea
  y herramientas, flecha detallada y atlas `fx_world.bmp` redibujado (arcos, estocadas, herramientas,
  bloqueo, impactos, humo, fuego, curación, veneno, estados, fardos, piedra, orbe y restos).
- **Retratos y pantallas:** `generate_ui_assets.py` ajusta los nuevos sprites al marco 96×96
  (72 px de arte) y las pantallas de carga usan los nuevos sprites a 2× (96 px) conservando la
  composición. La UI mantiene **460 BMP** y los **1181 textos** EN/ES/FR.
- **Pruebas:** `test/Presentation/ArtScaleTests.cs` (4 casos) comprueba las 67 unidades, los 70
  edificios (incluidas 12 hojas de fortificación 4×32 con máscaras y estados distintos), las 165
  hojas y los props; el sample queda en **561/561** pruebas en `net8.0` y
  `net10.0`.

---

## Nota v1.0 (2026-12-21)

Activos vigentes: 67 BMP de unidades + 67 hojas 6×30 (6 clips × 5 vistas canónicas), **16 hojas `e_*_sheet.bmp`** de overlay de equipo (armas/escudos), 70 BMP de edificios + 70 hojas (58 estándar 4×8 de 2 clips × 4 fachadas 2,5D y 12 de fortificación 4×32 con 16 máscaras de vecinos y 2 estados), 6 hojas
de props/obra/agua/flecha, `fx_world.bmp` 4×24 redibujado (incluye `stone`, `orb`, `wreck`),
**748 chunks** de terreno (25 layouts: 24 públicos + 1 campo de pruebas solo Debug), **460 BMP de interfaz** (244 iconos 32×32 + 204 retratos
96×96 + 3 estandartes de facción + 8 fondos/marcos/emblema/halo) y 289 WAV. Totales: 165 hojas `*_sheet.bmp`. Los assets
heredados sin origen/licencia (`Assets/Sounds`, `Sprites/{Company,Dungeons,Enemys,…}` y
subcarpetas antiguas de `Sprites/UI`) se **retiraron** (D-20); todo el arte se genera con
`tools/generate_assets.py` (+ `tools/game_art.py`, `tools/animal_art.py`), `generate_animation_assets.py` y
`generate_ui_assets.py` y `generate_cinematic_audio.py` para las voces de cinemática.
**Actualización posterior:** la localización pasa a EN/ES/FR (1181 claves),
los ids/assets/datos usan nombres ingleses y los diálogos de campaña se resuelven con
`Alis.Extension.Language.Dialogue`. El pase técnico añade 460 BMP de UI (con `ui_light_glow.bmp`),
6 resoluciones soportadas, opciones gráficas conectadas al render; el pase de arte refina todos los
sprites de juego (unidades 48/56/64 px, edificios detallados por facción, props y efectos) y deja
**561 pruebas** del sample en verde.
