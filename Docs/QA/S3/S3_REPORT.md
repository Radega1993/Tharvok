# Sprint 3 — perfil y progresión

Sprint: 3
Objetivos / archivos cambiados:
- Reglas de experiencia, rango 1–10, medallas y desbloqueo de rutas en `CampaignBook`.
- Guardado local `profile.json` + `.bak` + `.tmp`, escritura por temporal y reemplazo. Un esquema más nuevo no se sustituye. Si el primario está truncado, se recupera la copia. Si ambos están dañados, no se crea otro perfil hasta confirmarlo.
- Menú: campaña con medallas, compañía de hasta 6, códice, ajustes y aviso de perfil dañado o de batalla interrumpida.
- La batalla usa el equipo y los rangos guardados. Al terminar o al abandonar se guarda el resultado una sola vez por `runId`. Cerrar la aplicación a medias no otorga experiencia.
- No hay servicios de red.

MCP tools reales usadas y resultado:
- MCP Unity: NOT RUN. El puente HTTP no estaba escuchando. Verificación con el editor 6000.3.20f1 en batchmode.

Unity version / target:
- 6000.3.20f1. EditMode con `-nographics`. PlayMode en el editor, con GPU. Build Linux x64 posterior al HUD: Success.

EditMode: PASS (36/36, 0 fallos)
- `Docs/QA/S3/EditMode.xml` (2026-12-06 09:47:04Z).
- Incluye Sprint 0, P1–P8, Sprint 2 y 12 pruebas nuevas de perfil.
- Cubren rango con resto y tope, medallas por vida final, derrota sin desbloqueo, repetir la ruta sin subir el contador, abandono con cero oleadas, el mismo `runId` dos veces, cerrar y reabrir el archivo, partida interrumpida sin experiencia, primario truncado, las dos copias dañadas y un `schemaVersion` 2 que permanece intacto.

PlayMode: PASS (4/4, 0 fallos)
- `Docs/QA/S3/PlayMode.xml` (09:47:50Z–09:47:58Z).
- Menú → campaña → Paso de la Vigilia, colocación con ratón y toque, peana ocupada.
- Compañía visible, el Bosque queda bloqueado, abandonar sin oleadas deja la experiencia en 0 y muestra «Abandono».
- Sin defensas, la puerta cae, el resultado dice «Derrota», la experiencia queda guardada y Repetir abre otra batalla con 220 de oro.

Console: errores / warnings y evidencia
- Sin `error CS` en los registros finales `Docs/QA/S3/editmode.log` y `Docs/QA/S3/playmode.log`.
- Ruido de licencia del Hub y del SDK de `build-server`. No son fallos del juego.

Resoluciones QA / captures:
- `Docs/QA/S3/menu_1920.png`, `battle_1920.png`, `battle_1280.png`.
- Se leen el título, «Volver» y «Esa peana ya está ocupada.» Las etiquetas laterales del HUD siguen recortadas en la captura de batch.

Builds: PASS
- `Docs/QA/S3/linux-build.log`: «Build Finished, Result: Success.» y «[Umbral] Linux build finished: /home/raul/games/THARVOK/Builds/Linux/BastionesDelUmbral.x86_64».
- Incluye el perfil del sprint 3, el HUD a los lados y la barra de vida. Comprobado en ventana: oleada 2, tres saqueadores con barra verde, botones fuera del camino.

Regresiones / bloqueos P0-P2:
- P0/P1: ninguno. Las pruebas de Sprint 0, 1 y 2 siguen en verde.
- P2: la captura de batch sigue recortando el HUD. En el jugador a 1600×900 el camino queda libre y los nombres se leen enteros.

Decisión PASS o FAIL (motivo):
- PASS. Las 36 pruebas de EditMode y las 4 de PlayMode se ejecutaron y pasaron. El perfil no se borra en silencio y el mismo resultado no se aplica dos veces.

Reglas que quedaron fijadas:
- Cada miembro del equipo recibe 10 de experiencia por oleada cerrada. El rango sube al pasar 70+25×(rango−1). El sobrante sigue. En el rango 10 no se acumula.
- Medallas solo en victoria: 3 si la puerta queda en 15 o más, 2 si queda en 8 o más, 1 si queda por encima de 0.
- La primera victoria del Paso abre el Bosque y las unidades de `unlockAfterRoute` 1. La victoria del Bosque abre la Cornisa y el resto. Repetir no avanza el contador. Una derrota o un abandono no desbloquean.
- El guardado vive en `persistentDataPath/Umbral/profile.json`.

Siguiente sprint propuesto:
- Sprint 4, solo cuando se pida: layout, safe area, touch y accesibilidad. No está empezado.
