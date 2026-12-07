# THARVOK — auditoría de la V1 jugable

Fecha: 7 de diciembre de 2026. Estado leído del código y de los JSON que carga la partida, antes de cerrar las habilidades. `Docs/REFERENCIA.md` describe las cifras. `Docs/JUEGO.md` sigue siendo el diseño; donde discrepan, manda el código.

Unity no estaba abierto en esta lectura. Las escenas no se revisaron por MCP en esta pasada. La compilación de las habilidades se anota al ejecutar los tests.

## Qué ya está en la partida

| Funcionalidad | Estado | Dónde |
|---|---|---|
| Tres mapas pintados 24×16, 16 peanas, camino por distancia | IMPLEMENTED | `RouteLayout`, `BattleMapView`, `route_layouts_v1_3.json` |
| 300 oleadas, 24 enemigos, estrellas y checkpoints | IMPLEMENTED | `v1_waves.json`, `CampaignPlan` |
| Oro por baja al perfil; el bonus de cierre no se cobra | IMPLEMENTED | `BattleShellController.NoteKill`, `CreditWave` |
| Niveles 1–99, coste ×8, clase en 36, rama en 67 | IMPLEMENTED | `V1Math`, `TavernBook.TryTrain` |
| Diez razas, tirada por perfil, cien objetos, tres huecos | IMPLEMENTED | `TavernRules`, `v1_items.json`, compañía |
| Doce clases y veinticuatro ramas | IMPLEMENTED | El golpe usa el kit del catálogo. Tests `KitCombatTests` 8/8, incluido el barrido de las 36 |
| Clérigo | IMPLEMENTED | No golpea. Aura de daño y pulso de prisa o de frenado |
| Velocidad ×1–×4, pausa, autooleada a 5 s, arrastre | IMPLEMENTED | `BattleShellController` |
| Autorepetir al perder: no, checkpoint o desde el principio | IMPLEMENTED | `Profile.AutoRepeat` |
| Primera explicación y recluta forzado si nadie golpea | IMPLEMENTED | `MainMenuController`, `GrantRecruitGold` |
| Goblin de nivel 10, una vez por perfil | IMPLEMENTED | `TryGiftGoblin` |
| Prioridad primero, último, más fuerte, más cercano, voladores, más débil, armadura, resguardo y élite | IMPLEMENTED | El botón recorre las nueve. El centinela sale apuntando a voladores |
| Antiaéreo | PARTIAL | `TargetsAir` existe. Si la oleada trae un volador y una unidad no le alcanza, la previsión lo dice. No hay una regla nueva que impida el cuerpo a cuerpo |
| Alcance al seleccionar | PARTIAL | Hay rango al colocar. No hay previsión del camino ni color de peana |
| Estadísticas de combate por héroe | PARTIAL | El cierre lista daño y bajas de quien golpeó. No hay DPS, críticos ni atribución de aura |
| Calidad de la tirada, proyección y entrenamiento en lote | IMPLEMENTED | La ficha muestra la letra y la fuerza y magia a 36, 67 y 99 con el equipo puesto. El lote se detiene antes de la clase y de la rama |
| Comparador y cinco formaciones | PARTIAL | Cada objeto libre muestra el cambio de F, M, alcance y recarga frente al hueco que ocuparía. Las cinco formaciones guardan la última colocación |
| Farming, oro por minuto e historial | IMPLEMENTED | La parada sigue en Ajustes. El oro por minuto usa el reloj real. El historial guarda las doce últimas partidas |
| Códice de la campaña | IMPLEMENTED | Con la campaña cargada lista los 24, su rango y el primer efecto. Sin campaña sigue el prototipo |
| Tutorial | PARTIAL | Se puede saltar desde la compañía y queda en el perfil. No hay pasos de juego |
| Previsión de la oleada y cierre | PARTIAL | Antes de empezar se listan hasta cuatro grupos. El cierre añade el daño de cada héroe |
| Feedback de habilidades, números de daño, audio de cada efecto | PARTIAL | El daño flota sobre el golpe, el veneno y el salpicado. No hay un audio distinto por efecto |
| Guardado local versionado con copia | IMPLEMENTED | Esquema 1. Formaciones, paradas de farming y el salto de la guía se escriben y, si faltan, valen vacío o cero |
| Comportamiento especial de enemigos | IMPLEMENTED | `FoeTraitReader` copia `effects` y `BattleSimulation` los aplica. Ver `Docs/V1_ENEMY_BEHAVIOURS.md` |
| Tests de campaña, taberna, mapas y flujo | PARTIAL | `KitCombatTests` 8/8 y `V1RemainderTests` 12/12 pasaron. La suite completa y el camino pintado no se reejecutaron |
| Simulador de balance sin interfaz | MISSING | |
| Android e iOS | UNVERIFIED | Los módulos no están instalados en este editor |

## Diferencias con Docs/JUEGO.md

- El nivel máximo jugable es 99, no 100.
- El entrenamiento usa la curva del documento multiplicada por 8.
- El oro del perfil entra por cada baja. El bonus de cierre se calcula y no se ingresa.
- La batalla siempre permite ×1–×4. El tope de diseño ×2 queda en el prototipo.
- La compañía equipa. El gremio entrena y renombra. No hay un equipo activo distinto de los héroes reclutados.
- El códice y `enemies.json` son el prototipo de 15 oleadas. La campaña es `v1_waves.json`.
- Las habilidades de cada N ataques, el aura y los pulsos sí se ejecutan. La regla queda en `Docs/V1_COMBAT_SPEC.md`.
- La resistencia se corta al 90 % en el golpe. `v1_economy.json` todavía dice 85 %.
- `balance.json` deja la recarga mínima del prototipo en 0,2 s. El héroe ya sale de la ficha con suelo 0,35 s.

## Qué no se toca en esta fase

Fórmula de entrenamiento, precios de recluta y de objetos, bandas raciales, botines, escalado de las 300 oleadas y el bonus de cierre. Los perfiles viejos siguen leyéndose: los campos nuevos tienen valor por defecto.
