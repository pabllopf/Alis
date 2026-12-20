# 08 — Decisiones, riesgos y preguntas abiertas

## 1. Decisiones tomadas (registro breve de arquitectura / diseño)

| Id | Decisión | Motivo | Consecuencias |
|---|---|---|---|
| **D-01** | **Simulación en C# puro con tick fijo de 30 Hz**, separada del ECS y de OpenGL; el ECS solo pinta vistas. | Determinismo, pruebas headless rápidas, guardado y futuro multijugador. Evita el coste del ciclo de vida del ECS por cientos de unidades. | Hay que mantener a mano la sincronización de vistas (`ViewSync`) y reinventar tilemap/pathfinding/niebla en el sample. |
| **D-02** | **2D cenital ortográfico en rejilla** (no isométrico, no 3D). | El motor dibuja quads alineados a ejes y ordena por `Depth`; el arte y la selección son simples; encaja con el objetivo de ejemplo del motor. | Se pierde el “aspecto” 3D del original; el isométrico queda como opción estética futura (obligaría a rehacer arte y picking). |
| **D-03** | **1 tile = 1 unidad de simulación = 32 px de arte**; Y de simulación hacia abajo y Y del motor invertida. | Coincide con la rejilla de pathfinding y con el arte pixel-art de 32 px; simplifica todas las conversiones. | El render del motor escala `32·zoom` px lógicos por tile (`Camera.Resolution = viewport/zoom`). Documentado en `05`. |
| **D-04** | **Datos en JSON embebido, validados al cargar** (`gamedata.json`, misión) y generados/versionados en el repo. | Añadir contenido sin tocar sistemas; los tests detectan datos rotos; compilar sigue siendo autocontenido. | El binario lleva los datos; para mods habría que externalizarlos (Fase 6). |
| **D-05** | **HUD con overlay propio (`UiBatch` + `BitmapFont`)**, sin integrar ImGui. | Ligero, multiplataforma, testeable sin GL, sin dependencias nativas extra; el motor gana una capacidad reutilizable. | Hay que construir a mano cada pantalla (retratos, iconos, menús) y no hay widgets estándar. |
| **D-06** | **Equipo: modelo actual “investigar + fabricar una vez → disponible global”**; el botín desbloquea gratis la pieza (sin stock). Objetivo del diseño: stock limitado por pieza y coste variable (Fase 4). | Entrega rápida del MVP con la mecánica esencial (investigar/fabricar/equipar) ya funcionando. | Diferencia conocida frente al original hasta F4-01/02/03. Documentado como brecha. |
| **D-07** | **Assets extra presentes en `src/Assets/Sprites` (UI, Town, Enemys, Dungeons…) y `src/Assets/Sounds` no se integran ni se borran** por ahora. | No se conoce su origen/licencia; el juego actual no los referencia. | Antes de Fase 4 hay que decidir reutilizarlos o retirarlos (tarea F4-83); mientras tanto aumentan el tamaño de `assets.pack`. |
| **D-08** | **Contenido original**: nombres históricos genéricos y textos propios; la referencia solo aporta mecánicas. El sample se llama `Ancient.Wars.Sparta` por la referencia de estudio, pero el juego visible es «Alis: Guerras del Egeo». | Evitar copiar material protegido del juego de 2006 y dejar claro el propósito de ejemplo. | Si el proyecto se publica, revisar el nombre del sample y no usar la marca “Ancient Wars: Sparta” en la ventana/ejecutable. |
| **D-09** | **Pruebas en proyecto hermano (`test/`)** con xUnit, excluidas de la compilación del juego vía `Compile Remove`. | Mantiene el ejecutable limpio y sigue la convención del repositorio. | Hay que recordar actualizar el `.csproj` si se mueven carpetas. |
| **D-10** | **Sin física del motor para unidades** (colisión por rejilla + separación suave; daño instantáneo con proyectil visual). | Determinismo y rendimiento; en 2D no aporta nada usar el motor de física. | No hay empujes realistas ni proyectiles que fallen; el equilibrio se controla con reglas. |
| **D-11** | **Un único componente guionado (`RtsGame`)** que posee `Context` y orquesta input, simulación, vistas y HUD. | Evita el despacho de eventos del ECS a cientos de entidades y centraliza el orden del frame. | `RtsGame` es grande; conviene mantener las clases de `Presentation/` y `Sim/` bien separadas. |
| **D-12** | **El renombrado del sample** (`alis.sample.rts` → `alis.sample.ancient.wars.sparta/src`, `Alis.Sample.Ancient.Wars.Sparta`) lo hizo el usuario; las pruebas se repararon restaurando `using` perdidos. | Mantener el proyecto ordenado por nombre de referencia. | Rutas y espacios de nombres nuevos; este plan y el README usan ya las rutas nuevas. |
| **D-13** | **Juego bilingüe inglés/español y código en inglés.** Inglés por defecto y de reserva; cambio en caliente (botón `ES`/`EN`, tecla `L`, `ALIS_RTS_LANG`). UI en `strings-en.json`/`strings-es.json`; datos y misión con `LocalizedText { en, es }`; eventos con clave + argumentos. El código (identificadores, comentarios, mensajes de validación/pruebas) está en inglés; la documentación en español. | El español es el idioma del usuario y el inglés el estándar del repositorio/motor; permite traducir sin duplicar lógica y probar ambas lenguas. | Todo texto nuevo debe añadirse en ambos JSON/objetos `{ en, es }`; las pruebas `LocTests` exigen las mismas claves y ningún hueco. El selector persistente de idioma en opciones llega con F5-02. |

## 2. Riesgos

| Riesgo | Probabilidad | Impacto | Mitigación |
|---|---|---|---|
| **Alcance enorme** (el original tiene 26 misiones, 3 facciones completas, naval, multijugador). | Alta | Alto | Fases con v1.0 acotada; campañas cortas primero; backlog priorizado; nada de multijugador antes de 1.0. |
| **Rendimiento con cientos de unidades** (O(n²) en separación/adquisición, aura O(n) por golpe, sin batched sprites). | Media | Alto | Hash espacial y caché por tick en F4-92; presupuesto de pathfinding; presupuestos de la Fase 5; medir temprano con escenarios headless. |
| **Complejidad de sistemas grandes**: tripulaciones, monturas, naval, muros/puertas, niebla. | Media | Medio-Alto | Implementar por incrementos verticales pequeños con pruebas; `MapGrid` con capas de dominio; datos antes de UI. |
| **Deuda en el motor**: sin modificadores de teclado, sin subrect/tinte, texturas no liberadas al sustituir sprites, culling conservador, `StartupHook` roto en Graphic.Test, un `OpenGL error 0x502` al arrancar en macOS. | Media | Medio | Tareas de motor F4-90/91 explícitas; F5-05 gestión de texturas; no bloquear el juego por la suite del motor; anotar y acotar. |
| **Pérdida de determinismo** al añadir sistemas (orden de diccionarios, aleatoriedad, tiempo real). | Baja-Media | Alto | Revisión de cada sistema nuevo; `SimHash` de replay en tests; RNG propio; nada de `DateTime`/`Random` en simulación. |
| **Estilo/arte**: arte procedural sencillo, mezcla con carpetas de sprites no originales, pocas animaciones. | Alta | Medio | Decisión F4-83; plan de arte por lotes (F4-80/81/82); guía de estilo en `05`; mantener placeholders coherentes. |
| **Audio**: poca experiencia previa con `AudioSource`; sonidos presentes sin verificar. | Media | Bajo-Medio | Spike temprano en F4-70 con WAV propio; si falla, aislar tras una interfaz `IAudio`. |
| **Equilibrio y diversión** (críticas al original: ritmo lento, brawls). | Media | Alto | Objetivos medibles en `00`/`03`; simulaciones headless de batallas y economía; telemetría en F5-03; playtests por hito. |
| **Regresiones por renombrado/movimiento de carpetas** (ya pasó con los `using` de test). | Media | Bajo | Rutas centralizadas en docs; comprobar `dotnet test` tras cada movimiento; no duplicar proyectos. |
| **Licencia/estilo de assets ajenos** (carpetas extra sin origen claro). | Media | Medio | No integrarlos hasta aclarar origen; D-07/F4-83; arte propio generado o encargado. |
| **Propiedad intelectual / marca** (nombre del sample y de la ventana). | Baja | Medio | D-08: contenido y textos propios; revisar nombres antes de publicar. |

## 3. Preguntas abiertas (decidir antes o durante Fase 4)

1. **Estilo visual definitivo:** ¿se mantiene el cenital con arte procedural/placeholder y se
   contrata/dibuja pixel art 2D encima, o se migra a un pipeline de sprites con animación y retratos
   desde el inicio de la Fase 4?
2. **Assets extra de `src/Assets/Sprites/Town`, `UI`, `Enemys`…:** ¿son una base aprovechable
   (estilo pixel art/medieval) o se retiran del sample? (F4-83).
3. **Alcance de campañas para v1.0:** ¿3 misiones por facción (9 en total) como mínimo o aspirar
   ya a 9/8/9 (26)? El plan asume 3–5 por facción en v1.0 y 9/8/9 como objetivo final.
4. **Stock de botín:** ¿se implementa el stock limitado por pieza (fiel al original) o se mantiene
   el desbloqueo global actual simplificado? El plan propone stock limitado (F4-03).
5. **Naval y monturas:** ¿entran en v1.0 o se posponen a 1.1? El plan las sitúa en Fase 4 (P2) con
   posibilidad de recorte.
6. **Multijugador:** confirmar que queda para post-1.0 (F6-01) y que la 1.0 es solo un jugador +
   escaramuza contra IA.
7. **Idioma:** ✅ resuelto (D-13): inglés + español, inglés por defecto, cambio en caliente; la
   persistencia del idioma entrará con las opciones de Fase 5.
8. **Nombre:** ¿se mantiene «Alis: Guerras del Egeo» como nombre visible del juego y
   `Ancient.Wars.Sparta` solo como nombre del sample/carpeta?
