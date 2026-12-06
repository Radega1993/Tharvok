# Sprint 5 — equilibrio, rendimiento y builds

Sprint: 5
Objetivos / archivos cambiados:
- Semilla 1 repetida 100 veces sobre el fixture de tres oleadas: el digest no cambia.
- Dos políticas automáticas (mejorar primero, y quedarse en rango 1) sobre Paso, Bosque y Cresta. El informe guarda fase, oleada, fugas, bajas y el enemigo que se coló.
- 180 saqueadores vivos durante 200 ticks, y el tope de 128 proyectiles visuales.
- Pausa, reanudación, pausa al perder el foco y los botones tras cambiar a 1366×768.
- Builds de desarrollo Linux y Windows. El jugador Linux se abrió en este equipo.

Archivos de este sprint: `Assets/Umbral/Tests/EditMode/Sprint5BalanceTests.cs`, `Assets/Umbral/Tests/PlayMode/Sprint5FlowTests.cs`, `Assets/Umbral/Editor/UmbralDesktopBuild.cs`, la referencia a Domain en `Umbral.Tests.PlayMode.asmdef`, y el contador de proyectiles en `BattleWorldView`.

MCP tools reales usadas y resultado:
- MCP Unity: NOT RUN. Había un proceso del puente en el puerto 8080 y el editor no estaba abierto. La verificación se hizo con el editor 6000.3.20f1 en batchmode. No hay resultado de herramienta MCP.

Unity version / target:
- 6000.3.20f1. EditMode con `-nographics`. PlayMode con GPU. Módulos de reproducción instalados: Linux, Windows y WebGL. Android e iOS no están instalados.

EditMode: PASS (41/41, 0 fallos)
- `Docs/QA/S5/EditMode.xml` (2026-12-06 10:12:07Z, 0,56 s).
- Incluye las 38 anteriores y tres nuevas: semilla repetida, cobertura de las tres rutas y el presupuesto de 180 enemigos.

PlayMode: PASS (6/6, 0 fallos)
- `Docs/QA/S5/PlayMode.xml` (10:15:44Z–10:15:50Z).
- La pausa deja el tick quieto. Al reanudar, el tick avanza. Perder el foco vuelve a pausar, y el botón de pausa reanuda. Tras 1366×768 siguen el botón de oleada, el defensor y la ventana del mapa.
- 200 ataques visuales dejan el pool en 128 proyectiles.

Console: errores / warnings y evidencia
- Sin `error CS` en `Docs/QA/S5/editmode.log` ni en `playmode.log`.
- El jugador Linux arrancó con 0 errores y 0 warnings en el informe de arranque. El log no tiene excepción. Avisa de DPI del host (`Couldn't get DPI`) y el escritorio es 1920×1200 a 60 Hz.
- Ruido de licencia del Hub y de `build-server` en los logs de batch. No son fallos del juego.

Resoluciones QA / captures:
- Menú del jugador Linux a 1600×900: `Docs/QA/S5/linux-menu.png`. Se leen Continuar, Compañía, Códice y Ajustes, y la marca Development Build.
- Muestras: `Docs/QA/S5/golden.txt`, `coverage.txt`, `stress.txt`, `frames.txt`.

Cobertura (simulación automática, semilla 1, huecos p01 / p04 / p08). El playtest humano no se hizo.
- Paso, mejorar primero: victoria en la oleada 15, 13 fugas, 181 bajas, puerta 4. Fugas: harpía 7, espectro 3, acorazado 3. Coincide con el resultado ya cerrado del sprint 2.
- Paso, rango 1: derrota en la oleada 11, puerta 0. Fugas: harpía 9, espectro 2, acorazado 2, cacique 1.
- Bosque, mejorar primero: derrota en la oleada 10. Fugas: harpía 12, espectro 4, acorazado 2.
- Bosque, rango 1: derrota en la oleada 7. Fugas: saqueador 6, acorazado 6, harpía 3.
- Cresta, mejorar primero: derrota en la oleada 9. Fugas: harpía 11, espectro 5, saqueador 1, acorazado 2.
- Cresta, rango 1: derrota en la oleada 6. Fugas: saqueador 12, acorazado 4.
- Catálogo comprobado: 12 unidades, 7 enemigos, 45 oleadas. La semilla de Bosque y Cresta no se retocó.

Rendimiento medido:
- Dominio, 180 vivos y 200 ticks: p95 0,003 ms, máximo 0,047 ms, presupuesto 16 ms. Mono de 838729728 a 838848512 bytes. Cero fugas en esa prueba.
- 40 fotogramas de PlayMode al empezar la oleada: p95 0,446 ms, presupuesto de referencia 16,7 ms. Memoria asignada 191909311. Proyectiles 128.
- Esas dos cifras caben en el presupuesto de 60 fps. La de dominio es solo la simulación. La de PlayMode es un muestreo corto en batchmode, con el tiempo sin escalar, y el batch no espera al vértigo vertical. No hay una captura larga del Profiler sobre la batalla dibujada en el jugador. El objetivo de 30 fps en móvil no se midió: no hay módulo Android ni dispositivo.

Builds:
- Linux x64 Development: PASS. `Docs/QA/S5/desktop-build.log` («Build Finished, Result: Success.» y «[Umbral] Desktop build finished: /home/raul/games/THARVOK/Builds/Linux/BastionesDelUmbral.x86_64»). El jugador se abrió y se cerró después de la captura. Carpeta `Builds/Linux`, 228 MB.
- Windows x64 Development: PASS de la compilación, NOT RUN al abrir. Este equipo es Linux. `Builds/Windows/BastionesDelUmbral.exe`, carpeta 214 MB. El mismo log cierra con «Desktop build finished» sobre ese exe.
- La build dejó `InputSystem_Actions` en `preloadedAssets` de `ProjectSettings/ProjectSettings.asset`.
- Android APK: NOT RUN. El módulo Android no está en PlaybackEngines. No se instaló ni se firmó.
- iOS: NOT RUN. No hay módulo ni Mac/Xcode.
- No se publicó.

Procedencia de assets:
- Siguen los PNG de prototipo ya incluidos en `Assets/Umbral/Art` y los originales de `SourceArt`. Este sprint no descargó arte ni audio. `SourceArt/Concept/Battle_ArtDirection.png` sigue fuera de Assets. La dirección de arte no se usó como regla.

Regresiones / bloqueos P0-P2:
- P0/P1: ninguno. EditMode 41/41, PlayMode 6/6, y el jugador Linux abrió el menú.
- P2: con estas dos políticas automáticas, Bosque y Cresta se pierden. El Paso se gana si se mejora. Hace falta otra política, o un ajuste de semilla documentado, antes de tratar esas rutas como cerradas en equilibrio. La semilla no se cambió.
- P2 de medición: falta la captura sostenida del jugador dibujado y falta el objetivo móvil.

Decisión PASS o FAIL (motivo):
- PASS en lo que este equipo puede ejecutar. Las 41 pruebas de EditMode y las 6 de PlayMode se ejecutaron y pasaron. La semilla se repite, el tick de 180 enemigos queda muy por debajo de 16 ms, la pausa y el cambio de tamaño responden, y los jugadores de desarrollo Linux y Windows compilaron. El Linux se abrió sin excepción. El APK y la exportación iOS quedan sin ejecutar porque faltan el módulo y el Mac.

Siguiente sprint propuesto:
- V1, solo cuando se pida. No está empezado.
- El trabajo de los sprints 4 y 5 sigue en el árbol local. El remoto sigue en el commit anterior a estos sprints.
