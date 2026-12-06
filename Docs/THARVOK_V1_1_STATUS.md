# THARVOK V1.1 — estado real

Auditoría del 6 de diciembre de 2026 sobre la rama de trabajo, sin commit. El Editor Unity por MCP no respondió (`user-unityMCP` en error de descubrimiento). La comprobación se hizo con el editor en batchmode.

## Lo que ya había antes de este cambio

| Sistema | Estado previo | Evidencia |
|---|---|---|
| 10 razas, 12 clases, 24 ramas, 100 objetos | Datos y taberna | `v1_*.json`, EditMode de contenido |
| 370 miniaturas y 100 iconos | Vinculados por hojas | `Docs/QA/V1Art/visual_report.txt`, 470/470 |
| Oro de campaña, entrenamiento, equipo | En perfil schema 1 | `TavernBook`, `ProfileCodec` |
| Combate en vivo | 100 oleadas explícitas de `v1_waves.json` por ruta | El catálogo de 15 oleadas sigue en `routes.json` para los digests |
| Estrellas y checkpoints | Primera victoria de campaña, idempotentes | `campaignClears` en el perfil, schema 1 |
| MCP | El editor expone el servidor en el puerto 8080 | El puente de Cursor no conectó; las pruebas de oleadas se lanzaron contra ese servidor |

## Matriz de este prompt

| Requisito | Estado | Acción hecha |
|---|---|---|
| Precio 1–6 y tope desde el 7.º | Hecho | `V1Math.RecruitCost`, contador `purchaseCount` |
| Recluta dirigido | Hecho en reglas y taberna | Visible solo con 3 estrellas. Hoy el perfil sigue en 0 estrellas porque la campaña de 100 no las otorga |
| Entrenamiento +1/+5/+10/máximo | Hecho | Se detiene en 35 y 66 |
| Reparto 60/40 y margen del jefe | Hecho con los importes del JSON | El monedero persistente cobra el botín de cada baja original y el bonus de victoria una sola vez. El contador de la partida sigue empezando en el oro de ruta |
| Plantillas | Parcial | Guarda hasta seis identificadores. No coloca la plantilla en el mapa ni transfiere equipo |
| Autooleada y ×3/×4 | Parcial | Botón real entre oleadas. ×3/×4 existen, bloqueados hasta 5/10 estrellas |
| Pasivas, maestrías, terreno, targeting | Hecho como contrato | La simulación de combate no los consulta todavía |
| 30 efectos de objeto | Catálogo de identificadores | Sin aplicación en el daño |
| Desbloqueo de compra | Hecho | La tienda marca el requisito y `TryRecruitItem` lo respeta. Lo ya poseído sigue comprable |
| 24 enemigos y 300 oleadas | Importadas, `campaign_001` | Un solo id `siege`. 17 enemigos nuevos usan un cuadrado de color hasta que haya arte |
| Desafíos, resistencia, códice, héroes únicos, contratos | Tablas y validación | Sin escena ni concesión en la victoria |
| Informe, export/import, balance de 30 semillas | Ausente | No hay harness nuevo |
| Android/iOS | NOT RUN | No hay módulo de plataforma en este editor |

## Oleadas campaign_001

El JSON `Assets/Umbral/Resources/Umbral/Data/v1_waves.json` es la campaña que abre el menú. No se regenera por semilla y no se vuelve a escalar el preview: la vida es `ceil(base × multiplicador)` y la velocidad es `base × multiplicador` solo en esas oleadas. El prototipo de 15 oleadas permanece en `routes.json`.

Comprobado al cargar: 3 × 100, 1672 enemigos programados por ruta, oro máximo 2753 / 3263 / 3813, jefes 29506 / 37768 / 48685, 440 invocaciones previstas solo en Fanal, 10 estrellas y 10 checkpoints por ruta, un minijefe en 25/50/75 y un jefe en la 100. Las oleadas 1–10 de Vigilia coinciden con el orden del diseño. El desbloqueo es 0 / 5 / 10 estrellas.

No está en la simulación: fases de Varkhul, Ghar’Vok y Kharzeth, regeneración de Mordraíz y Thal’Ruun, ni las crías. El preview las cuenta; no dan oro y no aumentan N. El harness de 30 semillas no se ha ejecutado. Esto no aprueba el balance.

## Bestiario V1.1

Las miniaturas nuevas están en `Assets/Tharvok/Art/Enemies/Painted/V1_1/`. El sprite antiguo de `siege` sigue en su sitio; el catálogo de batalla usa el Ghar’Vok nuevo. Pivote (0.5, 0.21) y 256 PPU. Los 24 ids de campaña resuelven sprite. Las crías, la furia de Ghar’Vok y el Kharzeth alado están importados y no se intercambian todavía, porque la simulación no emite esas fases ni esas invocaciones. `siege_arcane_alt` no está asignado a Azhrak.

En partida, el minijefe se dibuja a 0,92 y el jefe a 1,15, sin tocar la trayectoria. Hay un balanceo corto mientras avanzan y un destello al recibir daño. La fuga usa `sfx_gate_leak`; la oleada 25/50/75 avisa con el sonido de minijefe y la 100 con el de jefe. El mismo cue no se repite antes de 0,2 s (1 s si los efectos están reducidos). Iconos de terreno, modos y overlays están en el catálogo. No hay selector de desafío, resistencia o expedición al que pegarlos, ni peanas pintadas con terreno.

## Decisión

El schema del perfil sigue en 1. Un perfil antiguo se lee, conserva oro, semilla y atributos, toma `purchaseCount` igual al número de héroes y marca como concedidos los modelos que ya tenía. Las estrellas solo se suman la primera vez que se gana esa oleada en campaña.

## Identidad

El nombre de producto es THARVOK. El splash nativo de Unity sigue activo y no se ha metido dentro del vídeo. Después arranca la intro una sola vez, desde Bootstrap, y luego el menú. Volver de la batalla o de la taberna no la repite.

El editor y el player de este Linux rechazan el H.264 del MP4 (`Error while reading movie` al importar; el player dispara el error de vídeo). La intro que se ve es el mismo plano en VP8, `Assets/StreamingAssets/THARVOK_Intro_1080p.webm`, generado desde el 1080p. El MP4 original sigue en `Assets/Tharvok/Video/`. El 720p no entra en este build. Si el vídeo no prepara en 3 s, queda el fotograma estático 1,5 s. Esc, espacio o «Omitir» saltan la intro pasados 0,6 s.

El logotipo del menú es `THARVOK_Logo.png`, 2100×571, sin recorte. Los iconos Standalone usan las variantes opacas 16–1024. Android e iOS no tienen módulo en este editor.

## Menú

El menú principal tiene el botón Salir, debajo de Ajustes. Cierra el player. En el editor sale del modo de juego.

Elegir mapa muestra las tres rutas en fila: la miniatura de `Assets/Tharvok/Art/Maps`, diez estrellas y el nombre. Las estrellas doradas son las oleadas 10, 20, …, 100 ganadas por primera vez en esa ruta. Bosque y Cornisa siguen pidiendo 5 y 10 estrellas; el mapa se ve igual, atenuado, y el clic no entra. El perfil de prueba tenía 0 estrellas, así que las diez salen apagadas.

## Plataformas

Build Linux x64: `Builds/Linux/THARVOK.x86_64`, resultado Success, 6 de diciembre de 2026. La ventana de 1600×900 mostró la intro y, al terminar, el menú con el logo. PlayMode de la guarda de omisión: 1/1. Windows, 1280×720, 1920×1080, 2560×1440, Android e iOS: NOT RUN.
