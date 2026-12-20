# 08 — Decisiones, riesgos y preguntas abiertas

## 1. Decisiones tomadas (registro breve de arquitectura / diseño)

| Id | Decisión | Motivo | Consecuencias |
|---|---|---|---|
| **D-01** | **Simulación en C# puro con tick fijo de 30 Hz**, separada del ECS y de OpenGL; el ECS solo pinta vistas. | Determinismo, pruebas headless rápidas, guardado y futuro multijugador. Evita el coste del ciclo de vida del ECS por cientos de unidades. | Hay que mantener a mano la sincronización de vistas (`ViewSync`) y reinventar tilemap/pathfinding/niebla en el sample. |
| **D-02** | **2D cenital ortográfico en rejilla** (no isométrico, no 3D). | El motor dibuja quads alineados a ejes y ordena por `Depth`; el arte y la selección son simples; encaja con el objetivo de ejemplo del motor. | Se pierde el “aspecto” 3D del original; el isométrico queda como opción estética futura (obligaría a rehacer arte y picking). |
| **D-03** | **1 tile = 1 unidad de simulación = 32 px de arte**; Y de simulación hacia abajo y Y del motor invertida. | Coincide con la rejilla de pathfinding y con el arte pixel-art de 32 px; simplifica todas las conversiones. | El render del motor escala `32·zoom` px lógicos por tile (`Camera.Resolution = viewport/zoom`). Documentado en `05`. |
| **D-04** | **Datos en JSON embebido, validados al cargar** (`gamedata.json`, misión) y generados/versionados en el repo. | Añadir contenido sin tocar sistemas; los tests detectan datos rotos; compilar sigue siendo autocontenido. | El binario lleva los datos; para mods habría que externalizarlos (Fase 6). |
| **D-05** | **HUD con overlay propio (`UiBatch` + `BitmapFont`)**, sin integrar ImGui. | Ligero, multiplataforma, testeable sin GL, sin dependencias nativas extra; el motor gana una capacidad reutilizable. | Hay que construir a mano cada pantalla (retratos, iconos, menús) y no hay widgets estándar. |
| **D-06** | **Equipo: investigar + fabricar una vez → disponible global, más stock limitado de botín** (`LootStock`). El botín se consume al diseñar/equipar y abarata la unidad; si se agota se usa la pieza investigada pagando recargo. | Recoge la mecánica del original (stock verde/rojo y fallback investigado) sin perder la progresión de tecnología/fabricación. | El coste/tiempo variable y el stock ya están probados (F4-01/02/03). Queda pendiente la venta de botín a mitad de valor y armas de dos manos (ver `11`). |
| **D-07** | **Assets extra presentes en `src/Assets/Sprites` (UI, Town, Enemys, Dungeons…) y `src/Assets/Sounds` no se integran ni se borran** por ahora. | No se conoce su origen/licencia; el juego actual no los referencia. | Antes de Fase 4 hay que decidir reutilizarlos o retirarlos (tarea F4-83); mientras tanto aumentan el tamaño de `assets.pack`. |
| **D-08** | **Contenido original**: nombres históricos genéricos y textos propios; la referencia solo aporta mecánicas. El sample se llama `Ancient.Wars.Sparta` por la referencia de estudio, pero el juego visible es «Alis: Guerras del Egeo». | Evitar copiar material protegido del juego de 2006 y dejar claro el propósito de ejemplo. | Si el proyecto se publica, revisar el nombre del sample y no usar la marca “Ancient Wars: Sparta” en la ventana/ejecutable. |
| **D-09** | **Pruebas en proyecto hermano (`test/`)** con xUnit, excluidas de la compilación del juego vía `Compile Remove`. | Mantiene el ejecutable limpio y sigue la convención del repositorio. | Hay que recordar actualizar el `.csproj` si se mueven carpetas. |
| **D-10** | **Sin física del motor para unidades** (colisión por rejilla + separación suave; daño instantáneo con proyectil visual). | Determinismo y rendimiento; en 2D no aporta nada usar el motor de física. | No hay empujes realistas ni proyectiles que fallen; el equilibrio se controla con reglas. |
| **D-11** | **Un único componente guionado (`RtsGame`)** que posee `Context` y orquesta input, simulación, vistas y HUD. | Evita el despacho de eventos del ECS a cientos de entidades y centraliza el orden del frame. | `RtsGame` es grande; conviene mantener las clases de `Presentation/` y `Sim/` bien separadas. |
| **D-12** | **El renombrado del sample** (`alis.sample.rts` → `alis.sample.ancient.wars.sparta/src`, `Alis.Sample.Ancient.Wars.Sparta`) lo hizo el usuario; las pruebas se repararon restaurando `using` perdidos. | Mantener el proyecto ordenado por nombre de referencia. | Rutas y espacios de nombres nuevos; este plan y el README usan ya las rutas nuevas. |
| **D-13** | **Juego bilingüe inglés/español y código en inglés.** Inglés por defecto y de reserva; cambio en caliente (botón `ES`/`EN`, tecla `L`, `ALIS_RTS_LANG`). UI en `strings-en.json`/`strings-es.json`; datos y misión con `LocalizedText { en, es }`; eventos con clave + argumentos. El código (identificadores, comentarios, mensajes de validación/pruebas) está en inglés; la documentación en español. | El español es el idioma del usuario y el inglés el estándar del repositorio/motor; permite traducir sin duplicar lógica y probar ambas lenguas. | Todo texto nuevo debe añadirse en ambos JSON/objetos `{ en, es }`; las pruebas `LocTests` exigen las mismas claves y ningún hueco. El selector persistente de idioma en opciones llega con F5-02. |
| **D-14** | **La Enciclopedia documental es la referencia principal de fidelidad.** Se guarda en `original_game/Ancient_Wars_Sparta_Enciclopedia_Documental.pdf`; se usa para confirmar mecánicas, catálogos, controles, campañas (26 posiciones/13 títulos) y límites de evidencia (`ND`). No se copian textos, imágenes, voces ni música del original; el juego sigue siendo 2D y de contenido propio. | Unificar criterio frente a manual/Wikipedia y evitar inventar datos no documentados. | Las tareas de `06-hoja-de-ruta.md` y la brecha de `11-enciclopedia-y-brecha.md` se ajustan a esta fuente; todo lo `ND` se decide como valor propio y se documenta. |
| **D-15** | **Inaros como héroe egipcio jugable es contenido propio**, no una fidelidad documentada. La enciclopedia sólo confirma a Leónidas y Jerjes como héroes jugables; Pausanias, Demarato, Mardonio, Inaros y Megabizo aparecen como personajes narrativos. | Dar a Egipto una figura heroica jugable en 2D manteniendo honestidad sobre la evidencia. | En documentación y datos se etiqueta como añadido propio; no se añaden más héroes «documentados» sin evidencia (si se desea Mardonio/Demarato, marcarlos como contenido original opcional). |
| **D-17** | **Interfaz clonada del original con arte propio.** Se reproduce la disposición, marcos, paleta, botones, retratos, minimapa circular, rejilla de órdenes y flujo de pantallas del atlas de la Enciclopedia (pp. 49–65, 90–96), generando fondos, iconos, retratos, emblema y anillo de minimapa con `tools/generate_ui_assets.py`. No se copian píxeles, textos ni música del original. | El usuario pidió mantener la esencia visual original; el arte procedural propio evita problemas de licencia y encaja con el motor 2D. | Todo cambio de UI debe respetar `UiTheme`/`UiAssets` y documentarse en `12-interfaz-original.md`; las capturas se validan con `ALIS_RTS_SCREEN`. |
| **D-16** | **Compatibilidad AOT obligatoria.** El juego debe publicarse con `PublishAot` (sin reflexión dinámica ni serializadores reflexivos) y mantener los analizadores ALIS (`ALIS001`–`ALIS010`) y el analizador AOT de .NET en cero errores. Datos, misiones, strings y perfil usan `JsonDocument`/`Utf8JsonWriter`; recursos vía `assets.pack`/`AssetRegistry`. | El repositorio y los samples se distribuyen con `PublishAot` e `IlcDisableReflection`; `ALIS007` y errores `IL` rompen la compilación AOT o el arranque nativo. | Todo código nuevo de entrada/salida debe evitar `JsonSerializer` reflexivo y APIs de reflexión; el `.csproj` del juego activa `RunAnalyzersDuringBuild=true` y `EnableAotAnalyzer=true`; cada release debe probar `dotnet publish -c Release -r <rid>` y arrancar el binario nativo. |

## 2. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| **Alcance enorme** (el original tiene 26 misiones, 3 facciones completas, naval, multijugador). | Alta | Alto | Fases con v1.0 acotada; campañas cortas primero; backlog priorizado; nada de multijugador antes de 1.0. |
| **Rendimiento con cientos de unidades** (O(n²) en separación/adquisición, aura O(n) por golpe, sin batched sprites). | Media | Alto | Hash espacial y caché por tick en F4-92; presupuesto de pathfinding; presupuestos de la Fase 5; medir temprano con escenarios headless. |
| **Complejidad de sistemas grandes**: tripulaciones, monturas, naval, muros/puertas, niebla. | Media | Medio-Alto | Implementar por incrementos verticales pequeños con pruebas; `MapGrid` con capas de dominio; datos antes de UI. |
| **Deuda en el motor**: sin modificadores de teclado, sin subrect/tinte, texturas no liberadas al sustituir sprites, culling conservador, `StartupHook` roto en Graphic.Test, un `OpenGL error 0x502` al arrancar en macOS. | Media | Medio | Tareas de motor F4-90/91 explícitas; F5-05 gestión de texturas; no bloquear el juego por la suite del motor; anotar y acotar. |
| **Incompatibilidad AOT/trimming** (serialización reflexiva, recursos por `Assembly.GetManifestResource*`, genéricos creados en tiempo de ejecución). | Media | Alto | D-16: analizadores ALIS/AOT activos en el proyecto, `JsonDocument`/`Utf8JsonWriter` y `AssetRegistry`, pruebas en `net8.0`/`net10.0` y publish AOT nativo con arranque/captura antes de cada release. |
| **Pérdida de determinismo** al añadir sistemas (orden de diccionarios, aleatoriedad, tiempo real). | Baja-Media | Alto | Revisión de cada sistema nuevo; `SimHash` de replay en tests; RNG propio; nada de `DateTime`/`Random` en simulación. |
| **Estilo/arte**: arte procedural sencillo, mezcla con carpetas de sprites no originales, pocas animaciones. | Alta | Medio | Decisión F4-83; plan de arte por lotes (F4-80/81/82); guía de estilo en `05`; mantener placeholders coherentes. |
| **Audio**: poca experiencia previa con `AudioSource`; sonidos presentes sin verificar. | Media | Bajo-Medio | Spike temprano en F4-70 con WAV propio; si falla, aislar tras una interfaz `IAudio`. |
| **Equilibrio y diversión** (críticas al original: ritmo lento, brawls). | Media | Alto | Objetivos medibles en `00`/`03`; simulaciones headless de batallas y economía; telemetría en F5-03; playtests por hito. |
| **Regresiones por renombrado/movimiento de carpetas** (ya pasó con los `using` de test). | Media | Bajo | Rutas centralizadas en docs; comprobar `dotnet test` tras cada movimiento; no duplicar proyectos. |
| **Licencia/estilo de assets ajenos** (carpetas extra sin origen claro). | Media | Medio | No integrarlos hasta aclarar origen; D-07/F4-83; arte propio generado o encargado. |
| **Propiedad intelectual / marca** (nombre del sample y de la ventana). | Baja | Medio | D-08: contenido y textos propios; revisar nombres antes de publicar. |
| **Brecha de fidelidad vs alcance**: la enciclopedia documenta 3 facciones con decenas de edificios, 26 posiciones de campaña, máquinas, animales, naval, clima, audio y pantallas; muchas cifras y detalles son `ND`. | Alta | Medio | Priorización P0/P1/P2 de `11-enciclopedia-y-brecha.md`; replicar primero sistemas identitarios y marcar lo propio (D-15); no inventar datos `ND`; entregar por incrementos con pruebas. |

## 3. Preguntas abiertas (decidir antes o durante Fase 4)

1. **Estilo visual definitivo:** ¿se mantiene el cenital con arte procedural/placeholder y se
   contrata/dibuja pixel art 2D encima, o se migra a un pipeline de sprites con animación y retratos
   desde el inicio de la Fase 4?
2. **Assets extra de `src/Assets/Sprites/Town`, `UI`, `Enemys`…:** ¿son una base aprovechable
   (estilo pixel art/medieval) o se retiran del sample? (F4-83).
3. **Alcance de campañas para v1.0:** la enciclopedia documenta **26 posiciones** (9 Esparta, 8
   Persia, 9 Egipto; 13 títulos identificados). Se mantiene el plan de **3–5 misiones por facción**
   como mínimo de v1.0 y las 26 posiciones como objetivo final (F4-42/F4-45).
4. **Stock de botín:** ✅ resuelto e implementado (F4-03, D-06): stock limitado con fallback
   investigado; queda la venta a mitad de valor (individual/lotes de 5).
5. **Naval y monturas:** ¿entran en v1.0 o se posponen a 1.1? El plan las sitúa en Fase 4 (P2) con
   posibilidad de recorte.
6. **Multijugador:** confirmar que queda para post-1.0 (F6-01) y que la 1.0 es solo un jugador +
   escaramuza contra IA.
7. **Idioma:** ✅ resuelto (D-13): inglés + español, inglés por defecto, cambio en caliente; la
   persistencia del idioma entrará con las opciones de Fase 5.
8. **Nombre:** ¿se mantiene «Alis: Guerras del Egeo» como nombre visible del juego y
   `Ancient.Wars.Sparta` solo como nombre del sample/carpeta?
9. **Catálogo de nombres:** ¿se aceptan los nombres funcionales documentados del manual
   (Spartiate, Mighty Nadsez, Kara, Noble, etc.) manteniendo ids de datos estables, o se prefieren
   nombres propios alternativos? Propuesta: usar los documentados como referencia funcional y
   conservar ids internos estables; los textos visibles siguen siendo bilingües propios.
10. **Inaros y futuros héroes no confirmados:** ¿se deja sólo a Inaros como héroe egipcio propio
    (D-15) o se añaden también Mardonio/Demarato/Megabizo etiquetados como contenido original?
