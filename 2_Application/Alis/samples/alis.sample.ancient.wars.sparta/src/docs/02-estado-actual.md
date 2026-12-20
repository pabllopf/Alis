# 02 — Estado actual del proyecto

> Fecha de corte: **2026-12-20**. Este documento describe lo que existe *hoy* en el repositorio, no
> lo que se planea. El plan está en `06-hoja-de-ruta.md`; la **brecha detallada frente a la
> Enciclopedia documental** (y los siguientes pasos ajustados) está en
> [`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md). Antes de esta última iteración el
> inventario ampliado se mantuvo en `10-registro-de-progreso.md`.

## 1. Instantánea

| Aspecto | Estado |
|---|---|
| Ruta del sample | `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/` |
| Proyecto de juego | `src/Alis.Sample.Ancient.Wars.Sparta.csproj` (`net8.0;net10.0`, salida Exe) |
| Proyecto de pruebas | `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj` (`net8.0;net10.0`, xUnit) |
| Espacios de nombres | `Alis.Sample.Ancient.Wars.Sparta[.Game.*]` (juego) y `...Test.*` (pruebas) |
| Nombre visible del juego | «Alis: Guerras del Egeo» (`Program.cs`); sample `Ancient.Wars.Sparta` |
| Compilación Debug | ✅ 0 errores en `net8.0` y `net10.0` |
| Pruebas del sample | ✅ **170/170** en `net8.0` y `net10.0` |
| Pruebas de motor relacionadas | ✅ 50 filtradas en `net8.0` (modificadores, puntero, overlay, orden/recorte) |
| Ejecución real | ✅ Ventana 1280×720; capturas verificadas de `termopilas`, `persia` y `egipto` (EN/ES) |
| Facciones | **3**: Lacedemonios, Persas y Egipcios (todas jugables) |
| Misiones jugables | 3: `termopilas` (Lacedemonios), `persia` (Persas), `egipto` (Egipcios); catálogo `MissionCatalog` |
| Datos | 3 facciones · 10 equipos · 5 tecnologías · 21 edificios · 23 unidades · 3 misiones embebidas |
| Idiomas | Inglés (por defecto) y español; código y datos fuente en inglés, documentación en español |
| Perfil | `ProfileStore` JSON: idioma, última misión, completadas, volúmenes (`ALIS_RTS_PROFILE`) |
| Arte activo | 81 BMP procedurales generados (30 terreno + 21 edificios + 23 unidades + 7 props) + assets extra heredados sin integrar (661 BMP en total en `Assets/Sprites`) |
| Documentación | `src/README.md` + `src/docs/` (español) |
| Referencias originales | manual PDF + **Enciclopedia documental PDF** + artículo de Wikipedia (en `original_game/` y `01`/`11`) |

## 2. Mapa de código

```text
src/
├─ Program.cs                      # Compone ajustes/escena con RtsGame
├─ Assets/
│  ├─ Data/gamedata.json           # Facciones, equipo, tecnologías, edificios, unidades (textos {en,es})
│  ├─ Data/strings-en.json · strings-es.json  # 300 claves de UI, avisos, ayuda y tooltips
│  ├─ Data/mission_termopilas.json · mission_persas.json · mission_egipcios.json
│  ├─ Sprites/…                    # BMP generados + carpetas heredadas sin integrar
│  ├─ font/ · Icon/
│  └─ tools/generate_assets.py     # Genera misiones, mapa, sprites, nodos hunt y assets
└─ Game/
   ├─ RtsGame.cs                   # Director único: input con modificadores, ticks, eventos, cámara, HUD, perfil
   ├─ Core/SimHash.cs              # Hash FNV-1a del estado (determinismo)
   ├─ Localization/                # Loc (EN/ES, fallback), LocalizedText
   ├─ Persistence/ProfileStore.cs  # Perfil JSON (opciones/progreso)
   ├─ Data/                        # Definitions POCOs + GameDatabase (carga/validación)
   ├─ Sim/                         # Simulación pura determinista 30 Hz:
   │  ├─ SimTypes/SimCommands/SimEvents/SimEntities/MapGrid
   │  ├─ SimWorld*.cs              # Núcleo, comandos, movimiento, economía, combate, estados/vision
   │  ├─ UnitDesigner.cs           # Coste/tiempo variable, stock de botín, validación de loadout
   │  ├─ VisibilityGrid.cs         # Niebla por jugador (desconocido/explorado/visible)
   │  └─ StatusEffects.cs          # Estados temporales y consultas
   ├─ Ai/                          # Pathfinder A* con presupuesto, formaciones, AiDirector por oleadas
   ├─ Missions/                    # MissionCatalog + MissionRuntime (objetivos, triggers, victoria/derrota)
   └─ Presentation/                # CameraRig, ViewSync, SelectionState/Groups, HudFrame, HudController
```

## 3. Qué está implementado

### 3.1 Datos y contenido

- **Facciones:** Lacedemonios, Persas y Egipcios, con edificios construibles, centro principal,
  trabajador, clases de infantería, héroe y unidades de apoyo. Las descripciones, nombres y
  habilidades están en `gamedata.json` en inglés y español; los ids de datos son estables.
- **Edificios (21):** Lacedemonios — Acrópolis, Almacén, Granja, Mina, Cuartel, Campo de tiro,
  Taller, Taller de asedio; Persas — Tachara, Cuartel persa, Redil, Refinería, Sala de trazado,
  Templo persa; Egipcios — Palacio del Faraón, Oasis, Tamiz de oro, Cuartel egipcio, Campo de tiro
  egipcio, Casa del conocimiento, Templo egipcio. Cada uno con costes, vida, huella, armadura,
  visión, plazas de trabajo, entrenamiento/investigación y validación.
- **Unidades (23):** Lacedemonios — Ilota, Psilo, Perieco, Hoplita, Leónidas, Flautista, Sanador,
  Ariete; Persas — Esclavo, Arquero persa, Lancero persa, Inmortal, Jerjes, Misterio, Acólito de
  fuego; Egipcios — Nubio, Guardia del Faraón, Arquero egipcio, Inaros, Sacerdote de Horus,
  Sacerdote de Anubis, Sacerdotisa de Bast, Pantera.
- **Equipo (10), tecnologías (5), habilidades de héroe y de apoyo, estados y triggers** descritos en
  `09-guia-de-datos.md` y en `11-enciclopedia-y-brecha.md` (donde se listan las diferencias con el
  catálogo documentado del original).
- **Misiones (3):** `mission_termopilas.json`, `mission_persas.json`, `mission_egipcios.json`;
  mapa 48×40 con 8×8 tiles por chunk, 14 árboles, 3 yacimientos de oro y 5 nodos de caza; jugadores,
  edificios/unidades iniciales, objetivos primarios/secundarios y configuración de IA.

### 3.2 Simulación (`Game/Sim`, `Game/Ai`, `Game/Missions`)

- **Tick fijo de 30 Hz**, determinista, sin dependencias de render; comandos aplicados al inicio del
  tick; eventos drenados por presentación/misiones.
- **Comandos:** mover/atacar-mover, atacar, detener, recolectar, cazar, construir, reparar,
  saquear, asignar trabajador, colocar edificio, entrenar (con `Loadout` opcional de diseñador),
  investigar, fabricar, equipar, estancia, formación, alternar arma (`ToggleWeaponCommand`),
  habilidad de héroe, habilidad de apoyo (`UseAbilityCommand`), punto de reunión, elegir habilidad
  de héroe (`ChooseHeroSkillCommand`), revivir héroe (`ReviveHeroCommand`), cancelar cola
  (`CancelQueueCommand`).
- **Economía:** madera (tala/carga/descarga), oro por mina/refinería/tamiz con plazas, alimento por
  granja/redil/oasis y caza (`hunt`), almacenamiento global con tope, mantenimiento y hambruna al
  10 %; construcción con auto-asignación; **talleres que exigen 1–2 trabajadores** (1,5× con dos);
  **reparación con coste en madera**, auto-reparación y auto-saqueo; **diseñador de unidad** con
  coste/tiempo variable y **stock limitado de botín** (`LootStock`) consumido al encolar/equipar;
  cola cancelable con reembolso de recursos y stock.
- **Combate y apoyo:** matriz de daño, armadura, estancias y formaciones, adquisición limitada por
  niebla (`VisibilityGrid`), veteranos internos no implementados aún; héroe con XP, niveles
  (umbrales 100/250/450/700), **elección de habilidades** de héroe y auras de mando, Arenga,
  revivir héroes con coste y `DefeatOnHeroDeath`; estados temporales (veneno, quemadura, ceguera,
  ralentización, rotura de armadura, buff de daño, regeneración); habilidades de apoyo: cura +
  pulso de visión, daño en área + estado, ceguera/quemadura, armadura/veneno y cura + invocación.
- **Misiones:** `MissionRuntime` evalúa objetivos `DestroyAll`, `ProtectBuilding`,
  `CollectResource`, `KillHero`, `SurviveTime`, `Escort`, `CaptureArea` (secuenciales mediante
  `Sequential`), dispara triggers (`time`, `areaEntered`, `unitKilled`, `buildingDestroyed`,
  `objectiveState`) con acciones (`spawnUnits`, `message`, `reward`, `addObjective`,
  `completeObjective`, `endMission`), otorga recompensas y decide victoria/derrota.
- **IA (`AiDirector`):** por ahora ingresos guionizados por segundo, entrenamiento en el cuartel
  configurado según composición, tope de unidades, guarnición y oleadas crecientes hacia la base
  humana; funciona para las tres facciones con sus datos. **Pendiente:** IA económica por
  trabajadores, IA militar adaptativa y dificultades.

### 3.3 Presentación, HUD y experiencia

- **Cámara 2D cenital** (`CameraRig`): paneo WASD/flechas/botón central/minimapa, zoom anclado al
  cursor, límites del mapa, arranque centrado en la sede.
- **Mundo:** `ViewSync` sincroniza sprites de terreno por chunks, unidades, edificios, nodos
  (árbol/oro/caza), cadáveres, flechas y escombros; oculta enemigos y nodos no visibles/explorados
  por niebla; volteo e inclinación/embestida procedural.
- **Niebla:** overlay en mundo y minimapa; estados desconocido/explorado/visible; adquisición,
  clic y selección de enemigos limitadas; pulsos de visión temporales.
- **HUD:** barra superior (oro/madera/alimento con tasas, población, tiempo, oleada, botones Pausa/
  Velocidad/Idioma/Ayuda/Depurar/Misiones/Salir), objetivos con progreso/recompensas,
  notificaciones clicables con salto de cámara, minimapa con nodos/unidades/edificios/pings/
  marcadores de objetivo/puntos de ociosos, barra de grupos clicable, panel de selección con
  estadísticas/equipo/colas cancelables, tarjeta de comandos contextual (construcción, órdenes,
  estancias/formaciones, arma, habilidad de héroe/apoyo, entrenar, investigar/fabricar, diseñador,
  elección de habilidad de héroe, revivir héroe), tooltips, ayuda F1, depuración F3, pausa,
  menú de misiones (`M`), menú de pausa (`Esc`), fin de misión.
- **Feedback:** marcadores de órdenes en mundo, pistas contextuales de cursor, pings de minimapa,
  barras de vida con Alt para todo lo visible, notificaciones posicionadas.
- **Bilingüe:** `Loc` con inglés por defecto y español; botón `ES`/`EN`, tecla `L`, variable
  `ALIS_RTS_LANG`; eventos guardan clave + argumentos y resuelven al leerse; 300 claves de UI y
  todos los textos de datos/misión en ambos idiomas. `LocTests` exige mismas claves y sin huecos.
- **Perfil:** `ProfileStore` guarda idioma, última misión, misiones completadas y volúmenes
  (música/SFX/silencio) en JSON de usuario; se actualiza al cambiar idioma/misión o ganar.

## 4. Pruebas y verificación

- **170/170** pruebas xUnit del sample en `net8.0` y `net10.0`:
  datos (12), localización (8), pathfinding (10), formaciones (8), IA (1), determinismo (3),
  diseñador (7), gestión (4), niebla (5), habilidades de héroe (3), apoyo/estados (5), revivir
  héroe (3), grupos de selección (4), triggers/misiones (5), catálogo de misiones (2), cola/
  feedback (3), perfil (3), economía (15), combate (24), cámara (10), UI (35) — total 170.
- **50 pruebas filtradas de motor** en `net8.0`: `KeyEventInfo`/`KeyModifiers`, `PointerState`,
  refresco de puntero, modificadores, overlay y orden/recorte de sprites.
- **Capturas reales:** `ALIS_RTS_SHOT` + `ALIS_RTS_DEMO` en `termopilas`, `persia` y `egipto`
  (inglés y español), revisadas sin excepciones; `OpenGL error 0x502` inicial es un aviso conocido
  del entorno macOS.
- Comandos rápidos: ver `README.md` de `src/` y `07-plan-de-pruebas.md`.

## 5. Limitaciones conocidas hoy

El listado exhaustivo de brecha frente al original está en
[`11-enciclopedia-y-brecha.md`](11-enciclopedia-y-brecha.md). Resumen de lo que **no** existe aún:

- **Campañas largas:** sólo 3 misiones sobre el mismo mapa; el original documenta 26 posiciones
  (9 Esparta, 8 Persia, 9 Egipto), de las que 13 tienen título identificado. Faltan mapas propios,
  escaramuza configurable, dificultad y desbloqueo persistente de campaña.
- **Guardado/carga de partida** (`F5-01`): sólo hay perfil de opciones/progreso.
- **Pantallas completas:** menú principal, carga, opciones completas, créditos, resultados.
- **Catálogo fiel de facciones:** faltan edificios documentados (Oráculo, Gimnasio, Forja, Arena,
  Puerto, Establos; Armería, Hornos, Stud, Corral, Choza del sanador, Salón ritual, Altar/Santuario,
  Casa de guerra, Ballesta; Almacenes egipcios, Casa de armas, Cobertizo, Campamento de asalto,
  Taller de asedio, Astillero, Obelisco), mejoras de edificios (Acrópolis→Palacio, Casa del Faraón→
  Palacio, Altar→Santuario…) y reasignación de apoyos/renombrado de clases (ver doc 11).
- **Máquinas con tripulación y captura, monturas/animales, armas estacionarias, murallas/puertas/
  trampas, escalas y naval** no están implementados; el ariete es una unidad autónoma.
- **Héroes:** nivel máximo actual 5 (original documenta 6) y veteranos de 3 niveles no existen;
  faltan más habilidades por nivel; Inaros es un héroe egipcio propio no confirmado en el original.
- **Economía/logística:** plazas de granja/tamiz a corregir (2→3, 3→4), almacenes por raza,
  transporte/venta de botín (mitad de valor, individual o lotes de 5), armas de dos manos.
- **IA:** sin economía de trabajadores ni IA militar adaptativa/dificultades; ingresos guionizados.
- **Audio, animaciones por frames, retratos/iconos, clima/viento/fuego propagado** no existen.
- **Pulido y release:** sin guardado, rendimiento/optimizaciones F4-92/93/F5-04, gestión de
  texturas, empaquetado, accesibilidad/remap completo ni multijugador/editor/mods (F6).
