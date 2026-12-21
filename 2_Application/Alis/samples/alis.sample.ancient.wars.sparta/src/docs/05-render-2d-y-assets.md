# 05 — Render 2D y assets

El juego es **2D cenital ortográfico sobre rejilla de tiles**. Todo lo visible son sprites
(`Transform + Sprite` del ECS de Alis) más el overlay inmediato `UiBatch`. No hay modelos, altura
ni iluminación 3D.

## 1. Sistema de coordenadas y cámara

| Concepto | Valor |
|---|---|
| Unidad de simulación | 1 tile = 1 unidad de mundo. Origen arriba-izquierda, **Y hacia abajo** (como la rejilla). |
| Mundo del motor | X igual; **Y invertida**: `engineY = MapHeight − simY`. |
| Arte | 32 px por tile (un sprite de 32×32 px cubre 1×1 tile). Escala de los sprites de mundo: `1.0`. |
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
| Terreno | `-100000 + índice` | 102 chunks de 8×8 tiles (256×256 px) |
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
  bosque, `#` roca (bloquea), `~` agua (bloquea salvo barcos en Fase 4). La misión actual es 48×40.
- **Chunks por mapa:** `tools/generate_assets.py` pinta el layout base (`mountain_pass`) y
  `tools/generate_terrain_assets.py` recorre las misiones, deduplica sus rejillas y genera
  `chunk_{mapId}_r{fila}_c{col}.bmp` para los 5 mapas propios (**102 chunks**: 30 desfiladero,
  20 costa, 20 desierto, 20 islas y 12 llanura). Cada chunk mide 8×8 tiles (256×256 BMP) y los
  bordes parciales de mapas que no son múltiplo de 8 quedan transparentes fuera del mapa; el
  `mapId` viaja en el JSON de misión y `ViewSync` usa `ceil(width/chunk)` × `ceil(height/chunk)`.
- **Props y nodos:** árbol (`p_tree.bmp`), yacimiento de oro (`p_gold.bmp`), obra en construcción
  (`p_construction.bmp`, 64×64 estirado a la huella), escombros (`p_rubble.bmp`), cadáver
  (`p_corpse.bmp`), flecha (`p_arrow.bmp`).
- **Cómo pintar un mapa nuevo:** definir la rejilla y los nodos (`tools/generate_campaigns.py` o a
  mano), escribir el JSON de misión con su `mapId` y ejecutar `generate_assets.py`,
  `generate_campaigns.py` y `generate_terrain_assets.py`. Alternativa futura: editor de mapas 2D.
- **Agua y barcos (Fase 4):** el agua ya es un tile; para naval se necesitará un `MapGrid` con
  transitabilidad por dominio (tierra/agua) y sprites de barco con Y-sort sobre el agua.
- **Animación de agua:** las celdas de agua en costa reciben un overlay animado (`p_water_sheet.bmp`,
  4 frames de ondas/brillos); los chunks de terreno siguen estáticos (se descartan frames por chunk
  por coste).

## 4. Unidades y edificios

### 4.1 Estado actual

- **Unidades:** un sprite de 32×32 px (`u_<id>.bmp`) centrado en la posición de simulación. La
  orientación se representa **volteando horizontalmente** (`scale.X = ±1`) según `cos(facing) < 0`.
  Cada unidad usa su hoja 6×6 (`u_<id>_sheet.bmp`) con filas `idle`, `walk`, `attack`, `work`,
  `death` y `cast`; el ariete mide 48×32 por frame y la pantera tiene hoja propia 6×6. El clip se
  elige en `ViewSync` según estado/`AttackWindup`/casteo y se escribe la UV del frame con
  `Sprite.SetSheetFrame`. La orientación sigue siendo espejo horizontal (`scale.X = ±1`).
- **Edificios:** sprite `b_<id>.bmp` del tamaño de su huella (2×2 → 64×64; 3×3 → 96×96;
  4×4 → 128×128) centrado en la huella. Mientras está en obra se muestra `p_construction.bmp` escalado a
  la huella (escala `0,5·w × 0,5·h`); al completarse se sustituye el componente `Sprite` por el
  sprite final y se restaura la escala 1:1. Los destruidos dejan escombros y desaparecen.
- **Proyectiles:** `p_arrow.bmp` (16×6 px) rota hacia su dirección de vuelo y avanza en línea recta
  durante 0,08–0,45 s; no hay proyectiles de catapulta todavía.
- **Colores por bando:** los sprites de tropas persas usan azul y los lacedemonios rojo; no hay
  tintado dinámico. Con el arte actual cada facción tiene sus propios BMP.

### 4.2 Objetivo 2D (Fase 4–5)

- **Direcciones:** mantener 1 orientación espejada para la mayoría de unidades (barato) u 8
  direcciones solo para héroes/unidades clave. La rotación de sprites ya está soportada por el
  motor (`Transform.Rotation` en grados) para proyectiles.
- **Animaciones por frames:** implementadas en F4-81 mediante hojas y UV de `Sprite`
  (`docs/14-animaciones.md`): unidades 6×6, edificios 4×2 (`idle`/`active`), obra, props, agua,
  flecha y efectos `fx_world.bmp` 4×24. Los sprites BMP sueltos siguen usándose para retratos de
  UI, escombros y cadáveres. Pendiente: tinte por shader (F4-91) y animaciones de sistemas futuros
  (máquinas con tripulación, monturas, naval).
- **Silueta y legibilidad:** cada clase debe leerse por silueta (pelta/escudo redondo, lanza larga,
  arco, cresta del héroe, aura del flautista). Tamaño mínimo de unidad 32×32 px; héroes y máquinas
  pueden ocupar 1,5–2 tiles.
- **Efectos visuales 2D:** destellos de golpe (rectángulo/estrella breve sobre el objetivo), arcos
  de ataque cuerpo a cuerpo (sprite o línea en overlay), números de daño opcionales, aura del
  flautista (círculo tenue en overlay), círculo de Arenga, humo de obra, polvo al caminar, sangre
  estilizada o chispas al morir, salpicaduras de agua, olas en la orilla, trayectoria parabólica de
  piedras de catapulta (`offsetY = −h·4t(1−t)`), flechas de fuego, nubes de veneno (círculo verde),
  destello de curación. Todo con `UiBatch` (rects/líneas) o sprites temporales de `ViewSync`.
- **Retratos 2D:** imágenes de 96×96 px (`ui_p_*.bmp`) con fondo, rayos, sombra y marco metálico
  para el panel de selección, grupo, diseñador, HUD y wiki (un retrato por unidad/héroe/edificio).
  El panel de selección y la ficha ya los muestran en v1.0.
- **Iconos de comandos:** 72 iconos 32×32 (`ui_i_*.bmp`) redibujados con supermuestreo 4× y
  contorno/sombra para recursos, órdenes, estancias, formaciones, equipo, sistema y wiki. La
  tarjeta de comandos y la wiki ya los usan en v1.0.

### 4.3 Inventario de arte que falta (Fase 4)

| Categoría | Necesario |
|---|---|
| Unidades Lacedemonios | ✅ ilota, psilo, perieco, hoplita, leónidas, flautista, ariete · ⬜ misterio, carro, carro de batalla, torre de asedio, catapulta, caballo montado |
| Unidades Persas | ✅ arquero, lancero, inmortal · ⬜ esclavo, acólito de fuego, sanador, portador de estandarte/aura, camello, elefante, elefante de guerra, ariete persa, máquinas |
| Unidades Egipcios | ⬜ todas: esclavo, mercenario nubio, Mighty Nadsez, guardia del Faraón, tres sacerdotes, caballo, carro pesado, ariete, máquina de lanzamiento |
| Edificios | ✅ los 10 actuales · ⬜ Palacio, Gimnasio, Oráculo, Establos, Puerto, murallas (madera/piedra), trampas, y los ~30 edificios persas/egipcios del diseño |
| Barcos | ⬜ birreme, trirreme, barcaza (sprites 48×48/64×64) y restos/abordaje |
| Efectos y proyectiles | ⬜ piedra de catapulta, flecha de fuego, aura de Arenga, círculo de curación, tienda, pantera, humo, polvo |
| Retratos e iconos | ⬜ todos |
| UI / pantallas | ✅ marco de retrato, iconos de recursos/órdenes, botones con icono, portada, campaña, carga, opciones, HUD original y arte procedural propio (208 BMP en `Assets/Sprites/UI/ui_*.bmp`, ver `12-interfaz-original.md`) |
| Minimapa | ✅ se dibuja con rectángulos; ⬜ máscara de niebla y marcadores de eventos/objetivos |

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
  ayuda, tooltips y wiki están en `Assets/Data/strings-{en,es,fr}.json` (946 claves idénticas en los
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
- **Generador `tools/generate_animation_assets.py`:** importa la paleta y utilidades de
  `generate_assets.py` y genera de forma determinista las **134 hojas de animación (~31 MB)**:
  61 de unidades (6×6, ariete 48×32 por frame), 67 de edificios (4×2), `p_construction_sheet` y props/agua/
  flecha (`p_tree/p_gold/p_hunt/p_water/p_arrow_*_sheet`, 4×1) más el atlas
  `Assets/Sprites/fx/fx_world.bmp` (24 filas × 4 frames).
- **Generador `tools/generate_assets.py`:** Python 3 sin dependencias. Contiene una mini-librería
  RGBA (`Img`: rect, disc, ellipse, line, poly, save_bmp), la definición del mapa de la misión
  (límites de acantilado/costa, caminos, bosques, yacimientos), el pintado de sprites de
  unidades/edificios/props y la escritura de `mission_thermopylae.json`, `mission_persia.json` y
  `mission_egypt.json` con textos `{ en, es, fr }`. `tools/generate_campaigns.py` genera las otras
  9 misiones (4 por facción) y `tools/generate_terrain_assets.py` los chunks por mapa. Son
  deterministas (semillas fijas) y reproducen los nombres ingleses de assets, ids y datos. Al
  añadir arte procedural, ampliar el script (nuevas funciones de pintado y entradas en
  `build_unit_sprites`, `build_building_sprites`, `build_props`).
- **Fuentes:** el HUD usa el `BitmapFont` embebido en el motor (glifos 7×13, **141 caracteres**:
  ASCII, acentos españoles y franceses, `ñÑ¿¡`, ligaduras `œŒ`, apóstrofo tipográfico `’` y `°`);
  `BitmapFontData` se amplió para que el francés se dibuje sin signos de sustitución. El archivo
  `Assets/font/mono.bmp` heredado del motor ya no lo usa el juego (se puede mantener por
  compatibilidad o retirar).
- **Audio:** **99 WAV originales (~20,6 MB) en `Assets/Audio/{Music,Ambience,Sfx,Voice}`**,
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
- Cambiar el `Sprite` de un edificio al completarse deja la textura antigua sin liberar (fuga
  menor: una por edificio y partida); al reiniciar la misión las vistas se borran sin llamar a
  `OnExit`. Anotado para Fase 5 (gestión de texturas).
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

La interfaz se dibuja con `UiBatch`/`UiRenderer` usando **208 BMP propios** en
`Assets/Sprites/UI/ui_*.bmp`: 72 iconos 32×32 supermuestreados 4× (se añadieron `chat`,
`diplomacy`, `home`, `map`, `color`, `panel_hide`, `panel_show`, `wind`, `network`, `profile` y
`team`), 128 retratos 96×96, fondos de menú/campaña/carga, emblema, anillo de minimapa y
`ui_light_glow.bmp` (halo suave para luces dinámicas). Las nuevas pantallas y superposiciones
(perfiles, guardar con nombre, opciones de cinco pestañas, multijugador local, chat, diplomacia,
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

## Nota v1.0 (2026-12-21)

Activos vigentes: 61 BMP de unidades + 61 hojas 6×6, 67 BMP de edificios + 67 hojas 4×2, 6 hojas
de props/obra/agua/flecha, `fx_world.bmp` 4×24 (incluye `stone`, `orb`, `wreck`), **102 chunks**
de terreno (5 layouts), **208 BMP de interfaz** (72 iconos 32×32 + 128 retratos 96×96 + 8 fondos/
marcos/emblema/halo) y 99 WAV. Totales: 134 hojas `*_sheet.bmp`. Los assets heredados sin origen/licencia (`Assets/Sounds`,
`Sprites/{Company,Dungeons,Enemys,…}` y subcarpetas antiguas de `Sprites/UI`) se **retiraron**
(D-20); todo el arte se genera con `tools/generate_assets.py`,
`generate_animation_assets.py` y `generate_ui_assets.py`. **Actualización posterior:** la
localización pasa a EN/ES/FR (946 claves), los ids/assets/datos usan nombres ingleses y los diálogos
de campaña se resuelven con `Alis.Extension.Language.Dialogue`. El pase técnico añade 208 BMP de UI
(con `ui_light_glow.bmp`), 6 resoluciones soportadas, opciones gráficas conectadas al render y 300
pruebas del sample en verde.
