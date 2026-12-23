# Tráilers — Ancient Wars: Sparta

Videos promocionales generados a partir de fotogramas reales del juego a **1920×1080 ·
30 fps · H.264/AAC · `+faststart`**, con tipografía y placas de marketing renderizadas aparte y
una **banda sonora épica original compuesta solo para los tráilers** (no usa la música del menú):
`audio/trailer_epic_15s.wav`, `audio/trailer_epic_30s.wav` y `audio/trailer_epic_60s.wav`.

## Campaña de lanzamiento — 6 spots localizados (EN / ES)

Dos versiones lingüísticas (inglés y español) por duración: reveal cinematográfico en inglés y
spot de características en español. Todos muestran las 3 facciones, ciudades amuralladas con
todos los edificios de cada facción, el desfile de las 67 unidades (58 terrestres + 9 navales),
combates terrestres y navales, campañas, los 3 idiomas y el multijugador de hasta 4 jugadores.

| Video | Duración | Idioma | Enfoque |
|---|---|---|---|
| [`ancient_wars_sparta_trailer_15s_en.mp4`](ancient_wars_sparta_trailer_15s_en.mp4) | 15 s | English | Spot rápido: ciudades y murallas, facciones, 67 unidades, batalla terrestre/naval, 3 idiomas y multijugador 4p. |
| [`ancient_wars_sparta_trailer_15s_es.mp4`](ancient_wars_sparta_trailer_15s_es.mp4) | 15 s | Español | Spot rápido: ciudad egipcia amurallada, facciones, campañas, 67 unidades, guerra naval/terrestre, idiomas y 4 jugadores. |
| [`ancient_wars_sparta_trailer_30s_en.mp4`](ancient_wars_sparta_trailer_30s_en.mp4) | 30 s | English | Reveal: facciones y 12 campañas, las 3 ciudades amuralladas, unidades y flotas, batalla con HUD, mecánicas, naval, idiomas y lobby 4p. |
| [`ancient_wars_sparta_trailer_30s_es.mp4`](ancient_wars_sparta_trailer_30s_es.mp4) | 30 s | Español | Spot de características: facciones y campañas, capitales de las 3 facciones, 67 unidades, batallas, idiomas y multijugador 4p. |
| [`ancient_wars_sparta_trailer_60s_en.mp4`](ancient_wars_sparta_trailer_60s_en.mp4) | 60 s | English | Tráiler épico completo: ciudades y murallas, 3 facciones, 12 campañas, 67 unidades, batallas terrestre/naval, idiomas y multijugador 4p. |
| [`ancient_wars_sparta_trailer_60s_es.mp4`](ancient_wars_sparta_trailer_60s_es.mp4) | 60 s | Español | Tráiler épico completo en español con la misma cobertura y montaje propio. |

## Tráilers originales (documentación)

| Video | Duración | Resumen |
|---|---|---|
| [`ancient_wars_sparta_trailer_15s.mp4`](ancient_wars_sparta_trailer_15s.mp4) | 15 s | Montaje rápido: título, cinemática, base, marcha, combate y flota. |
| [`ancient_wars_sparta_trailer_30s.mp4`](ancient_wars_sparta_trailer_30s.mp4) | 30 s | Menús, facciones, campaña, cinemática, economía, batalla, naval y diplomacia. |
| [`ancient_wars_sparta_trailer_60s.mp4`](ancient_wars_sparta_trailer_60s.mp4) | 60 s | Recorrido completo del juego con música original del propio juego. |

Capturas extraídas del mismo material en [`../screenshoots/`](../screenshoots/README.md).

## Reproducir

```bash
# macOS
open ancient_wars_sparta_trailer_60s_en.mp4
# Cualquier sistema con ffplay
ffplay ancient_wars_sparta_trailer_60s_es.mp4
```

## Cómo se generaron

Los 6 spots nuevos se pueden regenerar por completo con:

```bash
python3 src/tools/generate_trailers.py                 # captura + música + overlays + montaje
python3 src/tools/generate_trailers.py --reuse         # sólo remonta desde clips/música cacheados
python3 src/tools/generate_trailers.py --capture all   # sólo recaptura escenas con el juego
```

Los clips y overlays intermedios se guardan en la carpeta temporal del sistema (puede cambiarse con
`ALIS_TRAILER_WORK=/ruta`); `--reuse` reutiliza clips y música ya generados para remontar rápido.

1. **Captura real del juego** (`ALIS_RTS_CAPTURE=1`, `ALIS_RTS_TRAILER_SCENE=...`,
   `ALIS_RTS_RECORD=<fifo>`, `ALIS_RTS_RECORD_FRAMES=<n>`): render nativo 2560×1440 volcado por
   tubería a `ffmpeg` para producir clips intermedios de 1920×1080. Escenas disponibles:
   `ui` (menú/facciones/campañas/cambio EN-ES-FR/lobby 4p), `city_sparta`, `city_persia`,
   `city_egypt` (todos los edificios de la facción + muralla completa, puerta y torres),
   `units_land` (las 58 unidades terrestres), `units_naval` (las 9 naves), `battle_land` y
   `battle_naval` (HUD y combate real). La lógica del juego se ejecuta normalmente; sólo se
   dirigen cámara, selección, oleadas y escenografía.
2. **Música original de tráiler:** `src/tools/generate_trailer_music.py` sintetiza desde cero
   tres cues épicos a 96 BPM (`15 s`, `30 s`, `60 s`) con tambores de guerra, cuerdas graves,
   metales, coro y risers; se guardan en `audio/`.
3. **Tipografía y placas:** `src/tools/render_trailer_overlays.swift` compone con CoreText/AppKit
   portadas, contracartelas, rótulos de características localizados EN/ES, marcas de agua y
   letterbox cinematográfico a 1920×1080 con transparencia.
4. **Montaje:** `src/tools/generate_trailers.py` corta las tomas, aplica fundidos y rótulos y
   mezcla la música con `ffmpeg` (`libx264`, `yuv420p`, AAC 48 kHz, `+faststart`).
