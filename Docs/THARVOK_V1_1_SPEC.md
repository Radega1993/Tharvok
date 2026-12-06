# THARVOK V1.1 — contratos implementados

Este documento registra los contratos nuevos respecto de `Docs/JUEGO.md`. Donde V1.1 no habla, sigue vigente el GDD. Las cifras son valores iniciales, no un balance cerrado.

## Economía

- Compras 1–6: 10, 15, 23, 34, 51, 76. A partir de la 7.ª: `min(500, 100 + 25 × (n − 7))`, con n empezando en 1.
- El contador es `purchaseCount`. No baja. Un héroe gratuito no lo incrementa.
- Recluta dirigido, con 3 estrellas o más: `ceil(precio × 1,5)`, raza elegida, misma cantidad de pasos de semilla (un descarte de raza y las cuatro tiradas de atributos).
- Entrenamiento: +1, +5, +10 y máximo asequible. Se detiene en el nivel 35 y en el 66, antes de la elección.
- Presupuesto de oleada B = `floor(X × G)`, donde X es la fórmula del GDD sin los 75 del jefe. El margen del jefe es `floor((X+75)×G) − floor(X×G)` y solo se paga si la oleada 100 se gana.
- Botín = `floor(0,6 × B)`, repartido por restos mayores (normal 1, élite 3, jefe 8; empate por spawnId menor). La victoria paga `B − botín`. Una fuga no cobra su parte. El abandono no cobra la oleada. El bonus económico no pasa de `floor(0,25 × botín obtenido)`.

## Compañía, velocidad y parada

- Hasta 8 plantillas. Cada una guarda como máximo los seis primeros reclutas, sin duplicar el identificador. No clona objetos.
- Velocidad ×1/×2 siempre. ×3 desde 5 estrellas. ×4 desde 10. El tope vive en la simulación; por defecto sigue en 2 para no abrir ×3 en las partidas actuales.
- Autooleada: solo entre oleadas, con preparación de 1–5 s (por defecto 5). La primera oleada sigue pidiendo acción. Detener apaga el autoavance.

## Pasivas, terreno y objetivo

- Diez pasivas con los tres tramos 1 / 10 / 20. Maestría de atacante +3 % / +5 % / +8 % en los niveles 50 / 85 / 100, sin sumar los tramos. El clérigo suma 0,1 / 0,2 / 0,3 de radio, con tope 6, y no recibe el bonus de daño.
- Korax revela. El gnoll cuenta como máximo dos aliados y no a sí mismo. El goblin tiene tope de oro 2 / 3 / 4.
- Prioridad: avanzado, retrasado, más vida, menos vida, más rápido, blindado, aéreo, élite, apoyo, oculto revelado. Sin candidatos, vuelve a avanzado. Empate: más recorrido, menos vida, spawnId menor.
- Dieciséis peanas por ruta, con al menos dos llanuras y dos terrenos especiales. El bosque solo beneficia a druida, centinela y sus ramas.

## Objetos y metajuego de datos

- 35 iniciales, 30 por estrellas (10/10/10), 15 de jefe, 15 de desafío y 5 secretos. Unión de 100, sin solapes. I001–I003 e I085 son iniciales.
- Estrellas 5: I017, I020, I028, I036, I037, I039, I051, I058, I059, I060.
- Estrellas 10: I061, I066, I067, I068, I069, I071, I073, I074, I075, I076.
- Estrellas 15: I078, I081, I086, I087, I092, I093, I094, I095, I096, I097.
- Una copia ya poseída, o un modelo en `grantedModels`, permite seguir comprando aunque el requisito nuevo no se cumpla.
- Treinta identificadores tienen efecto declarado en `V11Rules.EffectItems`. El motor de combate aún no los aplica.
- Dieciocho arquetipos y la oleada de introducción por ruta. Quince desafíos, seis contratos y cinco secretos tienen su objeto y su oro. Los tres héroes únicos caben en la banda racial (Durn 14/2 y 3/1, Elyra 7/2 y 12/2, Vharok 8/1 y 13/3).
- Resistencia: vida `1,035^(oleada−100)` hasta la oleada 1000, oro extra como máximo +50 %, un enemigo más cada cinco oleadas.

## Lo que este contrato no da por hecho

La simulación de las 15 oleadas del catálogo no reparte el botín 60/40, no coloca a los reclutas, no aplica pasivas ni efectos de objeto y no genera las 100 oleadas. Esos sistemas están en el dominio para no contradecir el GDD cuando se conecten. El estado real está en `Docs/THARVOK_V1_1_STATUS.md`.
