# 06 — Hoja de ruta (plan vivo)

> **Este es el documento que se actualiza a medida que se avanza.** Cada tarea tiene un id
> (`F4-01`, `F5-03`…). Al completarla: cambia `[ ]` por `[x]`, anota la entrada en
> `10-registro-de-progreso.md` y actualiza `02-estado-actual.md` si cambia el estado técnico.
> Leyenda: `[x]` hecho · `[ ]` pendiente. Contexto de cada sistema: `03-diseno-juego.md`;
> detalle técnico: `04-arquitectura-tecnica.md`.

## Resumen de fases

| Fase | Contenido | Estado | % aprox. |
|---|---|---|---|
| **F0** | Habilitadores del motor (ratón, overlay UI, profundidad, culling, captura) | ✅ Completada | 100 % |
| **F1** | Núcleo de simulación determinista headless | ✅ Completada | 100 % |
| **F2** | Primer vertical slice jugable (mapa, cámara, selección, HUD, IA mínima) | ✅ Completada | 100 % |
| **F3** | Combate y ejército base (clases, equipo, estancias, héroe, apoyo, asedio) | ✅ Completada | 100 % |
| **F4** | Contenido y sistemas del original (gestión fiel, 2 facciones más, niebla, apoyo, asedio, monturas, naval, campañas, IA, UI, audio, arte) | 🟡 Parcial (4.1/4.7 completas, 4.3/4.6 avanzadas, 4.5 y 4.4 parciales) | ~60 % |
| **F5** | Guardado, opciones, balance, rendimiento, pulido y release | ⬜ Pendiente | 0 % |
| **F6** | Post-1.0: multijugador, editor, más contenido | ⬜ Futuro | 0 % |

> **Requisito transversal — compatibilidad AOT:** el juego debe compilar con `PublishAot` sin
> reflexión dinámica ni serializadores reflexivos (`ALIS001`–`ALIS010` y analizador AOT de .NET en
> cero; ver `04-arquitectura-tecnica.md` §6.1 y D-16). Verificación: `dotnet publish -c Release -f
> net10.0 -r <rid>` y arranque/captura del binario nativo. Aplicar a todo contenido nuevo.

---

## Fase 0 — Habilitadores del motor ✅

- [x] F0-01 `PointerState` en `Context.Pointer` (posición, deltas, botones, rueda, viewport) + tests.
- [x] F0-02 Ratón macOS en coordenadas de ventana, eventos de arrastre y botón central, sin logs de depuración.
- [x] F0-03 `UiBatch` + `BitmapFont` + `UiRenderer` + `Context.Ui`; overlay tras la escena + tests.
- [x] F0-04 Orden de sprites por `Sprite.Depth` estable + tests.
- [x] F0-05 Culling de `Sprite` con el semiextenso real de la cámara + tests actualizados.
- [x] F0-06 Captura de fotograma a BMP (`CaptureFramePath`, `WriteBmp`) + tests.
- [x] F0-07 Teclas adicionales sondeadas (dígitos, flechas, F1–F4, Tab, +/−).
- [x] F0-08 Proyecto de pruebas del sample y alta en `alis.slnx`.

## Fase 1 — Núcleo de simulación (headless) ✅

- [x] F1-01 `gamedata.json` + `mission_termopilas.json` con carga, índices y validación + tests.
- [x] F1-02 `SimWorld` con tick fijo de 30 Hz, comandos (16) y eventos (14) + `SimHash`.
- [x] F1-03 `MapGrid` (terreno, ocupación, nodos, validación de huella) y `Pathfinder` A* con presupuesto + tests.
- [x] F1-04 Movimiento por waypoints, llegada, separación suave y formaciones (línea/columna/libre) + tests.
- [x] F1-05 Economía: tala y descarga, granjas/minas con plazas, construcción con trabajadores, colas + tests.
- [x] F1-06 Investigación, fabricación única y equipo (3 ranuras, restricciones, cambio por alcance) + tests.
- [x] F1-07 Botín de cadáveres (saqueo y auto-saqueo) + tests.
- [x] F1-08 Combate: matriz de daño, armadura, estancias, adquisición, persecución con leash, ariete + tests.
- [x] F1-09 Héroe: XP, niveles, Arenga; flautista: aura; mantenimiento y hambruna + tests.
- [x] F1-10 Objetivos, recompensas, victoria/derrota (`MissionRuntime`) + tests.
- [x] F1-11 IA de misión por oleadas (`AiDirector`) + test de integración con la misión real.
- [x] F1-12 Determinismo (replay de 3000 ticks con IA, hashes iguales) + tests.

## Fase 2 — Primer vertical slice jugable ✅

- [x] F2-01 Mapa renderizado por chunks, cámara RTS (paneo, zoom anclado, límites) + tests de cámara.
- [x] F2-02 Selección por clic, caja y doble clic; panel de selección e inspección de enemigos.
- [x] F2-03 HUD: barra de recursos con tasas, objetivos, notificaciones, minimapa interactivo, tarjeta de comandos.
- [x] F2-04 Colocación de edificios con fantasma, validez y motivo; auto-asignación de constructor.
- [x] F2-05 Pausa, velocidades 1×/2×/4×, reinicio de misión, pantalla de victoria/derrota.
- [x] F2-06 IA mínima (ingresos, entrenamiento, oleadas) y misión jugable de 15–30 min.
- [x] F2-07 Automatización visual (`ALIS_RTS_DEMO`, `ALIS_RTS_SHOT`, `ALIS_RTS_SHOT_FRAME`) y README.

## Fase 3 — Combate y ejército base ✅

- [x] F3-01 Tres clases (psilo/perieco/hoplita) + entrenamiento melee (cuartel) y a distancia (campo de tiro).
- [x] F3-02 Investigación + fabricación única + equipar (ciclo de ranuras desde el panel de selección).
- [x] F3-03 Botín de armas básico (desbloqueo gratuito al saquear) y auto-saqueo opcional.
- [x] F3-04 Cuatro estancias con comportamiento y tres formaciones de grupo.
- [x] F3-05 Leónidas (XP, niveles, Arenga), flautista (aura), ariete (asedio).
- [x] F3-06 Feedback: barras de vida/obra, selección, flechas en vuelo, escombros, alertas, tooltips.
- [x] F3-07 117 pruebas en verde (net8.0/net10.0), incluida la verificación visual con capturas reales.

---

## Fase 4 — Contenido y sistemas del original (plan detallado)

> Esta es la fase grande pendiente. Se recomienda abordarla en el orden 4.1 → 4.2 → 4.3 → 4.4 →
> 4.5 → 4.6 → 4.7 → 4.8, intercalando 4.9 (motor) cuando una tarea lo exija.

> **Estado 2026-12-20 (actualizado tras la Enciclopedia):** hechas F4-01…F4-09, F4-10, F4-11, F4-20, F4-21, F4-22, F4-30…F4-34, F4-40, F4-41, F4-52, F4-61, F4-62, F4-63, F4-64, F4-65, F4-66, F4-70…F4-72, F4-81 y F4-90.
> Parciales: F4-23, F4-42, F4-43, F4-45, F4-50, F4-51, F5-02. Ya están: plazas/almacenes por raza, cadenas de mejora, equipo a dos manos/venta de botín, veteranos y héroes de nivel 6, IA económica opcional y dificultades, patrulla/cola con Shift y registro F12.
> Detalle en `10-registro-de-progreso.md` y brecha en `11-enciclopedia-y-brecha.md`.

### 4.1 Gestión fiel al original

- [x] **F4-01 Diseñador de unidad en el HUD.** Ventana/paso previo al entrenamiento: elegir clase y
  3 ranuras (principal, secundaria, escudo) con el equipo disponible, coste total y stock; entrenar
  con ese loadout. Debe convivir con el cambio de equipo posterior. Pruebas: comandos + UI
  (lógica de opciones/costes testeable sin GL).
- [x] **F4-02 Coste y tiempo variables de entrenamiento.** `TrainUnitCommand` lleva el loadout
  elegido; el coste/tiempo de la unidad depende del equipo (p. ej. multiplicador por pieza) y se
  cobra al encolar; el equipo se conserva al aparecer la unidad. Pruebas de economía.
- [x] **F4-03 Stock limitado de armas de botín.** Cambiar el modelo global por inventario por
  arma (`PlayerState.LootStock[equipoId]`): el trabajador recoge el arma del cadáver y la lleva al
  edificio principal; el diseñador muestra el stock (verde/rojo); las piezas con stock abaratan la
  unidad; al agotarse solo se puede usar la versión investigada. Pruebas: recolección, transporte,
  gasto de stock, mezcla botín/investigado.
- [x] **F4-04 Trabajadores en talleres de investigación/fabricación.** Taller/Forja/Armería/
  Fundiciones/Casa del Conocimiento requieren 1 trabajador asignado (2 para acelerar); sin él no
  avanza la cola. Pruebas de economía.
- [x] **F4-05 Reparación.** Orden `RepairCommand`: el trabajador repara edificios y máquinas
  dañadas (coste/tiempo por definir); botón de auto-reparación para trabajadores ociosos cercanos.
  Pruebas de economía/combate. **Nota Enciclopedia:** repara edificios; la reparación de máquinas/vehículos llega con F4-35.
- [x] **F4-06 Caza.** Nodos de animales 2D (`kind: "caza"`, sprite y cantidad) que los trabajadores
  recolectan como alimento; orden `HuntCommand` y render en `ViewSync`. Pruebas.
- [x] **F4-07 Almacenes por raza.** Lacedemonios: almacén global para los 3 recursos (actual).
  Persas y Egipcios: almacén de madera y almacén de alimento separados; la capacidad de oro depende
  del edificio principal. Dropoffs según recurso. Pruebas. **Enciclopedia:** Esparta = Almacén de oro/madera + Granero; Persia y Egipto = almacén de madera y almacén de alimento separados; capacidad de oro según centro principal (ver `11-enciclopedia-y-brecha.md` §1.3/§3.3).
- [x] **F4-08 Plazas de trabajadores por raza.** Granja lacedemonia 3; redil persa 2; oasis egipcio
  4; refinería/tamiz de oro 3/4; datos y pruebas. **Enciclopedia:** Granja espartana **3**, Redil persa **2**, Refinería persa **3**, Oasis egipcio **4**, Tamiz egipcio **4**; corregir granja (2→3) y tamiz (3→4).
- [x] **F4-09 Mejoras y requisitos de edificios.** Cadena Acrópolis→Palacio (y equivalentes),
  Altar de fuego→Santuario, Pinfold→granja de animales; requisitos tecnológicos/de edificio para
  construir; coste/tiempo de mejora; `PlaceBuildingCommand`/nuevo `UpgradeBuildingCommand`. Pruebas. **Enciclopedia:** cadenas confirmadas: Acrópolis→Palacio, Casa del Faraón→Palacio del Faraón, Altar de fuego→Santuario, corral de camellos→granja de animales de guerra; Tachara no tiene mejora a palacio confirmada en la fuente.
- [x] **F4-10 Cambio manual de arma en combate.** Botón/atajo para alternar principal/secundaria en
  unidades seleccionadas (además de la elección automática por alcance). Pruebas de combate.
- [x] **F4-11 Gestión de trabajadores ociosos.** Lista/botón de ociosos, Tab para ciclar, y
  prioridades de auto-asignación configurables. Pruebas de UI/lógica.

### 4.2 Facciones jugables

- [x] **F4-20 Persas jugables.** `PlayerState` con esclavos reclutables en el Tachara; edificios
  persas del diseño (redil, refinería, armería, fundiciones, sala de trazado, salón ritual, altar de
  fuego/santuario, pinfold/granja de animales, stud, choza de sanadores, casa de guerra, ballesta,
  escuela de guerra y campo de tiro); roster completo (Kara, Noble, Inmortal + apoyo + máquinas);
  sprites, datos, validación, pruebas y tutorial de facción. **Enciclopedia:** catálogo persa completo: Kara/Noble/Inmortal + Acólito de fuego y Sanador; Armería, Hornos de fundición, Sala de trazado, Stud, corral de camellos→granja de animales de guerra, Escuela de guerra, Campo de tiro, Choza del sanador, Salón ritual, Altar de fuego→Santuario, Casa de guerra, Ballesta, sin puerto (construcción en costa). Ver `11` §1.5.
- [x] **F4-21 Egipcios jugables.** Casa del Faraón, almacenes separados, tamiz de oro, oasis, templo,
  casa de armas, casa del conocimiento, establo, cuartel, campo de tiro, campamento de asalto,
  taller de asedio, astillero y obelisco; unidades base (mercenario nubio, Mighty Nadsez, guardia
  del Faraón) + sacerdotes (Horus, Anubis, Bast) + máquinas; sprites, datos, pruebas. **Enciclopedia:** catálogo egipcio: Mercenario nubio, Mighty Nadsez, Guardia del Faraón, Horus, Anubis, Bast/pantera; Casa del Faraón→Palacio, Almacenes de comida y madera, Casa de armas, Casa del conocimiento, Cobertizo de caballos, Templo, Cuartel, Campo de tiro, Campamento de asalto, Taller de asedio, Astillero, Obelisco. Ver `11` §1.5.
- [x] **F4-22 Héroes de facción.** (parcial: Jerjes e Inaros con habilidades propias; Inaros es añadido propio, no confirmado como héroe en el original) Héroes persas y egipcios con habilidades propias y niveles; sólo Leónidas y Jerjes están confirmados como héroes en la enciclopedia; pruebas. **Ajuste Enciclopedia:** sólo **Leónidas** y **Jerjes** están confirmados como héroes jugables; Pausanias, Demarato, Mardonio, Inaros, Megabizo… son personajes narrativos sin rol de héroe confirmado. Inaros egipcio es una decisión propia (ver D-15 en `08`); no convertir automáticamente todos los personajes en héroes.
- [ ] **F4-23 Diferenciales de facción.** (parcial: habilidades/plazas propias y datos por facción; almacenes por raza y auras de edificio pendientes) Auras de edificio (Santuario), Obelisco (ralentizar),
  bonificaciones de recolección/construcción, costes y tiempos propios; equilibrio entre las 3
  facciones; pruebas de comparación. **Enciclopedia:** tecnologías nombradas: `Spartiate Mobilization`, `Hoplite Training`, `Sharpshooting`, `Dual-sword Combat`, `Aishma`, `Spirit Shift`, `Strength of Nile`, `Fire Breath`, `Improved Balance`; magnitudes no publicadas, definir valores propios.

### 4.3 Sistemas de combate avanzados

- [x] **F4-30 Niebla de guerra 2D.** `VisibilityGrid` por jugador (desconocido/explorado/visible),
  radios de visión, render con overlay en `UiBatch` y minimapa, ocultar enemigos no visibles,
  adquisición de objetivos condicionada por visibilidad; pruebas de simulación y de render.
- [x] **F4-31 Habilidades de héroe.** Al subir de nivel, elegir 1 de 3 habilidades (datos
  `HeroSkillDef`: id, nivel, nombre, descripción, efecto); UI de elección; efectos permanentes
  (p. ej. +10 % daño melee a tropas cercanas); comando `ChooseHeroSkillCommand`; pruebas.
- [x] **F4-32 Revivir héroes.** Coste en el edificio principal, reaparición; misión con «si muere
  el héroe, derrota»; pruebas de misión.
- [x] **F4-33 Unidades de apoyo y sus habilidades.** Misterio (cura + visión), Acólito de fuego
  (orbe en área), Sanador (tienda de curación + halcón/visión), Sacerdote de Horus (cegar + quemar),
  Sacerdote de Anubis (reducir armadura + veneno), Sacerdotisa de Bast (curar + invocar pantera);
  comando de habilidad, objetivos, cooldowns, investigación de mejoras; pruebas. **Enciclopedia:** asignación documentada: Misterio (Oráculo espartano), Sanador (Choza del sanador persa), Acólito de fuego (Salón ritual persa), Horus/Anubis/Bast (Templo egipcio). Reasignar las unidades que hoy están en facciones/edificios provisionales.
- [x] **F4-34 Estados y daño en área.** `StatusEffect` (duración, tipo, magnitud): veneno, quemadura,
  ceguera, ralentización, buff/debuff de armadura/daño/velocidad; daño en área circular;
  `StatusAppliedEvent`/`AreaDamageEvent`; pruebas.
- [ ] **F4-35 Máquinas de asedio con tripulación y captura.** Catapulta (2 operarios), máquina de
  lanzamiento (área), torre de asedio (cruza muros, 2 operarios + 4 pasajeros), carro y carro de
  batalla (conductor + pasajeros, embestida), ariete con operarios; `CrewCommand`; máquina sin
  tripulación inerte y capturable; pruebas.
- [ ] **F4-36 Animales de montura y captura.** Caballo (1), camello (2), elefante (2), elefante de
  guerra (4); `MountCommand`/`DismountCommand`; solo armas permitidas; embestida con daño propio;
  muerte del elefante con daño cercano; animales capturables; criaderos; pruebas.
- [ ] **F4-37 Armas estacionarias y asalto.** Ballesta, escudos/arcos estacionarios, escalas de
  asedio; montar/desmontar; ballesta consume madera; pruebas.
- [ ] **F4-38 Murallas, puertas y trampas.** Muros de madera (débiles al fuego) y piedra como
  edificios de 1 celda con bloqueo de rejilla; puertas transitables para el dueño; trampas de
  estacas/piedra; ataque a muros; pruebas de pathfinding y combate.
- [ ] **F4-39 Naval y transporte.** Astillero/puerto junto al agua (Persas construyen en la orilla);
  birreme/trirreme/barcaza; navegación por celdas de agua; embarque/desembarque en orillas;
  abordaje/captura; máquinas de largo alcance contra barcos; pruebas.

### 4.4 Misiones, campañas y modos

- [x] **F4-40 Ampliar `MissionDef`.** Triggers (`time`, `areaEntered`, `unitKilled`,
  `buildingDestroyed`, `objectiveState`), acciones (`spawnWave`, `message/dialogue`, `reward`,
  `addObjective`, `completeObjective`, `endMission`), objetivos nuevos (`KillHero`, `SurviveTime`,
  `Escort`, `CaptureArea`), objetivos secuenciales, oleadas/refuerzos por trigger, dificultad.
- [x] **F4-41 `MissionRuntime` con triggers y objetivos secuenciales.** Evaluación determinista,
  eventos y validación (`ValidateMission` ampliado) + pruebas.
- [ ] **F4-42 Campañas.** (parcial: 3 misiones jugables, una por facción, sobre el mismo mapa; faltan cadenas de campaña y más misiones) 3 campañas independientes (Egipto, Persia, Esparta), mínimo 3–5 misiones
  por facción (objetivo final 9/8/9); textos y diálogos propios inspirados en la historia; pruebas
  de misión para cada objetivo.
- [ ] **F4-43 Selección de campaña/misión y perfil.** (parcial: menú de misiones, misión recordada y completadas en perfil; desbloqueo y campañas pendientes) Pantalla de campañas, misiones bloqueadas/
  desbloqueadas, progreso guardado en perfil local; pruebas de lógica de desbloqueo.
- [ ] **F4-44 Escaramuza configurable.** Mapa, facción, 0–4 jugadores (IA/humano/abierta), dificultad;
  reutiliza `SimWorld.Create(MissionDef)` con misión generada al vuelo; pruebas.
- [ ] **F4-45 Mapas nuevos.** (parcial: 2 escenarios nuevos reutilizan el mapa del desfiladero; faltan mapas propios) Al menos 3–5 mapas 2D jugables (incluido el actual) con nodos,
  decorado y ajustes de IA; generados/validados con `tools/generate_assets.py`.

### 4.5 Inteligencia artificial

- [ ] **F4-50 IA económica.** (parcial: modo `EconomicMode` con trabajadores, construcción de almacenes/granja/mina/cuartel, asignación y recolección real; las misiones actuales siguen usando ingreso guionizado por defecto)  Trabajadores, asignación de recursos, orden de construcción, mejoras y
  mantenimiento; sin ingresos mágicos; pruebas headless de crecimiento económico.
- [ ] **F4-51 IA militar.** (parcial: composición fija y oleadas; falta adaptación, estancias/formaciones, retirada y uso de asedio/apoyo)  Composición adaptativa, agrupación, estancias/formaciones, ataque,
  defensa, retirada/repliegue, uso de apoyo/asedio; pruebas de escenarios.
- [x] **F4-52 Dificultades y scripting.** Fácil/normal/difícil (multiplicadores, tiempo de reacción,
  agresividad); oleadas y refuerzos por trigger; anuncios al jugador; pruebas. **Hecho:** perfiles
  de dificultad en `AiConfig`/`AiDirector` (ingreso, retardo y tamaño de oleada, cadencia de
  entrenamiento, tope de unidades), triggers de misión ya operativos; selección de dificultad en
  pantalla de escaramuza pendiente dentro de F4-44.
- [ ] **F4-53 IA para las 3 facciones.** Datos de edificios/unidades por facción usados por el
  `AiDirector`; pruebas de que cada facción entrena y ataca correctamente.

### 4.6 Interfaz 2D completa

- [ ] **F4-60 Retrato, iconos y ficha.** Retrato 2D de la unidad/edificio seleccionado, iconos de
  recursos, de equipo y de comandos; ficha con estadísticas y loadout.
- [x] **F4-61 Modificadores y grupos.** `KeyEventInfo` con Shift/Ctrl/Alt (tarea de motor F4-90);
  selección aditiva (Shift), mismo tipo (Ctrl/doble clic), quitar (Shift+clic), grupos Ctrl+1–9 y
  selección 1–9, barra de grupos; Alt para ver barras de vida de todo; pruebas de lógica.
- [x] **F4-62 Minimapa completo.** (parcial: niebla, ocultación y marcadores de nodos ya integrados) Niebla de guerra, marcadores de objetivos (amarillo), eventos
  (verde), ataques (rojo), clic en notificaciones para saltar al lugar del evento, ociosos.
- [x] **F4-63 Pantallas.** Menú principal con perfil, selección de campaña/misión con ilustración y
  relato, carga narrativa, partida personalizada con los 9 mapas documentados, opciones
  (vídeo/audio/juego/controles), cargar, créditos, sala multijugador, pausa táctica, ayuda/F12 y
  resultados; arte procedural propio y capturas automatizadas por pantalla (ver `12-interfaz-original.md`).
  **Nota:** el guardado real de partidas sigue en F5-01 y el remap de teclas en F5-07.
- [x] **F4-64 Árbol de tecnologías y colas.** Panel visual de tecnologías/equipo con estados
  (disponible, investigando, investigada, fabricando, fabricada), cola completa con progreso y
  cancelación.
- [x] **F4-65 Feedback de órdenes.** (parcial: marcadores de destino, ping de minimapa, avisos contextuales y de ociosos; faltan cola con Shift y patrullar) Marcadores de destino/ataque/recolección/construcción en el
  mundo, cursores contextuales, cola de órdenes con Shift, patrullar, avisos de trabajadores ociosos.
- [x] **F4-66 Localización.** Textos de UI, avisos, ayuda y tooltips fuera del código
  (`Assets/Data/strings-en.json` y `strings-es.json`, 439 claves cada uno); datos y misión con
  textos bilingües `{ "en": …, "es": … }` (`LocalizedText`); `Loc` con inglés por defecto y
  español, cambio en caliente con botón `ES`/`EN` de la barra superior, tecla `L` o variable
  `ALIS_RTS_LANG=es|en`; `AlertEvent`/`MissionEndedEvent` guardan clave + argumentos y resuelven en
  el idioma activo; `HudController` sin literales de juego; 8 pruebas de localización (125 en total).
  **Nota:** la persistencia del idioma en Opciones se resolvió en F4-63; F5-02 cubre remap y más ajustes.

### 4.7 Audio

- [x] **F4-70 Sistema de audio.** Módulo reutilizable `Alis.Core.Audio` con `AudioMixer` (buses
  maestro/música/ambiente/efectos/voces + *mute*), `AudioLibrary`/`AudioClip`, `AudioEngine` (pool de
  voces, *cooldowns*, prioridad, atenuación posicional, handles) y `MusicDirector` (estados con
  solape); fachada `GameAudio`/`AudioCatalog` en el sample, sin SFX de simulación en pausa y con
  opciones persistentes; pruebas de motor (691) y de lógica de catálogo/fachada.
- [x] **F4-71 SFX del juego.** Interfaz, selección, órdenes y confirmaciones de facción, combate
  (espada/lanza/escudo/arco/muertes/héroe/asedio), construcción, obra terminada, recolección, venta/
  saqueo, investigación/fabricación, habilidades, oleada, objetivos, alertas y actividad visible
  (trabajo, martilleo, fuego en edificios dañados).
- [x] **F4-72 Música y ambientes.** Tema de menú, tema de campaña, tres cargas narrativas por
  facción, música adaptativa calma/tensa/guerra por calor de combate, victoria/derrota y ambientes
  de mapa (costa/desierto/Nilo); **99 WAV propios** generados con `tools/generate_audio_assets.py`
  (los WAV heredados de `Assets/Sounds/` siguen sin usar). Detalle en `13-audio.md`.

### 4.8 Arte 2D

- [ ] **F4-80 Sprites de todo el contenido nuevo.** Unidades y edificios de Persas y Egipcios,
  máquinas, monturas, barcos, muros/trampas, armas estacionarias; retratos e iconos (ver inventario
  en `05-render-2d-y-assets.md` §4.3).
- [x] **F4-81 Animaciones por frames.** Hojas UV procedurales para las 24 unidades (6×6: idle,
  caminar, atacar, trabajar/recolectar/construir, morir, castear; ariete y pantera incluidos), los 34
  edificios (4×2 idle/active con estandartes, antorchas, humo, forja, cultivos, oasis, flechas…),
  obra en construcción, árboles/oro/caza/agua/flecha y 21 efectos/herramientas/estados en
  `fx_world.bmp`; `ViewSync` sincroniza impactos con frames y adjunta estados/auras/humo/fuego;
  selección pulsante y destello de golpe en el HUD; pruebas de UV de `Sprite` y de
  `AnimationTests`. Sin recarga de texturas por frame (se sube la hoja una vez). Detalle en
  `14-animaciones.md`.
- [ ] **F4-82 Efectos 2D.** Impactos, arcos de golpe, auras, humo/polvo, fuego, veneno, curación,
  proyectiles (flecha, piedra, orbe), restos de barcos.
- [ ] **F4-83 Decidir el destino de los assets extra.** Revisar las carpetas no integradas
  (`Sprites/UI`, `Enemys`, `Town`, `Dungeons`, `Sounds`…) por estilo y licencia; reutilizar como base
  de UI/efectos o retirarlas del sample. Documentar la decisión en `08-riesgos-y-decisiones.md`.

### 4.9 Motor (soporte a la Fase 4)

- [x] **F4-90 Modificadores de teclado.** Añadir `Shift/Ctrl/Alt` a `KeyEventInfo` y al sondeo de
  plataformas; pruebas de motor.
- [ ] **F4-91 `Sprite` con rect de origen y tinte.** (parcial: rect UV por frame implementado y
  probado en `Sprite.SetUvRect`/`SetSheetFrame`; falta tinte por shader) Opcional (recomendado para
  variantes de bando y efectos); pruebas.
- [ ] **F4-92 Optimización de simulación.** Hash espacial para separación/adquisición, caché de
  auras por tick, eliminar asignaciones en el bucle caliente; pruebas de rendimiento.
- [ ] **F4-93 Terreno eficiente (opcional).** Tilemap o instancing si los mapas/objetivos de
  rendimiento lo exigen.

---

## Fase 5 — Pulido y release

- [ ] **F5-01 Guardado y carga de partida** (JSON versionado, `SimWorld.FromSave`, roundtrip con
  `SimHash` igual y misma evolución posterior).
- [ ] **F5-02 Opciones y perfil persistentes** (parcial: pantalla de opciones y perfil JSON con idioma, dificultad, misión, completadas, 5 volúmenes + silencios por categoría, brillo, velocidad de cámara, calidad y barras de vida; faltan remap de teclas y más ajustes de vídeo) en directorio de datos del usuario.
- [ ] **F5-03 Equilibrio con telemetría** (simulaciones headless, veces de partida, composiciones
  dominantes, ajustes de costes/tiempos).
- [ ] **F5-04 Rendimiento y memoria** (presupuesto: 500 unidades + 200 edificios, tick ≤ 4 ms, 60 FPS;
  perfilado y ajustes).
- [ ] **F5-05 Gestión de texturas** (liberar al sustituir sprites, al borrar vistas y al reiniciar;
  revisar errores GL conocidos).
- [ ] **F5-06 Pulido visual final** (animaciones, efectos, transiciones de pantalla, consistencia de
  arte).
- [ ] **F5-07 Accesibilidad y calidad de vida** (remap de teclas, escalado de UI, tutorial, textos
  claros, pausa en foco perdido, guardado automático opcional).
- [ ] **F5-08 Empaquetado y CI** (builds net8/net10, macOS/Windows/Linux, iconos, ejecutable,
  publicación AOT nativa `dotnet publish -c Release -r <rid>`, verificación de assets incrustados y
  del arranque del binario AOT).
- [ ] **F5-09 Documentación final** (README de juego, manual, este plan al día, guía de datos).
- [ ] **F5-10 Criterios de release v1.0** (checklist de la tabla de éxito de `00-vision-y-alcance.md`).

## Fase 6 — Post-1.0

- [ ] **F6-01 Multijugador** LAN/online (lobby, lockstep determinista o sincronización de comandos).
- [ ] **F6-02 Editor de mapas y misiones** (pintar terreno, nodos, edificios, objetivos, triggers).
- [ ] **F6-03 Más contenido** (misiones extra, facciones/unidades opcionales).
- [ ] **F6-04 Mods** (datos externos al ejecutable).

---

## Ajustes de alcance desde la Enciclopedia documental (20/12/2026)

La nueva fuente (`original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`) confirma y
concreta los sistemas de la Fase 4. El análisis completo está en
[`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md); las decisiones que afectan al plan:

- **Capacidades exactas:** Granja espartana 3, Redil persa 2, Refinería persa 3, Oasis egipcio 4,
  Tamiz egipcio 4; la mina espartana no tiene cifra documentada. Corregir `granja` (2→3) y
  `tamiz_de_oro` (3→4) dentro de F4-08.
- **Apoyos por facción:** Misterio → Oráculo (Esparta); Sanador y Acólito de fuego → Persia;
  Horus, Anubis y Bast → Egipto. Corregir datos de F4-33/F4-20/F4-21.
- **Clases base documentadas:** Esparta Psiloi/**Spartiate**/Hoplita; Persia Kara/Noble/Inmortal;
  Egipto Mercenario nubio/**Mighty Nadsez**/Guardia del Faraón. Mapear `perieco`→Spartiate y añadir
  Mighty Nadsez; los arqueros actuales son variantes de diseño, no clases base nuevas.
- **Mejoras de edificio confirmadas:** Acrópolis→Palacio, Casa del Faraón→Palacio del Faraón,
  Altar de fuego→Santuario, corral de camellos→granja de animales de guerra. F4-09 debe cubrirlas
  con `UpgradeBuildingCommand`.
- **Héroes y veteranos:** héroes de **6 niveles** con habilidades progresivas (sólo Leónidas y
  Jerjes confirmados como héroes; Inaros es contenido propio D-15); guerreros ordinarios con **3
  niveles de veterano** (nuevo dentro de F4-22/F4-31).
- **Equipo:** armas de una y dos manos con escudo incompatible; venta de botín recuperado a mitad
  de valor (individual o lotes de 5) dentro de F4-03; familias asta/espada/proyectil/escudo/hacha.
- **Campañas:** 26 posiciones documentadas (9/8/9) y 13 títulos identificados; mantener el objetivo
  de 3–5 misiones por facción como mínimo v1.0 (F4-42/F4-45).
- **Controles originales:** añadir compatibilidad/alias con A/M/P/S/K (atacar/mover/patrullar/
  detener/destruir), B/V/N (construir), C/R (recoger/reparar o diseñador), E/G/U (montar,
  estacionarias, puertas/disparar), F/T (formación/actitud) y **Mayús+clic derecho** para encadenar
  órdenes (F4-65/F5-07).
- **Límites de la evidencia:** no se inventan cifras ni misiones `ND`; la música (27 pistas del
  álbum) y los recursos gráficos del original **no se copian** (F4-70…F4-83 usan contenido propio).

---

## Backlog priorizado (siguiente trabajo)

> Estado actual: **67 tareas hechas · 34 pendientes** (F4 33/53 · F5 0/10 · F6 0/4; 199 pruebas del sample + 691 del módulo de audio).
> Orden ajustado tras la Enciclopedia documental; detalle en
> [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md) §4.

| Prioridad | Tarea | Motivo |
|---|---|---|
| **P0** | F4-20/F4-21 resto de catálogo persa/egipcio: clases Kara/Noble, edificios documentados (Armería, Hornos, Stud, corral/granja de guerra, Choza/Oráculo ya, Casa de armas, Cobertizo, Campamento de asalto, Taller de asedio, Astillero, Obelisco, Arena, Máquinas, Puerto, Establos, Gimnasio) y tecnologías nombradas | Completar las tres facciones con el catálogo documentado |
| **P0** | F4-35 máquinas con tripulación/captura + F4-37/F4-38 estacionarias, muros, puertas, trampas | Núcleo de asedio/defensa del original |
| **P1** | F4-36 animales/monturas/carros + F4-39 naval y transporte | Sistemas grandes con reglas propias |
| **P1** | F4-42 campañas (mínimo 3–5 por facción; 26 posiciones/13 títulos como referencia), F4-43 perfil/desbloqueo, F4-44 escaramuza configurable y dificultad en UI, F4-45 mapas propios | Modos de juego completos |
| **P1** | F4-50 IA económica como modo por defecto en nuevas misiones, F4-51 IA militar adaptativa, F4-53 IA para las 3 facciones | Desafío real y coherente |
| **P1** | F5-01 guardado/carga real, F5-02/F5-07 opciones completas y remap, F4-42/F4-43 campañas con más misiones y desbloqueo | Experiencia de producto completa |
| **P2** | F4-60 retrato/iconos, F4-64 resto de árbol de tecnologías visual, F4-65 remap de controles originales, F4-23 diferenciales y auras de edificio | Fidelidad de interfaz y facciones |
| **P2** | F4-80/F4-82/F4-83 arte/efectos extra, F5-03…F5-10 balance/rendimiento/empaquetado/release (audio F4-70…F4-72 y animaciones F4-81 ya completados) | Presentación y pulido final |
| **P0 (calidad)** | Reparar el arranque de la suite `Alis.Core.Graphic.Test` (StartupHook) | Fuera del sample, afecta a verificación global |
| **Post-1.0** | F6-01 multijugador, F6-02 editor, F6-03 más contenido, F6-04 mods | Fuera de v1.0 |

### Próximo paso recomendado

1. **F4-35 + F4-37/F4-38** (asedio, tripulación/captura, estacionarias, muros/puertas/trampas):
   sentar las bases de rejilla/ocupación y pruebas de pathfinding/combate.
2. **F4-36 + F4-39**: monturas/animales/carros y naval (embarque, abordaje, viento).
3. **F4-42/F4-44/F4-45 + F4-63/F5-01**: campañas cortas, escaramuza con dificultad, mapas propios,
   pantallas de menú/carga y guardado versionado.
4. **F4-50/51/53**: activar la IA económica por defecto en misiones nuevas, IA militar adaptativa y
   validación en las tres facciones; después arte/efectos para sistemas nuevos y release F5-03…F5-10.
