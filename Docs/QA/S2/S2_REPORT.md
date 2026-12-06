# Sprint 2 — catálogo y primera ruta

Sprint: 2
Objetivos / archivos cambiados:
- Catálogo completo en la simulación: 12 perfiles, 7 enemigos, efectos, resistencias, tiers, prioridades y las 15 oleadas de las 3 rutas.
- `BattleCatalog.Create` acepta `completedRoutes` (por defecto 0). Un perfil con `unlockAfterRoute` mayor sigue bloqueado.
- El menú abre el Paso de la Vigilia de producción. El fixture de 3 oleadas queda solo para las pruebas golden de Sprint 1.
- El roster del HUD sale de las unidades con `unlockAfterRoute` 0.
- Ajuste de semilla solo en las oleadas de `pass`, después de medir ocho políticas. Bosque y cornisa no se tocaron. No se cambió texto ni ids de cartas.

MCP tools reales usadas y resultado:
- MCP Unity: NOT RUN. El puente HTTP no estaba escuchando. Verificación con el editor 6000.3.20f1 en batchmode.

Unity version / target:
- 6000.3.20f1. EditMode con `-nographics`. PlayMode en el editor, con GPU. Build de jugador: NOT RUN.

EditMode: PASS (24/24, 0 fallos)
- `Docs/QA/S2/EditMode.xml` (2026-12-06 09:31:43Z).
- Incluye las 4 de Sprint 0, P1–P8 y las 12 de Sprint 2.
- Fixtures ejecutados: daño con tier, rango y resistencia; cooldown de 14 y 22 ticks sin disparos acumulados; prioridades primero, último, más fuerte, más cercano y desempate por id; splash a un vecino y no al rezagado; slow que conserva la fracción mayor y capa en 0,50; auras de prisa y daño sin sumarse, con tope 0,25; antiaéreo (el defensor no hiere a la arpía, la arquera sí); fuga del jefe que deja la puerta en 0; 15 oleadas en las 3 rutas; sprites de unidades y enemigos en disco.
- La primera medición, con la semilla original, perdió las ocho políticas como tarde en la oleada 10. Tras el ajuste, `Pass_Rank1Starters_CanWin` pasa. Detalle en `Docs/QA/S2/balance.txt`.

PlayMode: PASS (2/2, 0 fallos)
- `Docs/QA/S2/PlayMode.xml` (09:32:49Z–09:32:51Z).
- Menú → batalla, oro 220, colocación con ratón y toque, peana ocupada rechazada, rango 1.7, alto mínimo 112.
- Las capturas nuevas están en `Docs/QA/S2/`. Las de Sprint 0 y Sprint 1 se dejaron como estaban.

Console: errores / warnings y evidencia
- Sin `error CS` ni excepciones del juego en `Docs/QA/S2/editmode.log` ni `Docs/QA/S2/playmode.log`.
- Ruido de licencia del Hub (`Access token is unavailable`) y del SDK de `build-server`. No son fallos del juego.

Resoluciones QA / captures:
- 1920×1080 y 1280×720: `Docs/QA/S2/battle_1920.png`, `Docs/QA/S2/battle_1280.png`, `Docs/QA/S2/menu_1920.png`.
- Se leen el título «Paso de la Vigilia», «Volver», «Esa peana ya está ocupada.», dos unidades, el círculo de rango y la puerta.
- P2 heredado: las etiquetas laterales del HUD siguen recortadas en la captura de batch. El layout es el de Sprint 4.

Builds: NOT RUN
- El jugador Linux de `Builds/Linux/` sigue siendo el de Sprint 0. No incluye este combate.

Regresiones / bloqueos P0-P2:
- P0/P1: ninguno. P1–P8 siguen en verde.
- P2: HUD lateral recortado en la captura, igual que en Sprint 1.

Decisión PASS o FAIL (motivo):
- PASS. Las 24 pruebas de EditMode y las 2 de PlayMode se ejecutaron y pasaron. La primera ruta se puede ganar con los tres iniciales en rango 1.

Ajuste de semilla (solo `pass`):
- Antes: las ocho políticas morían como tarde en la oleada 10. La mejor, con las tres torres en tier 3, llegaba al jefe con la puerta ya en 0. El jefe de 680 de vida por 1,315 no cabe en la ventana de daño de defensor, arquera y maestra rúnica.
- Ahora: los grupos de la ruta se redujeron a la mitad, con mínimo 1. La vida de oleada es `1 + (n−1)×0,012`, salvo la 10 (`0,58`) y la 15 (`0,68`). El oro de cierre no cambió. El chieftain sigue en 680 de vida base, así que las oleadas 10 y 15 siguen siendo de jefe. Bosque y cornisa conservan sus multiplicadores.
- Política que gana: defensor en p01, arquera en p04, maestra rúnica en p08, prioridad primero, y mejorar en ese orden cuando hay oro. Terminan en tier 3. Victoria en el tick 7884, puerta 4, 13 fugas, 181 bajas, oro 1672. Las oleadas 1–10 no fugan; la puerta baja en las 11–14.
- Sin mejoras, la misma colocación pierde en la oleada 11. Otras seis políticas también pierden. Otra colocación (p03, p04 y p06, prioridad más fuerte, con mejoras) gana con la puerta en 2.

Siguiente sprint propuesto:
- Sprint 3, solo cuando se pida: menú de compañía, desbloqueos, XP, resultado y guardado. No está empezado.
