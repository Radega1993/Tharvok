# Desarrollo por sprints y criterios de aceptación
Estimaciones de planificación para una persona con experiencia Unity y ayuda Cursor, no fechas prometidas. 75–130 h para MVP con arte provisional; arte final y V1 adicionales. Iterar si las pruebas demuestran problemas.
| Sprint | Objetivo | Entregable verificable | Horas estimadas |
|---|---|---|---:|
| 0 | Bootstrap y repositorio | Unity versionada, MCP conectado, asmdefs, pipeline de assets, validación | 4–8 |
| 1 | Vertical slice | Mapa 1, 3 unidades starter, spawns básicos, oro, fuga, victoria/derrota, 3 oleadas de fixture | 16–24 |
| 2 | Dominio completo | 12 unidades, 7 enemigos, anti-air, resistencias, efectos, tiers, prioridades y 45 oleadas | 16–24 |
| 3 | Perfil y progresión | Menú/rutas/compañía/medallas/XP/rangos, guardado y recuperación | 12–20 |
| 4 | UI/UX multiplataforma | Menús y HUD adaptativos, touch y safe area, accesibilidad, sonido/VFX | 14–24 |
| 5 | Equilibrio, rendimiento, builds | simulación, QA desktop/mobile, APK, Windows/Linux, iOS export si disponible | 13–30 |
| V1 | Profundidad y polish | juramentos, objetivos, checkpoint, arte final, localización | estimar tras MVP |

## S0
- Registrar versión exacta Unity, módulos instalados, render pipeline, estado Git, MCP tools reales. No instalar paquetes redundantes.
- Copiar assets de starter, configurar Sprite/PPU/pivotes, atlas, audio. Crear escenas Bootstrap/MainMenu/Battle y Build Profiles. Configurar asmdefs, desacoplar.
- `python3 Tools/validate_bundle.py` PASS; Unity compile 0 errors. Crear 1 prueba Domain y 1 PlayMode mínima que cargue escena. Capturar Console/Hierarchy. No entrar S1 si S0 falla.

## S1 vertical slice (primero divertido, luego mucho contenido)
- Usar ruta pass y fixture separado de tres oleadas raider/runner, no editar JSON producción por demo. Mapa 20x12 en cámara. Peanas, tres unidades iniciales, ataques, visuales simples, oro, recompensas, spawn/tick, fugas y final. Escena completa real; no fake HUD ni botón sin lógica.
- Mostrar oro y vida antes/después; impedir doble colocación y compras inválidas. Probar con mouse y simulación touch, tras rotación/resize. Vista rango circular exacta.
- Casos golden: P1 coloca starter y G decrementa; P2 compra rechazada sin cambios; P3 mata y recompensa una vez; P4 fuga resta una vez; P5 final de fixture victoria; P6 puerta a cero derrota; P7 1x y 2x digest idéntico al mismo tick/acciones; P8 pausa congela tick.
- EditMode y PlayMode reales, capturas 1920x1080 y 1280x720. Registro por test. Si no pasa, reparar antes de más contenido.

## S2
- Importar todo catálogo: efectos y perfiles. Fixtures para daño, cooldown, target, splash, slow, auras, antiaéreo, jefe, 15 oleadas, 3 rutas. Validar asset lookups. Refactor sin romper S1.
- Verificar la posibilidad de victoria de primera ruta con starters rank1. Ajustar solo semilla tras simular varias políticas de colocación, mejoras y rutas; ninguna oleada requiere ID bloqueado. Documentar ajustes de balance, no cambiar TCG.

## S3
- Menú, roster, desbloqueos, XP, resultado, medallas, guardado e idempotencia. Probar derrota, repetir ruta, abandonar, cerrar app, archivo truncado, backup y schema nuevo. No reiniciar silenciosamente perfil. No servicios.

## S4
- Layout adaptativo, safe area, touch real, teclado opcional, escala/foco, labels de todos los iconos, contraste y sonido.
- Screenshots matriz: 1920x1080; 1600x900; 1280x720; 1366x768; 2400x1080 landscape; tablet 4:3. Tests de paneles con textos largos. Comprobar que mapa, slots y roster son accesibles.
- Usar art direction como objetivo estilístico, NO como verdad de reglas/medidas. Reemplazar prototipos solo cuando se apruebe arte final.

## S5
- Unity Profiler: tiempo frame y GC con 180 vivos/128 VFX; pool, memoria. Objetivos 60fps desktop, 30fps móvil objetivo con métricas de p95 frame time, sin crash. Probar pause/resume, background, reconexión de UI tras resize.
- Golden seed, test de 100 runs y tres rutas; informe de cobertura, tasa de victoria por política y motivos de fugas. No confundir resultados simulados con playtest humano.
- Builds dev Windows/Linux/Android, abrir en sistema adecuado; iOS export solo si hay herramienta, build/distribución requiere Mac Xcode. Build profile y log. No publicar.
- Acceptance MVP: 3 rutas completas desbloqueables, 12 unidades y 7 enemigos, 45 oleadas, todos los controles funcionales, perfiles reanudables, cero P0/P1, pruebas y captura de builds, asset provenance revisada. Arte prototipo permitido hasta polish.

## Formato obligatorio de cierre por sprint
```
Sprint:
Objetivos / archivos cambiados:
MCP tools reales usadas y resultado:
Unity version / target:
EditMode: PASS/FAIL/NOT RUN (número y XML)
PlayMode: PASS/FAIL/NOT RUN (número y XML)
Console: errores / warnings y evidencia
Resoluciones QA / captures:
Builds: PASS/FAIL/NOT RUN y ruta de log
Regresiones / bloqueos P0-P2:
Decisión PASS o FAIL (motivo):
Siguiente sprint propuesto:
```
No empezar otro sprint sin comunicar el cierre; corregir errores dentro del sprint actual. Prioridades: P0 crash/pérdida datos/compila mal; P1 impide jugar/UX inaccesible; P2 visual/pulido.
