# Arquitectura y contratos de implementación

## Stack y decisiones
Unity 6 LTS (usar versión exacta instalada, compatible con módulos de destino), 2D built-in o URP 2D si ya viene con plantilla; no migrar render pipeline por capricho. uGUI + TextMeshPro + Input System; Unity Test Framework. Preferir implementación por C# y ScriptableObjects de configuración, datos de contenido JSON versionado para actualizaciones. Sin ECS/DOTS/Addressables para MVP, sin librerías externas. No dependencia de KARVETH: reutilizar solo contenido y conocimiento arquitectónico.

## Estructura sugerida
```
Assets/Umbral/
  Domain/         Umbral.Domain.asmdef (noEngineReferences)
    Combat/ Entities/ Commands/ Events/ Progression/
  Application/    Umbral.Application.asmdef (ref Domain, noEngineReferences)
    BattleSession/ Catalog/ SaveContracts/
  Infrastructure/ Umbral.Infrastructure.asmdef (ref Application, Domain)
    Json/ FileSave/ UnityAdapters/
  Presentation/   Umbral.Presentation.asmdef
    Bootstrap/ Battle/ UI/ Audio/ Input/
  Editor/         Umbral.Editor.asmdef (Editor only)
  Scenes/ Bootstrap.unity MainMenu.unity Battle.unity
  Prefabs/ Units/ Enemies/ UI/
  Art/ Audio/ Resources/Umbral/Data/
  Tests/ EditMode/ PlayMode/
Docs/ SourceArt/ Tools/
```
Dependencias Domain←Application←Infrastructure/Presentation. Presentation usa composición en Bootstrap; Infrastructure no conoce Presentation. Domain no usa Unity ni serializers. DTO de JSON separado de modelo validado. Evitar asmdefs circulares. Editor tools reproducibles e idempotentes: no reconstruir arte ni escenas ajenas.

## Interfaces
- `Catalog.Load()` en Application sobre IContentSource (Resources TextAssets en Unity), validación completa antes de partida. JsonUtility con wrapper items (no diccionarios) o parser existente comprobado; campos serializables, no leer JSON dentro del tick.
- `BattleSession.Create(routeId, rosterIds, rankSnapshot, seed, runId)`.
- `TryExecute(command)` => accepted/reason/events. Commands: Place(unitId,slotId), Upgrade(entityId), Sell(entityId), SetPriority(entityId,mode), StartWave, TogglePause, SetSpeed(1|2). Identificador secuencial; no confiar en UI. Pause/speed desde controlador del reloj de Application, no cambian reglas.
- `Tick()` consume un paso de 1/20 s, produce eventos (Spawned, UnitPlaced, Attacked, Damaged, Killed, Leaked, WaveEnded, RunEnded...). Exponer snapshots inmutables/read-only; presentación interpola sin decidir impacto, salud u oro.
- EntityId autoincremental estable por run. IRandom seed explícita si se añade aleatoriedad; no es necesaria para semilla inicial. StateDigest ordenado para test de determinismo; no usar hash de objetos ni GetHashCode aleatorio.
- Movimiento continuo a lo largo de segmentos ortogonales; clamp distancia al total, no saltar segmentos al usar 2x. Posiciones en unidades de casilla; usar doubles/fijos según consistencia y pruebas. Convertir segundos a ticks con ceil; spawns ordenados por startTick, groupIndex, ordinal. Limitaciones: max 180 enemigos simultáneos, no descartar spawns por exceder límite; diseño valida y en caso de catálogo inválido no arranca.
- Actualización de cámara y render independiente; max 128 proyectiles visuales, si pool lleno omitir VFX sin alterar combate. No Instantiate/Destroy por ataque, pooling enemigos/proyectiles/UI filas.
- Estados: Preparing → Running → Preparing (siguiente wave) o Victory/Defeat. Paused como estado overlay con estado anterior; final terminal no admite acciones de combate.
- Presentation: selección del roster -> highlight slots -> comando -> actualiza solo si accepted. Dialog de derrota/recompensa disparado una vez. EventSystem + InputSystemUIInputModule, comprobar si clic/tap está sobre UI antes del raycast mundo. El mismo selector para ratón y touch, sin clicks duplicados.
- Runtime loader carga JSON semilla desde Resources; sprites/AudioClips mediante referencias de catálogo ScriptableObject creado por Editor, no por path de Assets en Player. Copiar retratos seleccionados a Assets/Umbral/Art/Portraits mediante Editor o script local (SourceArt es archivo maestro). Resolver id a referencia; placeholder neutro y warning único para arte faltante, error fatal para datos inválidos.
- Cámara ortográfica tipo top-down. Tilemap/Grid o SpriteRenderer para 20x12; no colisiones usadas para rules. Una SpriteRenderer por camino/casilla equivalente; hacer batching, atlas sprite. Sorting layers Ground/Road/Props/Units/FX.
- UI canvas Screen Space Overlay, referencia 1920x1080, match 0.5 base, anchors. SafeAreaFitter en raíz; recalcular si dimensiones/safeArea cambian. LayoutGroup + tamaños mínimos, no posiciones absolutas a resolución fija. Textos legibles, localized strings.

## Guardado local
Persistir en Application.persistentDataPath (no ruta fija): profile.json + .bak + .tmp. Write temp, flush, reemplazo atómico cuando plataforma lo soporte; si no, fallback move con backup y recuperación documentada. Nunca escribir dentro de Assets. Serializar con DTO de schemaVersion 1, profileId UUID, createdUtc, lastPlayedUtc, xp/rank por unitId, roster, completedRouteIds, medalsByRoute, settings, processedRunIds. Roster validado con catálogo y desbloqueos. Migration pipeline versionada y backup (si versión superior, no sobreescribir). Al arrancar: primary válida -> cargar; si inválida, intentar backup; si ambos corruptos, informar y ofrecer perfil limpio previa confirmación. No wipe silencioso. Reconciliar resultado runId idempotente; guardar resultado como una transacción de perfil. No guardar progreso de oleada activa en MVP; mostrar aviso si abandonar app, iniciar batalla desde cero en regreso. Pausar al fondo/pérdida de foco; guardar perfil/ajustes, no farmear en background. V1 añade checkpoint entre oleadas y recuperación. PlayerPrefs solo opcional para preferencias no críticas, nunca progreso principal.

## Desktop / mobile
- Build profiles: Windows x64, Linux x64, Android ARM64 (AAB release / APK QA), iOS ARM64 (export Xcode). landscape left/right, desactivar portrait. No usar rutas absolutas ni APIs exclusivas de Windows.
- Windows/Linux: 1920x1080, 1600x900, 1280x720, 1366x768, 2560x1440; fullscreen/ventana. Mouse, teclado opcional (Space siguiente/pausa según estado; Esc menú; 1–6 selección).
- Android: touch real 16:9, 20:9, safe area notch/gestos; probar teléfono modesto y tablet 4:3. Target/SDK/NDK según versión Unity instalada y requisitos tienda al publicar. Android Build Support con SDK/NDK/JDK en Hub. No publicar ni firmar por defecto.
- iOS: preparar Build Profile, Input System y settings compatibles; build/sign/distribución requieren entorno macOS/Xcode y credenciales del propietario, no asumir que se dispone desde Kubuntu. QA en dispositivo real; marcar pendiente si no existe Mac.
- Frame pacing: objetivo desktop 60 FPS, móvil 30 FPS estable en dispositivo objetivo (60 opcional). Simulación 20 Hz independiente. Limitar catch-up por frame, mantener backlog hasta recuperar; no perder ticks. maxDelta real y pausa explícita al volver de background. Evitar GC en tick y pooling.
- Texturas: prototipo sprites PPU64 terreno y 96 para miniaturas; pivote bottom center para personajes y props; cámara escala por mapa. Mobile atlas máx 2048, sin mipmaps para sprites UI, aspect ratio preservado; compresión por plataforma tras prueba visual. Audio WAV original -> import compression Vorbis para música futura, PCM/ADPCM cues cortas. Verificar licencia fuentes (usar TMP default para prototipo).

## Pruebas
Domain: placements, roster/coste/slot/ocupación, venta/refund, tiers, cooldown, prioridad/tie break, físicas/magia, anti-air, splash/slow/aura, spawn, fugas/vida, oro no duplicado, oleada/jefe, victoria/derrota, pause/speed/determinism. Saves: roundtrip/migración/corrupto/recovery/idempotencia. App: catálogo y referencias. PlayMode: flujo menú→partida→resultado, input touch simulation, reconexión de pantalla, pooling, no logs rojos. Benchmark 100 simulaciones con seeds reproducibles si RNG activo; política de colocación documentada, no afirmar que son partidas humanas. Incluir 3 escenarios deterministas de regresión.
