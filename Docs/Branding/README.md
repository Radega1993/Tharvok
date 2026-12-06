# THARVOK — Identidad visual y secuencia de entrada V1.1

Nueva marca propia: THARVOK en bronce envejecido, corona de fortaleza y símbolo T integrado en una puerta medieval. Conserva la estética de fantasía oscura de Gol’wark.

## Entrega
- Logotipo PNG RGBA transparente, original de alta resolución.
- Iconos PNG opacos (1024, 512, 256, 192, 180, 144, 128, 96, 72, 64, 48, 32, 16 px), ICO multiresolución para escritorio.
- Dos vídeos reales MP4: 1920×1080 y 1280×720, 30 fps, duración 6,4 s, H.264, AAC estéreo, fundido a negro.
- Fotograma de fallback, fondo de la intro y audio WAV original sintetizado. No contiene música externa.
- Fuentes y scripts de render en Source/Tools; licencia Noto adjunta.
- Prompt de integración para Cursor + MCP Unity.

## Secuencia
0–0,65 s: negro a paisaje; acercamiento lento y brasas.
1,10–2,40 s: aparición del logo con golpe metálico en 1,54 s.
2,54–3,24 s: aparición de «un juego del universo gol’wark».
3,24–5,62 s: presentación completa.
5,62–6,4 s: fundido a negro y transición al menú.

## Instalación
Fusionar Assets/Tharvok con el proyecto, elegir un vídeo por plataforma y seguir PROMPT_CURSOR.md. Source y Tools quedan fuera de Assets. Se conservan los recursos previos en sus rutas originales. La intro es una pieza motion-graphics a partir de arte 2D original, no un clip de personajes animados en 3D. El icono es convencional y opaco; las capas específicas para Android adaptive icon se deben configurar y validar en el proyecto si son necesarias.

La imagen y el audio son originales para THARVOK. No se ha incluido el splash de Unity en el clip. No se ha ejecutado Unity: la integración y compatibilidad en plataformas requieren verificación por Cursor.
