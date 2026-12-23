# 01 — Análisis de la referencia y traducción a 2D

Fuentes estudiadas:

<p align="center"><img src="../../../../../../docs/screenshoots/02_faction_select.png" alt="Selector de facción: Lacedemonios, Persas y Egipcios." width="760"><br><sub>Selector de facción: Lacedemonios, Persas y Egipcios.</sub></p>


<p align="center"><img src="../../../../../../docs/screenshoots/03_campaign_select.png" alt="Selector de campaña y misiones con progreso y estrellas." width="760"><br><sub>Selector de campaña y misiones con progreso y estrellas.</sub></p>


- **Manual original** (`original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf`, 28 páginas):
  «The Main Screen», «Units» (1. Unit control, 2. Battles, 3. Formations, 4. Unit producing,
  5. Heroes, 6. Siege weapons / War animals / Stationary weapons, 7. Ships, 8. Workers), «Controls»,
  y los capítulos de facción: **Sparta** (edificios, unidades y barcos), **Persians** y **Egyptians**.
- **Enciclopedia documental** (`original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`,
  48 páginas, edición revisada 20/12/2026): dossier con 46 secciones sobre identidad, modos,
  interfaz, controles, economía, edificios, unidades, equipo, combate, héroes, asedio, animales,
  naval, entorno, catálogos por facción, campañas (26 posiciones y 13 títulos) y presentación/audio;
  distingue evidencia de manual, captura y registro externo, y marca lo no determinado (`ND`). La
  síntesis, la brecha frente a nuestro 2D y el plan ajustado están en
  [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md).
- **Artículo de Wikipedia** aportado por el usuario: ficha, modos de juego, recursos y trabajadores,
  combate, las tres campañas, desarrollo, disputa legal y **recepción/críticas** (Metacritic 59,
  Eurogamer 4/10, GameSpot 6.3/10, IGN 5.8–6/10, GamesRadar 2/5).

> Este documento resume **cómo funciona el original** para extraer mecánicas y lecciones. No es una
> especificación de copia: nuestro juego es 2D y con contenido propio. Al final se indica qué se
> adopta ahora, qué se adapta y qué se descarta.

---

## 1. Modos de juego

| Modo original | Descripción | Nuestra adaptación 2D |
|---|---|---|
| **Campaña** | 26 misiones en total: 9 egipcia, 8 persa, 9 espartana. Campañas independientes entre sí (jugables en cualquier orden); dentro de cada una las misiones son lineales y se desbloquean al completar la anterior. Objetivos primarios (a veces secuenciales) y secundarios opcionales que dan tropas o recursos. | 3 campañas de 3–5 misiones inicialmente (objetivo final: 9/8/9), con objetivos primarios/secundarios y recompensas, selección de misión y progreso persistente. Fase 4. |
| **Escaramuza** | Se elige mapa y tipo: «No other players» (sin oposición), «AI» (solo contra la IA) u «Open» (combinación de humanos e IA). | Escaramuza configurable: mapa, facción, 1–4 jugadores, dificultad de IA, sin humanos (0–N IAs). Fase 4. |
| **Multijugador** | Hasta 4 jugadores por LAN o internet (GameSpy). | ✅ Implementado con `Alis.Extension.Network` (salas WebSocket anfitrión/invitado, lobby/chat sincronizados y lockstep determinista; `F6-01`). |

## 2. Recursos, economía y trabajadores

- **Tres recursos:** oro, madera y alimento. Oro y madera se gastan en edificios, investigación,
  armamento y máquinas de guerra; el alimento mantiene al ejército y a los trabajadores.
- **Hambruna:** si el alimento llega a cero, la vida de todas las unidades de combate baja
  progresivamente hasta el **10 %** de su máximo.
- **Obtención:** oro construyendo minas/refinerías sobre yacimientos; madera talando bosques;
  alimento con edificios (granjas, rediles, oasis) o cazando animales.
- **Trabajadores** (esclavos en Egipto y Persia, ilotas en Esparta):
  - Se reclutan **uno a uno** en el edificio principal.
  - Construyen, reparan, talan, extraen oro, cultivan, cazan, recogen armas del campo de batalla,
    construyen barcos y máquinas y, si hace falta, luchan.
  - **Ocupan los edificios** para que funcionen: granjas y minas tienen un número limitado de
    plazas (p. ej. granja espartana 3; refinería persa 3; tamiz egipcio 4; oasis egipcio 4; redil
    persa 2). Los trabajadores sobrantes quedan ociosos.
  - **Transportan** los recursos desde su origen (mina, bosque, granja) hasta el edificio principal
    o un almacén; no hace falta transportar hasta obras, talleres de investigación o fabricación.
  - El trabajador que construye un edificio económico se queda asignado automáticamente a él.
  - **Automatismos:** botones para que los trabajadores cercanos reparen o recojan armas solos.
- **Almacenes por raza:** los espartanos necesitan almacenes para los tres recursos; egipcios y
  persas solo para alimento y madera (almacén de madera, almacén de alimento).

## 3. Edificios y roster del original (resumen del manual)

### 3.1 Esparta (Sparta)

Edificios: **Acrópolis** (principal; se mejora a **Palacio**), **Almacén** (oro/madera), **Granja**
(3 ilotas), **Mina de oro** (sobre yacimiento), **Cuartel** (cuerpo a cuerpo), **Campo de tiro**
(Training Camp, arqueros), **Taller** (Workshop: investiga armas; 1–2 ilotas), **Forja** (Forge:
tecnologías y mejoras de armas; 1 ilota), **Gimnasio** (flautistas, mejoras y tecnologías de
movilización/training), **Oráculo** (Misterios y sus habilidades), **Establos** (caballos),
**Taller de máquinas** (carros, carros de batalla, torre de asedio, catapulta), **Puerto** (birreme,
trirreme, barcaza; investigaciones navales), **Muralla de madera**, **Muralla de piedra**,
**Trampa de estacas**, **Trampa de piedra**.

Unidades: **Ilota** (trabajador), **Psiloi** (ligero sin armadura, vocado a distancia), **Spartiate**
(medio, melee y distancia), **Hoplita** (pesado, cuerpo a cuerpo, punta de lanza del ejército),
**Flautista** (apoyo: moral/consistencia), **Misterio** (apoyo: cura y visión a distancia),
**Leónidas** y héroes; **Carro**, **Carro de batalla**, **Torre de asedio**, **Catapulta**;
**Caballo** (montura de 1 jinete); barcos **Birreme** (ligero, 5 tripulantes), **Trirreme** (pesado,
catapulta a bordo, 10 guerreros) y **Barcaza** (transporte lento y espacioso).

### 3.2 Persas (Persians)

Edificios: **Tachara** (principal; esclavos; se mejora a Palacio), **Stud** (racers/caballos),
**Armería** (investiga armas con esclavos), **Pinfold de camellos** (se mejora a granja de animales
de guerra), **Sala de trazado** (investigación para barcos y arietes), **Granja de animales de
guerra** (camellos, elefantes, elefantes de guerra), **Campo de tiro**, **Altar de fuego** (aura;
se mejora a **Santuario** con aura mayor), **Redil de ovejas** (2 esclavos), **Escuela de guerra**
(melee), **Choza de sanadores**, **Casa de guerra** (equipo de combate: escalas, escudos y arcos
estacionarios), **Refinería de oro** (3 esclavos), **Fundiciones** (investigación de armas y
escudos), **Salón ritual** (ceremonias de mejora y acólitos de fuego), **Ballesta** (torre de
asedio estacionaria que consume madera por disparo), **Murallas y trampas**.

Unidades: **Esclavo**, **Guerrero Kara** (ligero), **Noble** (medio), **Inmortal** (pesado de élite),
**Acólito de fuego** (lanza orbes de fuego), **Sanador** (tiendas de curación; halcón que revela
zona), **Racer**, **Racer blindado**, **Camello** (2 jinetes; puede embestir), **Elefante**
(2 tripulantes a distancia; embiste; al morir arrasa a los cercanos), **Elefante de guerra**
(4 tripulantes, blindado), **Ariete** (con escudos que protegen a los operarios), **Barcaza**,
**Birreme ligero** y **Barco de guerra pesado** (10 tripulantes, armas a bordo). Los persas
construyen barcos **directamente en la orilla**, sin puerto.

### 3.3 Egipcios (Egyptians)

Edificios: **Casa del Faraón** (principal; se mejora a **Palacio del Faraón**), **Almacén de
madera**, **Almacén de alimento**, **Tamiz de oro** (4 esclavos), **Templo** (sacerdotes de Horus,
Anubis y Bast y sus investigaciones), **Casa de armas** (investigación de armas y escudos),
**Oasis** (4 esclavos, alimento), **Casa del conocimiento** (mejora de escudos y daño; 1–2
esclavos), **Establo** (caballos y carros), **Cuartel** (melee), **Campo de tiro**, **Campamento
de asalto** (equipo: escalas, arcos y escudos estacionarios), **Taller de asedio** (carros de
batalla pesados, máquinas de lanzamiento, arietes), **Astillero** (junto al agua: barcos ligeros,
pesados y barcazas), **Obelisco** (ralentiza a los enemigos cercanos) y **murallas/trampas**.

Unidades: **Esclavo**, **Mercenario nubio** (ligero), **Mighty Nadsez** (medio), **Guardia del
Faraón** (pesado), **Sacerdote de Horus** (ciega; con investigación quema con fuego), **Sacerdote
de Anubis** (ganchos; grito que reduce armadura; con investigación envenena), **Sacerdotisa de
Bast** (cura; con investigación invoca una pantera), **Caballo** montable, **Carro de batalla
pesado** (3 unidades: conductor + 2 arqueros; embiste), **Ariete**, **Máquina de lanzamiento**
(lluvia de flechas en área), **Barcaza**, **Barco ligero** (5 tripulantes, rápido, puede embestir),
**Barco pesado** (10 tripulantes, armas a bordo).

### 3.4 Equipo, diseño de unidad y botín (manual pp. 8–9)

- **3 ranuras por unidad:** arma principal, arma secundaria y escudo (el escudo depende de las
  armas elegidas).
- **Diseñador de unidad:** antes de entrenar se elige el equipo; el coste y el tiempo de
  entrenamiento suben con el equipo. El edificio donde se entrena (cuartel/escuela de guerra frente
  a campo de tiro) determina qué arma es la **primaria**.
- **Investigación + fabricación única:** cada arma/mejora debe investigarse en un edificio y
  fabricarse en otro; una vez hecho, queda disponible para todas las unidades sin repetir el gasto.
  Algunas armas requieren tecnologías previas.
- **Armas recogidas en el campo:** los trabajadores recogen armas de los caídos y las llevan al
  edificio principal. Estas armas:
  - **no** requieren investigación ni fabricación;
  - son mejores que las básicas;
  - tienen **cantidad limitada** (stock indicado en el diseñador; en verde si hay, en rojo si se
    agotó);
  - abaratan el coste de la unidad;
  - si se agotan y no se ha investigado la versión propia, no se puede equipar ese equipo.
- **Cambio de arma en combate:** las unidades con más de un arma pueden alternar entre ellas.
- **Héroes:** más vida y ataque, brillo dorado, ganan experiencia y niveles; al subir de nivel se
  elige **1 de 3 habilidades** que quedan activas para siempre (p. ej. Leónidas: +10 % de daño
  cuerpo a cuerpo a tropas normales). Si un héroe muere: en misiones donde debe sobrevivir se
  pierde la misión; en otras puede **revivirse** en el edificio principal pagando un coste.
- **Máquinas, animales y armas estacionarias:** se fabrican en edificios específicos y necesitan
  **operarios** (un ariete o catapulta no funciona solo). Si se eliminan a los operarios enemigos
  se puede **capturar** la máquina. Los animales no son unidades sueltas: un guerrero se sube a
  ellos (caballo 1 jinete, camello 2, elefante 2–4). Los enemigos también pueden capturar los
  tuyos.
- **Barcos:** tres clases (ligero rápido, barcaza de transporte, pesado con catapulta/armas).
  Embarque/desembarque (solo en playas llanas) y **abordaje** (acercarse, dañar, eliminar a la
  tripulación y tomar el barco). Pueden atacarse con máquinas de largo alcance o embestir (con
  daño propio).
- **Armas estacionarias:** ballestas, escudos y arcos estacionarios, escalas de asedio en el
  «Warfare House» / «Assault Camp»; requieren montaje/desmontaje y protección.

## 4. Combate, estancias y formaciones

- **Estancias** (se eligen en el menú de órdenes; por defecto **Defensiva**):
  - **Agresiva:** ataca al detectar y persigue al enemigo sin límite.
  - **Defensiva:** ataca al detectar, pero persigue solo dentro de un radio y vuelve a su
    formación.
  - **Mantener posición:** defiende su posición y no persigue.
  - **Pasiva:** no ataca salvo si la atacan primero.
- **Formaciones:** línea, columna y libre.
- **Órdenes:** atacar (clic en icono «Attack» y luego clic en el objetivo), mover, patrullar, parar,
  recoger armas, reparar, estancias, cambios de formación y órdenes específicas por raza.
- **Héroes y apoyo:** habilidades activas y auras; curanderos/tiendas de curación; sacerdotes que
  ciegan, queman, envenenan, reducen armadura o invocan animales; auras de edificios (Altar de
  fuego/Santuario) y de unidades (Flautista, Misterios).
- **Muros y asedio:** murallas de madera (débiles al fuego) y piedra; trampas; torres de asedio con
  escalas; catapultas y arietes para derribar fortificaciones.

## 5. Interfaz y controles del original (manual pp. 7–14)

- **Pantalla principal:** minimapa (zonas inexploradas en negro, marcadores de unidades y
  edificios, objetivos en amarillo, eventos en verde intermitente, ataques en rojo), retrato del
  personaje seleccionado, panel de selección (unidad/edificio), panel de órdenes, recursos,
  noticias/eventos clicables (te llevan al lugar del evento), héroes accesibles con un clic, aviso
  de trabajadores ociosos, grupos de ejército en la parte superior.
- **Selección:** clic izquierdo; arrastrar para caja; doble clic o Ctrl+clic = mismo tipo;
  Shift+clic = añadir/quitar; Ctrl+Shift+clic = añadir del mismo tipo; Ctrl+1…9 = crear grupo;
  1…9 = seleccionar grupo; **Alt** = mostrar barras de vida de todo.
- **Cámara:** flechas, botón central, rueda (zoom), Inicio/Fin (zoom), Ins/RePág (rotar), Ctrl+MMB
  (rotar). *(En 2D no habrá rotación de cámara; ver §7.)*
- **Colocación de edificios:** fantasma que se vuelve rojo si no cabe; la rueda lo rota antes de
  colocar.
- **Otros:** punto de reunión (rally) por edificio marcado con banderín; barras de vida y estados.

## 6. Campañas del original (resumen argumental, sin copiar textos)

- **Egipto (485–… a. C.):** Egipto bajo dominio persa; Jerjes envía a Megabizo; Inaros (nieto del
  último faraón) se rebela tras la destrucción de su aldea y la captura de su amada; derrota un
  campamento persa, recluta nubios en el Nilo y libios, se alía con Leónidas y toma Menfis.
- **Persia:** Jerjes asegura el trono con ayuda de Demarato y Mardonio, sofoca la rebelión egipcia,
  invade la India, y choca con Grecia: Termópilas, Salamina y Platea; Jerjes muere ahogado.
- **Esparta:** Leónidas defiende Termópilas con una fuerza pequeña; su sobrino Pausanias duda, y
  Leónidas le cuenta su propia historia (el exilio de Demarato, la rebelión de Helos, la traición y
  el asedio de Esparta). Tras la muerte de Leónidas, Pausanias lidera a los griegos en Salamina y
  Platea.

Estas tramas sirven de **inspiración histórica** para nuestras misiones 2D; los textos, diálogos y
personajes concretos se escribirán de nuevo (y con arcos propios).

## 7. Traducción a un juego 2D

Nuestro juego es **2D**: proyección ortográfica cenital, rejilla de tiles, sprites, orden por
profundidad (Y-sort) y capas. Cada sistema del original se adapta así:

| Sistema del original | Original (3D) | Nuestra versión 2D |
|---|---|---|
| Mapa | Terreno 3D con desniveles | Rejilla de tiles 48×40 o mayor: `#` roca, `~` agua, `.` hierba, `,` tierra, `f` suelo de bosque. Un tile = una unidad de mundo = 32 px de arte. |
| Cámara | Orbital con rotación y elevación | Cenital con paneo (WASD/flechas/arrastre central), **zoom anclado al cursor** y límites de mapa. Sin rotación (Fase 4 opcional: 4 orientaciones fijas). |
| Selección | Raycast 3D | Punto en pantalla → coordenadas de simulación; selección por distancia/rectángulo y por celda de huella. |
| Edificios | Modelos 3D, rotación libre | Sprites de `w×h` tiles centrados en su huella; fantasma verde/rojo; colocación en rejilla (sin rotación en v1; 2 orientaciones opcionales). |
| Unidades | Modelos con animación 3D | Sprites 2D de 32 px (1 tile) con volteo horizontal según orientación; animación por frames (idle/caminar/atacar/…) en Fase 4–5; de momento inclinación/embestida procedural. |
| Monturas y máquinas | Animales/vehículos 3D con pasajeros | Sprites 2D con ranuras de tripulación: la unidad “conduce” una montura/máquina que se dibuja bajo ella; al morir los operarios la máquina queda vacía y capturable. |
| Proyectiles | Física 3D / parábola | Flechas como sprite rotado que viaja en línea recta 2D durante 0,08–0,45 s; piedras de catapulta con parábola simulada en pantalla (offset vertical `-h·4t(1−t)`). El daño es instantáneo al disparar o al impactar (decisión en `04-arquitectura-tecnica.md`). |
| Muros, puertas, escalas | Geometría 3D transitable | Muros = edificios de 1 celda que bloquean la rejilla; puertas = celda transitable para el dueño; escalas/torres = máquinas que permiten cruzar muros; todo validado en `MapGrid`. |
| Naval | Agua 3D con boyantes | El agua es un tipo de terreno; barcos y barcazas se mueven por celdas de agua con su propio coste/pathfinding; embarque al pisar la orilla. |
| Niebla de guerra | Volumétrica | Rejilla 2D de visibilidad por jugador (3 estados: desconocido / explorado / visible); sprites y unidades enemigas se ocultan fuera de la vista; overlay oscuro por celdas en pantalla y minimapa. |
| Caza | Animales 3D con IA | Nodos de caza 2D (ciervos/jabalíes) con cantidad de alimento; el trabajador se acerca y “caza” como un nodo más (equivalente a talar). |
| Cámaras de asedio y proyectiles de área | Física | Área de efecto como círculo 2D sobre la rejilla; la física de juego 2D usa `Alis.Core.Physic` (sin física 3D). |
| Efectos (fuego, veneno, curación) | Partículas 3D | Overlays 2D: sprite/aura de color semitransparente, icono sobre la unidad y barras; sin iluminación dinámica. |
| Minimapa | Render 3D a textura | Rejilla 2D dibujada con `UiBatch` (cola de rectángulos por terrenos + puntos de unidades/edificios + rectángulo de cámara + niebla). |
| Iluminación/sombras | Motor AWE (bloom, bump, etc.) | Sombra 2D sencilla bajo sprites (elipse semitransparente generada o incluida en el sprite), sin shaders de iluminación. |

**Decisión de proyección:** cenital ortográfico en rejilla (no isométrico) porque el motor dibuja
quads alineados a los ejes y ordena por `Depth`; un isométrico 2:1 sería posible más adelante con
sprites de diamante y offset de dibujo, pero multiplica el arte y las reglas de selección. Se deja
como opción estética futura (ver `08-riesgos-y-decisiones.md`, D-02).

## 8. Lecciones de las críticas al original (qué evitar)

| Crítica recibida (Wikipedia/reviews) | Nuestra respuesta de diseño |
|---|---|
| **Ritmo lento**: producción de recursos y tiempos de construcción/investigación/entrenamiento demasiado largos (IGN, GamesRadar, Eurogamer). | Tiempos cortos (unidad 9–22 s, edificios 8–18 s, tecnologías 14–20 s), velocidades 1×/2×/4×, colas y asignación automática. Objetivo: acción en el primer minuto. |
| **Combate sin estrategia**: «mass, mindless brawls», todo se resuelve amasando unidades (IGN, Eurogamer). | Matriz de daño real (cortante/perforante/contundente), estancias con consecuencias, formaciones, auras, habilidad de héroe con radio/duración, asedio con bonus ×3,5. Pruebas que demuestren que composición y órdenes cambian el resultado. |
| **Microgestión tediosa y anticuada** (GamesRadar). | Trabajadores con auto-asignación al construir, auto-saqueo opcional, colas de producción, punto de reunión, mejoras de edificio claras. La profundidad viene de decisiones, no de clics repetidos. |
| **Poca originalidad / genérico** (GameSpot, IGN, GamesRadar). | Identidad propia: 2D cenital legible, contenido y textos originales, foco en claridad de gestión + táctica; el sample además sirve como escaparate del motor Alis. |
| **Narrativa, voces y guion pobres** (todas las críticas). | Nada de voces: diálogos breves en texto con retrato 2D y objetivos claros; guion propio y sobrio. |
| **Misiones muy lineales** (Eurogamer). | Objetivos primarios/secundarios con recompensas, triggers variados (oleadas, zonas, tiempos, escoltas) y escaramuza configurable. |
| **Dificultad alta/injusta** (GameSpot). | Dificultades de IA (fácil/normal/difícil), avisos de oleada con cuenta atrás, alertas claras de ataque y hambruna. |

## 9. Matriz de cobertura referencia → nuestro juego (actualizada 2026-12-20)

Leyenda: ✅ implementado · 🟡 parcial · ⬜ pendiente. El detalle de cada brecha, con tareas y orden
de implementación, está en [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md).

| Sistema del original | Estado 2D actual |
|---|---|
| 3 recursos + mantenimiento + hambruna al 10 % | ✅ |
| Trabajadores reclutados uno a uno en centro principal | ✅ (ilota/esclavo/nubio) |
| Edificios que exigen trabajadores; 2 aceleran talleres | ✅ (talleres exigen 1–2) |
| Transporte de madera y recogida de botín al centro | ✅ madera/botín; 🟡 oro/alimento directos al almacén |
| Almacenes por raza (Esparta 3 recursos; Persia/Egipto madera/alimento separados) | ⬜ |
| Plazas por raza (granja 3, redil 2, oasis 4, refinería 3, tamiz 4) | 🟡 (granja 2 y tamiz 3 a corregir; resto OK) |
| Reparar / cazar / auto-reparar / auto-recoger | ✅ (reparación de edificios; falta de máquinas) |
| Diseñador de unidad con coste/tiempo variable, 3 ranuras y stock | ✅; ⬜ venta de botín y armas de dos manos |
| Investigar + fabricar una vez + equipar | ✅ |
| Botín de armas con stock limitado y fallback investigado | ✅ |
| Estancias (4) y formaciones (3) | ✅ |
| Héroes con XP, niveles y habilidades | 🟡 (nivel 5 actual frente a 6 documentado; falta veteranos de 3 niveles) |
| Revivir héroes y derrota por héroe requerido | ✅ |
| Unidades de apoyo (Misterio, Flautista, Sanador, Acólito, Horus, Anubis, Bast) | ✅ mecánicas; 🟡 reasignar Misterio/Sanador/Acólito a su facción documentada |
| Estados y habilidades de área | ✅ |
| Máquinas de asedio con tripulación y captura | 🟡 (ariete como unidad sin tripulación; faltan catapulta, torre, carro, máquina lanzadora) |
| Animales de montura y captura (caballo, racer, camello, elefante...) | ✅ |
| Armamento estacionario (ballesta, escudos, arcos, escalas) | ✅ |
| Murallas, puertas, trampas | ✅ |
| Naval, embarque y abordaje | ✅ |
| Niebla de guerra 2D | ✅ |
| 3 facciones jugables | ✅ (Lacedemonios, Persas, Egipcios; catálogo de edificios/clases aún parcial) |
| Campañas y progresión (26 posiciones documentadas) | 🟡 (3 misiones sobre un mapa; perfil de completadas) |
| Escaramuza configurable y dificultad | ⬜ |
| HUD tipo original (minimapa con marcadores, cola cancelable, grupos, Alt, notificaciones clicables, feedback) | ✅ (retrato/iconos, F12, cola Shift, patrullar y audio integrados) |
| Pantallas: menú principal, carga, opciones, créditos, resultados | ✅ (clon completo con arte procedural propio; ver `12-interfaz-original.md`) |
| Guardado/carga y opciones persistentes | 🟡 (perfil JSON de idioma/misión/completadas/volúmenes; falta guardado de partida) |
| Audio y música | ✅ (289 WAV propios: música adaptativa, 3 ambientes, 70 SFX, 206 voces; `Alis.Core.Audio` + opciones persistentes; ver `13-audio.md`) |
| Animaciones y efectos 2D | 🟡 (sprites estáticos, marcadores/proyectiles; faltan frames y efectos) |
| Multijugador y editor/mods | 🟡 Multijugador en red ✅ (`F6-01`); editor/mods pendientes (`F6-02`…`F6-04`) |
