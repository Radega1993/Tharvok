# Sprint 4 — HUD y accesibilidad

Sprint: 4
Objetivos / archivos cambiados:
- El mapa queda entre una banda superior (oro, puerta, oleada, pausa, velocidad, comenzar) y una inferior (equipo con scroll, mejorar, vender, prioridad). La cámara encuadra solo ese hueco, así que el camino no queda debajo de los botones.
- Comenzar oleada muestra el próximo grupo, por ejemplo «Saqueador ×3».
- Atajos opcionales: Espacio pausa, 1 y 2 cambian la velocidad, Intro comienza la oleada, Escape vuelve o cierra el abandono. El toque sigue bastando.
- Compañía en filas de dos, con retrato, raza, daño, alcance y filtro por raza. El texto largo cabe en el botón.
- El tamaño de texto (0,8–1,6), los volúmenes y la calidad salen del perfil. Menos efectos omite los proyectiles visuales. La vibración solo se compila en Android e iOS.

MCP tools reales usadas y resultado:
- MCP Unity: NOT RUN. El puente HTTP no estaba escuchando. Verificación con el editor 6000.3.20f1 en batchmode.

Unity version / target:
- 6000.3.20f1. EditMode con `-nographics`. PlayMode con GPU. Linux x64.

EditMode: PASS (38/38, 0 fallos)
- `Docs/QA/S4/EditMode.xml` (2026-12-06 10:05:26Z).
- Incluye Sprint 0, P1–P8, Sprint 2, Sprint 3 y dos pruebas nuevas: límites de texto, volumen y calidad, y la previa de la primera oleada del Paso (3 saqueadores, luego 4).

PlayMode: PASS (5/5, 0 fallos)
- `Docs/QA/S4/PlayMode.xml` (10:06:59Z–10:07:04Z).
- El botón de oleada no pisa el mapa, tampoco el equipo, en 1920×1080, 1600×900, 1280×720, 1366×768, 2400×1080 y 1440×1080 (4:3).
- Un rótulo de 48 emes más el nombre largo sigue dentro de su panel y mide al menos 112.
- Pausa, velocidad 2x/1x y el diálogo de abandono responden al atajo.

Console: errores / warnings y evidencia
- Sin `error CS` en `Docs/QA/S4/editmode.log` ni en `playmode.log`.
- La primera build de jugador falló porque `Handheld` no existe al compilar Linux. Quedó dentro de `UNITY_ANDROID || UNITY_IOS`. La segunda build no tiene ese error.
- Ruido de licencia del Hub y de `build-server`. No son fallos del juego.

Resoluciones QA / captures:
- `Docs/QA/S4/1920x1080.png`, `1600x900.png`, `1280x720.png`, `1366x768.png`, `2400x1080.png`, `1440x1080.png`.
- La aserción de solape usa el layout real. La imagen de batch sigue metiendo el HUD en el hueco de la cámara, así que recorta rótulos; es el mismo límite de la captura, no el jugador.

Builds: PASS
- `Docs/QA/S4/linux-build.log`: «Build Finished, Result: Success.» y «[Umbral] Linux build finished: /home/raul/games/THARVOK/Builds/Linux/BastionesDelUmbral.x86_64».

Regresiones / bloqueos P0-P2:
- P0/P1: ninguno. EditMode 38/38 y PlayMode 5/5, con las pruebas de los sprints anteriores en verde.
- P2: la captura de batch sigue recortando el cromo. En la ventana el mapa es el rectángulo central.

Decisión PASS o FAIL (motivo):
- PASS. Las 38 pruebas de EditMode y las 5 de PlayMode se ejecutaron y pasaron. El campo queda libre en las seis resoluciones pedidas y la previa de oleada sale del catálogo.

Siguiente sprint propuesto:
- Sprint 5, solo cuando se pida: equilibrio, rendimiento y builds de Windows y Android. No está empezado.
