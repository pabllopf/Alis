# 02 — Estado actual del proyecto

> Fecha de corte: **2026-12-20** (última actualización: gestión fiel, niebla de guerra, habilidades de héroe, estados y apoyo; textos bilingües EN/ES, código en inglés). Este documento describe lo que existe *hoy* en el repositorio,
> no lo que se planea. Lo planificado está en `06-hoja-de-ruta.md`.

## 1. Instantánea

| Aspecto | Estado |
|---|---|
| Ruta del sample | `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/` |
| Proyecto de juego | `src/Alis.Sample.Ancient.Wars.Sparta.csproj` (`net8.0;net10.0`, salida Exe) |
| Proyecto de pruebas | `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj` (`net8.0;net10.0`, xUnit) |
| Espacios de nombres | `Alis.Sample.Ancient.Wars.Sparta` (juego) y `Alis.Sample.Ancient.Wars.Sparta.Test.*` (pruebas) |
| Nombre visible del juego | «Alis: Guerras del Egeo» (`Program.cs`) |
| Compilación Debug | ✅ 0 errores en `net8.0` y `net10.0` |
| Pruebas del sample | ✅ **170/170** en `net8.0` y `net10.0` (datos, simulación, presentación, localización, niebla, gestión, habilidades, estados, triggers, facciones, misiones y perfil) |
| Ejecución real | ✅ Ventana 1280×720, partida jugable de principio a fin (capturas verificadas) |
| Documentación | `src/README.md` + esta carpeta `src/docs/` (en español) |
| Misiones jugables | Thermopylae (Lacedemonios), Persia (Persas) y Egipto (Egipcios); catálogo `MissionCatalog`, menú `M` y `ALIS_RTS_MISSION=termopilas\|persia\|egipto`. |
| Perfil | `ProfileStore` JSON en datos de usuario (`ALIS_RTS_PROFILE`): idioma, última misión, completadas y volúmenes. |
| Idiomas del juego | Inglés (por defecto) y español: botón `ES`/`EN` en la barra superior, tecla `L`, variable `ALIS_RTS_LANG=en|es`. El código, los identificadores y los comentarios están en inglés. |
| Assets de arte usados | 56 BMP originales generados por `tools/generate_assets.py` (30 chunks de terreno, 10 edificios, 10 unidades, 6 props) |
| Assets extra presentes sin integrar | Carpetas ajenas al juego actual en `Assets/Sprites/` (UI, Enemys, Town, Dungeons, Items, NPCs, Pets, Places, Players, Projectiles, Company, Lights) y `Assets/Sounds/` (Effect, Extra, MainMenu, PauseMenu). No las referencia el código ni los datos; se dejan intactas. |

### Nota sobre el renombrado

El sample se llamó antes `alis.sample.rts` / `Alis.Sample.Rts` en la raíz de `samples/`. Se movió
a `alis.sample.ancient.wars.sparta/src` con el nombre `Alis.Sample.Ancient.Wars.Sparta` y sus
pruebas a `test/`. El renombrado actualizó espacios de nombres pero dejó varios `using` de los
archivos de prueba sin actualizar; se restauraron para volver a **117/117 en verde**
(ver `10-registro-de-progreso.md`). El proyecto de pruebas está en `alis.slnx` (línea de
`Alis.Sample.Ancient.Wars.Sparta.Test.csproj`).

## 2. Estructura de carpetas

```text
2_Application/Alis/samples/alis.sample.ancient.wars.sparta/
├─ src/
│  ├─ Alis.Sample.Ancient.Wars.Sparta.csproj
│  ├─ Program.cs                    # Compone ajustes + escena "Batalla" con RtsGame
│  ├─ README.md                     # Guía de juego, arquitectura y uso
│  ├─ docs/                         # ← este plan vivo (+ original_game/ con el manual PDF)
│  ├─ tools/generate_assets.py      # Genera misión, mapa y todos los BMP del juego
│  ├─ Assets/
│  │  ├─ Data/gamedata.json         # Facciones, equipo, tecnologías, edificios, unidades (textos {en, es})
│  │  ├─ Data/strings-en.json · strings-es.json   # Tablas de textos de UI, avisos y ayuda (238 claves)
│  │  ├─ Data/mission_termopilas.json
│  │  ├─ Sprites/{terrain,units,buildings,props}/   # 56 BMP usados
│  │  ├─ Sprites/{UI,Enemys,Town,…}/                 # sin integrar
│  │  ├─ Sounds/…                                    # sin integrar
│  │  ├─ font/mono.bmp · Icon/app.ico
│  ├─ Game/
│  │  ├─ RtsGame.cs                 # Único componente guionado (input, ticks, eventos, cámara, HUD)
│  │  ├─ Core/SimHash.cs            # Hash FNV-1a del estado de simulación
│  │  ├─ Localization/Loc.cs · LocalizedText.cs   # Inglés/español: tablas, cambio de idioma, texto bilingüe
│  │  ├─ Sim/VisibilityGrid.cs · StatusEffects.cs · UnitDesigner.cs # Niebla por jugador, estados, diseñador/costes/stock
│  │  ├─ Presentation/SelectionGroups.cs # Grupos Ctrl+1-9
│  │  ├─ Data/Definitions.cs · GameDatabase.cs
│  │  ├─ Sim/                       # Simulación C# pura
│  │  │  ├─ SimTypes.cs · SimEntities.cs · SimCommands.cs · SimEvents.cs
│  │  │  ├─ MapGrid.cs              # Rejilla, ocupación, validación de huella, búsquedas de celda
│  │  │  ├─ SimWorld.cs             # Núcleo: setup, tick, recursos, daño
│  │  │  ├─ SimWorld.Commands.cs    # Aplicación de comandos y spawns
│  │  │  ├─ SimWorld.Movement.cs    # Peticiones de ruta, waypoints, separación, llegada
│  │  │  ├─ SimWorld.Economy.cs     # Tala, construcción, granjas/minas, colas, botín, hambruna
│  │  │  └─ SimWorld.Combat.cs      # Objetivos, estancias, ataques, XP, muerte, escombros
│  │  ├─ Ai/Pathfinder.cs · FormationLayouts.cs · AiDirector.cs
│  │  ├─ Missions/MissionRuntime.cs # Objetivos, recompensas, victoria/derrota
│  │  └─ Presentation/
│  │     ├─ CameraRig.cs            # Paneo, zoom anclado, límites, mapeo pantalla↔simulación
│  │     ├─ ViewSync.cs             # Vistas ECS: terreno por chunks, unidades, edificios, props…
│  │     ├─ SelectionState.cs · HudFrame.cs
│  │     └─ HudController.cs        # HUD inmediato: barras, minimapa, paneles, regiones, tooltips
└─ test/
   ├─ Alis.Sample.Ancient.Wars.Sparta.Test.csproj
   ├─ Localization/LocTests.cs       # 8 pruebas: claves EN=ES, cambio de idioma, fallback, datos y misión bilingües
   ├─ Sim/UnitDesignerTests.cs · FogOfWarTests.cs · HeroSkillTests.cs · SupportAbilityTests.cs · ReviveHeroTests.cs · ManagementTests.cs
   ├─ Presentation/SelectionGroupsTests.cs
   ├─ Sim/EconomyTests.cs · CombatTests.cs  # gestión fiel, apoyo, estados, armas y reparación
   ├─ Data/GameDataTests.cs          # 12 pruebas: base, misión, validaciones
   ├─ Ai/PathfinderTests.cs          # 10 pruebas: A*, esquinas, snapping, presupuesto
   ├─ Ai/FormationTests.cs           # 8 pruebas: línea, columna, libre, envoltura
   ├─ Ai/AiDirectorTests.cs          # 1 prueba: misión real headless con IA
   ├─ Sim/TestWorld.cs               # Ayudante de mundos de prueba
   ├─ Sim/EconomyTests.cs            # 15 pruebas: tala, granja, mina, plazas, obra, colas, héroe, taller, botín…
   ├─ Sim/CombatTests.cs             # 23 pruebas: daño, estancias, rango, héroe, aura, asedio, victoria/derrota
   ├─ Sim/DeterminismTests.cs        # 3 pruebas: replay 3000 ticks con IA, hashes distintos, RNG
   ├─ Presentation/CameraRigTests.cs # 10 pruebas: coordenadas, límites, zoom, resize
   └─ Ui/UiBatchTests.cs             # 35 pruebas: UiBatch, BitmapFont y generación de vértices
```

## 3. Qué está implementado (por área)

### 3.1 Motor — Fase 0 (fuera del sample)

| Capacidad | Archivos | Pruebas |
|---|---|---|
| `PointerState` en `Context.Pointer` (x/y normalizados, deltas, flancos de 3 botones, rueda, viewport) actualizado cada fotograma desde la plataforma. | `2_Application/Alis/src/Core/Ecs/Systems/Input/PointerState.cs`, `Graphic/GraphicManager.cs`, `Scope/Context.cs` | `2_Application/Alis/test/.../Input/PointerStateTests.cs`, `.../Graphic/GraphicManagerPointerTests.cs` |
| Ratón en macOS a coordenadas de ventana (origen arriba-izquierda), arrastres y botón central; sin `Console.WriteLine` de depuración. | `4_Operation/Graphic/src/Platforms/Osx/MacNativePlatform.cs` | (la suite del proyecto Graphic no arranca en este entorno por un `StartupHook` previo; compila sin errores) |
| Overlay UI inmediato: `UiBatch`, `BitmapFont` (atlas 1-bit embebido, 115 glifos con acentos y `¿¡`), `UiRenderer` (GL 3.3, sólidos + texto), `Context.Ui`. | `4_Operation/Graphic/src/Ui/{UiBatch,BitmapFont,BitmapFontData,UiRenderer}.cs`, `Image.FromRgba`, `GraphicManager.RenderUiOverlay` | `test/Ui/UiBatchTests.cs` (dentro del proyecto de pruebas del sample) |
| Orden de sprites por `Sprite.Depth` estable. | `GraphicManager.RenderSprites` / `SortSpritesByDepth` | `GraphicManagerOverlaySupportTests` |
| Culling de sprites con el semiextenso real de la cámara (antes descartaba la mitad exterior). | `2_Application/Alis/src/Core/Ecs/Components/Render/Sprite.cs` | `SpriteCoverageTest` / `SpriteEnhancedCoverageTests` actualizados |
| Captura de fotograma a BMP (`CaptureFramePath`, `ExitAfterCapture`, `WriteBmp`). | `GraphicManager.cs` | `GraphicManagerOverlaySupportTests` |
| Teclas sondeadas extra: dígitos, flechas, F1–F4, Tab, `+`/`-`. | `GraphicManager.allKeys` | — |

### 3.2 Datos y reglas (`Assets/Data/*.json`)

| Catálogo | Contenido actual |
|---|---|
| Facciones (2) | `lacedemonios` (jugable), `persas` (enemiga) |
| Equipo (10) | Armas: `punos` (oculta), `lanza_corta`, `espada`, `lanza`, `arco`, `hacha` (requiere `forja_hachas`), `arco_largo` (requiere `arco_largo`), `ariete` (oculta). Escudos: `pelte`, `aspis`. Campos: daño, tipo (slash/pierce/blunt), alcance, cooldown, `vsBuilding`, `ranged`, `armorBonus`, `initial`, `hidden`, `tech`, costes y tiempo de fabricación. |
| Tecnologías (5) | `forja_hachas` (desbloquea hacha), `arco_largo` (desbloquea arco largo), `coraza_bronce` (+8 % armadura), `logistica` (+15 % recolección), `disciplina` (+10 % daño) |
| Edificios (10) | Lacedemonios: `acropolis` (4×4, inicial, entrena ilota/Leónidas/flautista, dropoff, +200 almacenamiento, +25 pob.), `almacen` (2×2, +150, dropoff), `granja` (2×2, 2 plazas, +0,95 alim/s por trabajador), `mina` (1×1 sobre oro, 3 plazas, +0,55 oro/s), `cuartel` (3×3, entrena psilo/perieco/hoplita melee), `campo_de_tiro` (3×3, mismas clases con arco), `taller` (3×3, investiga y fabrica), `taller_de_asedio` (3×3, ariete). Persas: `tachara` (4×4, inicial), `cuartel_persa` (3×3, entrena arquero/lancero/inmortal). |
| Unidades (10) | Lacedemonios: `ilota` (trabajador), `psilo` (ligera), `perieco` (media), `hoplita` (pesada), `leonidas` (héroe, única, Arenga), `flautista` (apoyo, aura +20 % en 5,5), `ariete` (asedio). Persas: `arquero_persa`, `lancero_persa`, `inmortal`. Campos: costes, tiempo, vida, velocidad, armadura, clase de armadura, visión, población, mantenimiento, carga/recolección/construcción, loadout por defecto, aura, datos de héroe/habilidad, sprite. |
| Misión (1) | `mission_termopilas.json` — «La Garganta de las Termópilas»: mapa 48×40 (chunks 8×8), 14 árboles, 3 yacimientos de oro, 2 jugadores, 3 edificios iniciales, 13 unidades iniciales, 3 objetivos: destruir el Tachara (principal), recaudar 250 de oro (secundario, +120 alimento/+60 madera), no perder la Acrópolis (principal); IA persa con ingreso guionizado, composición y oleadas (75 s la primera, luego cada 55 s, tamaño 4 + 2·n, guarnición 3, máx. 26 unidades). |

Validación: `GameDatabase.Validate()` (ids duplicados, referencias de facción/equipo/tecnología,
rangos, costes, textos `en`/`es` presentes…) y `ValidateMission()` (mapa, nodos, jugadores,
 edificios/unidades iniciales, objetivos con texto bilingüe, configuración de IA). Los mensajes de
validación son en inglés (son para desarrolladores).

### 3.3 Simulación (`Game/Sim`, `Game/Ai`, `Game/Missions`)

- **Tick fijo de 30 Hz**; `SimWorld.Step()` ejecuta: comandos → pathfinding con presupuesto
  (24 peticiones/tick, A* 8 direcciones sin cortar esquinas, hasta 3000 expansiones) → movimiento
  (waypoints, llegada, separación suave ≤0,03 casillas/unidad/tick) → IA → economía → combate →
  limpieza de muertos/nodos/cadáveres → mantenimiento y hambruna → misión.
- **Comandos (16):** `Move`, `AttackMove` (vía `MoveCommand`), `Attack`, `Stop`, `Gather`, `Build`,
  `Salvage`, `AssignWorker`, `PlaceBuilding`, `TrainUnit`, `Research`, `Craft`, `Equip`, `Stance`,
  `Formation`, `HeroAbility`, `Rally`.
- **Eventos:** `UnitSpawned`, `UnitDied`, `BuildingPlaced`, `BuildingCompleted`, `BuildingDestroyed`,
  `Attack` (con `Ranged`, `Damage`, `Killed`…), `CorpseSpawned`, `CorpseRemoved`,
  `EquipmentUnlocked`, `TechResearched`, `Alert` (guarda **clave + argumentos**; el texto se resuelve
  en el idioma activo al leerse), `Wave`, `Objective`, `MissionEnded` (clave de motivo).
- **Economía:** tala → carga (10) → descarga en dropoff más cercano → retorno; granjas/minas
  producen con trabajadores presentes (`State == Working`); construcción por progreso con
  trabajadores (auto-asignación del más cercano al colocar); colas de 5 por edificio; botín: los
  cadáveres de unidades militares conservan su loadout y un ilota lo recupera en 1,5 s
  (desbloquea equipo no disponible); auto-saqueo opcional; mantenimiento por unidad; hambruna tras
  6 s sin alimento con daño del 2 % de vida máx./s hasta el 10 %.
- **Equipo:** el arma primaria por defecto depende del edificio (melee) o es el mejor arco
  disponible (rango); el arco primario quita el escudo y lo bloquea; arma secundaria intercambiable
  y usada por alcance en combate; investigación → fabricación única → disponibilidad global;
  `Equip` cambia ranuras de unidades seleccionadas.
- **Combate:** estancias (Agresiva persigue sin límite; Defensiva con leash de 6 casillas desde su
  ancla; Mantener no persigue; Pasiva solo responde), adquisición automática cada ~0,2 s en visión,
  matriz de daño, armadura (base + escudo + tecnología, tope 75 %), aura del flautista (1,2), buff
  temporal de Arenga (1,3; radio 6; 10 s; recarga 45 s), héroe con XP (0,6 × daño + 25 por muerte,
  umbrales 100/250/450/700 → +30 vida máx. y +10 % daño por nivel), ariete ×3,5 contra edificios,
  muerte con cadáver y alertas.
- **IA (`AiDirector`):** ingresos por segundo (`gold 1,6`, `food 3,2`, `wood 0,5`), entrena en el
  cuartel persa según composición y tope de unidades, oleadas hacia la Acrópolis con formación en
  línea y atacar-mover; anuncio por alerta y `WaveEvent`.
- **Misión:** evalúa `DestroyAll`, `CollectResource` (con progreso), `ProtectBuilding`; otorga
  recompensas; decide victoria/derrota.

### 3.4 Presentación 2D (`Game/Presentation`, `Game/RtsGame.cs`)

- **Cámara (`CameraRig`):** 1 tile = 1 unidad; `32 × zoom` px lógicos por tile; zoom
  `[0,6 … 2,6]` (por defecto 1,25; arranque de misión a 1,6 sobre la Acrópolis); zoom anclado al
  cursor; paneo por WASD/flechas, arrastre con botón central y minimapa; límites del mapa;
  `Camera.Resolution = viewport / zoom`.
- **Vistas (`ViewSync`):** chunks de terreno 8×8 (30 sprites, `Depth = -100000+`), nodos (árbol/oro),
  cadáveres, unidades (sprite de `UnitDef.Sprite`, volteo por orientación, balanceo al caminar y
  embestida al atacar), edificios (sprite de obra `p_obra.bmp` escalado a la huella mientras se
  construyen; sprite final `b_<id>.bmp` al completarse), escombros al destruir, flechas en vuelo
  (0,08–0,45 s). Diferenciación por estado contra el mundo (no por eventos salvo proyectiles y
  escombros).
- **HUD (`HudController` sobre `UiBatch`, textos vía `Loc.T`):** barra superior (oro/madera/alimento con tasas
  estimadas, población, tiempo, cuenta atrás de oleada, botones Pausa/Velocidad/Depurar/Ayuda/Salir),
  panel de objetivos con recompensas, notificaciones apiladas con expiración, minimapa interactivo
  (terreno por tiradas, nodos, edificios, unidades, rectángulo de cámara), panel de selección
  (unidades propias, inspección de enemigos, edificios con progreso/cola/trabajadores/descripción,
  filas de equipo con `<` `>`), tarjeta de comandos (paleta de construcción para trabajadores,
  órdenes militares con estancias/formaciones/atacar-mover/alto/Arenga/auto-saqueo, entrenar en
  edificios, investigar y fabricar en el taller), overlays de mundo (barras de vida, obra,
  selección, caja de selección, fantasma de construcción con validez, aviso de atacar-mover),
  tooltips, ayuda (F1), depuración (F3), pausa y pantalla final con botón de reinicio.
- **Entrada (`RtsGame`):** clic/arrastre/doble clic, clic derecho contextual (mover, atacar, talar,
  construir, asignar trabajador, saquear, punto de reunión), teclas Q/E/R/F estancias, Z/X/C
  formaciones, A atacar-mover, S alto, H mantener, Espacio/P pausa, T velocidad, L idioma, F1/F3, Esc, Intro.
  Teclas en cola desde `OnPressKey` y consumo en `OnUpdate`; puntero desde `Context.Pointer`.
- **Automatización:** `ALIS_RTS_DEMO=1` (guion de demo con velocidad 4×), `ALIS_RTS_SHOT=<ruta.bmp>`
  y `ALIS_RTS_SHOT_FRAME=<n>`.

## 4. Brechas frente al juego completo (resumen)

Todo esto está detallado con casillas en `06-hoja-de-ruta.md`:

1. **Fidelidad de gestión:** diseñador de unidad visual con coste variable y stock limitado de
   armas de botín; trabajadores necesarios para investigar/fabricar; reparar; cazar; almacenes
   separados por raza; mejoras de edificio; límites de trabajadores por edificio variables por
   raza.
2. **Dos facciones jugables más:** Persas con su economía real de esclavos y edificios; Egipcios
   completos (datos, sprites, mecánicas de sus sacerdotes y edificios).
3. **Sistemas del original aún ausentes:** niebla de guerra 2D, habilidades de héroe (elegir 1 de 3
   por nivel) y revivir héroes, unidades de apoyo adicionales y sus habilidades (cegar, quemar,
   envenenar, debilitar armadura, curar, invocar), armas estacionarias, máquinas de asedio con
   tripulación y captura, animales de montura, armas de asedio contra muros (escalas, torres),
   murallas/puertas/trampas, barcos y combate naval con embarque y abordaje.
4. **Contenido:** más misiones y 3 campañas con selección, desbloqueo y progreso persistente;
   escaramuza configurable; más mapas.
5. **IA:** economía completa con trabajadores y construcción para la IA; gestión de dificultad;
   scripting de oleadas/triggers por misión; IA aliada.
6. **HUD y UX:** retrato de unidad, grupos Ctrl+1–9 y barra de grupos, Alt para ver vidas, pantallas
   de menú principal/carga/opciones/resultados, árbol de tecnologías visual, feedback de órdenes
   (marcadores de destino/ataque), cursores contextuales, rebinding de teclas.
7. **Audio, guardado y pulido:** todo Fase 5 (ver hoja de ruta).
8. **Textos:** la UI y los avisos ya son bilingües (EN/ES); falta el selector de idioma en una
   pantalla de opciones persistente (F5-02).
9. **Motor (mejoras opcionales):** atlas de sprites/subrects y `tint` para equipos/bando y
   animaciones más eficientes; animaciones por frames reales; partículas 2D ligeras; `Tilemap`
   nativo si el rendimiento de chunks lo pide; corregir el `StartupHook` del proyecto Graphic Test.

## 5. Limitaciones conocidas hoy

- Una sola misión y una sola facción jugable; Persas sin economía de trabajadores.
- Sin audio, sin guardado, sin opciones persistentes, sin menú principal.
- Sprites estáticos (sin animación por frames); arte procedural 2D sencillo.
- Silencios/errores conocidos: en macOS se registra una vez `OpenGL error 0x502` al arrancar (sin
  efecto visible); el bucle nativo procesa un evento por frame (comportamiento previo del motor);
  el culling de sprites es conservador; `Release` del combinado `Alis` requiere
  `-p:AllowUnsafeBlocks=true` por `WindowsPlayer.cs`.
- Sin modificadores de teclado (Shift/Ctrl) en los eventos de teclado del motor: la selección
  aditiva y los grupos Ctrl+1–9 necesitarán ampliar `KeyEventInfo` o consultar el estado de
  modificadores en la plataforma (tarea F4 de motor).

## 6. Verificación rápida

```bash
# Compilar y probar
dotnet build 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0
dotnet test  2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0

# Ejecutar
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0

# Captura automática de la batalla del desfiladero (demostración)
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/termopilas.bmp ALIS_RTS_SHOT_FRAME=232 \
  dotnet bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll
```
