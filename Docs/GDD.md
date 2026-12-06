# Game Design Document 0.1 — Bastiones del Umbral

## Visión
Defiende los pasos comerciales y fortalezas de Gol’wark con compañías de aventureros. Las fuerzas del Umbral avanzan por rutas terrestres/aéreas; el jugador prepara posiciones, mejora habilidades y desbloquea nuevos miembros tras cada campaña. Juego original de estrategia 2D, no adaptación de un juego existente. Título, localizaciones y antagonistas sujetos a aprobación de lore.

**Pilares:** estrategia espacial clara; personajes carismáticos, sin un único equipo dominante; progresión que respeta sesiones cortas; misma experiencia escritorio/móvil. Público casual/medio, partidas de 10–20 min como objetivo.

## Bucle
Menú → compañía (máximo 6 héroes distintos; 3 iniciales) → mapa desbloqueado → preparación (oro, despliegue, inspección) → oleada → pausa táctica/preparación → oleada → victoria/derrota → XP/informe/recompensas → compañía. El jugador puede repetir rutas para probar estrategias. Nunca se exige grind ilimitado para superar una ruta; calibrar victoria con rango inicial.

## Identidad diferenciadora: formaciones y juramentos (V1)
En MVP las unidades ocupan plataformas discretas fuera del camino. Desde V1, el jugador equipa UN juramento antes de la ruta, con ventaja y contrapartida, p.ej. Bastión (mejora +10% ataque en peanas próximas a la puerta, -10% alcance fuera), Vanguardia (10% coste despliegue menos al principio, coste mejora +15%), Vigilia (revela enemigos velados, pero menos oro de inicio). No son mecánicas de TCG ni ventajas monetizadas. Formaciones: dos tipos de apoyos con aura local (cadencia o daño), no buffs globales. Posponer sinergias raciales, árboles complejos y mapas dinámicos hasta que MVP sea divertido.

## Reglas de combate MVP
- Mapa discreto de 20x12; centros de casillas (x+0.5,y+0.5), y crece hacia arriba. Ruta ortogonal de waypoints, entrada x=0, salida x=19, enemigos avanzan por distancia acumulada. Slots fijos; nunca bloquean el camino. No navmesh.
- Equipo de hasta 6 identidades distintas y máximo 8 despliegues simultáneos; **1 copia desplegada por ID en MVP**, por lo que el límite efectivo es 6. Máximo físico de slots preparado para ampliación. No se puede desplegar ID fuera del roster.
- Oro de campaña por bajas y recompensa de oleada; se reinicia cada partida. Nunca existe deuda. Se permite desplegar/mejorar/vender en preparación; durante oleada se mantienen solo inspección, pausa y velocidad. Efectos de una compra solo después de validar comando. Vender devuelve floor(65% del coste invertido efectivo). No vender durante oleada.
- Ataque automático: distancia euclídea desde centro slot a posición enemiga. Prioridad first (mayor progreso acumulado), last, strongest (HP actual), nearest (distancia²), desempate por entityId ascendente. Filtro aire: solo targetsAir=true; unidades antiaéreas también pueden atacar tierra. Aura no ataca. Cada unidad base tiene cooldown inicial 0; no acumula ataques durante ausencia de objetivo.
- Ataques instantáneos en dominio; proyectiles son VFX sin daño propio. Daño = base × multiplicador tier × (1+0.03×(rank−1)) × (1+auraDamage) × (1−resistencia). Resistencias [0,0.90]. Redondear determinísticamente a milésimas o usar punto fijo; HP no negativo. Valores semilla: physical/magic/none.
- Splash: radio effectMagnitude en tiles alrededor de posición objetivo; mismo daño a secundarios elegibles, sin doble daño primario. Slow: fracción de reducción effectMagnitude durante effectSeconds; gana la mayor activa, no se suman. Máx. 50%. Auras con radio = rangeTiles, a unidades atacantes; seleccionar mayor por tipo con cap 25%; sin autobeneficio, sin cadenas. Haste reduce intervalo multiplicando por (1−aura), mínimo 0.20 s. Rangos no escalan en MVP.
- En cada tick: procesar comandos (orden secuencial), spawn, actualizar estados, atacar en orden de entityId, resolver muertes/oro, avanzar enemigos restantes, resolver fugas, comprobar fin. Si vida de puerta =0, derrota prevalece. Cada baja y fuga se liquida una sola vez. No generar oleada siguiente automáticamente en MVP.
- Speed 1x/2x solo afecta ticks por tiempo real; pausa detiene ticks, no cambia resultados. Previsualización alcance e indicador de auto-target al inspeccionar.
- Cada mapa 15 oleadas. Jefes en oleadas 10 y 15. Base comienza con 20 HP, oro según ruta. Victoria si última oleada se agota y puerta >0 HP, derrota HP <=0. Una oleada termina cuando no quedan spawns ni vivos.
- Al inicio del catálogo hay Defensor del Bastión, Arquera de Hoja Clara y Maestra Rúnica Enana. Primera victoria desbloquea IDs con unlockAfterRoute<=1 y ruta 2; segunda desbloquea los restantes y ruta 3. unlockAfterRoute equivale al número de rutas consecutivas completadas; repetir no aumenta el contador.
- Cada unidad del roster recibe XP (10 por oleada completada en balance.json). Recompensa al final de partida o al abandonar deliberadamente; no recompensa por oleadas incompletas. Guardado inmediato del resultado, transactionId runId para evitar duplicación. Rango 1..10; umbral para siguiente rango =70+25×(rank−1); XP sobrante pasa al siguiente; cap no acumula. +3% daño por rango de experiencia (tope +27%); apoyo sin daño no escala: evolución cosmética inicial. Experiencia no sustituye estrategia.
- Mejoras dentro de la partida tier 1/2/3: daño ×1/1.5/2.1; coste base ×0.65 para tier 2, ×1.05 para tier 3 (ceil). Los apoyos no tienen botón de mejora hasta definir su escalado. No venta/colocación por drag obligatorio.
- Sin gacha, tienda real, modo AFK/offline ni servidor inicial. Localización y accesibilidad desde el principio. Auto-wave opcional post-MVP solo en primer plano y con pausa automática al perder.

## Campaña semilla
| Ruta | Entorno | Desafío |
|---|---|---|
| Paso de la Vigilia | Pradera/fortaleza | enseñanza alcance, vuelo, armadura |
| Bosque del Fanal | bosque/ruinas | múltiples recodos, unidades veloces |
| Cornisa de Basalto | ceniza/montaña | peanas costosas, oleadas mixtas, coloso |

Rutas de `routes.json` son geografía jugable provisional, no canon de WARPAZ. La dificultad y los valores son hipótesis, comprobar por simulación y jugadores. 12 unidades, siete arquetipos enemigos, inicialmente una ruta implementada integralmente, después las otras dos mediante datos.

## Pantallas y UX
1. Principal: Jugar/Compañía/Códice/Ajustes; continuar solo si existe guardado.
2. Campaña: mapa tipo pergamino + capítulos, estado 0–3 medallas (base final >=15, >=8, >0), previa de amenazas; no ocultar ruta en scroll horizontal.
3. Compañía: cuadrícula de miniaturas + filtros por raza/clase/rol; equipo persistente siempre visible, selección con tap/click, fichas de info accesibles, indicador aire/daño/alcance.
4. Batalla: mapa ocupa mayor superficie (~70% de altura desktop); HUD compacto arriba: vida, oro, oleada, pausa, 1x/2x; abajo cartas/miniaturas de roster; seleccionar defensor → peanas válidas resaltadas → tap para colocar; selector de objetivo + mejorar/vender en panel contextual. Mostrar coste y motivo de bloqueo. Botón comenzar oleada con enemigo y cantidad previstos. Nunca usar tooltip como único medio.
5. Resultado: victoria/derrota, oleada alcanzada, bajas, fugas, XP/rango, medallas, desbloqueos, repetir/continuar.
6. Ajustes: volumen máster/música/SFX, idioma, tamaño textos, reducción VFX, vibración opcional, calidad, confirmar reset.

Pantalla móvil landscape: priorizar mapa, bandeja inferior scrollable de roster, panel detalle modal/bottom sheet que no cubra selección, botones >=48dp. Safe area; sin funciones exclusivas de hover, teclado o clic derecho. En 4:3 adaptar sin recortar; en ultra-wide conservar proporción campo con letterbox controlado. No zoom obligatorio. Mantener números y color+icono para distinguir roles/estado.

## Arte y audio
Fantasía medieval 2D vista ortográfica superior 3/4, miniaturas de silueta fuerte, paleta piedra/pátina/musgo/bronce, contrastes de equipo azul verdoso vs enemigos rojo cálido. Los retratos fuente son referencia racial (no retratos exactos). Estilo alternativo pixel art coherente sería válido, pero no mezclar atlas incompatibles. Usar PNG prototipo incluido; reemplazar después de validar jugabilidad.

## Retención sin frustración
MVP campaña, códice y progreso limitado. V1 juramentos y objetivos secundarios. V2 nuevos territorios, reliquias y desafíos diarios locales; no comprometer multiplayer/servicios. Métricas locales de pruebas: duración, % victoria, fuga por tipo, daño por ID, oro sobrante, tiempo de decisión, FPS.
