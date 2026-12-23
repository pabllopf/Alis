# 03 — Diseño de juego (GDD 2D)

> **Vigencia (20/12/2026):** este GDD nació como diseño inicial de Fase 0–3; algunas tablas y
> estados de sus secciones 2–13 se han quedado atrás respecto al código actual. El **estado real**
> está en [`02-estado-actual.md`](02-estado-actual.md), la **brecha detallada frente al original**
> en [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md) y las correcciones de diseño
> aportadas por la Enciclopedia documental en el **anexo 14** al final de este documento (que
> prevalece sobre detalles concretos de las secciones anteriores).
> Leyenda: ✅ ya implementado · 🟡 parcial · ⬜ planificado. Los números marcados como
> «propuesta» son puntos de partida para balancear; los implementados viven en
> `Assets/Data/gamedata.json`.

<p align="center"><img src="screenshoots/14_gameplay_combat.png" alt="Combate con formaciones, estancias y habilidades." width="760"><br><sub>Combate con formaciones, estancias y habilidades.</sub></p>


<p align="center"><img src="screenshoots/20_gameplay_unit_designer.png" alt="Diseñador de unidad con loadout, coste y stock de botín." width="760"><br><sub>Diseñador de unidad con loadout, coste y stock de botín.</sub></p>


## 1. Bucle de juego

1. **Reclutar** trabajadores en el edificio principal.
2. **Recolectar** oro (minas sobre yacimientos), madera (talar árboles) y alimento (granjas y
   caza de animales por ecosistema) y transportarlo a la Acrópolis/almacenes.
3. **Construir** edificios económicos y militares; los edificios productivos necesitan trabajadores
   dentro.
4. **Investigar** tecnologías y **fabricar** equipo una sola vez; el equipo queda disponible para
   todo el ejército. Alternativa: **saquear** equipo de los cadáveres.
5. **Entrenar y equipar** soldados (3 clases × 3 ranuras) y héroes.
6. **Formar** el ejército, elegir estancia/formación y **combatir** cumpliendo objetivos.
7. **Ganar** cumpliendo los objetivos primarios; los secundarios dan recompensas.

## 2. Recursos y economía

| Recurso | Obtención | Notas de diseño | Estado |
|---|---|---|---|
| **Oro** | Mina sobre yacimiento (1×1); trabajadores dentro producen +0,55/s cada uno (3 plazas). | En el original cada raza tiene su edificio (mina/refinería/tamiz). | ✅ Lacedemonios |
| **Madera** | Ilotas talan árboles (nodo con 70 de madera), cargan 10 y descargan en Acrópolis/almacén. | Se puede mandar cualquier número de trabajadores. | ✅ |
| **Alimento** | Granjas (2×2, 2 plazas, +0,95/s por trabajador). Caza de fauna nativa por ecosistema (ciervo, íbice, jabalí, gacela, órix, avestruz) que vaga y huye por el mapa. | El cazador persigue a la presa; el animal se detiene acorralado y su carne se lleva al depósito. | ✅ granja · ✅ caza |
| **Almacenamiento** | Capacidad base 200 por recurso + 200 de la Acrópolis + 150 por almacén. | Original: espartanos necesitan almacén para los 3 recursos; egipcios/persas tienen almacenes separados de madera y alimento. | ✅ global · ⬜ por raza |
| **Mantenimiento** | Cada unidad consume alimento por minuto (campos `upkeep`). | | ✅ |
| **Hambruna** | Si el alimento llega a 0 durante >6 s, la vida baja un 2 % del máximo por segundo hasta el 10 %. Al volver el alimento se recupera el aviso; la vida no se regenera sola. | Igual que el original (suelo del 10 %). | ✅ |
| **Tope de población** | Acrópolis +25; las unidades y la cola consumen población. | Futuro: edificios que amplíen el tope. | ✅ |

Cifras iniciales de la misión: 140 oro, 190 madera, 230 alimento (tope 400 con la Acrópolis).

## 3. Trabajadores

- **Ilotas** (Lacedemonios; Esclavos en Persas/Egipcios): 50 alimento, 9 s, 1 de población, 70 de
  vida, velocidad 3,0, visión 5, mantenimiento 2/min, carga 10, recolección 0,8/s, construcción 1,0.
  Se entrenan **de uno en uno** en la Acrópolis. ✅
- **Tareas:** talar (✅), construir/terminar obras (✅), trabajar en granja/mina (✅), saquear
  cadáveres (✅), **reparar** edificios y máquinas (⬜), **cazar** (✅: persiguen animales por
  ecosistema, los acorralan y recogen carne), **operar máquinas de asedio
  y moverlas** (⬜), **recoger armas y llevarlas al edificio principal** (🟡: hoy el saqueo añade el
  equipo al inventario global), **construir barcos** (⬜), **luchar** (⬜: hoy no combaten),
  **auto-reparar / auto-recoger** (⬜; existe auto-saqueo ✅).
- **Asignación:** al colocar una obra acude sola el ilota inactivo más cercano (≤14 casillas); el
  resto se asigna con clic derecho sobre la obra/granja/mina. Las plazas de granja (2) y mina (3)
  están limitadas; en Fase 4 serán por raza (original: granja espartana 3, refinería persa 3,
  tamiz egipcio 4, oasis egipcio 4, redil persa 2).
- **Mejora futura (Fase 4):** un trabajador por edificio de investigación/fabricación (o 2 para
  acelerar).

## 4. Edificios

Estado: ✅ en el juego · 🟡 existe pero falta algo del diseño · ⬜ planeado (Fase 4).

### 4.1 Lacedemonios

| Edificio | Coste (oro/madera) | Tiempo | Huella | Plazas / función | Estado |
|---|---|---|---|---|---|
| **Acrópolis** (→ Palacio) | inicial | — | 4×4 | Entrena ilota, Leónidas, flautista; dropoff; +200 almacén; +25 pob. | ✅ · ⬜ mejora a Palacio |
| **Almacén** | 40 madera | 8 s | 2×2 | +150 almacén; dropoff | 🟡 (en el original hay almacén de oro y de madera separados) |
| **Granja** | 50 madera | 10 s | 2×2 | 2 plazas (original 3); +0,95 alim/s por ilota | ✅ |
| **Mina de oro** | 60 madera | 12 s | 1×1 sobre yacimiento | 3 plazas; +0,55 oro/s por ilota | ✅ |
| **Cuartel** | 70 madera + 20 oro | 14 s | 3×3 | Entrena psilo, perieco y hoplita con arma melee | ✅ |
| **Campo de tiro** | 70 madera + 20 oro | 14 s | 3×3 | Entrena las 3 clases como arqueros (requiere arco disponible) | ✅ |
| **Taller** | 90 madera + 40 oro | 16 s | 3×3 | Investiga las 5 tecnologías y fabrica el equipo investigado | 🟡 (en el original Taller de armas + Forja + 1–2 trabajadores; hoy no requiere trabajador) |
| **Taller de asedio** | 100 madera + 50 oro | 18 s | 3×3 | Entrena ariete | 🟡 (faltan carro, carro de batalla, torre de asedio, catapulta) |
| **Gimnasio** | propuesta | | 2×2 | Flautistas, mejoras de apoyo | ⬜ |
| **Oráculo** | propuesta | | 2×2 | Misterios (curandera/vidente) | ⬜ |
| **Establos** | propuesta | | 2×2 | Cría caballos | ⬜ |
| **Puerto** | propuesta, junto al agua | | 3×3 | Birreme, trirreme, barcaza; investigaciones navales | ⬜ |
| **Muralla de madera / piedra**, **trampas** | propuesta | | 1×1 | Bloqueo de rejilla / daño | ⬜ |
| **Palacio** (mejora de Acrópolis) | propuesta | | 4×4 | Nuevos edificios, unidades e investigación | ⬜ |

### 4.2 Persas (base jugable implementada; catálogo documentado pendiente)

| Edificio | Función (según manual) | Estado |
|---|---|---|
| **Tachara** (→ Palacio) | Edificio principal; esclavos; dropoff de todo | 🟡 (solo edificio objetivo; sin entrenar esclavos) |
| **Cuartel persa** | Entrena lancero/inmortal/arquero (hoy) | 🟡 (en el original: Escuela de guerra melee + Campo de tiro) |
| **Refinería de oro** | 3 esclavos extraen oro | ⬜ |
| **Redil de ovejas** | 2 esclavos producen alimento | ⬜ |
| **Armería** | Investiga armas (con esclavo) | ⬜ |
| **Fundiciones** | Mejoras de armas y escudos | ⬜ |
| **Sala de trazado** | Investigación para barcos y arietes | ⬜ |
| **Salón ritual** | Acolitos de fuego; ceremonias de mejora | ⬜ |
| **Altar de fuego** (→ Santuario) | Aura de mejora para guerreros cercanos | ⬜ |
| **Pinfold de camellos** (→ Granja de animales de guerra) | Camellos, elefantes, elefantes de guerra | ⬜ |
| **Stud** | Racer / caballos | ⬜ |
| **Choza de sanadores** | Sanadores | ⬜ |
| **Casa de guerra** | Equipo: escalas, escudos y arcos estacionarios | ⬜ |
| **Ballesta** | Torre estacionaria que consume madera | ⬜ |
| **Murallas y trampas** | Defensa | ⬜ |

### 4.3 Egipcios (base jugable implementada; catálogo documentado pendiente)

| Edificio | Función | Estado |
|---|---|---|
| **Casa del Faraón** (→ Palacio del Faraón) | Edificio principal; esclavos; dropoff | ⬜ |
| **Almacén de madera / Almacén de alimento** | Almacenes separados | ⬜ |
| **Tamiz de oro** | 4 esclavos extraen oro | ⬜ |
| **Oasis** | 4 esclavos producen alimento | ⬜ |
| **Templo** | Horus, Anubis y Bast + investigaciones | ⬜ |
| **Casa de armas** | Investiga armas y escudos | ⬜ |
| **Casa del conocimiento** | Mejora escudos y daño | ⬜ |
| **Establo** | Caballos y carros | ⬜ |
| **Cuartel / Campo de tiro** | Entrenamiento melee / rango | ⬜ |
| **Campamento de asalto** | Equipo de asedio (escalas, arcos/escudos estacionarios) | ⬜ |
| **Taller de asedio** | Carro de batalla pesado, máquina de lanzamiento, ariete | ⬜ |
| **Astillero** | Barcos (junto al agua) | ⬜ |
| **Obelisco** | Ralentiza enemigos cercanos | ⬜ |

Reglas comunes de edificios: huella en rejilla, validación de terreno/ocupación, obra progresiva
con trabajadores, vida y armadura, requisitos tecnológicos, destrucción → escombros. En Fase 4:
**requisitos de construcción** (algunos edificios exigen tener otro o una tecnología), **mejoras**
(Acrópolis→Palacio, altar→santuario, etc.) y **puertas/murallas** que modifican la rejilla.

## 5. Unidades

### 5.1 Clases base (3 por facción)

| Clase | Rol | Lacedemonios | Persas | Egipcios |
|---|---|---|---|---|
| **Ligera** | Rápida, barata, poca armadura; buena como arquero u hostigador | Psilo ✅ | Guerrero Kara ⬜ | Mercenario nubio ⬜ |
| **Media** | Equilibrada melee/distancia | Perieco ✅ | Noble ⬜ (hoy «lancero_persa» 🟡) | Mighty Nadsez ⬜ |
| **Pesada** | Muro de escudos lento y muy resistente | Hoplita ✅ | Inmortal ✅ | Guardia del Faraón ⬜ |

Todas las clases pueden entrenarse como cuerpo a cuerpo (cuartel) o como arqueros (campo de tiro)
y personalizarse con equipo. Stats actuales de las clases lacedemonias: psilo (80 vida, vel. 3,1,
armadura 0, ligera), perieco (120, 2,7, 0,05, media), hoplita (175, 2,35, 0,10, pesada). Costes y
tiempos en `gamedata.json` (45/15 alim/oro 11 s; 60/25 15 s; 80/35 20 s).

### 5.2 Héroes

- **Leónidas** (Lacedemonios) ✅: 330 de vida, vel. 2,8, armadura 0,12 pesada, 2 de población,
  35 s, único. Habilidad activa **¡Arenga!**: +30 % de daño a soldados aliados en 6 casillas
  durante 10 s, recarga 45 s. Gana XP combatiendo y sube hasta nivel 5 (+30 vida máx. y +10 % daño
  por nivel).
- **Plan Fase 4 (fiel al original):** al subir de nivel el héroe ofrece **elegir 1 de 3
  habilidades** que quedan activas; los héroes pueden **revivirse** en el edificio principal por un
  coste si la misión no exige que sobrevivan; héroes por facción: Jerjes, Mardonio, Demarato
  (Persas), Inaros, Megabizo (Egipcios)… con perks propios. Misiones con «si muere el héroe, derrota».

### 5.3 Unidades de apoyo

| Facción | Unidad | Habilidades (original) | Estado |
|---|---|---|---|
| Lacedemonios | **Flautista** | Aura de moral: +20 % de daño a soldados aliados en 5,5 casillas | ✅ |
| Lacedemonios | **Misterio** (sacerdotisa) | Cura unidades heridas; visión a través de la niebla; mejoras en el Oráculo | ⬜ |
| Persas | **Acólito de fuego** | Lanza orbes de fuego a distancia (daño en área); investigación en Salón ritual | ⬜ |
| Persas | **Sanador** | Coloca tiendas de curación en el campo; halcón que revela niebla | ⬜ |
| Egipcios | **Sacerdote de Horus** | Ciega enemigos; con investigación, aliento de fuego que quema | ⬜ |
| Egipcios | **Sacerdote de Anubis** | Golpea con ganchos; grito que reduce armadura; con investigación, veneno | ⬜ |
| Egipcios | **Sacerdotisa de Bast** | Cura aliados; con investigación, invoca una pantera | ⬜ |

### 5.4 Máquinas de asedio, estacionarias y monturas

| Elemento | Reglas del original | Nuestro plan 2D | Estado |
|---|---|---|---|
| **Ariete** | Vehículo de asedio con escudos que protegen a los operarios; necesita operarios; capturable | Ya existe como unidad autónoma de asedio (Lacedemonios). Fase 4: requiere tripulación y puede capturarse | 🟡 |
| **Catapulta / máquina de lanzamiento** | Lanza piedras o lluvia de flechas en área; requiere 2 operarios (uno la mueve/opera) | Proyectil 2D con parábola y daño en área | ⬜ |
| **Torre de asedio** | Permite a la infantería cruzar murallas; 2 operarios, 4 pasajeros | Máquina que permite cruzar muros; sprites 2D grandes | ⬜ |
| **Carro / carro de batalla** | Rápido, 1 conductor + 1–2 guerreros a distancia; embiste con daño propio | Vehículo 2D con pasajeros | ⬜ |
| **Ballesta / armas estacionarias** | Ballestas, escudos y arcos estacionarios; montar/desmontar; consumen madera por disparo | Edificio/entidad fija o transportable que dispara | ⬜ |
| **Escaleras de asedio** | Equipo para cruzar murallas | Objeto de equipo de asalto | ⬜ |
| **Animales** | Caballo (1), camello (2), elefante (2), elefante de guerra (4); embisten; al morir el elefante daña a los cercanos | Entidades «montura» con plazas; un guerrero hace clic derecho para montar; capturables | ⬜ |
| **Armas de botín** | Equipo de caídos, con stock limitado | Ver §6 | 🟡 |

### 5.5 Animales de caza por ecosistema

- **Especies nativas:** `deer` (ciervo), `ibex` (íbice), `boar` (jabalí), `gazelle` (gacela),
  `oryx` (órix) y `ostrich` (avestruz). `AnimalSpecies.EcosystemFor` clasifica cada mapa
  (`highlands`, `desert`, `nile`, `wetlands`, `coast`, `islands`, `forest`, `plains`) por
  `mapId`, clima y mezcla de terreno; cada nodo `hunt` recibe una especie nativa determinista y
  los biomas mezclan al menos dos especies.
- **Movimiento:** cada animal tiene un territorio (`Home`, radio 13 casillas), alterna pastoreo y
  paseo aleatorio determinista (radio 8) por celdas transitables con comprobación de camino
  (`IsAnimalPathClear`) y rodeo de obstáculos, y actualiza su celda/ocupación del mapa; si un
  trabajador o soldado se acerca (≤4,8 casillas) huye más lejos y a mayor velocidad, y al verse
  acorralado (≤2,25) se detiene para poder ser cazado. `UpdateAnimals` corre cada tick a 30 Hz y
  su estado viaja en guardado y `SimHash`.
- **Caza:** el trabajador persigue al animal si se aleja más de 1,75 casillas, lo esquila
  mientras está en alcance y devuelve la carne al depósito; al agotar el nodo el animal
  desaparece y libera su celda. Escala visual 64×48 por especie (`p_animal_<id>.bmp` y hoja de 4
  frames `p_animal_<id>_sheet.bmp`), con espejo horizontal según `Facing` y sombra suave acorde.

### 5.6 Barcos (Fase 4)

| Barco | Tripulantes / función | Disponible en |
|---|---|---|
| **Birreme / barco ligero** | 5 tripulantes, rápido, sin armas a bordo, puede embestir (con daño propio) y abordar | Puerto (Lacedemonios/Egipcios) o directamente en la orilla (Persas) |
| **Trirreme / barco pesado** | 10 tripulantes, catapulta/armas a bordo | Puerto / orilla |
| **Barcaza** | Transporte lento y espacioso de tropas, animales y máquinas | Puerto / orilla |

Reglas: el agua es terreno transitable solo para barcos; embarque/desembarque con clic derecho
(solo en orillas llanas); **abordaje** al acercarse a un barco enemigo dañado y eliminar a su
tripulación para capturarlo; los barcos se construyen en el puerto (o en la orilla para Persas) y
se pueden atacar con máquinas de largo alcance.

## 6. Equipo y diseñador de unidad

### 6.1 Reglas (objetivo del diseño)

- **Tres ranuras:** principal, secundaria, escudo. El **edificio de entrenamiento** determina el
  arma primaria: cuartel/escuela de guerra → arma melee predeterminada de la clase; campo de tiro →
  arco (la mejor arma a distancia disponible).
- **Restricciones:** un arma a distancia como **principal** impide llevar escudo; un arma no puede
  ocupar las dos ranuras; el escudo depende de la combinación de armas; solo algunas clases pueden
  equipar armas/escudo (trabajadores y apoyo no; ariete tampoco).
- **Cambio en combate:** la unidad con arma secundaria elige automáticamente la adecuada según la
  distancia (y puede añadirse un botón de cambio manual).
- **Investigación + fabricación única:** una tecnología desbloquea la pieza; se fabrica una vez en
  el taller (coste y tiempo únicos) y queda disponible para todas las unidades. Las piezas
  iniciales (lanza corta, espada, lanza, arco, pelta, aspis) están disponibles desde el inicio.
- **Coste variable:** el coste/tiempo de entrenar una unidad depende del equipo elegido (más equipo
  = más caro/lento). ✅
- **Diseñador de unidad (UI):** antes de entrenar se elige clase + equipo en una ventana con las
  tres ranuras y la lista de equipo disponible, con coste total y stock. ✅
- **Reentrenamiento con coste y tiempo:** una unidad ya entrenada **no cambia de equipo gratis**.
  Desde el panel de selección se abre el mismo diseñador en modo reentrenamiento: elegir un loadout
  distinto cobra al instante los recursos y el stock de botín de cada unidad del grupo (todo o
  nada) y la encierra en `UnitState.Retraining` durante un tiempo proporcional al cambio. Mientras
  reentrena permanece inmóvil, ignora órdenes y no combate, pero sigue siendo atacable y puede
  morir; el nuevo loadout solo se aplica al terminar el temporizador. Requiere un edificio propio
  completado que entrene esa clase (cuartel/escuela para cuerpo a cuerpo, campo de tiro para
  arqueros). ✅
- **Identificación visual:** cada pieza de equipo tiene un **icono representativo único**
  (`ui_i_equip_<id>.bmp`) visible en el panel de selección, las filas del diseñador/reentrenamiento,
  el taller y la wiki, y cada arma/escudo tiene su **hoja de animación direccional propia**
  (`e_<id>_sheet.bmp`) que se compone sobre la unidad según su loadout vivo (ataque distinto para
  lanza, espada, hachas, arcos, espadas dobles, escudos, etc.). ✅
- **Botín de armas (Fase 4):** las armas de los caídos se recogen (hoy se desbloquean
  globalmente y gratis 🟡). El objetivo fiel al original es un **stock limitado por pieza** (p. ej.
  «hacha ×3»), que abarata la unidad, no requiere investigación y se agota; si se agota y no está
  investigada, no se puede equipar (se muestra en rojo). Los trabajadores llevan el botín al
  edificio principal.

### 6.2 Catálogo actual de equipo

| Equipo | Tipo | Daño | Tipo de daño | Alcance | Cd | Vs edificio | Notas |
|---|---|---|---|---|---|---|---|
| Puños (`fists`, oculta) | arma | 4 | perforante | 0,9 | 1,2 | 0,1 | Solo trabajadores/apoyo |
| Lanza corta | arma | 12 | perforante | 1,05 | 1,1 | 0,4 | Inicial (psilo) |
| Espada (xiphos) | arma | 14 | cortante | 0,95 | 1,0 | 0,4 | Inicial (Espartiata/Leónidas) |
| Lanza larga (dory) | arma | 16 | perforante | 1,35 | 1,25 | 0,45 | Inicial (hoplita) |
| Arco corto | arma | 11 | perforante | 5,5 | 1,6 | 0,15 | Inicial, a distancia, sin escudo |
| Hacha de guerra | arma | 19 | contundente | 0,95 | 1,5 | 0,8 | Requiere `axe_forge`; fabricar 35 oro + 25 madera, 12 s |
| Arco largo | arma | 15 | perforante | 6,5 | 1,65 | 0,15 | Requiere `long_bow`; fabricar 30 oro + 40 madera, 14 s |
| Ariete (oculta) | arma | 55 | contundente | 1,7 | 2,5 | 3,5 | Solo para la unidad `battering_ram` |
| Pelta | escudo | — | — | — | — | — | +0,06 armadura, inicial |
| Aspis | escudo | — | — | — | — | — | +0,14 armadura, inicial |

**Matriz de daño** (multiplicador según tipo de daño × clase de armadura del objetivo):

| Daño \ Armadura | Ligera | Media | Pesada |
|---|---|---|---|
| **Cortante** (espada) | 1,5 | 1,0 | 0,75 |
| **Perforante** (lanza, arco) | 0,75 | 1,5 | 1,0 |
| **Contundente** (hacha, ariete) | 1,0 | 0,75 | 1,5 |

Daño = daño del arma × multiplicador × (1 − armadura efectiva) × multiplicadores del atacante
(tecnologías, aura, buffs, nivel de héroe), mínimo 1. Armadura efectiva = armadura base + escudo +
tecnología, tope 75 %. Contra edificios: daño × `vsBuilding` × (1 − armadura del edificio).

### 6.3 Tecnologías actuales (Taller)

| Tecnología | Coste | Tiempo | Efecto |
|---|---|---|---|
| Forja de hachas | 40 oro, 25 madera | 14 s | Desbloquea la fabricación de `war_axe` |
| Arco largo | 45 oro, 35 madera | 16 s | Desbloquea la fabricación de `long_bow` |
| Coraza de bronce | 60 oro, 20 madera | 18 s | +8 % armadura para todas las unidades |
| Logística de campaña | 50 oro, 40 madera | 16 s | +15 % recolección y producción de trabajadores |
| Disciplina espartana | 70 oro, 30 madera | 20 s | +10 % daño para todas las unidades |

Fase 4: prerrequisitos entre tecnologías, más tecnologías por facción (mejoras de clase como
«Sharpshooting», «Dual-sword Combat», «Strength of Nile», movilización, navegación, mejoras de
asedio, etc.) y mejoras de edificio.

## 7. Combate

- **Estancias** (por defecto Defensiva): Agresiva (persigue sin límite), Defensiva (persigue hasta
  6 casillas de su ancla y vuelve), Mantener posición (no persigue; solo lo que tenga a alcance),
  Pasiva (no inicia; responde si la atacan). ✅
- **Formaciones** de grupo: Línea (hasta 8 por fila, luego envuelve), Columna (detrás del destino),
  Libre (todos al punto). Las selecciones mixtas se ordenan por rango: cuerpo a cuerpo y animales
  delante, arqueros/unidades a distancia, artillería/asedio y héroes/ilotas al final. Mantener el
  clic derecho en el suelo previsualiza las plazas y permite orientar la formación con el ratón
  antes de soltar. La actitud de combate se aplica a todas las unidades seleccionadas. ✅
- **Adquisición automática:** cada 0,2 s en el radio de visión (`sight`); el ariete prioriza
  edificios. ✅
- **Buffs/estados:** aura del flautista, Arenga del héroe. Fase 4: curación, ceguera, quemadura,
  veneno, reducción de armadura, ralentización (Obelisco), auras de edificio (Altar/Santuario),
  invocaciones (pantera) y **daño en área** de catapultas/máquinas de lanzamiento.
- **Asedio de fortificaciones (Fase 4):** muros de madera (débiles al fuego) y piedra; puertas;
  escalas y torres para cruzar; trampas (estacas/piedra). Al atacar cualquier edificio o muralla,
  las unidades lanzan una antorcha de fuego: la estructura arde, pierde salud gradualmente mientras
  no se repare y se muestra con fuego/humo; al llegar un trabajador a repararla se sofocan las llamas
  y recupera salud con madera.
- **Progresión de construcciones:** la paleta de los ilotas muestra todas las construcciones
  de la facción con su icono único: primero las desbloqueadas y después las bloqueadas
  atenuadas con etiqueta `LOCK` y sus requisitos en el tooltip (sin permitir clic). Se
  desbloquean al completar edificios prerrequisito (cuartel → taller de asedio,
  taller → forja, muro de piedra → puerta/trampa, etc.) o al investigar mejoras tecnológicas
  (`discipline` → arena, `spartiate_mobilization` → gimnasio, etc.) y al mejorar la sede principal
  o altares (`palace`, `sanctuary`, `palace_of_the_pharaoh`). Cada construcción tiene un icono
  único en la paleta y en el cursor.
- **Tripulación y captura (Fase 4):** las máquinas necesitan operarios (p. ej. catapulta 2, ariete
  con operarios protegidos por escudos); sin operarios no funcionan; si mueren los operarios
  enemigos, la máquina puede ser tripulada por el jugador. Igual para animales y barcos.
- **Muerte y cadáveres:** las unidades militares no-trabajadoras y no-asedio dejan cadáver con su
  loadout; los cadáveres se pueden saquear y caducan a los 90 s. Los héroes caídos: alerta; Fase 4:
  revivir.
- **Condiciones de victoria/derrota:** por misión (`DestroyAll`, `CollectResource`,
  `ProtectBuilding`; Fase 4: `KillHero`, `SurviveTime`, `Escort`, `CaptureArea`, triggers).

## 8. Niebla de guerra y visión (Fase 4)

- **Rejilla de visibilidad 2D por jugador** con tres estados: desconocido (negro), explorado (gris,
  sin unidades enemigas visibles) y visible (a color).
- Cada unidad/edificio aporta un radio de visión (`sight`/visión de edificio); las unidades de
  apoyo pueden ampliar o atravesar la niebla (Misterios, Sanadores con halcón).
- Render: overlay de oscurecimiento por celdas en el mundo (o textura de máscara) y minimapa con
  zonas negras/grises. Las unidades enemigas fuera de la vista no se dibujan ni se pueden
  seleccionar; las estructuras exploradas se recuerdan.
- Impacto en la simulación: la adquisición de objetivos enemigos requiere visibilidad; la IA
  recuerda posiciones exploradas con histéresis.

## 9. Misiones, campañas y modos

- **Estructura de misión (`MissionDef`):** mapa, nodos, jugadores, edificios/unidades iniciales,
  objetivos (primarios/secundarios con recompensa) y configuración de IA. Validada al cargar. ✅
- **Objetivos actuales:** `DestroyAll`, `CollectResource`, `ProtectBuilding`. ✅
- **Ampliación Fase 4:** triggers por tiempo/zona/muerte/construcción/objetivo con acciones
  (oleada, mensaje/diálogo con retrato, recompensa, nuevo objetivo, victoria/derrota), objetivos
  secuenciales, `KillHero`, `SurviveTime`, `Escort`, `CaptureArea`.
- **Campañas (v1.0):** 3 campañas independientes entre sí (Egipto, Persia, Esparta), **4 misiones jugables cada una (12 en total)** sobre 5 mapas propios y con desbloqueo secuencial; diseño previsto originalmente:
- **Campañas (diseño base):** 3 campañas independientes entre sí (Egipto, Persia, Esparta), lineales por dentro:
  - **Plan mínimo v1.0:** 3–5 misiones por facción (9–15 en total).
  - **Objetivo final:** 9 egipcias, 8 persas, 9 espartanas (26, como el original).
  - Inspiración histórica: rebelión egipcia de Inaros; ascenso de Jerjes, Termópilas, Salamina y
    Platea; defensa de Leónidas y liderazgo de Pausanias. Textos y diálogos propios.
  - **Progreso persistente:** misiones desbloqueadas, resultados, perfil (oro de campaña/medallas).
- **Escaramuza:** elegir mapa, facción, número de oponentes (IA/humano), dificultad y tipo («sin
  oponentes», «solo IA», «abierta»). Cada participante (jugador o IA) empieza con trabajadores y
  soldados básicos más un grupo de exhibición: 1 caballo de su facción con jinete, 1 montura
  especial (carro de batalla / elefante de guerra / carro pesado egipcio) con sus jinetes y su
  conductor cuando lo necesita, y 1 máquina de asedio con tripulación. Cada base tiene un
  yacimiento de oro propio cerca y la IA construye su mina en el depósito más cercano a su sede,
  nunca en el de otra base. ✅
- **Multijugador en red (✅ `F6-01`):** hasta 4 jugadores simultáneos por WebSocket con salas anfitrión/invitado, lobby/chat sincronizados y lockstep determinista sobre `Alis.Extension.Network`; en navegador se avisa de la limitación de sockets de escucha.

## 10. Inteligencia artificial

- **IA de misión actual (`AiDirector`):** ingreso guionizado, entrenamiento continuo en el cuartel
  persa con composición fija, tope de unidades, guarnición y oleadas periódicas crecientes hacia la
  Acrópolis. ✅
- **IA objetivo (Fase 4):**
  - **Económica:** recluta trabajadores, asigna recursos por prioridades dinámicas, construye y
    amplía según una orden de construcción, gestiona el mantenimiento y la hambruna.
  - **Militar:** elige composición y equipo según lo que ve (scouting), agrupa, usa estancias y
    formaciones, defiende puntos clave, ataca cuando tiene superioridad, gestiona oleadas y
    refuerzos con dificultad (fácil/normal/difícil: multiplicadores de ingreso, tiempo de reacción
    y agresividad).
  - **Scripting de misión:** triggers de oleadas, emboscadas, refuerzos por zona/tiempo, diálogos.
- **IA de unidad:** la actual (adquisición, estancias, leash, prioridad de asedio) se amplía con
  tripulaciones, monturas, naval, curación y habilidades de apoyo.

## 11. Interfaz y controles (2D)

### 11.1 HUD actual

- Barra superior: oro/madera/alimento (stock/tope y tasa +X/s), población, tiempo, cuenta atrás de
  oleada, botones Pausa/Velocidad/Depurar/Ayuda/Salir.
- Objetivos con estado `[ ]`/`[OK]`/`[X]`, progreso y recompensas.
- Notificaciones apiladas con color por severidad y expiración.
- Minimapa con terreno, nodos, edificios, unidades y rectángulo de cámara; clic/arrastre mueve la
  cámara.
- Panel de selección: título, vida, estadísticas de combate, estancia/formación/estado, carga del
  trabajador, filas de equipo de solo lectura con botón **Reentrenar** (o estado y progreso de
  reentrenamiento); inspección de enemigos; edificio con progreso, cola, trabajadores y
  descripción.
- Tarjeta de comandos contextual: paleta de construcción (trabajadores), órdenes militares
  (estancias, formaciones, atacar-mover, alto, Arenga, auto-saqueo), entrenar (edificios con
  cola), investigar y fabricar (taller).
- Overlays de mundo: barras de vida, barras de obra + % de construcción, contorno de selección,
  caja de selección, fantasma de colocación con validez/motivo, aviso de modo atacar-mover.
- Tooltips, ayuda (F1), depuración (F3), pausa y pantalla de victoria/derrota con reinicio.

### 11.2 HUD y UX objetivo (Fase 4–5)

- Retrato 2D de la unidad seleccionada y del edificio; ficha con estadísticas y equipo.
- **Diseñador de unidad** integrado en la tarjeta de entrenamiento (clase + 3 ranuras + coste total
  + stock de botín) y reutilizado en modo **reentrenamiento** desde el panel de selección.
- **Grupos:** Ctrl+1…9 crear, 1…9 seleccionar, Shift/Ctrl/Alt+clic para añadir/quitar; barra de
  grupos.
- **Alt** para mostrar barras de vida de todo; **Tab** para alternar unidades ociosas.
- Minimapa con niebla de guerra, marcadores de objetivos (amarillo), eventos (verde), ataques
  (rojo) y avisos clicables que llevan al lugar del evento.
- Pantallas: menú principal, selección de campaña/misión, escaramuza, carga, opciones
  (audio/vídeo/teclas), pausa, resultados; guardado/carga.
- Árbol de tecnologías visual y feedback de investigación/fabricación en curso.
- Marcadores de orden en el mundo (destino, ataque, recolectar, construir) y cursores contextuales.
- Barra de salud de edificios con nombre y estado (en obra, dañado, atacado).

### 11.3 Controles (actuales y objetivo)

| Acción | Actual | Objetivo |
|---|---|---|
| Seleccionar / caja / doble clic | ✅ | ✅ + Shift/Ctrl/Alt + grupos Ctrl+1–9 |
| Mover / atacar / recolectar / construir / asignar / saquear / rally | ✅ clic derecho | ✅ + cola de órdenes con Shift |
| Cámara | WASD, flechas, botón central, minimapa, rueda (zoom) | ✅ + bordes de pantalla opcionales |
| Estancias / formaciones | Q/E/R/F · Z/X/C | ✅ + botones |
| Atacar-mover / alto | A / S | ✅ |
| Pausa / velocidad | Espacio, P / T | ✅ + botones |
| Ayuda / depuración | F1 / F3 | ✅ |
| Cancelar / deseleccionar | Esc | ✅ |
| Reiniciar | Intro / botón | ✅ |
| Habilidades de héroe | Botón Arenga | + árbol de habilidades y teclas |
| Patrullar, reparar, recoger armas, montar, embarcar, desembarcar, abordar | ⬜ | ⬜ Fase 4 |

## 12. Audio (Fase 4–5) — implementado

- **Música adaptativa:** tema de menú, tema de campaña, carga narrativa por facción (Esparta, Persia,
  Egipto), capas de partida calma/tensa/guerra según el calor de combate y temas de victoria/derrota.
- **Ambiente por misión:** costa (Termópilas), desierto (Persia) y Nilo (Egipto), con olas, viento,
  arena, agua, aves y ecos lejanos; actividad visible de trabajo, martilleo y fuego en edificios
  dañados.
- **SFX:** interfaz, selección, órdenes (ack de facción), espada/lanza/escudo/arco, muertes y héroe,
  construcción, obra terminada, recolección de recursos, investigación/fabricación, venta/saqueo,
  habilidad de héroe/apoyo, trompa de oleada, objetivos y alertas.
- **Mezcla:** buses maestro/música/ambiente/efectos/voces con volumen y silencio propios; pausa sin
  SFX de simulación; persistencia en el perfil; pestaña Audio y tecla `N`. Implementación en
  `Alis.Core.Audio` + `Game/Audio` y detalle completo en [`13-audio.md`](13-audio.md).

### 12.1 Animaciones (F4-81) — implementado

- **Unidades:** hojas 6×30 (6 clips × 5 vistas canónicas = 8 direcciones con espejo) con idle, caminar, atacar, trabajar (talar/minar/cultivar/martillear),
  morir y castear; armas, escudos, capas, crestas y herramientas dibujadas por pose; ariete con
  ruedas/cabezal y pantera cuadrúpeda.
- **Edificios:** hojas 4×8 (2 clips × 4 fachadas 2,5D) idle/activa con estandartes de facción, antorchas, humo, forja, cultivos,
  animales, agua del oasis, flechas de campo de tiro y orbes de santuario; obra en construcción
  animada; humo/fuego en edificios dañados.
- **Herramientas y efectos:** atlas `fx_world.bmp` 4×24 (golpes de espada/lanza/hacha/pico/martillo/
  azada/arco/escudo, impactos, polvo, humo, fuego, curación, veneno, quemadura, aturdimiento, rotura
  de armadura, aura y fardos de recursos) sincronizado con el frame de impacto; las antorchas
  contra edificios y murallas usan la fila `fire` como proyectil con estela de brasas/humo e impacto
  ígneo, y los edificios ardientes muestran fuego/humo aunque conserven salud alta. Selección pulsante
  y destello de golpe en HUD. Implementación en `Game/Presentation/Animation/SpriteAnimation.cs`,
  `ViewSync` y `tools/generate_animation_assets.py`; detalle en [`14-animaciones.md`](14-animaciones.md).

## 13. Ritmo y balance: objetivos de aceptación

- Primera unidad entrenable en < 30 s; primer edificio militar en 2–3 min; partida de 15–30 min.
- Con una economía estable de 4–5 ilotas, el jugador puede sostener un ejército de 10–15 unidades
  sin hambruna y con crecimiento neto.
- En una batalla de 6 unidades contra 6 de coste similar, cambiar estancia/formación/composición
  debe cambiar el vencedor (prueba de diseño en `07-plan-de-pruebas.md`).
- Las oleadas persas deben ser un desafío creciente pero superable con la economía inicial +
  refuerzos (se validará con simulaciones headless y telemetría de partidas).


---

## 14. Anexo — Ajustes de diseño según la Enciclopedia documental (20/12/2026)

Este anexo resume lo que la nueva fuente confirma o corrige respecto al GDD inicial. El contraste
completo y las tareas están en [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md).

### 14.1 Economía, plazas y almacenes

- **Plazas documentadas:** Esparta Granja **3**; Persia Redil **2** y Refinería de oro **3**;
  Egipto Oasis **4** y Tamiz de oro **4**. La Mina de oro espartana no tiene cifra fijada en la
  fuente. Nuestro dato actual debe corregirse: `farm` 2→3 y `gold_sieve` 3→4.
- **Almacenes por raza:** Esparta usa Almacén (oro/madera) + Granero; Persia y Egipto tienen
  Almacén de madera y Almacén de alimento separados, con la capacidad de oro dependiente del centro
  principal. Nuestro `storageBonus = 9999` en Tachara/Palacio es una simplificación a sustituir.
- **Trabajadores:** se reclutan de uno en uno en el centro principal; varios colaboran en obras y
  dos aceleran talleres/investigación; el constructor se autoasigna si el edificio requiere
  personal; reparar/recolectar puede automatizarse; los persas construyen barcos y arietes en la
  costa mediante trabajadores tras investigar.
- **Caza y botín:** la caza da alimento (nodos `hunt` ya implementados); el equipo de caídos pasa a
  inventario con stock verde/rojo, abarata el diseño, puede ser ajeno/no investigable y puede
  **venderse a mitad de valor (individual o lotes de 5)**.

### 14.2 Diseñador, equipo y tecnología

- Tres ranuras (principal, secundaria, escudo). Las armas pueden ser de **una o dos manos**; el
  escudo es incompatible con armas de dos manos (`TwoHanded` implementado).
- El cambio de loadout tras entrenar exige **reentrenamiento pagado y temporizado** en un edificio
  de entrenamiento propio (`RetrainUnitCommand`, `UnitState.Retraining`); no se cambia gratis desde
  el panel de selección. Atributos mostrados: daño mín./máx., cuerpo a cuerpo/distancia, armadura,
  salud, nivel, coste y tiempo. El diseño queda como plantilla de reclutamiento de la instalación.
- Familias documentadas: asta, espadas, proyectiles, escudos y hachas (observadas); valores y
  listado completo `ND`.
- Cadenas de conocimiento: mejoras del centro (Acrópolis→Palacio, Casa del Faraón→Palacio),
  talleres por facción y descubrimientos previos. Tecnologías nombradas: `Spartiate Mobilization`,
  `Hoplite Training`, `Sharpshooting`, `Dual-sword Combat`, `Aishma`, `Spirit Shift`,
  `Strength of Nile`, `Fire Breath`, `Improved Balance` (algunas sólo con nombre; magnitudes a
  definir como valores propios de balance).

### 14.3 Edificios y unidades por facción (catálogo de referencia)

- **Esparta:** Acrópolis→Palacio, Granja (3), Granero, Almacén, Mina de oro, Taller (1–2
  trabajadores), Forja, Cuartel, Campamento de entrenamiento, Arena (escalas/escudos/arcos
  estacionarios), Taller de máquinas (carros, torre, catapulta), Puerto (barcaza/birreme/trirreme),
  Establos, Oráculo (Misterios), Gimnasio (flautistas y mejoras), muros/trampas. Unidades: Helota,
  Psiloi, **Spartiate** (clase media; sustituye a nuestro «perieco» como nombre documentado),
  Hoplita, Misterio, Flautista, Leónidas, caballo, carro, carro de batalla, torre de asedio,
  catapulta, barcaza, birreme (5), trirreme (10 + catapulta).
- **Persia:** Tachara, Refinería (3), Redil (2), Armería, Hornos de fundición, Sala de trazado,
  Stud, Corral de camellos→Granja de animales de guerra, Escuela de guerra, Campo de tiro, Choza
  del sanador, Salón ritual, Altar de fuego→Santuario, Casa de guerra, Ballesta fija, muros y
  trampas; sin puerto (construcción en costa). Unidades: Esclavo, **Kara** (ligero), **Noble**
  (medio), Inmortal (pesado), Acólito de fuego, **Sanador**, Jerjes, Racer/Racer blindado, Camello
  (2), Elefante (2), Elefante de guerra (4), ariete, barcaza, nave ligera (5), nave pesada (10),
  ballesta.
- **Egipto:** Casa del Faraón→Palacio del Faraón, Tamiz de oro (4), Oasis (4), Almacenes de comida
  y madera, Casa de armas, Casa del conocimiento (1–2 trabajadores), Cobertizo de caballos, Templo
  (Horus, Anubis, Bast), Cuartel, Campo de tiro, Campamento de asalto, Taller de asedio,
  Astillero, Obelisco (ralentiza enemigos), muros/trampas. Unidades: Esclavo, Mercenario nubio,
  **Mighty Nadsez** (medio; falta en nuestros datos), Guardia del Faraón, Horus, Anubis, Bast,
  Pantera, caballo, carro de batalla pesado (3), ariete, máquina lanzadora (área, daño a aliados),
  barcaza, nave ligera (5), nave pesada (10).
- **Héroes:** sólo **Leónidas** y **Jerjes** están confirmados como héroes jugables en la fuente;
  otros personajes (Pausanias, Demarato, Mardonio, Inaros, Megabizo, etc.) son narrativos o no
  tienen rol jugable confirmado. Nuestro **Inaros** egipcio es una decisión propia para dar héroe a
  la facción; documentarlo como contenido original y no como fidelidad documentada. Héroes: **6
  niveles** (hoy 5), habilidades/mejoras al subir; veteranos ordinarios: **3 niveles** (no
  implementados); ejemplo Leónidas +10 % daño melee; «Flecha de Perseo» es ejemplo de habilidad sin
  héroe confirmado.
- **Reasignación de apoyos pendiente:** Misterio → Oráculo espartano; Sanador y Acólito de fuego →
  Persia (Choza del sanador / Salón ritual); Horus, Anubis y Bast → Templo egipcio.

### 14.4 Máquinas, animales, defensas y naval (resumen de reglas)

- **Máquinas con tripulación:** catapulta (2), torre de asedio (2 operarios + 4 pasajeros, cruza
  muros), carro (conductor + 1 a distancia), carro de batalla (reforzado; Egipto: conductor + 2 a
  distancia), ariete (protege operarios), máquina lanzadora egipcia (área, puede dañar aliados).
  Sin operarios la máquina queda inerte y **capturable** si se elimina la tripulación enemiga.
- **Plazas y carga:** cada portador muestra encima un cuadrado por plaza (amarillo ocupado, gris
  libre). Más ocupación reduce la velocidad hasta un 18 %, mientras los pasajeros aumentan daño
  hasta un 20 %, aceleran la recarga hasta un 15 % y refuerzan embestidas un 25 %; la animación,
  escala, tinte y sombra cambian con la carga.
- **Animales/monturas:** caballo/racer (1), racer blindado, camello (2, embestida con daño propio),
  elefante (2, embestida, daño cercano al morir), elefante de guerra (4, blindado). Armas permitidas
  según montura; algunos animales son capturables.
- **Defensas y estacionarias:** muro de madera (vulnerable al fuego), muro de piedra, puerta
  transitable para el dueño, trampas de estaca/piedra, escalas, torre de asedio, escudo y arco
  estacionarios, ballesta persa que consume madera por disparo.
- **Naval:** barcaza de transporte (tropas/animales/máquinas aptas), nave ligera (5, sin arma fija,
  arqueros embarcados), nave pesada (10 + arma/catapulta); astillero/puerto (Esparta/Egipto) o
  construcción en costa tras Sala de trazado (Persia); embarque/desembarque en litoral apto;
  abordaje, embestida, fuego propagado y efecto del viento.

### 14.5 Entorno, modos y presentación

- **Terreno y clima:** niebla de tres estados (✅), agua infranqueable para tierra (✅), lluvia,
  nieve, viento y ciclo día/noche según escenario (⬜), incendios propagados por viento (⬜),
  destrucción → escombros (✅ básico).
- **Modos:** campaña de 3 facciones con 26 posiciones documentadas (9 Esparta, 8 Persia, 9 Egipto)
  y 13 títulos identificados; batalla personalizada con plazas IA/humano, facción, color y equipos
  (en Debug incluye el campo de pruebas con todos los edificios/unidades/opciones de la facción elegida);
  dificultad fácil/media/difícil; multijugador en red de hasta 4 jugadores con `Alis.Extension.Network` (`F6-01`). Perfil y guardados por
  perfil. En nuestro juego: 3 misiones sueltas, perfil de opciones/completadas; falta el resto.
- **Controles de referencia:** cámara con botón central/flechas/rueda; selección y grupos como ya
  tenemos; **Mayús+clic derecho encadena destinos**; `A/M/P/S/K` atacar/mover/patrullar/detener/
  destruir; `B/V/N` construir militar/económico/especial; `C/R` recoger/reparar o diseñador;
  `E` montar/desmontar/escalas/descargar; `G/U` puerta/disparar; `F/T/Esc` formación/actitud/
  cancelar. Añadir estas acciones (o alias configurables) es parte de F4-65/F5-07.
- **Audio y arte:** la música del original es de Dynamedion y su álbum tiene 27 pistas; **no se
  copian pistas, voces ni recursos gráficos**. Nuestro plan es música/SFX propios, sprites
  procedurales/arte propio, animaciones por frames y retratos/iconos 2D.
