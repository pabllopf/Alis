# 14 — Sistema de animaciones (unidades, edificios, herramientas y efectos)

> Referencia documental: **pp. 38, 96 y 101–102** de la Enciclopedia (animación de
> desplazamiento, recogida, trabajo, combate, ocupación, efectos de apoyo, fuego/humo/derrumbe y
> destrucción). Todo el arte de animación es **procedural propio**, generado por
> `tools/generate_animation_assets.py`; no se copian frames, sprites ni animaciones del original.

## 1. Arquitectura

### 1.1 Motor: rectángulo UV en `Sprite`

`Alis.Core.Ecs.Components.Render.Sprite` admite ahora una región UV arbitraria de la textura:

- Propiedades `UvOffsetX/Y` y `UvScaleX/Y` (por defecto `0,0,1,1`, textura completa).
- `SetUvRect(offsetX, offsetY, scaleX, scaleY)`, `ResetUvRect()` y
  `SetSheetFrame(column, row, columns, rows)` con indexado **de arriba abajo** (la fila 0 de la
  hoja es la superior visible) y validación de rejilla.
- El shader de sprites aplica `uv = aTexCoord * uvScale + uvOffset` y conserva el espejo
  horizontal (`flip`). El tamaño visible del sprite se calcula con el tamaño del **frame**
  (`ancho_textura × UvScaleX`, `alto_textura × UvScaleY`), por lo que un sprite de 32×32 dentro
  de una hoja de 192×192 sigue ocupando un tile.
- No hay reflexión ni cambios de estado GL adicionales; los uniformes usan `glUniform2f` ya
  existente. Pruebas nuevas en
  `2_Application/Alis/test/Core/Ecs/Components/Render/SpriteUvAnimationTests.cs`.

> Pendiente de F4-91: tinte por sprite en shader (hoy el color va en los frames BMP y el feedback
> de golpe/selección se dibuja en `UiBatch`).

### 1.2 Sample: `AnimationLibrary` y `SpriteAnimationPlayer`

`Game/Presentation/Animation/SpriteAnimation.cs` contiene:

- `SpriteAnimationClip`: recurso de hoja, columnas, filas, frame inicial, número de frames, FPS y
  bucle; valida que el clip no salga de la rejilla.
- `SpriteAnimationPlayer`: reproducción por tiempo real con acumulador de sub-frame, bucle o
  clamp en el último frame (`Finished`), reinicio explícito y escritura de UV con
  `Sprite.SetSheetFrame`.
- `AnimationLibrary`: catálogo de clips del sample:
  - **Unidades:** hoja 6×6 (`u_<id>_sheet.bmp`), filas `idle` (4 frames, 6 FPS), `walk` (6, 12 FPS),
    `attack` (4, 14 FPS), `work` (4, 9 FPS), `death` (5, 10 FPS, una vez) y `cast` (4, 10 FPS).
  - **Edificios:** hoja 4×2 (`b_<id>_sheet.bmp`), fila `idle` (4 frames, 4 FPS) y `active`
    (4 frames, 8 FPS).
  - **Obra:** `p_construction_sheet.bmp` (4 frames, 6 FPS).
  - **Props/proyectiles:** `p_tree_sheet.bmp` (balanceo), `p_gold_sheet.bmp` (destellos),
    `p_hunt_sheet.bmp` (respiración/pasto), `p_water_sheet.bmp` (ondas en orilla) y
    `p_arrow_sheet.bmp` (vuelo, 16 FPS).
  - **Efectos:** atlas `fx_world.bmp` 4×24 (24 filas de 4 frames): `slash`, `thrust`, `chop`,
    `mine`, `hammer`, `hoe`, `block`, `impact`, `dust`, `smoke`, `fire`, `heal`, `poison`, `burn`,
    `stun`, `armor_break`, `aura`, `bow`, `carry_wood`, `carry_gold`, `carry_food`, `stone`, `orb` y `wreck`.

### 1.3 `ViewSync`: qué se anima y cuándo

`Game/Presentation/ViewSync.cs` mantiene una vista animada por entidad:

| Entidad | Clip / animación | Disparador |
|---|---|---|
| Unidad | `walk` | `State == Moving` o `Returning` |
| Unidad | `attack` | `AttackWindup > 0`; se reinicia en cada nuevo ataque |
| Unidad | `work` | `Gathering`, `Building`, `Working` o `Salvaging`; el frame 2 genera el impacto de herramienta (`chop`, `mine`, `hammer`, `hoe`) |
| Unidad | `cast` | `NotifyCast(unitId)` durante 0,6 s (habilidad de héroe o apoyo) |
| Unidad | `idle` | reposo |
| Unidad (muerte) | `death` | al desaparecer una unidad muerta visible se crea una vista transitoria con su hoja y polvo |
| Edificio completo | `idle` / `active` | `active` con cola de producción, trabajadores asignados o mejora en curso |
| Edificio en obra | `construct` | hoja `p_construction_sheet.bmp`; al completar/mejorar se cambia de hoja |
| Nodos | `sway` / `glint` / `graze` | árboles, oro y caza |
| Agua | `ripple` | celdas de agua en costa (una de cada dos, determinista) |
| Proyectil | `fly` | `AddProjectile` (flechas a distancia) + `impact` al llegar |
| Partículas | `dust`, `smoke`, `fire`, `impact`, `heal`, `poison`, `burn`, `stun`, `armor_break`, `aura` | eventos de simulación y estados |
| Auras/adjuntos | `carry_*`, estados, `aura` de buff/abilidad, humo (<55 % vida) y fuego (<28 %) de edificios dañados | `UpdateUnitAttachments` / `SyncBuildings` |

Las vistas adjuntas (`TouchAttachment`) se crean, actualizan y eliminan por clave
(`u<id>:carry`, `u<id>:status`, `u<id>:buff`, `b<id>:smoke`, `b<id>:fire`), de modo que no se
duplican sprites ni texturas. Los efectos transitorios están limitados a 72 por frame.

**Efectos de combate y herramientas:** el frame 2 del clip `attack` lanza el efecto frontal según
el arma equipada (`slash` espada, `thrust` lanza, `chop` hacha, `bow` arco, `impact` puños/ariete),
orientado con `Facing`; el impacto de proyectiles añade `impact`. El trabajo visible (campo,
mina, tala, martillo) sincroniza el frame 2 de `work` con `chop`/`mine`/`hammer`/`hoe`.

**Presentación adicional (sin tocar la simulación):** el HUD dibuja un anillo pulsante en la
selección y un destello expansivo cuando `Unit.HitFlash > 0`; esto no altera el determinismo ni
`SimHash`.

## 2. Arte procedural generado

`tools/generate_animation_assets.py` (Python estándar, determinista) reutiliza la paleta y la
herramienta de imagen de `generate_assets.py` y escribe **134 hojas BMP** (~31 MB con las nuevas unidades/edificios y `fx_world.bmp`):

- **61 hojas de unidades** (6×6; 32×32 por frame salvo `u_battering_ram_sheet.bmp` de 48×32 por frame):
  - Humanoides: pose por frame (respiración, zancada, inclinación, escudo, lanza/espada/arco/flauta/
    bastón con gema, herramientas hacha/pico/martillo/azada, cresta y capa), ataque con windup/
    golpe/recuperación, trabajo con impacto y virutas/chispas, muerte en 5 fases y casteo con aura.
  - Ariete: ruedas giratorias, cabezal de bronce, lona ondeante, tripulación y choque.
  - Pantera sagrada: cuadrúpedo con cola, zancada, embestida, olfateo, casteo y muerte.
- **67 hojas de edificios** (4×2; cada edificio conserva su BMP base y añade por frame
  estandarte de facción ondeante, antorchas/llamas, humo de chimenea, resplandor de forja y
  chispas, cultivos meciéndose y animales en granjas/rediles, ondas en el oasis, destellos de oro y
  farol en minas, flechas volando en campos de tiro, lanzas/escudos en cuarteles y orbes/estrellas
  en santuarios y palacios). La fila `active` intensifica estos efectos.
- **6 hojas de props/obra/proyectil** (4×1): árbol con copa desplazada por seno, oro con
  destellos, caza con respiración, agua con ondas/brillos, obra con farol/banderín/polvo y flecha
  con estela.
- **Atlas `fx/fx_world.bmp`** (4×24 frames de 32×32): efectos de herramientas, golpes, bloqueo,
  impactos, polvo, humo, fuego, curación, veneno, quemadura, aturdimiento, rotura de armadura,
  aura, arco, fardos de carga (madera/oro/alimento), `stone`, `orb` y `wreck`. Total: **134 hojas
  `*_sheet.bmp`** más `fx_world.bmp` (4×24).

## 3. Validación

- **Sample:** **259/259** pruebas en `net8.0` y `net10.0` (+5 de `test/Presentation/AnimationTests.cs`; incluye los efectos `stone`, `orb` y `wreck` y el tinte de `Sprite`:
  nombres de hojas, clips de unidad, edificios/ambientes, atlas de 24 efectos y lógica de
  `SpriteAnimationPlayer` con UV; también `WikiCatalogTests` e `ImageLoadingTests`). La lectura de
  BMP en `Image.LoadFromStream` salta al `pixelDataOffset`, de modo que las hojas y efectos ya no
  se dibujan con 5 px de desplazamiento por fila ni con el borde derecho reapareciendo a la
  izquierda.
- **Motor:** pruebas de UV de `Sprite` en `Alis.Core.Test` (4 casos nuevos) y suites del módulo de
  audio sin cambios.
- **Compilación:** sin errores `ALIS`/AOT; publicación `osx-arm64` (binario ~26 MB) y capturas
  nativas de menú, opciones y demo en movimiento (unidades caminando/trabajando/atacando,
  edificios animados, obra, orilla y efectos) con audio activo, sin excepciones ni procesos
  `afplay` residuales.
- **Sin cambios de simulación:** las animaciones son 100 % presentación; `SimHash` y pruebas de
  determinismo no se modifican.

## 4. Límites y siguientes pasos

- No hay animaciones por **huesos/esqueleto** ni interpolación de subframes: son hojas de frames
  pixel-art con tiempo real; suficiente para el estilo 2D cenital.
- Tinte por sprite (F4-91) y animaciones específicas de sistemas futuros (máquinas con tripulación,
  monturas, naval, clima/incendio propagado) quedan para cuando existan esas mecánicas.
- Los retratos y fichas del HUD siguen usando el sprite estático como retrato (los frames
  animados se reservan para el mundo).
