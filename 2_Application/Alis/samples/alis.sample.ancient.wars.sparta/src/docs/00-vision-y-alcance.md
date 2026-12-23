# 00 — Visión y alcance

## 1. Visión

<p align="center"><img src="../../../../../../docs/screenshoots/01_main_menu.png" alt="Menú principal de Ancient Wars: Sparta." width="760"><br><sub>Menú principal de Ancient Wars: Sparta.</sub></p>


<p align="center"><img src="../../../../../../docs/screenshoots/14_gameplay_combat.png" alt="Combate en tiempo real con infantería, arqueros y efectos procedurales." width="760"><br><sub>Combate en tiempo real con infantería, arqueros y efectos procedurales.</sub></p>


**Ancient Wars: Sparta** es un RTS **2D** de gestión y combate en tiempo real ambientado en el
Mediterráneo oriental de la Antigüedad (siglo V a. C.). El jugador dirige una facción histórica
(Lacedemonios, Persas o Egipcios): recluta trabajadores, construye una base, administra tres
recursos, investiga y fabrica equipo, diseña a sus propios soldados combinando armas y escudos,
y conduce a su ejército en misiones con objetivos primarios y secundarios.

La referencia de diseño es *Ancient Wars: Sparta* (World Forge / Playlogic, 2006). De ella se
estudian y trasladan sus **mecánicas** (economía con trabajadores y almacenes, tres tipos de
recurso con hambruna, ejército personalizable en tres ranuras de equipo, investigación y
fabricación única, botín de guerra, estancias y formaciones, héroes, unidades de apoyo, máquinas de
asedio, animales de montura, barcos y campañas con objetivos). Todo el **contenido** (nombres
propios del juego, textos, mapas, sprites, sonidos) es original o histórico genérico.

El juego es el ejemplo vivo del motor **Alis**: demuestra cómo construir un juego de gestión
completo solo con los recursos del motor (ECS, sprites, cámara, bucle de juego, paquetes de assets)
más unas pocas extensiones mínimas de motor documentadas en `02-estado-actual.md`.

## 2. Restricciones clave

| Restricción | Decisión |
|---|---|
| **Es 2D** | Render por sprites sobre OpenGL 3.3 con proyección ortográfica cenital (top-down) en rejilla de tiles. Sin modelos, sin iluminación 3D ni altura real. Ver `05-render-2d-y-assets.md`. |
| **Motor Alis** | ECS propio, un único componente guionado (`RtsGame`), sprites `Transform + Sprite`, overlay `UiBatch`, assets BMP empaquetados en `assets.pack` y datos JSON embebidos. |
| **Sin tilemap ni pathfinding en el motor** | La rejilla, la ocupación, el A* con presupuesto, la separación y la futura niebla de guerra viven en el sample. |
| **Simulación determinista y testeable** | `Game/Sim` es C# puro con tick fijo de 30 Hz, sin OpenGL ni ECS; se prueba en headless y se resume con `SimHash`. |
| **Datos antes que código** | Edificios, unidades, equipo, tecnologías, misiones y facciones son JSON validado; añadir contenido no debería requerir tocar los sistemas. |
| **Compatibilidad AOT obligatoria** | El juego debe compilar y ejecutarse con `PublishAot` (`dotnet publish -c Release -r <rid>`) sin reflexión dinámica ni serializadores basados en reflexión. Los analizadores ALIS (`ALIS001`–`ALIS010`) y el analizador AOT de .NET se ejecutan en cada build (`RunAnalyzersDuringBuild=true`, `EnableAotAnalyzer=true`) y deben quedar sin errores. Datos/perfil con el JSON de ALIS (`Alis.Core.Aspect.Data.Json`, `JsonNativeAot`); assets desde `assets.pack`/`AssetRegistry`. Ver `04-arquitectura-tecnica.md` §6.1 y D-16. |
| **Trabajo en solitario / incremental** | Fases pequeñas con vertical slices jugables; cada fase deja el juego en un estado jugable y con pruebas. |

## 3. Pilares de diseño

1. **Gestión con trabajadores de verdad.** Los edificios económicos solo funcionan con trabajadores
   dentro; los recursos se transportan (madera, oro y botín) y se almacenan con topes; los
   trabajadores se reclutan de uno en uno.
2. **Ejército personalizable.** Tres clases base (ligera, media, pesada) × tres ranuras (arma
   principal, arma secundaria, escudo). El edificio de entrenamiento decide el arma principal
   (cuerpo a cuerpo o arco). Investigar → fabricar una vez → equipar gratis; o conseguir el equipo
   saqueándolo del enemigo.
3. **Combate con decisiones legibles en 2D.** Piedra-papel-tijera (cortante/perforante/contundente
   contra armadura ligera/media/pesada), cuatro estancias, tres formaciones, héroes con niveles y
   habilidades, auras y unidades de apoyo. El resultado de una batalla igualada debe cambiar según
   composición, formación y órdenes.
4. **Ritmo ágil (anti-defecto del original).** Las críticas al juego de 2006 citaban ritmo lento,
   combate sin estrategia y microgestión tediosa. Nuestro diseño fija objetivos medibles: primera
   unidad en < 30 s, primer edificio militar en 2–3 min, partida de 15–30 min, velocidades 1×/2×/4×,
   asignación automática de trabajadores y colas.
5. **Claridad 2D.** Un tile = una unidad de mundo = 32 px de arte (escalado con el zoom). Siluetas y
   colores por bando legibles, barras de vida, estados de obra, minimapa y avisos.
6. **Datos y pruebas.** Todo número de balance es dato; todo sistema tiene pruebas; las misiones se
   validan al cargar.

## 4. Alcance por versiones

| Versión | Contenido | Estado |
|---|---|---|
| **v0.1 — Vertical slice (actual)** | 1 misión jugable («La Garganta de las Termópilas»), Lacedemonios jugable, Persas como enemigo con IA por oleadas, economía de 3 recursos, 8 edificios construibles, 7 unidades propias + 3 persas, equipo de 3 ranuras con investigación y fabricación, botín, estancias, formaciones, Leónidas, flautista, ariete, objetivos, victoria/derrota, HUD completo, determinismo. | ✅ Implementado (Fases 0–3) |
| **v0.5 — Gestión fiel al original** | Diseñador de unidad en el HUD (coste variable y stock de armas de botín), trabajadores necesarios en talleres para investigar/fabricar, reparar, cazar, almacenes específicos por raza, mejoras de edificio (Acrópolis→Palacio, etc.), niebla de guerra 2D, habilidades de héroe (elegir 1 de 3 al subir de nivel), revivir héroes, armas estacionarias, máquinas con tripulación y captura. | ⬜ Planificado (Fase 4) |
| **v1.0 — Juego completo acotado** | 3 facciones jugables (Lacedemonios, Persas, Egipcios) con su roster completo de edificios, unidades, apoyo, héroes, asedio, monturas; naval y transporte; 3 campañas cortas (mínimo 3 misiones por facción, objetivo final 9/8/9 como el original); escaramuza configurable; selección de misión y progreso persistente; IA económica/militar completa; audio; guardado y opciones. | ⬜ Planificado (Fases 4–5) |
| **Post-1.0** | Multijugador LAN/online (hasta 4 jugadores), más misiones, editor de mapas, mods. | 🟡 Multijugador en red completado (`F6-01`); resto pendiente (Fase 6) |

## 5. Fuera de alcance

- **3D**: nada de modelos, altura real, sombras dinámicas 3D ni cámara libre. La profundidad se
  simula con capas y Y-sort 2D.
- **Física 3D realista** para unidades: el juego usa física 2D de juego con `Alis.Core.Physic`
  (cuerpos dinámicos/estáticos, filtros, raycasts y separación suave determinista), sin simulación 3D.
- **Voces** y secuencias cinemáticas 3D; los diálogos serán texto/banner con retrato 2D.
- **Contenido copiado del original**: no se reutilizan nombres propios inventados, textos,
  misiones literales, arte ni audio de *Ancient Wars: Sparta*. Los nombres históricos reales
  (Leónidas, Termópilas, Jerjes, Pausanias, Milcíades…) sí pueden usarse.

## 6. Propiedad intelectual y nombre

- El proyecto y su espacio de nombres usan `Ancient.Wars.Sparta` como identificación del sample de
  referencia (`Alis.Sample.Ancient.Wars.Sparta`). El nombre visible del juego en `Program.cs` es
  **«Ancient Wars: Sparta»**.
- Antes de una publicación externa conviene revisar que el nombre del ejecutable/ventana no use la
  marca «Ancient Wars: Sparta» y que todos los nombres propios de unidades, héroes y misiones sean
  históricos genéricos o propios (los actuales ya lo son: Ilota, Psilo, Perieco, Hoplita, Leónidas,
  Flautista, Ariete, Tácara, Inmortal…).
- Las facciones se nombran con gentilicios históricos (Lacedemonios, Persas, Egipcios); los textos y
  descripciones son redacciones propias.

## 7. Criterios de éxito

| Nivel | Criterio medible |
|---|---|
| Técnico | Simulación determinista (mismo hash en dos ejecuciones), 60 FPS con 300 unidades en un equipo de gama media, pruebas en verde en net8.0 y net10.0, publicación AOT nativa sin errores de analizador y arranque/captura del binario nativo. |
| Jugable | Una misión completa se puede ganar y perder en 15–30 min con feedback claro de cada acción. |
| Diseño | En una batalla igualada, cambiar estancia, formación o composición altera el vencedor. |
| Contenido (v1.0) | 3 facciones jugables, 3 campañas cortas, escaramuza, guardado y audio. |
| Documentación | Este plan actualizado refleja con exactitud lo hecho y lo que falta en cada momento. |
