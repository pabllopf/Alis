# Tráilers — Ancient Wars: Sparta

Videos generados a partir de fotogramas reales del juego (render nativo 2560×1440 → H.264
1920×1080 a 30 fps, H.264/AAC, `+faststart`) y música original del propio juego
(`music_war.wav` en bucle con fundidos).

| Video | Duración | Resolución | Resumen |
|---|---|---|---|
| [`ancient_wars_sparta_trailer_15s.mp4`](ancient_wars_sparta_trailer_15s.mp4) | 15 s | 1920×1080 · 30 fps | Montaje rápido: título, cinemática, base, marcha, combate y flota. |
| [`ancient_wars_sparta_trailer_30s.mp4`](ancient_wars_sparta_trailer_30s.mp4) | 30 s | 1920×1080 · 30 fps | Menús, facciones, campaña, cinemática, economía, batalla, naval y diplomacia. |
| [`ancient_wars_sparta_trailer_60s.mp4`](ancient_wars_sparta_trailer_60s.mp4) | 60 s | 1920×1080 · 30 fps | Recorrido completo: menú → facción → campaña → cinemática → economía → marcha → combate → naval → diplomacia/registro/ayuda/pausa → batalla. |

Capturas extraídas del mismo material en [`../screenshoots/`](../screenshoots/README.md).

## Reproducir

```bash
# macOS
open ancient_wars_sparta_trailer_60s.mp4
# Cualquier sistema con ffplay
ffplay ancient_wars_sparta_trailer_60s.mp4
```

## Cómo se generaron

1. Grabar fotogramas RGBA crudos con `ALIS_RTS_TRAILER=1 ALIS_RTS_RECORD=<archivo> ALIS_RTS_RECORD_FRAMES=1800`
   usando un perfil con `FpsLimit=30` y ventana 1280×720 (framebuffer 2560×1440 en Retina).
2. Codificar con `ffmpeg` (`libx264`, `yuv420p`) y mezclar la música original incluida en
   `src/Assets/Audio/Music/`.
