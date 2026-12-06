# THARVOK V1.1 — informe de pruebas

Fecha: 6 de diciembre de 2026. Editor Unity 6000.3.20f1, batchmode, proyecto `/home/raul/games/THARVOK`. MCP del Editor no disponible.

## EditMode

`/tmp/umbral-v11-editmode.xml`  
Inicio 2026-12-06 18:50:01Z, fin 18:50:02Z.  
**60/60 en verde.** Incluye los 51 anteriores y 9 de `V11RulesTests`.

Cubierto de verdad:

- Precios 10, 15, 23, 34, 51, 76 y, desde la séptima compra, 100, 175, 300, 425 y el tope 500.
- Recluta dirigido: bloqueado con 2 estrellas; con 3 paga el precio redondeado hacia arriba y fija la raza. El contador no cuenta un héroe que no se haya comprado.
- Entrenar 34 veces lleva al nivel 35 y se detiene sin elegir clase.
- Tres oleadas limpias del Paso suman al menos 15 de oro, así que el segundo recluta no depende de dejar el juego horas. Esto es la fórmula, no una partida con las diez tiradas mínimas.
- El botín no se paga si el enemigo escapa. El abandono no cobra. El margen de 75 del jefe solo entra si la oleada se gana. El bonus económico usa `floor(0,25 × botín)`.
- Pasivas, maestría, radio de clérigo, desempate de objetivo y terrenos (al menos dos llanuras y dos especiales).
- 100 objetos en orígenes disjuntos. I001, el alias `blade` e I085 son iniciales. I009 no se compra con estrellas; sí si ya se posee. I100 solo con concesión.
- 18 enemigos, oleada de entrada, desafíos, contratos, secreto I088, héroes únicos dentro de banda, tope de velocidad y resistencia finita.
- Un JSON de perfil V1 sin los campos nuevos conserva oro 40, semilla, atributos y el objeto I009, y fija `purchaseCount` en 1. Al reescribir no vuelve a cobrar.
- La plantilla guarda seis identificadores y no el séptimo. ×3 se rechaza con el tope por defecto; ×4 se acepta cuando el tope es 4.

La expectativa `RecruitCost(11) == 865` pasó a 225 porque la compra 12 ya no sigue `10 × 3^n / 2^n`. El resto de digests de combate no se tocaron.

## PlayMode

`/tmp/umbral-v11-playmode.xml`  
Inicio 2026-12-06 18:50:37Z, fin 18:50:45Z.  
**8/8 en verde:** batalla, menú, compañía, HUD, pausa, taberna y la captura visual. La taberna sigue reclutando por 10 y dejando el oro en 0. El HUD con el botón de autooleada no rompió el hueco del mapa.

Las capturas de QA de sprints cerrados se restauraron después de la pasada. No hay capturas nuevas de jefe, resistencia ni selector de oleada porque esas pantallas no existen.

## Oleadas, misma fecha, editor abierto

MCP del editor en `http://127.0.0.1:8080/mcp`, proyecto THARVOK. El puente de Cursor no llegó al puerto; las pruebas se lanzaron contra ese servidor.

**EditMode 61/61.** Incluye `CampaignWaveTests`: 300 oleadas, totales de oro, vida de jefe, estrellas, checkpoints, orden 1–10 de Vigilia y un solo tipo normal nuevo por oleada. Duración del job 0,7 s.

**PlayMode 8/8** en una pasada de 9,5 s, después de ajustar el rótulo de la primera oleada a Saqueador ×5. Derrota, abandono, taberna y el hueco del mapa siguen en verde. Las capturas de S0, S1 y S3 se restauraron.

## Bestiario

Catálogo reconstruido: enemigos 30 (los 7 anteriores más el bestiario, con un solo `siege`), interfaz 109, efectos 112, audio 21. PlayMode `BestiaryTests` 1/1: los 24 ids tienen sprite distinto, Ghar’Vok mide 512 px y el saqueador sigue en 384, las dos crías y las variantes de fase resuelven, y Azhrak no usa la variante arcana. Captura: `Docs/QA/V1_1/bestiary_24.png`. No se ha jugado una oleada 25/50/75/100 completa.

## Identidad y build Linux

PlayMode `BrandIntroTests.MissingClip_SkipAfterDelay_EntersOnce`: 1/1. Omitir antes de 0,6 s no entra al menú; después, entra una sola vez.

Build `Umbral/Build/Linux x64`: Success. Binario `Builds/Linux/THARVOK.x86_64`. El player se lanzó en ventana 1600×900. A los ~6 s se ve la intro con el botón Omitir (`Docs/QA/V1_1/branding_intro.png`). A los ~14 s el menú ya tiene el logotipo y Jugar, Taberna, Compañía, Códice y Ajustes (`Docs/QA/V1_1/branding_menu.png`). El log del player no registró error de vídeo en esa pasada.

El MP4 H.264 no lo importa este editor ni lo reproduce este player. La pasada que se ve usa el WebM VP8 del mismo plano. Windows, 1280×720, 1920×1080, 2560×1440, Android e iOS: NOT RUN.

## Menú: salir y mapas

PlayMode `MapSelectTests.Menu_ShowsQuit_AndRouteMapsWithStars`: 1/1. El menú muestra Salir (`Docs/QA/V1_1/menu_quit.png`). Jugar abre las tres miniaturas con diez estrellas (`Docs/QA/V1_1/map_select.png`). El bosque bloqueado no cambia de escena. El build Linux posterior terminó en Success y el ensamblado del player incluye `EnsureQuitButton`.

## No ejecutado

- Playtest de los diez peores reclutas contra las primeras oleadas. El combate no despliega reclutas.
- 30 semillas de balance, 50 expediciones, sesión larga a ×4, memoria y FPS.
- Windows, Android e iOS. NOT RUN.
- Cierre inesperado, importación y migración de un archivo real del usuario. La migración probada es un JSON mínimo de schema 1.
