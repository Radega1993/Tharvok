# Sprint 1 — vertical slice

Sprint: 1
Objetivos / archivos cambiados:
- Simulación determinista a 20 Hz en Domain: colocación, oro, ataque, splash, muerte, fuga, oleada y final.
- Fixture separado `Assets/Umbral/Resources/Umbral/Data/fixtures/pass_s1.json` (3 oleadas raider/runner). `routes.json` sigue con 15 oleadas.
- Escena de batalla real: peanas, tres starters, rango circular, HUD de oro/puerta/oleada, pausa, 1x/2x, comenzar oleada, mejorar/vender/prioridad.
- Pruebas golden P1–P8 y flujo PlayMode menú → batalla.

MCP tools reales usadas y resultado:
- MCP Unity: NOT RUN. El puente HTTP no estaba escuchando. Verificación con el editor 6000.3.20f1 en batchmode.

Unity version / target:
- 6000.3.20f1, EditMode y PlayMode en el editor. Build de jugador: NOT RUN en este sprint.

EditMode: PASS (12/12, 0 fallos)
- `Docs/QA/S1/EditMode.xml`
- Incluye las 4 de Sprint 0 y P1–P8.
- P5 victoria del fixture: `Docs/QA/S1/golden_p5.txt` (tick 677, puerta 20, oro 137, sin enemigos vivos).

PlayMode: PASS (2/2, 0 fallos)
- `Docs/QA/S1/PlayMode.xml`
- `Menu_OpensBattle_PlacementAndResize`: oro 220 → 165 con ratón, 100 con toque, peana ocupada rechazada, rango 1.7, botones con alto mínimo 112.
- `MainMenu_OpensBattle_WithoutCombat`: el nombre es el de Sprint 0; la aserción comprueba que el combate está activo y el oro es 220.

Console: errores / warnings y evidencia
- Sin `error CS` en `Docs/QA/S1/editmode.log` ni `Docs/QA/S1/playmode.log` de las pasadas finales.
- Ruido de licencia del Hub (`Access token is unavailable`) y del SDK de `build-server`. No son excepciones del juego.

Resoluciones QA / captures:
- `Docs/QA/S1/menu_1920.png`
- `Docs/QA/S1/battle_1920.png`
- `Docs/QA/S1/battle_1280.png`
- Se ven el mapa 20×12, dos unidades, el círculo de rango, «Oro 100», «Esa peana ya está ocupada», el título y Volver.
- P2 visual: en la captura por cámara de batchmode los rótulos laterales del HUD salen cortados. En juego el canvas es Screen Space Overlay; el recorte observado es de esa captura.

Builds: NOT RUN
- No se regeneró el jugador de Linux. La build de Sprint 0 no incluye este combate.

Regresiones / bloqueos P0-P2:
- P0: ninguno.
- P1: ninguno abierto. Las compras inválidas no cambian el estado.
- P2: rótulos laterales recortados en la captura automática. Compañía, códice, ajustes y guardado siguen fuera de este sprint.

Decisión PASS o FAIL (motivo):
- PASS. Las ocho pruebas golden y las dos de PlayMode se ejecutaron y pasaron. El fixture de tres oleadas se gana con defensor en p01, arquera en p04 y maestra rúnica en p08, sin fugas.

Siguiente sprint propuesto:
- Sprint 2: el resto de arquetipos y efectos sobre esta simulación, sin romper P1–P8.
