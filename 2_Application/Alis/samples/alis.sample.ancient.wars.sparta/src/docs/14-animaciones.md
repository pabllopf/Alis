# 14 — Sistema de animaciones (unidades, edificios, herramientas y efectos)

> Referencia documental: **pp. 38, 96 y 101–102** de la Enciclopedia (animación de
> desplazamiento, recogida, trabajo, combate, ocupación, efectos de apoyo, fuego/humo/derrumbe y
> destrucción). Todo el arte de animación es **procedural propio**, generado por
> `tools/generate_animation_assets.py`; no se copian frames, sprites ni animaciones del original.

<p align="center"><img src="screenshoots/15_gameplay_hero_battle.png" alt="Héroes y soldados animados por hojas procedurales en combate." width="760"><br><sub>Héroes y soldados animados por hojas procedurales en combate.</sub></p>


<p align="center"><img src="screenshoots/13_gameplay_marching_army.png" alt="Infantería en marcha con animación direccional." width="760"><br><sub>Infantería en marcha con animación direccional.</sub></p>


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
  - **Unidades:** hoja 6×30 (6 clips × 5 vistas canónicas) (`u_<id>_sheet.bmp`), filas `idle` (4 frames, 6 FPS), `walk` (6, 12 FPS),
    `attack` (4, 14 FPS), `work` (4, 9 FPS), `death` (5, 10 FPS, una vez) y `cast` (4, 10 FPS).
  - **Edificios:** hoja 4×8 (2 clips × 4 fachadas 2,5D) (`b_<id>_sheet.bmp`), fila `idle` (4 frames, 4 FPS) y `active`
    (4 frames, 8 FPS).
  - **Obra:** `p_construction_sheet.bmp` (4 frames, 6 FPS).
  - **Props/proyectiles:** `p_tree_sheet.bmp` (balanceo), `p_gold_sheet.bmp` (destellos),
    `p_hunt_sheet.bmp` (respiración/pasto), `p_water_sheet.bmp` (ondas en orilla) y
    `p_arrow_sheet.bmp` (vuelo, 16 FPS). La antorcha lanzada contra estructuras reutiliza la fila
    `fire` del atlas `fx_world.bmp` como proyectil animado (`AnimationLibrary.TorchProjectile`).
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
herramienta de imagen de `generate_assets.py` y el renderizador `tools/game_art.py`, y escribe
**165 hojas BMP** (celdas direccionales ampliadas y `fx_world.bmp`):

- **67 hojas de unidades** (6×30; celdas del tamaño exacto del sprite base: 48×48 humanoides,
  caballos, camellos, pantera y máquinas; 64×48 arietes; 72×56 carros; 64×64 elefantes; 56×48
  naves pesadas, trirremes y barcos pesados):
  - Humanoides: pose por frame con el nuevo arte detallado (respiración, zancada, inclinación,
    escudo con emblema, lanza/espada/arco/flauta/bastón con gema, herramientas hacha/pico/
    martillo/azada, cresta, capa y armadura), ataque con windup/golpe/recuperación, trabajo con
    impacto y virutas/chispas, muerte en 5 fases y fila `cast` con aura (antes quedaba tapada por
    `death`; ahora las 6 filas están completas).
  - Ariete: 64×48 con dos ruedas grandes giratorias, cabezal de bronce con cuernos, tronco largo,
    lona/tejado con costillas, escudos colgantes, tripulación, choque y colapso; los carros usan
    celdas de 72×56 con caballos a tamaño completo, carro y tripulación.
  - Pantera sagrada: 48×48, cuadrúpedo negro con collar de oro, cola, zancada, embestida con
    zarpas/fauces, casteo con aura dorada y muerte.
  - El **equipo dinámico** (armas y escudos) se compone en tiempo real: las 14 unidades militares
    humanoides usan una hoja de cuerpo sin arma/escudo horneados y `ViewSync` superpone la hoja de
    animación `e_<id>_sheet.bmp` del loadout vivo (idle, caminar, ataque, trabajo, muerte y casteo
    en las mismas 5 vistas). Cada una de las 16 piezas de equipo tiene su hoja propia 6×30 con
    animación diferenciada (estoque de lanza, tajo de espada, hachazo, arco corto/largo con tensado
    distinto, espadas dobles, lanza pesada, escudos pelta/aspis, ariete, piedra de catapulta,
    espolón naval, colmillos y ballesta).
  - Resto de unidades (caballos, camellos, elefantes, carros, naves, máquinas): hoja 6×30 (6 clips × 5 vistas canónicas) generada
    desde el sprite base detallado con mecido, avance, ataque, trabajo, muerte y casteo.
- **Hojas de equipo** (16, 6×30 de 48×48): una por cada arma/escudo de `gamedata.json`
    (`e_fists_sheet.bmp`, `e_short_spear_sheet.bmp`, ..., `e_heavy_spear_sheet.bmp`), con dibujo y
    movimiento propios por clip y dirección; se usan como capa de arma/escudo sobre las unidades
    con `AnimationLibrary.UsesEquipmentOverlay` y se validan en `EquipmentVisualTests`.
- **Hojas de fauna** (6, 4×1 de 64×48): una por especie de caza (`p_animal_deer_sheet.bmp`,
  `p_animal_ibex_sheet.bmp`, `p_animal_boar_sheet.bmp`, `p_animal_gazelle_sheet.bmp`,
  `p_animal_oryx_sheet.bmp` y `p_animal_ostrich_sheet.bmp`) con 4 frames de zancada/pastoreo,
  dibujadas por `tools/animal_art.py`; sus BMP base homónimos (`p_animal_<id>.bmp`) y las hojas se
  validan en `AnimalArtTests`.
- **70 hojas de edificios:** 58 edificios estándar usan **4×8** (2 clips idle/active × 4 fachadas
  2,5D; cada edificio conserva su BMP base detallado por facción y añade por frame estandarte de
  facción ondeante, antorchas/llamas, humo de chimenea, resplandor de forja y chispas, cultivos
  meciéndose y animales en granjas/rediles, ondas en el oasis, destellos de oro y farol en minas,
  flechas volando en campos de tiro, lanzas/escudos en cuarteles y orbes/estrellas en santuarios y
  palacios). Las **12 hojas de fortificación** (`wooden_wall`, `stone_wall`, `gate`, `watchtower`
  y sus variantes persa y egipcia) usan **4×32**: 16 máscaras de conexión N/E/S/O por 2 estados
  (puerta cerrada/abierta o torre inactiva/ocupada) con 4 frames de banderín/antorcha; las puertas
  abiertas muestran vano oscuro, rastrillo alzado y hojas plegadas. `ViewSync` mantiene la fachada
  frontal fija en edificios normales y elige máscara/estado de fortificación en cada tick. La fila
  `active` intensifica los efectos de los edificios estándar; las cuatro fachadas aplican
  espejo/oblicuidad y sombreado volumétrico para que lean como volúmenes 2,5D junto a las unidades
  direccionales.
- **Herramienta `tools/animal_art.py` (fauna):** 6 especies de caza (`deer`, `ibex`, `boar`,
  `gazelle`, `oryx`, `ostrich`) en celdas de 64×48 con contorno, sombreado y 4 frames de
  zancada/pastoreo; escribe `p_animal_<id>.bmp` y `p_animal_<id>_sheet.bmp` (4×1). El ciervo,
  el íbice y el órix llevan astas/cuernos ramificados, el jabalí cerdas y colmillos, la gacela
  franja lateral y el avestruz cuello/patas rosadas; la escala 0,94–1,0 deja cuerpos de ~1,5
  casillas junto a los humanoides de 48 px.
- **Hojas de props/obra/proyectil** (4×1): árbol 48×56 con copa desplazada por seno, oro 48×40
  con destellos, íbice 48×40 con respiración (legado `p_hunt`), agua 32×32 con ondas/brillos, obra
  64×64 con farol/banderín/polvo y flecha 16×6 con estela; `p_construction_sheet` mantiene 64×64.
- **Atlas `fx/fx_world.bmp`** (4×24 frames de 32×32) redibujado con la paleta nueva: arcos,
  estocadas, herramientas (hacha/pico/martillo/azada), bloqueo con escudo lambda, impactos,
  polvo, humo, fuego, curación, veneno, quemadura, aturdimiento, rotura de armadura, aura, arco,
  fardos de carga (madera/oro/alimento), `stone`, `orb` y `wreck`. Total: **165 hojas
  `*_sheet.bmp`** más `fx_world.bmp` (4×24).

## 3. Validación

- **Sample:** **561/561** pruebas en `net8.0` y `net10.0` (incluye `AnimationTests` con mapeo de
  las 8 direcciones, espejo oeste, clips por fachada y `ReplaceClip`; `ArtScaleTests` con 4 casos
  que verifican celdas 6×30/4×8, escala de las 67 unidades y 70 edificios, 165 hojas, props y que
  las vistas direccionales/fachadas tienen píxeles distintos; `EquipmentVisualTests` (5) que
  exige un icono único y una hoja 6×30 única por cada uno de los 16 equipos, y que las 14
  unidades militares humanoides compongan overlays de su loadout; `AnimalArtTests` (1) valida los
  6 sprites base y hojas 4×1 de fauna; `WikiCatalogTests` e `ImageLoadingTests`). La
  lectura de BMP en `Image.LoadFromStream` salta al `pixelDataOffset`, de modo que las hojas y
  efectos ya no se dibujan con 5 px de desplazamiento por fila ni con el borde derecho reapareciendo
  a la izquierda.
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
