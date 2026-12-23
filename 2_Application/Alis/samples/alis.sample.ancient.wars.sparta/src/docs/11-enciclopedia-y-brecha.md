# 11 — Enciclopedia documental: síntesis, brecha y plan ajustado

> **Fuente nueva:** `original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf` (48 páginas,
> edición revisada del 20/12/2026, 46 secciones, códigos de evidencia `ED`/`OBS`/`REG`/`ND`).
> Complementa al manual original (`Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf`) y al artículo de
> Wikipedia ya analizados en `01-analisis-referencia.md`.
>
> **Criterio:** la enciclopedia es un dossier documental del juego de 2006/2007; **no** es una
> especificación de implementación ni una fuente de assets. Se usa para contrastar mecánicas,
> catálogos, nombres funcionales, estructura de campañas, controles y presentación. Todo lo que en
> ella figura como `ND` (no determinado) se deja abierto y no se inventa. Los textos, sprites, mapas
> y sonidos de nuestro juego siguen siendo propios; el juego final es **2D cenital** y todo lo que
> se pueda adaptar se replanteará en 2D sin copiar contenido protegido.
>
> **Estado del repo al redactar:** 170/170 pruebas en `net8.0` y `net10.0`; 56 tareas hechas y 45
> pendientes en `06-hoja-de-ruta.md` (F4 22/53, F5 0/10, F6 0/4 en aquel corte; estado actual F4 53/53, F5 10/10, F6 1/4).
>
> **Actualización 2026-12-21:** la Fase 4 (53/53) y la Fase 5 (10/10) están completas; **545/545 pruebas** del sample + 180 de Translator + 151 de Dialogue + 693 de audio y **98/101 tareas** hechas (sólo quedan `F6-02`…`F6-04`; `F6-01` multijugador en red completado). La exportación web (`browser-wasm`, WebGL2/OpenAL/localStorage) queda añadida como soporte de plataforma. El inventario y la matriz de brecha siguientes se conservan como diagnóstico inicial; el estado vigente está en `02-estado-actual.md`, `06-hoja-de-ruta.md` y `15-lanzamiento-v1.md`.
>
> **Ampliación de mecánicas originales (mismo día):** equipos/alianzas con visión, auras,
> objetivos, IA y minimapa compartidos; abordaje naval con superioridad de marines y tripulación
> de presa; aura de armadura de escudos estacionarios; habilidades de héroe de niveles 4–6
> (potencia/radio/recarga/armadura); campamento de curación persistente del sanador; IA que usa
> habilidades de héroe y revive caídos. 1181 claves trilingües y **545/545 pruebas** del sample.
>
> **Ampliación de asedio y fortificación (2026-12-22):** tripulación seleccionable desde el HUD y
> por clic derecho (los trabajadores caminan hasta la máquina), embarque/montura y desembarque con
> botones contextuales, escalas de asalto con dos plazas para cruzar murallas, bases enemigas de
> campaña y escaramuza con anillo de muralla de piedra, puerta y dos trampas, y asignación de
> tripulación por la IA. Suite del sample **545/545**; 1181 claves EN/ES/FR.
>
> **Ampliación de cinemáticas (2026-12-22):** 3 prólogos de campaña + 12 cinemáticas de misión +
> escaramuza con 41 líneas trilingües EN/ES/FR, voz hablada (123 WAV), subtítulos y cámara
> dinámica sobre el mapa vivo; `CinematicCatalog`/`CinematicDirector`/`CinematicCamera`,
> `cinematics.json`, `generate_cinematic_audio.py` y `CinematicTests`.
>
> **Actualización anterior (2026-12-20):** ya ejecutados el Paso 0 y parte del Paso 1/IA:
> correcciones de plazas/apoyos/clases; F4-07 almacenes por raza; F4-09 mejoras/requisitos/auras;
> equipo a dos manos y venta de botín; veteranos de 3 rangos y héroes de nivel 6; IA económica
> opcional y perfiles de dificultad (F4-52); patrulla, cola Shift y registro F12 (F4-65).
> Contadores actuales: **545/545 pruebas** del sample + **1151/1151** de `Alis.Extension.Network` (+180 de Translator + 151 de Dialogue + 693 del módulo de audio), **98 tareas hechas · 3 pendientes** (`F6-02`…`F6-04`). Las
> tablas siguientes conservan el diagnóstico original; el estado vigente está en `02`, `06` y
> `10-registro-de-progreso.md`.

<p align="center"><img src="../../../../../../docs/screenshoots/09_wiki_units.png" alt="Enciclopedia en juego: capítulo de unidades." width="760"><br><sub>Enciclopedia en juego: capítulo de unidades.</sub></p>


<p align="center"><img src="../../../../../../docs/screenshoots/12_gameplay_economy.png" alt="Gestión de trabajadores, recursos y construcción." width="760"><br><sub>Gestión de trabajadores, recursos y construcción.</sub></p>


---

## 1. Qué añade o confirma la enciclopedia

### 1.1 Identidad, modos y estructura de partida

- **Tres facciones jugables** (Esparta, Persia, Egipto), cada una con infraestructura, clases,
  apoyo, animales y barcos diferenciados.
- **Modos:** campaña (3 campañas independientes), **batalla personalizada** contra IA/sin
  oposición/abierta, **multijugador LAN e Internet** (GameSpy en la edición internacional; estado
  actual no verificado). Perfil con preferencias y progreso de campaña; los guardados dependen del
  perfil; carga y borrado de partidas.
- **Dificultad:** fácil, medio y difícil en la selección de misión/IA.
- **Derrota por héroe requerido:** en misiones narrativas la muerte de un héroe indispensable
  puede provocar derrota (el sistema de misiones debe soportarlo; ya tenemos `DefeatOnHeroDeath`).
- **Campañas:** el registro histórico da **26 posiciones**: 9 espartanas, 8 persas y 9 egipcias
  (corroborado por una revista rusa de febrero de 2007). Las cifras promocionales de «más de 27» o
  «más de 30» no se dan por confirmadas. Sólo 13 títulos están enlazados a grabaciones del
  original; el resto son `ND`.
- **Libertad de guion:** las misiones pueden empezar sin base, imponer condiciones especiales de
  victoria/derrota y mezclar objetivos de desarrollo de base, escolta, defensa de fortificación,
  eliminación de generales, destrucción de campamentos, etc.

### 1.2 Interfaz, controles y avisos

- **Menú principal:** perfil, Single Player (campaña/batalla), Multiplayer, Load Game, Options,
  Credits, Quit.
- **HUD:** recursos y población (oro, madera, comida; trabajadores/guerreros), minimapa (negro sin
  explorar, gris explorado sin visión, unidades/edificios/zonas activas; marcadores de ataque,
  objetivos y novedades de investigación), selección con nombre/clase/salud/atributos, órdenes
  contextuales según selección (trabajador, guerrero, estructura, montura o barco), acceso a héroes
  con salud e iconos, acceso a trabajadores ociosos; doble clic centra cámara.
- **Avisos:** objetivos en amarillo, ataque en rojo, investigación concluida en verde
  intermitente; clicar un evento del panel/lista lleva a su lugar. **Alt** muestra barras de vida de
  unidades y estructuras (y ayuda a localizar objetos recogibles según el manual español).
  Indicador de viento en el HUD; botón de objetivos parpadea al actualizarse; panel de descripción
  con requisitos disponibles en verde y pendientes en rojo; barras de vida individuales e iconos
  en selección múltiple; retrato individual con XP y órdenes; panel de edificio con salud,
  trabajadores, producción, entrenamiento, investigación y mejoras; punto de reunión con banderín;
  borde intermitente para automatismos (reparar/recoger); panel de máquinas con dotación;
  flecha de subida de nivel en héroe.
- **Controles documentados (manual inglés):**
  - Cámara: botón central/flechas; Insert/PageUp o Ctrl+botón central para rotar; Home/End o rueda
    para zoom. *En 2D no hay rotación de cámara; el resto se mantiene.*
  - Selección: clic, doble clic, Ctrl+clic (mismo tipo), arrastre, Mayús+clic (añadir/quitar),
    Ctrl+Mayús+clic (añadir mismo tipo), Ctrl+1–9 / 1–9 (asignar/recordar grupo).
  - Órdenes: clic derecho contextual; **Mayús+clic derecho encadena destinos**. Teclas
    `A` atacar, `M` mover, `P` patrullar, `S` detener, `K` destruir unidad; `B`/`V`/`N`
    construcción militar/económica/especial (y naval); `C` recoger armas (trabajador) o diseñador
    (edificio); `R` reparar; `E` montar/desmontar protección o arco fijo, anexar/separar escalera,
    descargar, accionar puente; `G`/`U` puerta o disparar a posición/unidad, descargar todo;
    `F` formación, `T` actitud, `Esc` cancelar. Las asignaciones son contextuales y pueden variar
    en la edición española de FX.
- **Opciones:** resolución, calidad gráfica (baja/media/alta/personalizada), brillo/contraste,
  sombras/reflejos/refracción/luces/rastros/humo/partículas, calidades de textura de terreno,
  objetos y personajes; volúmenes de música, voces y ambiente/efectos; sensibilidad/velocidad de
  cámara; adaptador/puerto de red.

### 1.3 Economía, trabajadores y logística

- **Tres recursos** (oro, madera, comida) y **mantenimiento**; la comida puede hacer caer la salud
  hasta el **10 %** del máximo. El inventario/transporte del trabajador condiciona cuándo quedan
  disponibles los recursos.
- **Capacidades de explotación confirmadas:**

  | Facción | Oro | Comida |
  |---|---|---|
  | Esparta | Mina de oro (capacidad no fijada en la fuente) | Granja: **3** trabajadores |
  | Persia | Refinería de oro: **3** | Redil de ovejas: **2** |
  | Egipto | Tamiz de oro: **4** | Oasis: **4** |

- **Trabajadores:** se reclutan en el centro principal (helota espartano; esclavo persa/egipcio),
  tienen capacidad limitada de combate, extraen/transportan/cultivan/cazan/construyen/reparan/
  recogen equipo; varios trabajadores colaboran en obras y talleres (**2 mejoran ritmo**); el
  constructor se asigna automáticamente al edificio si requiere trabajador; la construcción
  terminada no implica que el edificio funcione solo (producción/investigación pueden exigir
  personal); los persas construyen barcos y arietes con trabajadores tras investigaciones; algunos
  operan máquinas.
- **Almacenes por raza:** Esparta necesita almacenes para los tres recursos (Almacén de
  oro/madera + Granero); Persia y Egipto tienen almacenes separados de madera y alimento y su
  capacidad de oro depende del edificio principal.
- **Caza:** los trabajadores obtienen alimento de animales; no todos los animales son unidades de
  guerra.

### 1.4 Investigación, fabricación, diseñador y botín

- **Cadena de conocimiento:** mejoras del centro (Acrópolis→Palacio, Casa del Faraón→Palacio;
  Persia: Tachara como centro, sin mejora a palacio confirmada en esta fuente), edificios de
  tecnología por facción, descubrimientos previos; los talleres/estudios suelen requerir personal.
- **Diseñador de guerreros:** 3 ranuras (principal, secundaria, escudo), armas de una y dos manos;
  escudo incompatible con armas de dos manos según el manual español; atributos mostrados (daño
  mín./máx., combate cercano/remoto, armadura, salud, nivel, coste, tiempo); el diseño queda como
  plantilla de reclutamiento de la instalación correspondiente.
- **Material del enemigo caído:** se recoge en el campo y se transporta al centro; inventario
  limitado con indicador verde/rojo; un arma ajena puede equiparse sin investigarla; algunas
  armas capturadas pueden ser superiores y no investigables; al agotarse el stock y existir
  equivalente investigado se fabrica pagando coste; **venta de equipo recuperado a mitad de valor,
  individualmente o por lotes de cinco** (manual español).
- **Familias de armamento documentables:** armas de asta, espadas, proyectiles, escudos; se
  aprecian hachas en la interfaz. Valores, nombres españoles y lista completa de piezas son `ND`.
- **Mejoras:** de armas, armaduras, escudos, habilidades y vehículos; los efectos se describen sin
  tabla universal de valores. Tecnologías nombradas en la fuente: `Spartiate Mobilization`,
  `Hoplite Training`, `Sharpshooting`, `Dual-sword Combat`, `Aishma`, `Spirit Shift`,
  `Strength of Nile`, `Fire Breath`, `Improved Balance` (algunas sólo con nombre y sin magnitud).

### 1.5 Catálogo documentado por facción

#### Esparta

- **Edificios:** Acrópolis (→Palacio), Granja (3), Mina de oro, Granero, Almacén, Taller (Workshop:
  investigación/fabricación, 1 trabajador y otro acelera), Forja (mejoras de armas), Cuartel,
  Campamento de entrenamiento (distancia), Arena (equipo especial: escalas, escudos y arcos
  estacionarios), Taller de máquinas (carros, torre de asedio, catapulta), Puerto (barcaza,
  birreme, trirreme; investigaciones navales), Establos (caballos), Oráculo (Misterios), Gimnasio
  (flautistas; mejoras militares `Spartiate Mobilization`/`Hoplite Training`), muros de madera y
  piedra, trampas de estaca y piedra, puerta.
- **Unidades:** Helota; **Psiloi** (ligero), **Spartiate** (medio), **Hoplita** (pesado);
  **Misterio** (sacerdotisa que cura y revela zona), **Flautista** (moral/coordinación/resistencia);
  **Leónidas** (héroe documentado); **Caballo**, **Carro** (2 plazas: conductor + combatiente a
  distancia; embestida con desgaste propio), **Carro de batalla** (reforzado, cuchillas),
  **Torre de asedio** (2 operarios + 4 pasajeros; acceso a murallas), **Catapulta** (2 operarios;
  puede ser manejada por trabajadores); **Barcaza**, **Birreme** (5 ocupantes), **Trirreme**
  (10 ocupantes + catapulta).

#### Persia

- **Edificios:** Tachara (centro principal; esclavos; almacén/recepción), Refinería de oro (3),
  Redil de ovejas (2), Armería (investigación de armamento; requiere trabajadores), Hornos de
  fundición (mejora de armas/escudos), Sala de trazado (ingeniería, barcos y arietes), Stud
  (Racer y mejoras de caballo), Corral de camellos (→Granja de animales de guerra), Granja de
  animales de guerra (camellos/elefantes/elefantes de guerra según mejoras), Escuela de guerra
  (melee, diseñador), Campo de tiro (distancia), Choza del sanador (Sanador), Salón ritual (acólito
  de fuego y rituales), Altar de fuego (→Santuario; aura favorable a aliados), Casa de guerra
  (equipo especial: escalas, escudo y arco estacionarios para Kara/Noble/Immortal), Ballesta
  (defensa estacionaria que consume madera por disparo), muros/trampas/puerta. **Sin puerto:** los
  persas construyen barcos (y arietes) directamente en la costa tras investigar en la Sala de
  trazado.
- **Unidades:** Esclavo; **Guerrero Kara** (ligero, `Sharpshooting`), **Noble** (medio,
  `Dual-sword Combat`), **Inmortal** (pesado, `Aishma`); **Acólito de fuego** (orbe de fuego),
  **Sanador** (tienda curativa, curación de animales, halcón de exploración); **Jerjes** (héroe
  confirmado); **Racer** y **Racer blindado** (caballos), **Camello** (2: conductor + combatiente a
  distancia; embestida con daño propio y al blanco), **Elefante** (2 ocupantes; embestida; al
  morir afecta a los cercanos), **Elefante de guerra** (4 ocupantes, blindado), **Ariete**,
  **Barcaza**, **Nave ligera** (5 ocupantes), **Nave pesada** (10 + arma montada), **Ballesta**
  fija.

#### Egipto

- **Edificios:** Casa del Faraón (→Palacio del Faraón), Tamiz de oro (4), Oasis (4), Almacén de
  comida, Almacén de madera, Casa de armas (investigación de equipo), Casa del conocimiento
  (mejora de escudos y daño; 1–2 trabajadores), Cobertizo de caballos, Templo (Horus, Anubis,
  Bast; investigaciones), Cuartel, Campo de tiro, Campamento de asalto (escalas, escudos y arcos
  estacionarios), Taller de asedio (carro de batalla pesado, máquina lanzadora, arietes y
  mejoras), Astillero (barcazas, naves ligeras/pesadas e investigaciones navales), Obelisco
  (ralentiza unidades enemigas próximas), muros/trampas/puerta.
- **Unidades:** Esclavo; **Mercenario nubio** (ligero, `Spirit Shift`), **Mighty Nadsez** (medio),
  **Guardia del Faraón** (pesado, `Strength of Nile`); **Horus** (ciega; `Fire Breath`),
  **Anubis** (ganchos; grito reduce protección; mejora de veneno), **Bast** (cura; invoca
  **Pantera**); **Caballo**, **Carro de batalla pesado** (3 plazas: conductor + 2 a distancia;
  embestida con daño al carro), **Ariete** (`Improved Balance`), **Máquina lanzadora** (proyectiles
  en área que pueden dañar a cualquiera), **Barcaza**, **Nave ligera** (5), **Nave pesada** (10 +
  arma). El dossier no confirma a Inaros como héroe jugable; es un personaje de la narración.

### 1.6 Combate, héroes, asedio, animales, naval y entorno

- **Estancias:** Agresiva, Defensiva (por defecto; persigue y vuelve a su posición), Mantener
  posición (no persigue), Pasiva (no inicia combate; responde si la atacan). **Formaciones:**
  Línea, Columna, Libre. Combate cuerpo a cuerpo y a distancia; ocupantes de carro/barco pueden
  disparar si está permitido; intervalo de daño y armadura mostrados en panel sin fórmula pública.
- **Experiencia:** **3 niveles de veterano** para guerreros ordinarios; **6 niveles de héroe** con
  habilidades que progresan al subir de nivel; el manual español describe elegir una capacidad nueva
  o mejora disponible y el manual de FX cita tres habilidades por héroe y mejoras (distribución
  exacta `ND`). Leónidas: ejemplo de +10 % daño cuerpo a cuerpo a tropas cercanas; «Flecha de
  Perseo» se cita como ejemplo de habilidad sin héroe asignado. Héroes: centro principal puede
  reclutarlos/recuperarlos por coste cuando la misión no exige que sobrevivan. Personajes
  narrativos ≠ héroes jugables confirmados (sólo Leónidas y Jerjes están confirmados como héroes).
- **Máquinas y animales:** tripulación mínima para funcionar; si se eliminan los operarios la
  máquina queda vacía y puede ser capturada por el otro jugador; los animales se montan/desmontan
  y admiten 1–4 ocupantes según tipo; embestidas con daño propio; elefante al morir daña a los
  cercanos; ariete protege a sus operarios; máquina lanzadora egipcia puede dañar a aliados.
- **Defensas:** muros de madera (vulnerables al fuego), muros de piedra, puertas transitables por
  el dueño, trampas de estaca y piedra, escalas y torre de asedio para cruzar fortificaciones,
  escudos/arcos estacionarios, ballesta persa que consume madera por disparo.
- **Naval:** barcazas de transporte (tropas, animales y máquinas aptas), naves ligeras (5, sin
  arma fija, arqueros embarcados), naves pesadas (10 + arma/catapulta); construcción en Puerto
  (Esparta/Egipto) o costa (Persia tras Sala de trazado); embarque/desembarque en litoral apto;
  abordaje (superioridad de tripulación/experiencia), embestida (daño a ambos), fuego que puede
  propagarse con viento, investigaciones navales.
- **Entorno:** niebla de guerra conocida/visible/desconocida; agua infranqueable para tierra;
  meteorología oficial (lluvia, nieve, viento, ciclos de día/noche) según escenario; incendio de
  edificios/objetos con propagación según viento, murallas de madera vulnerables; destrucción con
  escombros/física (en nuestro 2D: sin física 3D).

### 1.7 Presentación, audio y fuentes

- Motor **AWE** 3D (Windows 2000/XP; DirectX 9.0c; requisitos históricos); no se puede ni se
  pretende replicar el 3D: nuestro juego es 2D cenital.
- **Música original:** Dynamedion (Alex Pfeffer, Alexander Röder, Markus Schmidt); álbum
  comercial KeepMoving Records KMRCD 013 con **27 pistas** (~65:44), sin correspondencia confirmada
  pista→misión y sin audio en el dossier. **No se copian pistas ni voces**; nuestro juego usará
  composición/SFX propios.
- **Audio:** música, voces (órdenes, respuestas, escenas) y ambiente/efectos con volúmenes
  separados; doblaje internacional Toninton y edición española FX/DL Multimedia; idiomas de
  interfaz internacionales (inglés, francés, alemán; español en la edición FX; italiano/ruso según
  edición, cobertura por canales variable).
- **Resto:** interfaz observada en capturas; menú principal y paneles contextuales descritos;
  reseñas/críticas del original ayudaron a fijar objetivos de ritmo y legibilidad.

---

## 2. Qué ya tenemos en el juego (inventario actual)

- **Motor:** simulación determinista a 30 Hz (`Game/Sim`), datos embebidos y validados, trilingüe
  inglés/español/francés estricto, HUD propio (`UiBatch`/`BitmapFont`), captura BMP, modificadores
  Shift/Ctrl/Alt y `Context.Modifiers`.
- **Gestión:** 3 recursos, mantenimiento y hambruna al 10 %, trabajadores con recolección de madera,
  comida y caza (`hunt`), carga/descarga, construcción con auto-asignación, **reparación con madera
  y auto-reparación**, **auto-saqueo**, **diseñador de unidad** con 3 ranuras, coste/tiempo variable,
  **stock limitado de botín** que abarata y se consume, fallback a pieza investigada, cambio de
  arma manual (`V`), investigar/fabricar una vez, **talleres que exigen trabajadores (1–2, 1,5×)**,
  cola con progreso y cancelación con reembolso.
- **Facciones jugables:** Lacedemonios, Persas y Egipcios con datos, edificios construibles,
  trabajadores, héroes, unidades de apoyo (Sanador, Misterio, Acólito, Horus, Anubis, Bast),
  estados (veneno, quemadura, ceguera, ralentización, rotura de armadura, buffos, regeneración),
  habilidades de apoyo (cura, área, ceguera/quemadura, armadura/veneno, cura+invocación, pulso de
  visión), auras, niveles de héroe con elección de habilidad, revivir héroes y derrota por héroe.
- **Misiones:** catálogo de 3 misiones (Thermopylae, Persia, Egipto) con 3 facciones humanas;
  triggers (tiempo, zona, baja, destrucción, estado de objetivo), acciones (spawn, mensaje,
  recompensa, añadir/completar objetivo, fin), objetivos `KillHero`, `SurviveTime`, `Escort`,
  `CaptureArea` y secuenciales; validación de misiones.
- **Interfaz:** barra superior, objetivos, notificaciones con salto de cámara, minimapa con niebla,
  marcadores de objetivos/ataques/ocio, pings, cola de edificio con cancelación, panel de selección
  con estadísticas/equipo, tarjeta de comandos contextual, grupos Ctrl+1–9 y barra, selección con
  Shift/Ctrl/Alt, Alt = barras de vida, Tab = ociosos, menú de misiones (`M`), menú de pausa
  (`Esc`), ayuda (`F1`), depuración (`F3`), perfil persistente (idioma, última misión, completadas,
  volúmenes), `ALIS_RTS_MISSION`, `ALIS_RTS_LANG`, `ALIS_RTS_PROFILE`.
- **Audio:** **implementado (F4-70…F4-72)** — 289 WAV originales (~20,6 MB): 10 pistas con música
  adaptativa (menú, campaña, carga por facción, calma/tensión/guerra, victoria/derrota), 3
  ambientes por misión, 70 SFX, 83 voces formantes de unidad y 123 narraciones de cinemática
  EN/ES/FR; mezclador de 5 buses con volúmenes/silencios
  persistentes, pestaña Audio, tecla `N` y botón en HUD; módulo reutilizable `Alis.Core.Audio`
  (ver `13-audio.md`).
- **Arte/animaciones:** 95 sprites base de mundo + **165 hojas de animación procedurales**
  unidades 6×30 (6 clips × 5 vistas canónicas; 8 direcciones con espejo), edificios 4×8 (2 clips × 4 fachadas 2,5D), obra/props/agua/flecha y `fx_world.bmp` 4×24 para
  herramientas/efectos/estados; 312 BMP de interfaz; ver `05-render-2d-y-assets.md` y
  `14-animaciones.md`.
- **Pruebas:** 199 pruebas del sample en `net8.0` y `net10.0` + 693 del módulo de audio + pruebas
  de motor (incluidas UV de `Sprite`).

### 2.1 Desviaciones y deuda detectadas al contrastar con la enciclopedia

| Punto | Documentado en la enciclopedia | Estado actual | Acción propuesta |
|---|---|---|---|
| Plazas de alimento/oro | Granja espartana 3; oasis 4; tamiz egipcio 4; refinería persa 3; redil persa 2 | Granja 2; tamiz 3; oasis 4; refinería 3; redil 2 | Corregir datos y pruebas (F4-08) |
| Almacenes por raza | Esparta: almacén oro/madera + granero; Persia/Egipto: almacén madera y alimento separados; capacidad de oro del edificio principal | Capacidad global por recurso; Tachara/Palacio con storage 9999 | Implementar F4-07 (almacenes por recurso/raza) y ajustar 9999 |
| Apoyo por facción | Misterio→Oráculo espartano; Sanador y Acólito→Persia; Horus/Anubis/Bast→Egipto | `healer` está en Lacedemonios; `mystery`/`fire_acolyte` en Persas | Reasignar y añadir edificios correctos (F4-20/F4-21/F4-33) |
| Clases base | Esparta: Psiloi/Spartiate/Hoplita; Persia: Kara/Noble/Inmortal; Egipto: Nubio/Mighty Nadsez/Guardia del Faraón | Esparta: psilo/perieco/hoplita; Persia: arquero/lancero/inmortal; Egipto: nubio/guardia/arquero | Mapear/renombrar y completar clase media (F4-20/F4-21/F4-23) |
| Edificios de facción | Catálogos amplios (talleres, forjas, armerías, stud, pinfold, establos, puerto/astillero, arena, etc.) | Subconjunto jugable: 1-2 edificios por rol | Completar catálogo por fases (F4-07/08/09/20/21/35/36/38/39) |
| Mejoras de edificio | Acrópolis→Palacio; Casa del Faraón→Palacio; Altar→Santuario; Pinfold→granja de guerra | No existen mejoras | Implementar `UpgradeBuildingCommand` y requisitos (F4-09) |
| Héroes | 6 niveles; habilidades progresivas; 3 habilidades por héroe según manual FX; sólo Leónidas y Jerjes confirmados como héroes | Nivel máximo 5; habilidades en niveles 2 y 3; Jerjes/Inaros/Leónidas con 3-6 habilidades | Subir a 6 niveles, habilidades por nivel, aclarar Inaros como añadido propio (F4-22) |
| Veteranos | 3 niveles para guerreros ordinarios | No existe | Añadir XP/rangos a no héroes (F4-31/F4-22) |
| Armas de dos manos | Escudo incompatible con armas de dos manos | Sólo arco+escudo | Añadir `TwoHanded` a `EquipmentDef` y validación (F4-01/02) |
| Venta de botín | Mitad de valor, individual o lotes de 5 | No existe | Añadir comando/venta en HUD (F4-03) |
| Máquinas y tripulación | Catapulta, torre, carro, carro de batalla, ariete con operarios, captura | Ariete como unidad sin tripulación | Implementar tripulación/captura (F4-35) |
| Monturas/animales | Caballo, Racer, Racer blindado, Camello, Elefante, Elefante de guerra; embestidas y muerte del elefante | No existen | Implementar F4-36 |
| Armas estacionarias | Ballesta persa (madera por disparo), escudos/arcos fijos, escalas, puertas | No existen | Implementar F4-37/F4-38 |
| Naval | Barcaza, nave ligera (5), pesada (10), puerto/astillero/costa persa, abordaje/embestida | ✅ Implementado (`F4-39`): embarque/desembarque, embestida, captura de naves vacías y abordaje con superioridad de marines + tripulación de presa | Mantener y añadir clima/fuego naval si se amplía |
| Campañas | 26 posiciones (9/8/9), 13 títulos documentados | 3 misiones sueltas sobre el mismo mapa | Diseñar campañas por facción (F4-42) y mapas propios (F4-45) |
| Escaramuza y modos | Batalla personalizada, mapas con capacidad original 2–8 jugadores, plazas IA/abiertas, equipos 1–4, alianzas, dificultad y multijugador | ✅ Pantalla Custom Game con 9 mapas documentados + 3 especiales, cada uno con layout y decoración propios, más el campo de pruebas solo Debug (72×56, 8 plazas, todos los edificios/unidades/opciones de la facción elegida), hasta 7 rivales IA y dificultad; equipos/alianzas aplicados a jugadores, IA, visión, objetivos y minimapa; **multijugador en red WebSocket de hasta 4 jugadores** con lockstep, lobby/chat sincronizados y sondeo real (`F6-01`) | ✅ |
| Guardado/carga | Guardados por perfil, carga/borrado | Sólo perfil de opciones/progreso | Implementar `SaveGame` (F5-01) y pantalla de carga |
| Pantallas/opciones | Menú principal, Single/Multiplayer, Load, Options, Credits, pausa con guardar/cargar | Clon completo de pantallas y HUD con arte propio; guardado real y remap pendientes | F5-01/F5-02/F5-07 |
| Controles | Mapa completo documentado (A/M/P/S/K, B/V/N, C/R, E, G/U, F/T…); Shift+clic derecho encadena | Q/E/R/F estancias, Z/X/C formaciones, V arma, etc.; no cola con Shift ni patrullar | Añadir compatibilidad/remap y acciones restantes (F4-65/F4-61/F5-07) |
| Audio/arte | Música propia de 27 pistas (no usar), voces/SFX, animaciones, clima, fuego, partículas | **Audio completo** (música adaptativa, ambientes, SFX y voces propios, módulo reutilizable) y **animaciones por hojas** para todas las unidades, edificios, herramientas, props y efectos; faltan animaciones de sistemas futuros | F4-80/F4-82/F4-83, F5-06 |
| Entorno | Niebla, agua, clima (lluvia/nieve/viento/día-noche), fuego propagado por viento | Niebla y agua bloqueante; sin clima/fuego | Añadir clima/fuego 2D simple (F4-34/F4-38/F5-06) |
| Rendimiento/escala | Mapas/objetivos mayores, 500 unidades + 200 edificios (nuestro presupuesto F5-04) | O(n²) en separación/aura; sin optimizar | F4-92/F4-93/F5-04 |

---

## 3. Matriz de brecha detallada

Leyenda: ✅ hecho · 🟡 parcial · ⬜ pendiente.

### 3.1 Modos, campañas, perfil y guardado

| Elemento del original | Estado 2D | Brecha / tarea |
|---|---|---|
| Campaña de 3 facciones con progreso | 🟡 | Hay 3 misiones (una por facción) y se guarda la última/completadas; faltan campañas de 3–5 misiones mínimo (objetivo 9/8/9) y desbloqueo secuencial (`F4-42`, `F4-43`) |
| Batalla personalizada (mapa/facción/color/equipos/IA/dificultad) | ⬜ | `F4-44`; reutilizar `SimWorld.Create(MissionDef)` con misiones generadas al vuelo y pantalla de configuración |
| Dificultad fácil/media/difícil | ⬜ | `F4-52` (multiplicadores de ingreso, tiempo de reacción, agresividad y tamaño de oleada) |
| Perfil y opciones persistentes | 🟡 | `ProfileStore` guarda idioma, última misión, completadas y volúmenes; faltan panel de opciones y persistencia de teclas/resolución/calidad (`F5-02`, `F5-07`) |
| Guardar/cargar/borrar partidas | ⬜ | `F5-01`: serialización versionada de `SimWorld`, estado de misión y perfil; UI de carga/guardado en pausa y menú |
| Multijugador LAN/Internet | ✅ | Salas anfitrión/invitado reales sobre `Alis.Extension.Network` para hasta 4 jugadores, lobby/chat y lockstep determinista (`F6-01`); el navegador avisa de la limitación de sockets |

### 3.2 Interfaz, controles y pantallas

| Elemento | Estado 2D | Brecha / tarea |
|---|---|---|
| HUD de recursos, población, tiempo, oleada, objetivos, notificaciones | ✅ | Mantener; añadir indicador de viento si se implementa clima (`F5-06`) |
| Minimapa: niebla, marcadores de objetivos/ataques/ocio, pings, clic para mover cámara | ✅ | Añadir marcadores de eventos de investigación (verde) y lista de eventos clicable (parcial hoy con notificaciones posicionadas) (`F4-62`) |
| Selección, grupos Ctrl+1–9, Shift/Ctrl/Alt, doble clic, caja | ✅ | Añadir Ctrl+Shift+clic para añadir mismo tipo y Shift+clic derecho para encadenar destinos (`F4-61`, `F4-65`) |
| Retrato/iconos de héroe, iconos de unidades en selección múltiple, barras individuales | 🟡 | Hay estadísticas y barras; faltan retrato e iconos (`F4-60`) |
| Diseñador de unidad | ✅ | Falta venta de botín y armas de dos manos/restricciones finas (`F4-03/F4-01`) |
| Panel de edificio con cola/progreso/cancelación | ✅ | Falta visualizar mejoras de edificio y requisitos en verde/rojo (`F4-09`, `F4-64`) |
| Punto de reunión con banderín | 🟡 | Existe rally lógico y se marca con orden, no banderín permanente |
| Automatismos reparar/recoger con borde intermitente | 🟡 | Existe auto-reparación/auto-saqueo en simulación y botones; falta indicador visual en mundo |
| Menú principal, Load, Options, Credits | ✅ | Clon visual con arte procedural propio, perfil y navegación (`12-interfaz-original.md`) |
| Pausa con guardar/cargar/reiniciar/opciones/salir | 🟡 | Pausa táctica con reanudar, guardar, cargar, reiniciar, opciones, wiki, menú principal y salir (sin cambio rápido de misión); falta guardado real F5-01 |
| Lista de eventos/historial (F12) | ✅ | Registro F12 clicable con salto a posición y estilo original |
| Controles originales (A/M/P/S/K, B/V/N, C/R, E, G/U, F/T) y remap | 🟡 | Atajos propios actuales; añadir patrullar, cola Shift, montar/embarcar, etc. y hacerlos configurables (`F4-65`, `F5-07`) |
| Retrato/órdenes de héroe con flecha de subida de nivel | 🟡 | Hay aviso de habilidad pendiente en tarjeta de comandos; falta retrato/panel de héroe (`F4-60`) |

### 3.3 Economía y logística

| Elemento | Estado 2D | Brecha / tarea |
|---|---|---|
| 3 recursos, hambruna al 10 %, mantenimiento | ✅ | Ajustar curvas con telemetría (`F5-03`) |
| Recolección/transporte de madera; oro y comida directos a almacén | 🟡 | Implementar transporte/almacenes por raza (`F4-07`), cola de tareas/prioridades de ociosos (`F4-11`) |
| Capacidades de trabajadores por facción | 🟡 | Corregir granja 2→3 y tamiz 3→4; documentar/ajustar mina espartana (`F4-08`) |
| Construcción con varios trabajadores; 2 aceleran talleres | ✅ | Mejora/construcción de edificios y requisitos previos (`F4-09`) |
| Reparación de edificios y máquinas; automatización | 🟡 | Hoy repara edificios; falta reparar máquinas/vehículos y prioridad automática configurable (`F4-05/F4-11/F4-35`) |
| Caza | ✅ | Nodos `hunt` en misión y sprite; opcional: animales con comportamiento propio/huida (`F4-06` ampliación) |
| Equipo abandonado y venta (individual/lote de 5) | 🟡 | Stock y recogida desde cadáver; falta objeto en suelo separado, venta a mitad de valor y lotes (`F4-03`) |
| Trabajadores construyen barcos/arietes persas en costa | ⬜ | Depende de `F4-39` y `F4-35` |
| Edificios que requieren trabajador para investigar/producir | ✅ | Talleres; extender a más edificios de facción (Forja, Armería, etc.) |

### 3.4 Tecnología, equipo y mejoras

| Elemento | Estado 2D | Brecha / tarea |
|---|---|---|
| Investigar → fabricar una vez → disponible global | ✅ | Añadir cadenas/requisitos por edificio y tecnología (p. ej. `Fire Breath`, `Improved Balance`) (`F4-09`, `F4-20/21`) |
| Diseñador 3 ranuras, coste/tiempo/stock variables | ✅ | Restricción de armas de dos manos y más familias (asta/espada/proyectil/escudo/hacha) (`F4-01/02`) |
| Tecnologías nombradas y sus efectos | 🟡 | Existen 5 tecnologías genéricas; faltan las documentadas y magnitudes `ND` a definir como propias (`F4-22/F4-23`) |
| Mejoras de edificio (centro, altares, criaderos) | ⬜ | `F4-09/F4-20/21/23` |
| Venta de botín a mitad de precio | ⬜ | `F4-03` |
| Equipo estacionario/escalas como equipo de asedio | ⬜ | `F4-37/F4-38` |

### 3.5 Facciones: catálogo de edificios y unidades

| Facción | Ya implementado | Falta (según enciclopedia) |
|---|---|---|
| **Esparta/Lacedemonios** | Acrópolis, Almacén, Granja, Mina, Cuartel, Campo de tiro, Taller (2 plazas), Taller de asedio (ariete), Ilota, Psilo, Perieco (→Spartiate), Hoplita, Flautista, Sanador (mover a Persia), Leónidas, Muralla no | Palacio (mejora), Granero, Forja, Arena, Taller de máquinas, Puerto, Establos, Oráculo, Gimnasio, murallas/puertas/trampas; Sacerdotisa Misterio (hoy en Persia); caballo, carros, torre de asedio, catapulta, barcos |
| **Persia** | Tachara, Cuartel persa, Redil, Refinería, Sala de trazado, Templo persa (Misterio/Acólito), Esclavo, Arquero/Lancero/Inmortal, Jerjes, Misterio, Acólito | Armería, Hornos de fundición, Stud, Corral de camellos→Granja de animales de guerra, Escuela de guerra vs Campo de tiro, Choza del sanador (mover Sanador), Salón ritual, Altar→Santuario, Casa de guerra, Ballesta, murallas/trampas; Kara, Noble, Racer/Armored Racer, Camello, Elefante, Elefante de guerra, ariete con tripulación, barcos (costa) |
| **Egipto** | Casa/Palacio del Faraón (usar Casa como base y Palacio como mejora), Oasis, Tamiz, Cuartel, Campo de tiro, Casa del conocimiento, Templo, Nubio, Guardia del Faraón, Arquero egipcio (variante), Inaros (héroe propio), Horus, Anubis, Bast, Pantera | Almacenes de comida/madera, Casa de armas, Cobertizo de caballos, Campamento de asalto, Taller de asedio, Astillero, Obelisco, murallas/trampas; Mighty Nadsez, caballo, carro pesado, ariete con tripulación, máquina lanzadora, barcos |

> **Nota de propiedad intelectual:** los nombres de facciones, edificios y unidades del original se
> usan como referencia funcional en esta documentación; el juego mantiene textos, descripciones y
> arte propios, y el nombre visible sigue siendo «Ancient Wars: Sparta». Los personajes
> históricos son de dominio público; no se copian textos del manual ni de la enciclopedia.

### 3.6 Combate, apoyo, experiencia y héroes

| Elemento | Estado 2D | Brecha / tarea |
|---|---|---|
| 4 estancias y 3 formaciones | ✅ | Alinear atajos/indicadores con el manual y añadir cola Shift (`F4-65`) |
| Matriz de daño, armadura, escudos, ataque a distancia | ✅ | Armas de dos manos, tipos de daño documentados y equilibrio (`F4-01/F5-03`) |
| Veteranos (3 niveles) y héroes (6 niveles, habilidades) | 🟡 | Héroes llegan a nivel 5; sólo habilidades en niveles 2/3; no hay veteranos (`F4-22/F4-31`) |
| Unidades de apoyo: cura, visión, área, ceguera/quemadura, armadura/veneno, invocación | ✅ | Reasignar a facción/edificio correctos y añadir mejoras/tiendas/halcón (`F4-33`) |
| Héroes confirmados (Leónidas, Jerjes) y narrativos | 🟡 | Inaros es decisión propia como héroe egipcio (marcar como contenido propio, no fidelidad documentada); no convertir a todos los personajes en héroes (`F4-22`) |
| Revivir héroes y derrota por héroe requerido | ✅ | UI de revivir ya en fila de héroe caído; añadir más casos de misión (`F4-32/F4-42`) |
| Máquinas con tripulación, captura, estacionarias y monturas | 🟡 / ⬜ | `F4-35`, `F4-36`, `F4-37`, `F4-38` |
| Naval y transporte | ⬜ | `F4-39` |
| Fuego/estados/clima en combate | 🟡 | Estados existen; falta fuego propagado por viento, clima y murallas de madera vulnerables (`F4-34/F4-38/F5-06`) |

### 3.7 Campañas, mapas, IA y modo de juego

| Elemento | Estado 2D | Brecha / tarea |
|---|---|---|
| 26 posiciones de campaña (9/8/9) y 13 títulos documentados | 🟡 | Sólo 3 misiones; planificar 3–5 por facción mínimo y reutilizar títulos/estructura documentados sin copiar guiones (`F4-42/F4-45`) |
| Triggers y objetivos variados | ✅ | Ampliar con más triggers/acciones (diálogos con retrato, oleadas por trigger, condiciones de héroe) (`F4-40/F4-41`) |
| Mapas 2D jugables variados (tierra, costa, agua, desierto, nieve/lluvia) | ✅ | 12 mapas de campaña únicos + 9 personalizados + 3 especiales + 1 campo de pruebas solo Debug con tamaños 40×32–72×56 (24 públicos hasta 56×40), nodos, vados/calzadas, decoración temática procedural (`map_layouts.py`, `MapLayoutTests`) |
| IA económica por trabajadores | ⬜ | `F4-50`: entrenar obreros, asignar recursos, construir/mejorar, sin ingresos mágicos |
| IA militar adaptativa | 🟡 | `F4-51`: composición/estancias/formaciones/retirada/asedio/apoyo |
| Dificultades y scripting | ⬜ | `F4-52`; `F4-53` para las 3 facciones |

### 3.8 Presentación, audio, arte y entorno

| Elemento | Estado 2D | Brecha / tarea |
|---|---|---|
| Sprites e icono propios; 56+ BMP procedurales | ✅ | Arte definitivo y retratos/iconos (`F4-60/F4-80`) |
| Animaciones por frames (idle/caminar/atacar/morir/recolectar/construir) | ✅ | `F4-81`: 165 hojas UV procedurales (unidades, edificios, obra, props, agua, flechas y 24 efectos/herramientas/estados); `14-animaciones.md` |
| Efectos visuales (impactos, arcos, auras, humo, fuego, veneno, curación, proyectiles) | 🟡 | Implementados impactos, arcos, auras, humo, fuego, veneno, curación, flecha animada y colapso; faltan piedra/orbe/restos navales y clima (`F4-82`) |
| Clima/agua/nieve/día-noche/incendios | ⬜ | Adaptación 2D ligera (`F5-06`) |
| Música original y SFX propios | ✅ | `F4-70`…`F4-72`: `Alis.Core.Audio` (mezclador, catálogo, pool de voces, director musical), 289 WAV propios, 5 buses persistentes, pestaña Audio, música adaptativa y ambientes por misión; **sin copiar el OST original** (`13-audio.md`) |
| Assets extra ajenos en `src/Assets/Sprites/{UI,Town,…}` y `Sounds` | 🟡 | `F4-83`: decidir reutilizar/retirar y documentar licencia; el audio nuevo vive en `Assets/Audio/` y no usa `Assets/Sounds/` |
| Trilingüe EN/ES/FR | ✅ | Ampliar nuevos textos y mantener paridad de claves (`LocTests`) |

### 3.9 Motor, rendimiento, release y post-1.0

| Elemento | Estado 2D | Brecha / tarea |
|---|---|---|
| Modificadores de teclado y UI overlay | ✅ | `F4-91` parcial: rect UV por frame ✅ en `Sprite`; falta tinte por shader |
| Rendimiento/optimización | ✅ | `F4-92/F4-93`, `F5-04`: presupuesto 500 unidades + 200 edificios, tick ≤ 4 ms, límite de FPS 30/60/120 seleccionable, caché de punteros OpenGL/texturas/clips y pacing preciso |
| Guardado/carga de partida | ⬜ | `F5-01` (JSON versionado, roundtrip con `SimHash` y misma evolución) |
| Opciones y perfil | 🟡 | `F5-02` (remap de teclas y más ajustes); audio/vídeo/juego/idioma/progreso ya persisten en el perfil |
| Gestión de texturas/errores GL | ✅ | `F5-05`: texturas de sprites compartidas por recurso, caché invalidada al cambiar calidad y liberación al borrar vistas/salir |
| Pulido visual/accesibilidad/calidad de vida | ⬜ | `F5-06/F5-07` |
| Empaquetado/CI/docs finales/release | ⬜ | `F5-08/F5-09/F5-10` |
| Interfaz clonada del original | ✅ | Pantallas y HUD con arte procedural propio (`12-interfaz-original.md`, D-17) |
| Compatibilidad AOT/analizadores | ✅ | `PublishAot` verificado en `osx-arm64`; `ALIS001`–`ALIS010` e `IL` en cero; datos/perfil con el JSON de ALIS (`Alis.Core.Aspect.Data.Json`) y recursos vía `assets.pack`/`AssetRegistry` (D-16) |
| Multijugador, editor, más contenido, mods | 🟡 | `F6-01` multijugador en red completado; `F6-02`…`F6-04` (editor, más contenido, mods) pendientes |

---

## 4. Siguientes pasos ajustados (orden recomendado)

El orden prioriza lo que más fidelidad aporta con menor riesgo técnico y prepara las bases para
lo demás. Cada paso debe terminar con pruebas en verde (`net8.0` y `net10.0`), datos validados y
documentación actualizada.

### Paso 0 — Correcciones inmediatas de fidelidad (1 iteración corta)

1. **Corregir datos y nomenclatura respecto a la enciclopedia** (`F4-08`, `F4-20/F4-21`):
   - Granja espartana a **3** plazas; Tamiz egipcio a **4** plazas.
   - Reasignar apoyos: **Misterio** → Esparta (Oráculo); **Sanador** y **Acólito de fuego** →
     Persia (Choza del sanador / Salón ritual); Egipto ya tiene Horus/Anubis/Bast.
   - Renombrar la clase media espartana `perieco` → `spartiate` (ya aplicado como id inglés) y añadir la clase media egipcia `Mighty Nadsez`; documentar que los arqueros
     persas son variantes de diseño de Kara/Noble/Inmortal y que Inaros es un héroe propio.
   - Corregir pruebas de datos/conteos y mantener paridad EN/ES/FR.
2. **Documentar decisiones propias en `08-riesgos-y-decisiones.md`**: Inaros como héroe egipcio
   (no confirmado en el original), nombres/ids de datos propios y simplificaciones 2D.

### Paso 1 — Gestión fiel y cadenas de facción (P0/P1)

- **F4-07 Almacenes por raza** y **F4-08 plazas por raza**: almacenes separados para Persia/Egipto
  (comida/madera) y almacén/granero para Esparta; capacidad de oro desde el centro principal;
  eliminar el `9999` global; pruebas de depósito/entrega por recurso.
- **F4-09 Mejoras y requisitos de edificios**: `UpgradeBuildingCommand` (Acrópolis→Palacio, Casa
  del Faraón→Palacio, Altar de fuego→Santuario, corral de camellos→granja de animales de guerra),
  costes/tiempos, requisitos de tecnología/edificio, nueva huella; UI de panel con requisitos en
  verde/rojo.
- **F4-01/02/03 ampliaciones**: `TwoHanded` en equipo (escudo incompatible), familias de armas
  (asta/espada/proyectil/escudo/hacha), venta de botín a mitad de valor individual o en lotes de 5,
  y estado «arma en el suelo» o cadáver equiparable.
- **F4-04/05/06/11**: reparación de vehículos/máquinas cuando existan; prioridades de
  auto-asignación configurables y acceso rápido a ociosos/héroes.
- **F4-20/21/22/23**: completar plantas y edificios documentados por facción (empezar por los que
  desbloquean sistemas: Oráculo, Choza del sanador, Salón ritual, Forja/Armería, Casa de armas,
  Arena/Campamento de asalto, Estudios de caballos), tecnologías documentadas, veteranos de 3
  niveles y héroes de 6 niveles con habilidades por nivel. **No** inventar héroes no confirmados
  sin marcarlos como contenido original.

### Paso 2 — Asedio, animales, defensas y naval (P1/P2, sistemas grandes)

- **F4-35 Máquinas con tripulación**: `CrewRequired`, operarios que montan/desmontan la máquina,
  máquina sin tripulación inerte y capturable; catapulta (2), torre de asedio (2+4 pasajeros,
  cruza muros), carros (conductor + pasajeros, embestida), ariete con protección de operarios;
  máquina lanzadora egipcia con daño en área (puede dañar aliados).
- **F4-36 Animales/monturas**: caballo, racer, racer blindado, camello, elefante, elefante de
  guerra; plazas de ocupantes, armas permitidas, embestida, muerte del elefante con daño cercano,
  captura; criaderos (Stud, corral de camellos, granja de animales, establos, cobertizo).
- **F4-37/38 Defensas y estacionarias**: ballesta (consume madera), escudos/arcos estacionarios,
  escalas; muros de madera (débiles al fuego) y piedra como edificios de rejilla; puertas
  transitables por el dueño; trampas de estaca/piedra; ataque a muros y torre de asedio.
- **F4-39 Naval**: barcazas/naves ligeras/pesadas (plazas 5/10), astillero/puerto, construcción
  persa en costa tras Sala de trazado, embarque/desembarque en litoral, abordaje, embestida, arma
  pesada/catapulta, viento (modificador simple 2D), fuego en barcos.

### Paso 3 — Modos, campañas y mapas (P1)

- **F4-42 Campañas**: tres campañas (Esparta 9, Persia 8, Egipto 9 posiciones documentadas; mínimo
  jugable 3–5 por facción antes de completar las 26). Reutilizar los 13 títulos documentados y
  crear textos/diálogos propios; objetivos variados con los triggers ya existentes y nuevos
  (diálogo con retrato, oleada por trigger, zona de captura/escolta). Las misiones deben poder
  empezar sin base y combinar objetivos.
- **F4-43 Perfil/progreso**: desbloqueo secuencial por campaña, estadísticas, perfil persistente
  (ampliar `ProfileStore`), y **F5-01 guardar/cargar** partidas versionadas con `SimHash`
  roundtrip.
- **F4-44 Escaramuza configurable**: mapa, facción, color, 0–8 plazas según capacidad del mapa (IA/abierta), equipos 1–4,
  dificultad; `MissionDef` generada en tiempo de ejecución y validada.
- **F4-45 Mapas**: ✅ 25 layouts únicos (12 campaña, 9 personalizados, 3 especiales y 1 campo de
  pruebas solo Debug) en `tools/map_layouts.py` con tamaños 40×32–72×56 (24 públicos hasta 56×40),
  nodos de bosque/oro/caza, vados/calzadas y
  decoración procedural temática; 748 chunks indexados de 8 bits.

### Paso 4 — IA y dificultad (P1/P2)

- **F4-50 IA económica**: los jugadores IA reclutan trabajadores en su centro, asignan recursos,
  construyen granjas/minas/talleres y mejoran sin ingresos mágicos; pruebas headless de crecimiento
  económico (mantener el modo actual como opción o migrarlo tras validar tiempos).
- **F4-51 IA militar**: composición adaptativa, estancias/formaciones, retirada/repliegue, uso de
  apoyo/asedio/máquinas/monturas, defensa de puntos clave.
- **F4-52 Dificultades**: fácil/medio/difícil con multiplicadores de ingreso, tiempo de reacción,
  agresividad y oleadas; mensajes/avisos al jugador.
- **F4-53 IA para las 3 facciones**: datos por facción, pruebas de que Lacedemonios, Persas y
  Egipcios entrenan, construyen y atacan correctamente.

### Paso 5 — Pantallas, HUD restante, audio, arte y entorno (P2)

- **F4-60 Retrato e iconos**: retrato 2D por unidad/héroe/edificio (propio), iconos de recursos,
  equipo y comandos, barras individuales en selección múltiple, iconos de héroes con salud,
  banderín de rally.
- **F4-63 Pantallas**: menú principal (perfil, individual, multijugador deshabilitado, cargar,
  opciones, créditos, salir), selección de campaña/misión, escaramuza, opciones (audio/vídeo/
  teclas), carga/guardado, resultados con estadísticas, ayuda.
- **F4-64/F4-65**: árbol de tecnologías visual con estados/requisitos; cola Shift+clic derecho,
  patrullar (`P`), historial F12, feedback de órdenes y cursores contextuales; compatibilidad de
  atajos del manual y remap.
- **F4-70…F4-72 Audio**: ✅ implementado — sistema de audio por categorías con volúmenes
  persistentes (música, voces propias, ambiente, SFX), pool de reproductores, sin SFX de simulación
  en pausa; 10 pistas, 3 ambientes, 70 SFX, 83 cues de unidad (16 de facción/héroe y 67 voces de
  selección personalizadas) y 123 narraciones de cinemática
  **propios** (sin copiar las 27 pistas del
  OST), pruebas de mezclador/colas/volumen y validación AOT nativa (`13-audio.md`).
- **F4-80…F4-83 Arte**: sprites para todo el catálogo nuevo, animaciones por frames (**F4-81 ✅
  implementado**: 165 hojas procedurales para unidades/edificios/herramientas/props/efectos), efectos
  2D (parcial), retratos/iconos y decisión final sobre los assets extra existentes.
- **F5-06 / entorno**: clima 2D ligero (lluvia/nieve/viento/día-noche como estado de misión y
  overlay), incendio/propagación por viento, agua/reflejos simples, pulido visual.

### Paso 6 — Opciones, rendimiento, release y post-1.0

- **F5-02 Opciones completas** y **F5-07 accesibilidad/calidad de vida** (remap, escalado UI,
  tutorial, pausa al perder foco, guardado automático opcional); persistir en `ProfileStore`.
- **F4-91/F4-92/F4-93 y F5-04**: tinte de sprites (rect UV ya hecho), física/broadphase de `Alis.Core.Physic` y caché de auras, medición de
  ticks y presupuesto 500 unidades + 200 edificios, tick ≤4 ms, 60 FPS; gestión de texturas
  `F5-05`.
- **F5-03 balance con telemetría**, **F5-08 empaquetado/CI**, **F5-09 documentación final**,
  **F5-10 criterios de release**.
- **F6-02…F6-04** (post-1.0): editor de mapas/misiones, más contenido y mods; `F6-01` (multijugador en red de hasta 4 jugadores) ya está implementado.

### Criterio de fidelidad para decidir qué replicar

| Prioridad | Criterio |
|---|---|
| **P0** | Sistemas que definen la identidad del original y tienen evidencia clara: economía con trabajadores/transporte/almacenes, diseñador de guerreros + botín, héroes/niveles, 3 facciones con sus edificios/clases base, niebla, asedio básico, campañas/misiones y controles clave. |
| **P1** | Sistemas muy presentes en el catálogo y las capturas: máquinas con tripulación y captura, animales/monturas, defensas, naval y transporte, IA por trabajadores, dificultad, escaramuza, guardado y pantallas. |
| **P2** | Todo lo demás que enriquece sin bloquear la v1.0: clima/incendios, retratos, audio original y animaciones de sistemas nuevos, pulido y optimizaciones. |
| **Fuera de alcance 2D / no copiar** | 3D AWE, rotación de cámara, física 3D real, voces/OST originales, assets gráficos originales y textos literales del manual/enciclopedia. |

---

## 5. Trazabilidad de fuentes

- Manual original: `original_game/Ancient_Wars_-_Sparta_-_Manual_-_PC.pdf` (28 pp.).
- **Enciclopedia documental:** `original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`
  (48 pp., edición 20/12/2026, con fuentes primarias y secundarias citadas en sus pp. 45–48:
  manuales EN/ES/DE, web y galería de World Forge, Steam, MobyGames, 3DJuegos/VidaExtra/Vandal,
  GryOnline, WorthPlaying, Game-Over, PCGamingWiki, catálogo del álbum KeepMoving, SteamDB,
  revista Strana Igr nº 2 (227), etc.).
- Artículo de Wikipedia aportado por el usuario (modos, economía, campañas, recepción).
- Estado real del código y pruebas: `02-estado-actual.md`, `06-hoja-de-ruta.md`,
  `10-registro-de-progreso.md` (170/170 pruebas en `net8.0` y `net10.0`).
