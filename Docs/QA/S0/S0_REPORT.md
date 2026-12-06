# Sprint 0 — Bastiones del Umbral

Sprint: 0
Objetivos / archivos cambiados:
- El proyecto abierto era THARVOK, plantilla 2D multiplataforma recién creada (productGUID b33d6fcf…). No es KARVETH ni WARPAZ. El kit 0.1 estaba anidado en `Assets/Bastiones_del_Umbral`; se colocó como manda el README: `Assets/Umbral`, `Docs`, `Tools`, `SourceArt`, `AGENTS.md`, `README.md`, `PROMPT_CURSOR.md` en la raíz. El kit 0.2 se apartó a `ReferenceKits/Bastiones_del_Umbral_v0.2` para que Unity no importe el concept art ni duplique sprites. Este sprint sigue el GDD 0.1.
- Asmdefs `Umbral.Domain` (noEngineReferences), `Umbral.Application`, `Umbral.Infrastructure`, `Umbral.Presentation`, `Umbral.Editor` y pruebas EditMode/PlayMode.
- `CatalogLoader` + `CatalogValidator`: JSON, ids, slots fuera del camino, rutas 20×12, oleadas 1–15, jefes en 10 y 15, audio PCM, sprites y retratos.
- Editor idempotente `UmbralProjectSetup`: importación de sprites/audio, atlas, catálogo `UmbralAssetCatalog`, escenas Bootstrap/MainMenu/Battle, capas de orden, orientación paisaje y build settings.
- Retratos usados por `units.json` copiados a `Assets/Umbral/Art/Portraits`. Los originales siguen en `SourceArt/Portraits`. El concept art no entra en la escena.
- Flujo MainMenu → Battle sin simulación de combate. UI en español, claves en `Loc`, inglés preparado.

MCP tools reales usadas y resultado:
- Cursor declara `unityMCP` en `http://127.0.0.1:8080/mcp`. Al empezar el sprint el puerto no aceptaba conexiones (`connection refused`) y el namespace estaba en error. El paquete `com.coplaydev.unity-mcp` sí está en el proyecto y compiló; el transporte HTTP no arranca solo (auto-start desactivado por defecto).
- El editor gráfico de THARVOK dejó de refrescar tras el primer error de compilación. Se cerró esa instancia (no había otra del proyecto) y el resto se hizo con el Unity 6000.3.20f1 en batchmode. No se invocó ninguna tool MCP en vivo. `UmbralMcpConnect` queda para el próximo arranque del editor: intenta levantar el servidor local y el puente.
- Herramientas que el paquete trae en código y que no se ejecutaron: escena, jerarquía, assets, consola, tests, capturas, builds.

Unity version / target:
- 6000.3.20f1 (c9ba695d4f07), URP 17.3.0 de la plantilla 2D (no se migró el pipeline). Input System 1.19.0 activo (`activeInputHandler=1`). uGUI/TMP 2.0.0. TMP Essentials importados desde el paquete de Unity.
- Módulos: LinuxStandaloneSupport, WindowsStandaloneSupport, WebGLSupport. Android e iOS no están instalados.
- Producto: Bastiones del Umbral. Orientación LandscapeLeft, retrato desactivado, `runInBackground=false`. Escenas de build: Bootstrap, MainMenu, Battle.
- Evidencia: `Docs/QA/S0/environment.txt`.

EditMode: PASS (4 tests, 0 fallos)
- XML: `Docs/QA/S0/EditMode.xml`
- Log: `Docs/QA/S0/editmode.log`
- `SecondsToTicks_UsesCeilingAt20Hz`, `SeedCatalog_IsValid`, `SlotOnPath_IsRejected`, `MissingSprite_IsRejected`.

PlayMode: PASS (1 test, 0 fallos)
- XML: `Docs/QA/S0/PlayMode.xml`
- Log: `Docs/QA/S0/playmode.log`
- `MainMenu_OpensBattle_WithoutCombat`: menú, CanvasScaler 1920×1080 match 0.5, SafeAreaFitter, cámara ortográfica, Jugar abre Battle, `CombatSimulationEnabled` es falso y el texto de estado es el de sprint 0.

Console: errores / warnings y evidencia
- Compilación final de Domain, Application, Infrastructure, Presentation, Editor y tests: 0 errores CS. El primer intento falló porque el namespace `Umbral.Application` ocultaba `UnityEngine.Application`; corregido en el mismo sprint.
- `python3 Tools/validate_bundle.py`: `PASS structural: 12 units, 7 enemies, 3 maps, 45 waves`.
- Logs de batchmode: `Docs/QA/S0/batch_setup.log`, `editmode.log`, `playmode.log`. Aparecen avisos del host (GTK al cerrar el batchmode y un aviso de licencia del Hub). No hay excepciones de juego en la corrida PlayMode que pasó.
- Jerarquía: `Docs/QA/S0/hierarchy_bootstrap.txt`, `hierarchy_mainmenu.txt`, `hierarchy_battle.txt`.

Resoluciones QA / captures:
- Menú 1920×1080: `Docs/QA/S0/mainmenu.png`. Título y botones en español (Jugar, Compañía, Códice, Ajustes).
- Importación comprobada en metas: unidades PPU 96, pivote (0.5, 0.1), sin mipmaps; césped PPU 64, pivote centro; `click.wav` forzado a mono, ADPCM, descompresión en carga.

Builds: NOT RUN
- S0 no pide ejecutables. Módulos Linux y Windows presentes; Android e iOS ausentes, así que no hay build de esas plataformas. No se firmó ni se publicó.

Regresiones / bloqueos P0-P2:
- P0: ninguno tras la corrección de compilación.
- P1: ninguno en el flujo menú → batalla.
- P2: el puente MCP HTTP no quedó escuchando en esta sesión. Android/iOS sin módulo. El editor gráfico se cerró para poder usar batchmode; hay que volver a abrirlo para seguir en el IDE. Compañía, Códice y Ajustes solo informan que llegan después. No hay simulación, guardado ni pooling todavía.

Decisión PASS o FAIL (motivo):
- PASS. El esqueleto compila, el catálogo semilla valida en Python y en EditMode, y PlayMode recorre menú → batalla sin fingir combate. La evidencia está en `Docs/QA/S0`.

Siguiente sprint propuesto:
- Sprint 1, solo cuando se pida: vertical slice del Paso de la Vigilia con fixture de tres oleadas, oro, fugas y victoria/derrota. No está empezado.
