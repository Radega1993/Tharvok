# THARVOK — Documento de diseño del juego V1

**Estado:** especificación funcional y propuesta de balance inicial para implementación  
**Versión:** 1.0 · 6 de diciembre de 2026  
**Universo:** Gol’wark  
**Motor:** Unity · 2D · escritorio Windows/Linux y móvil Android/iOS, orientación horizontal  
**Modo:** un jugador, offline, perfil local, sin servidor, multijugador, tienda de dinero real ni monetización en V1.

> Este documento sustituye las reglas de prototipo v0.2 (15 oleadas, héroes predefinidos y ascensos 15/35). Conserva el arte, las tres rutas y sus geometrías cuando sean compatibles. Las cifras nuevas que no estaban fijadas por el diseñador son valores de balance propuestos para V1: deben validarse mediante simulación y playtesting antes de publicar. No implican que estén implementadas.

## 1. Visión y pilares

THARVOK es un juego de defensa de rutas con progresión RPG persistente. El jugador recluta aventureros en la Taberna, forma una compañía de hasta seis personajes, los equipa y defiende caminos del mundo de Gol’wark durante 100 oleadas por ruta. Cada recluta es único por raza y atributos generados. La estrategia consiste en elegir qué personajes entrenar, su especialización definitiva, equipamiento, posición y sinergias. Las derrotas permiten reintentar desde hitos, conservando el avance de la cuenta.

- **Fácil de jugar, difícil de dominar:** controles sencillos, combate automático, decisiones entre oleadas.
- **Progresión permanente:** oro, personajes, niveles, objetos y estrellas sobreviven a la derrota.
- **Identidad:** razas, clases y ambientación de Gol’wark; arte pictórico medieval fantástico propio.
- **Sin obligaciones online:** todo funciona sin red, sin cuenta externa ni compras reales.
- **Diseño orientado a campañas largas:** las estrellas desbloquean rutas; la repetición genera oro, no estrellas adicionales.

### 1.1 Alcance cerrado de V1

| Sistema | Contenido |
|---|---|
| Rutas | 3, cada una con 100 oleadas y jefe final |
| Razas | 10 |
| Personajes reclutables | Instancias procedurales únicas, sin catálogo cerrado de héroes |
| Compañía y despliegue | Hasta 6 personajes distintos simultáneamente |
| Niveles | 1–100 |
| Clases de rango I | 12, elección única en nivel 36 |
| Especializaciones de rango II | 24, dos por clase, elección definitiva en nivel 67 |
| Objetos | 100 modelos de equipamiento, compras repetibles |
| Moneda | Oro persistente compartido |
| Estrellas | 30 máximas (10 por ruta) |
| Checkpoints | Tras oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90 y 99 |
| Combate | Automático; objetivo, posicionamiento, pausa, velocidad ×1/×2, autooleada |
| Perfil | Un perfil local, guardado automático, progreso y récords |
| Fuera de alcance | PvP, nube, servidor, tienda real, anuncios, comercio, venta de objetos/reclutas, crafting, respec, eventos live, progreso offline |

El rango II forma parte de la especificación de V1, aunque todavía no está en la partida actual. Debe implementarse para cerrar V1.

## 2. Bucle de juego y pantallas

1. Crear perfil: 10 de oro, sin personajes ni objetos, 0 estrellas.
2. Taberna: reclutar el primer aventurero por 10 de oro (obligatorio para poder jugar).
3. Compañía: formar equipo, consultar atributos, entrenar y equipar.
4. Jugar: seleccionar ruta desbloqueada y punto de inicio disponible.
5. Preparación: elegir/colocar hasta seis miembros de compañía y prepararlos.
6. Iniciar oleada; defender, mover personajes y observar el combate.
7. Al superar la oleada: cobrar oro, registrar récord y, si procede, estrella/checkpoint.
8. Preparar la siguiente o salir de forma segura. En derrota, reintentar o volver al menú.
9. Volver a la Taberna o Compañía con el oro acumulado, mejorar el equipo y continuar.

### 2.1 Menú

| Pantalla | Funciones |
|---|---|
| Jugar | Tres rutas, estrellas totales, récord, checkpoints disponibles, botón jugar/retomar |
| Taberna | Reclutar, mostrar coste siguiente, catálogo de 100 objetos, comprar, inventario resumido |
| Compañía | Hasta seis héroes preparados, ficha, equipo y formaciones |
| Gremio | Todos los reclutas, búsqueda, entrenamiento, clase y calidad de tirada |
| Códice | Razas, clases, especializaciones, enemigos descubiertos, reglas, estrellas y objetos |
| Ajustes | Música/efectos, idioma ES (arquitectura localizable), calidad, accesibilidad básica, confirmación de borrado de partida |

La Taberna no se abre desde una batalla activa. En preparación de batalla se permite gastar oro en entrenamiento y modificar equipamiento de inventario existente; para reclutar o comprar hay que volver al menú. El oro es siempre el mismo saldo.

## 3. Rutas, oleadas, estrellas y checkpoints

| ID estable | Ruta | Requisito | Oleadas | Estrellas |
|---|---|---:|---:|---:|
| pass | Paso de la Vigilia | 0 | 100 | 10 |
| forest | Bosque del Fanal | 5 | 100 | 10 |
| ridge | Cornisa de Basalto | 10 | 100 | 10 |

Los tres mapas conservan la geometría 24 × 16 del pack, sus rutas curvas y 16 peanas fuera del camino. El trazado es dato lógico independiente del fondo gráfico. El movimiento enemigo sigue una curva muestreada por distancia de recorrido; la colisión visual del arte nunca determina el camino. Las peanas son posiciones válidas predefinidas. No se colocan fichas en el camino, sobre decoración bloqueante ni sobre otra ficha.

### 3.1 Estrellas y récord

- Cada primera superación de las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 de una ruta concede **1 estrella permanente**.
- Repetir una oleada ya superada, una ruta o un checkpoint sí da oro por nueva victoria de oleada, pero nunca otra estrella por un hito previamente registrado.
- Las estrellas no se gastan; desbloquean rutas por el total acumulado. Ejemplo: 5 estrellas en la Vigilia abren el Bosque; 5 adicionales en cualquier ruta abren Cornisa.
- Checkpoint 99 no concede estrella. El jefe de la oleada 100 sí la concede al vencer por primera vez.
- El récord local guarda la mayor oleada superada en cada ruta, número de intentos, victorias de ruta, estrellas únicas y mejor resultado continuo desde oleada 1 (solo informativo).
- Una ruta se considera completada al superar la oleada 100, incluso iniciando desde un checkpoint legítimo. El récord continuo distingue ganar sin reinicio.

### 3.2 Checkpoints y salida

Al superar un hito se desbloquea permanentemente su checkpoint (tras 10–90, múltiplos de diez, y tras 99). El selector permite empezar en la oleada 1 o desde la siguiente oleada de cualquiera de los checkpoints alcanzados. No se puede desbloquear un checkpoint saltando directamente a él.

| Superación confirmada | Inicio habilitado |
|---|---:|
| 10 | 11 |
| 20 | 21 |
| … | … |
| 90 | 91 |
| 99 | 100 |

- Toda nueva sesión, incluida la iniciada en checkpoint, comienza con 20 de vida de puerta, sin enemigos y en preparación.
- Si pierdes, puedes elegir reintentar desde el último checkpoint desbloqueado de la ruta o elegir otro anterior/volver al inicio.
- Los checkpoints conservan el perfil actual (oro, nivel, clases, objetos y estrellas), no una copia antigua. El reinicio nunca devuelve el oro gastado ni rebaja personajes.
- Tras finalizar una oleada, guarda también la oleada siguiente de esa sesión, vida de puerta y posiciones para **continuar** si se sale en preparación.
- Salir durante una oleada requiere confirmar abandono. No concede su recompensa, conserva lo confirmado antes y no guarda enemigos a mitad de simulación; al volver se parte desde un checkpoint o estado de sesión seguro. Si se cierra inesperadamente, restaura la preparación anterior a la oleada (misma vida y semilla), sin recompensa de la oleada interrumpida.
- Cambiar de ruta descarta la sesión suspendida anterior tras confirmar; el progreso permanente permanece.

## 4. Combate y estados

### 4.1 Estados de sesión

```mermaid
stateDiagram-v2
    [*] --> Preparacion
    Preparacion --> Activa: iniciar
    Activa --> Preparacion: oleada vencida 1-99
    Activa --> Derrota: puerta = 0
    Activa --> Victoria: vencer oleada 100
    Preparacion --> Suspendida: salir
    Suspendida --> Preparacion: continuar
    Derrota --> Preparacion: reintento checkpoint
    Victoria --> [*]
    Derrota --> [*]
```

La pausa es una propiedad del estado Activa, no un resultado ni una preparación. En pausa se detiene el tiempo de simulación, generación de enemigos, ataques y efectos. La velocidad ×2 duplica el tiempo lógico de juego; no altera intervalos relativos, probabilidades ni pagos. El modo automático inicia la siguiente oleada tras 5 segundos de preparación, salvo que se abra una ficha, se esté arrastrando una unidad o haya una elección pendiente de clase; se puede desactivar en cualquier momento. La oleada inicial se inicia siempre manualmente.

### 4.2 Compañía y despliegue

- El jugador puede poseer más de seis reclutas, pero selecciona hasta seis para la compañía activa. Nunca puede desplegar dos veces la misma instancia. Dos personajes de la misma raza son válidos.
- El recluta se identifica por UUID, no por raza ni clase. Colocar, mover o retirar en preparación es gratis.
- En preparación se puede cambiar la composición entre los reclutas poseídos, entrenar, elegir clase, equipar, desequipar y colocar/retirar.
- Durante oleada activa se permite **mover arrastrando** un personaje desplegado a otra peana válida vacía, incluso en pausa (orden aplicada al soltar). No se permite reclutar, sustituir miembros, retirar unidades, modificar equipo o entrenar. Para evitar abuso de ataques, mover conserva recarga restante; impone pausa de ataque de 0,75 s de simulación (si la recarga restante es mayor, se conserva); no reinicia habilidades.
- En móvil hay alternativa al arrastre: tocar ficha y después peana válida. Destino ocupado/inválido restaura origen sin coste ni perder personaje. El rango se dibuja al seleccionar, no permanentemente.
- Sin fichas desplegadas no se puede iniciar oleada. El límite de seis incluye clérigos.
- Los personajes no reciben daño ni mueren: los enemigos avanzan hacia la puerta. La armadura/equipo aporta atributos de combate, no puntos de vida personales.
- Vida inicial de puerta 20, máximo 20; no se restaura al superar oleada; el reinicio de sesión sí la restaura. Los enemigos que alcanzan el final desaparecen y restan su daño a puerta. Puerta a 0 implica derrota inmediata, incluso si era el último enemigo.

### 4.3 Selección de objetivo y ataques

**Unidades de mapa:** 1 casilla = 1 unidad lógica. Alcance es radio euclídeo desde el centro de la peana al centro del enemigo. Ataques automáticos; se elige objetivo válido más avanzado en distancia de camino; empate, menor HP restante; último desempate, ID de aparición. Si no hay objetivo válido, la recarga puede quedar lista, pero no se acumulan ataques. Recalcular al atacar; no afectar objetivos fuera de alcance.

Los proyectiles visuales son presentación; el impacto se resuelve en el tick de ataque (evita diferencias en velocidad, FPS o dispositivos). Solo los enemigos vivos pueden recibir ataques; múltiples ataques se resuelven por orden estable de ID del atacante.

Se distinguen enemigos terrestres y aéreos. Cada recluta posee alcance, recarga y ambos poderes; puede atacar terrestres y aéreos por defecto para evitar bloquear un perfil aleatorio. Centinela y sus ramas tienen prioridad aérea y bonus especial cuando proceda. Los efectos de área afectan a ambos tipos salvo indicación contraria. Las ilustraciones no determinan capacidades.

### 4.4 Recursos de tiempo

- Simulación de paso fijo recomendado de 0,05 segundos; eventos y desempates deterministas.
- Velocidad ×1 o ×2. La pausa congela temporizadores; la preparación no consume tiempo de simulación.
- Antes de cada oleada: se limpian efectos sobre enemigos, se reinician contadores por oleada de las habilidades, ataques listos al inicio. Los efectos de compañero se recalculan a partir del despliegue y equipamiento.
- No existe maná ni botón de habilidad manual en V1. Todas las habilidades son pasivas o se disparan automáticamente por recarga/ataques.

## 5. Oro, Taberna y economía

### 5.1 Moneda única

Oro entero no negativo, persistente en el perfil. Se obtiene **al vencer oleadas** (incluidas repetidas) y se gasta en reclutar, comprar objetos y entrenar. No hay dos saldos separados. En batalla no se pueden comprar objetos ni reclutas; únicamente entrenar/equipar en preparación. Fallar oleada no paga (sin oro por muertes sueltas); abandonar tampoco. Así no hay duplicación por cerrar el juego durante una recompensa. No existe interés, venta, devolución ni recompensa AFK.

### 5.2 Reclutamiento

La partida nueva dispone de 10 monedas; el primer personaje cuesta exactamente 10. Los reclutas se generan en nivel 1, sin clase ni objetos.

```
costeReclutar(n) = redondeo_mitad_arriba(10 × 1,5^n)
n = número histórico de reclutamientos confirmados del perfil
```

Se calcula a partir de la expresión sin redondeos intermedios. No usar el coste anterior multiplicado por 1,5: daría 35 en lugar de 34 tras el tercer coste. Para evitar problemas de coma flotante se puede usar 10×3^n/2^n con enteros de precisión suficiente. Si el precio supera el máximo representable por el saldo (entero largo), mostrar no asequible sin desbordamiento ni truncado.

| Recluta | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Oro | 10 | 15 | 23 | 34 | 51 | 76 | 114 | 171 | 256 | 384 | 577 | 865 |

El coste no depende de raza ni calidad. Se muestran coste siguiente y probabilidades (10% por raza). Si no hay saldo, no se genera ni consume RNG. Confirmar la compra es transacción indivisible: descontar, generar recluta, incrementar contador y guardar. Cerrar/reabrir no permite repetir una compra anterior. El jugador no puede escoger raza ni cambiar la tirada.

### 5.3 Recompensa por oleada propuesta

```
Oro(w,r) = floor((6 + floor((w-1)/3) + floor(N(w)/4)
                  + (w % 10 == 0 ? 8 : 0) + (w == 100 ? 75 : 0)) × G[r])
G[pass]=1,00; G[forest]=1,20; G[ridge]=1,40
N(w) = cantidad de enemigos realmente programada para la oleada (incluido jefe).
```

Pago una vez por evento de victoria de oleada en cada intento (no al empezar ni por enemigo). Una estrella no incluye pago aparte; el oro ya aumenta en hitos. La derrota conserva todo oro agregado en oleadas previas. La fórmula es configurable, no promesa de balance verificado.

### 5.4 Entrenamiento

Nivel máximo 100. Cada compra aumenta exactamente un nivel, con coste creciente e independiente de raza o calidad del recluta. Sin XP automática ni nivel de cuenta.

```
costeNivel(n) = 2 + floor((n-1)/8) + floor((n-1)^2/500)
n = nivel actual, 1 ≤ n ≤ 99
```

Los niveles 36 y 67 cuestan lo mismo que un nivel normal según fórmula, pero exigen confirmar clase o especialización en la misma transacción. Las elecciones no cuestan adicionalmente. Ejemplos: 1→2 = 2 oro; 35→36 = 8; 66→67 = 18; 99→100 = 33. A nivel 100 botón desactivado. Mostrar siempre coste, saldo y vista previa del resultado.

El entrenamiento múltiple (×1, ×5, ×10, máximo asequible) es opcional V1; si existe, se detiene antes de cruzar una elección de clase que deba confirmarse. Si se cancela, no paga ese nivel. No permiten sobrepasar 100. Sin saldo, operación sin cambios.

## 6. Generación de personajes, razas y atributos

### 6.1 Génesis determinista

Al crear perfil se genera y guarda una semilla de perfil de 64 bits. Para cada reclutamiento se deriva una semilla estable del par (semillaPerfil, índiceRecluta) mediante algoritmo fijo versionado (por ejemplo SplitMix64 para derivación y PCG32 para tiradas; no usar GetHashCode ni UnityEngine.Random global). Cada raza tiene idéntica probabilidad: 1 de 10. Las tiradas enteras son uniformes e inclusivas. Se fijan una vez raza, cuatro números de poder, recarga y alcance racial (recarga/alcance fijos por raza V1, no tirados). Guardar además los valores resultantes, no regenerar al cargar.

Orden de tiradas: raza, base física, crecimiento físico, base mágica, crecimiento mágico. El UUID y nombre de presentación (p. ej. «Elfo #003», renombrable sin efecto) no alteran la secuencia RNG. Independencia de tiradas: puede haber dos excelentes o dos débiles de la misma raza.

### 6.2 Razas

| Raza | Físico base | Crec. físico | Mágico base | Crec. mágico | Recarga (s) | Alcance base |
|---|---:|---:|---:|---:|---:|---:|
| Enano | 8–14 | 2–3 | 1–5 | 0–1 | 1,25 | 2,6 |
| Elfo | 5–10 | 1–2 | 6–12 | 1–2 | 1,00 | 3,4 |
| Groshak | 9–15 | 2–3 | 3–8 | 1–2 | 1,45 | 2,7 |
| Korax | 6–11 | 1–2 | 4–9 | 1–2 | 0,95 | 3,5 |
| Lincer | 6–11 | 1–2 | 5–10 | 1–2 | 0,90 | 3,1 |
| Goblin | 3–8 | 1 | 7–13 | 2–3 | 1,15 | 3,0 |
| Draxxis | 4–9 | 1–2 | 7–13 | 2–3 | 1,30 | 3,2 |
| Humano | 5–11 | 1–2 | 5–11 | 1–2 | 1,10 | 3,0 |
| Orco | 10–16 | 2–3 | 1–5 | 0–1 | 1,20 | 2,5 |
| Gnoll | 7–13 | 1–2 | 2–7 | 1 | 0,85 | 2,8 |

IDs raciales estables en el orden de la tabla: dwarf, elf, groshak, korax, lincer, goblin, draxxis, human, orc, gnoll. Rangos de atributos proporcionados por el diseñador. Recargas y alcances son propuesta inicial: Groshak y orco golpean fuerte, Lincer y Gnoll son rápidos, Korax/Elfo cubren largo alcance; Goblin y Draxxis son especialistas mágicos. Ajustarlos tras las pruebas sin alterar las tiradas ya guardadas.

### 6.3 Fórmulas

```
F_n = F_base + (n−1) × F_crecimiento
M_n = M_base + (n−1) × M_crecimiento
F_total = F_n + suma(F_objetos)
M_total = M_n + suma(M_objetos)
Recarga = max(0,35, RecargaRacial × (1 − clamp(reducciones, 0, 0,40)))
Alcance = clamp(AlcanceRacial + alcanceObjetos + alcanceClase, 1,0, 6,0)
```

Las magnitudes de F/M son enteras base y equipo. Los bonus de clase modifican eficacia, no cambian ni regeneran los cuatro números ni sus crecimientos. Los porcentajes de recarga de clase/equipo se suman antes de limitar al 40%. No se redondea el daño hasta la visualización; internamente precisión fija o double determinista. Ejemplo del usuario: elfo 7+1 y 10+2 tiene F/M 7/10 al nivel 1, 42/80 al 36 y 73/142 al 67.

### 6.4 Tipo de ataque, daño y resistencias

| Estado | Daño bruto de ataque directo antes de bonus |
|---|---|
| Sin clase (niveles 1–35) | 0,5 × F_total físico y 0,5 × M_total mágico |
| Clase física | F_total físico |
| Clase mágica | M_total mágico |
| Clase mixta | 0,5 × F_total físico y 0,5 × M_total mágico |
| Clérigo y ramas | No ataca; F_total y M_total siguen existiendo para ficha, no se consumen como daño |

El daño resultante es la suma de componentes procesadas separadamente. Ante una resistencia física RF y mágica RM (0 a 0,85):

```
D = max(0, D_fisico × (1−RF) + D_magico × (1−RM))
```

Bonus ofensivos propios de clase y aura se aplican multiplicativamente al bruto (1+bonusClase)×(1+aura), excepto los específicos de un efecto. Reducción de resistencia resta puntos porcentuales antes de calcular daño, mínimo 0. Los críticos son exclusivos de clase salvo efectos explícitos y afectan a golpe directo, no a DoT/salpicadura. Ataques secundarios porcentuales usan el bruto por tipo del ataque que los origina, aplicando resistencia del objetivo secundario; por defecto no disparan otra habilidad ni crítico, ni cuentan como ataque adicional. Clérigo conserva recarga y rango para sus auras y pulsos.

## 7. Clases y especializaciones

En nivel 36 se elige una de las **12 clases** listadas por el diseñador (se mencionaban trece, pero la lista contiene doce; no se inventa una clase extra). La decisión es irreversible. Sin restricciones raciales. No se cambia el F/M de ficha ni su crecimiento. La interfaz muestra daño, DPS, recarga, alcance y habilidad antes de confirmar.

En nivel 67 se elige una de **dos ramas** pertenecientes a la clase ya elegida. No se escoge otra clase base. También es irreversible. En rango II los bonus y habilidades indicados para la rama **sustituyen**, no acumulan, a los del rango I. Se muestran como evolución de la misma identidad. No se permite obtener rango II sin clase I. Si se cancela elección, permanece en nivel anterior sin gastar oro.

### 7.1 Convenciones comunes para habilidades

- «Cada N ataques»: contador exclusivo de cada defensor durante la oleada, aumenta al resolver un ataque directo válido. El ataque N dispara efecto y reinicia el contador. No se acumula en espera.
- «Daño de ataque» en efectos = daño bruto por tipo del atacante, con bonus y aura ordinarios, antes de resistencias; los coeficientes no incluyen crítico salvo si se indica.
- «En radio R»: distancia euclídea desde impacto/defensor según texto; incluir objetivo principal únicamente si se indica. Si hay más candidatos que el máximo, elegir avanzados primero y desempatar por ID.
- Ralentización y vulnerabilidad: aplicar el valor más fuerte activo de cada categoría, no sumar; cada efecto tiene su propio vencimiento. Ralentización máxima general 50%; jefes 25%. Inmovilización solo no-jefes, y máximo 0,8 s; a jefe se le aplica ralentización 25% por la misma duración si no tiene una mayor.
- Vulnerabilidad (daño recibido +%) se multiplica después de resistencia; máximo 25%. Reducción de resistencia máxima 25 puntos por tipo, valor más fuerte. DoT de una misma instancia de origen se refresca, no acumula; instancias distintas pueden aplicar DoT hasta tres de la misma familia por enemigo (mantener las tres de mayor DPS, desempate por ID). Tick cada 0,5 s, daño proporcional.
- Auras de clérigos: no afectan al propio clérigo, ni a otros clérigos sin ataque; se aplica **solo el mayor bonus** de potencia entre todas las auras solapadas. No afectan a atributos base ni se multiplican recursivamente. Actualizar inmediatamente al mover.
- Jefes reciben críticos/daño/DoT normalmente; inmunes a inmovilización y ejecuciones; reducción de resistencia y vulnerabilidad siguen las reglas generales.
- Los pulsos de clérigo comienzan tras su intervalo, no al colocar/mover. Todos los temporizadores usan tiempo de simulación y se congelan al pausar.

### 7.2 Clases rango I — nivel 36

| ID | Clase | Tipo | Bonus permanente (sobre combate) | Habilidad automática |
|---|---|---|---|---|
| assassin | Asesino | Físico | Recarga −12% | **Golpe preciso:** cada 4.º ataque inflige ×1,75 daño directo físico. |
| berserker | Berserker | Físico | Daño +12% | **Furia:** cada 3.º golpe salpica 45% del ataque a hasta 2 enemigos adicionales en radio 1,1 del objetivo. |
| warlock | Brujo | Mágico | Daño +10% | **Maldición:** cada 3.º ataque aplica vulnerabilidad 12% durante 3 s al objetivo. |
| knight | Caballero | Físico | Alcance +0,5 | **Embestida:** cada 3.º ataque ralentiza 25% durante 1,5 s al objetivo. |
| sentinel | Centinela | Físico | Alcance +0,8 | **Vigía:** si hay enemigos aéreos en alcance, los prioriza y les inflige +25% de daño directo. |
| shaman | Chamán | Mágico | Recarga −8% | **Rayo en cadena:** cada 3.º ataque causa 55% del ataque mágico a hasta 2 enemigos adicionales en radio 1,8 del objetivo. |
| cleric | Clérigo | Soporte | Aura +12% de daño bruto aliado, radio = alcance efectivo | **Oración:** cada 6 s acelera en 10% (reducción de recarga) durante 3 s a aliados dentro del aura. El bonus temporal no se suma entre clérigos (mayor), sí con equipo/clase dentro del tope 40%. No ataca. |
| druid | Druida | Mágico | Alcance +0,5 | **Raíces:** cada 4.º ataque inmoviliza al objetivo no-jefe 0,7 s, y ralentiza 25% a hasta 2 enemigos adicionales en radio 1,5 durante 2 s. |
| mage | Mago | Mágico | Daño +15% | **Estallido arcano:** cada 4.º ataque salpica 60% a hasta 3 enemigos adicionales en radio 1,4 del objetivo. |
| paladin | Paladín | Físico | Daño +8% | **Castigo de luz:** cada 3.º ataque añade 45% de M_total como daño mágico directo adicional (con aura, sin crítico; resistido como magia). |
| templar | Templario | Físico | Daño +10% | **Quebrar:** cada 3.º ataque reduce RF 15 puntos durante 3 s después del golpe. |
| necromancer | Nigromante | Mixto | Daño +8% | **Marchitar:** cada 3.º ataque aplica DoT de daño mágico igual al 45% del ataque bruto por segundo durante 3 s. |

### 7.3 Clases rango II — nivel 67

Cada fila define el kit completo de esa rama. No se suma con la clase anterior. Las habilidades automáticas y nombres son propuesta original para la implementación.

| Clase I | ID rama | Especialización | Tipo | Bonus permanente | Habilidad II |
|---|---|---|---|---|---|
| Asesino | assassin_shadow | Hoja de las Sombras | Físico | Recarga −20% | Cada 3.º ataque crítico ×2,0 al objetivo. Si este muere por el golpe, no se transfiere excedente. |
| Asesino | assassin_executioner | Verdugo del Umbral | Físico | Daño +22% | Cada 4.º ataque ×1,5; si el objetivo no-jefe tenía HP inferior a 20% justo antes del golpe, ejecutarlo. A jefe solo ×1,5. |
| Berserker | berserker_ravager | Devastador | Físico | Daño +22% | Cada 3.º golpe salpica 75% a hasta 4 enemigos adicionales en radio 1,4. |
| Berserker | berserker_frenzy | Heraldo de la Furia | Físico | Recarga −18% | Cada 3.º ataque golpea ×1,7 al principal; después, siguientes 2 ataques tienen +20% de daño directo. No se acumula la racha; se renueva. |
| Brujo | warlock_hex | Tejedor de Maldiciones | Mágico | Alcance +0,7 | Cada 2.º ataque aplica vulnerabilidad 20% durante 4 s a objetivo y hasta 2 enemigos en radio 1,5. |
| Brujo | warlock_abyss | Invocador del Abismo | Mágico | Daño +22% | Cada 3.º ataque añade DoT mágico 55% del ataque bruto por segundo durante 4 s al principal. |
| Caballero | knight_bastion | Guardián del Bastión | Físico | Alcance +1,0 | Cada 3.º ataque ralentiza 40% durante 2,5 s al objetivo y hasta 2 adicionales en radio 1,3. |
| Caballero | knight_vanguard | Lanza de la Vanguardia | Físico | Daño +20% | Cada 3.º golpe inflige ×1,5 al principal y 50% a hasta 2 adicionales en radio 1,5. |
| Centinela | sentinel_sky | Vigía Celeste | Físico | Alcance +1,2 | Prioridad aérea; +50% de daño directo contra aéreos; cada 3.º ataque aéreo salpica 50% a 2 aéreos adicionales en radio 1,8. |
| Centinela | sentinel_marksman | Tirador de Lindes | Físico | Alcance +1,0 | Prioridad aérea; cada 3.º ataque ×1,8 al objetivo (cualquier tipo). |
| Chamán | shaman_storm | Portador de Tormentas | Mágico | Recarga −15% | Cada 3.º ataque encadena 75% a hasta 4 enemigos adicionales en radio 2,2 del objetivo. |
| Chamán | shaman_totem | Custodio Totémico | Mágico | Alcance +0,8 | Cada 3.º ataque aplica reducción RM 20 puntos durante 4 s a objetivo y 2 adicionales en radio 1,5; después del daño. |
| Clérigo | cleric_luminary | Luminaria del Alba | Soporte | Aura +20% de daño bruto aliado, radio = alcance efectivo +0,5 (máx. 6) | Cada 5 s pulsa reducción de recarga 18% durante 3 s a aliados dentro del aura. No ataca. |
| Clérigo | cleric_battle | Custodia de la Vigilia | Soporte | Aura +12% de daño bruto aliado, radio = alcance efectivo | Cada 4 s ralentiza 35% durante 2 s a hasta 6 enemigos dentro del aura. A jefe se aplica límite 25%. No ataca. |
| Druida | druid_roots | Guardián de las Raíces | Mágico | Alcance +0,9 | Cada 3.º ataque inmoviliza 0,8 s al objetivo y hasta 2 adicionales en radio 1,5; después ralentiza 35% durante 2 s a esos mismos enemigos (a jefe 25%). |
| Druida | druid_thorns | Espina del Bosque | Mágico | Daño +18% | Cada 3.º ataque aplica DoT mágico 35% del ataque bruto por segundo durante 3 s al objetivo y hasta 3 adicionales en radio 1,6. |
| Mago | mage_archmage | Archimago Rúnico | Mágico | Daño +28% | Cada 3.º ataque salpica 80% a hasta 4 enemigos adicionales en radio 1,8. |
| Mago | mage_frost | Tejedor de Escarcha | Mágico | Recarga −15% | Cada 3.º golpe salpica 45% a hasta 3 adicionales y ralentiza 40% durante 2,5 s a principal y esos adicionales (radio 1,6). |
| Paladín | paladin_dawn | Justiciero del Alba | Físico | Daño +18% | Cada 3.º ataque añade 80% de M_total como mágico directo al objetivo (con aura, sin crítico). |
| Paladín | paladin_oath | Guardián del Juramento | Físico | Alcance +0,7 | Cada 3.º ataque añade 40% de M_total como mágico a principal y hasta 2 adicionales en radio 1,5; ralentiza 25% 2 s a los afectados. |
| Templario | templar_inquisitor | Inquisidor del Sello | Físico | Daño +20% | Cada 2.º ataque reduce RF 25 puntos durante 4 s después del golpe al objetivo. |
| Templario | templar_crusader | Cruzado de la Forja | Físico | Recarga −15% | Cada 3.º golpe salpica 50% a hasta 3 adicionales en radio 1,4 y reduce RF 18 puntos durante 3 s a principal y esos adicionales. |
| Nigromante | necromancer_blight | Señor de la Pestilencia | Mixto | Daño +18% | Cada 3.º ataque aplica DoT mágico 50% del ataque bruto por segundo durante 4 s al principal y hasta 3 adicionales en radio 1,7. |
| Nigromante | necromancer_soul | Segador de Almas | Mixto | Recarga −15% | Cada 3.º ataque multiplica ambos componentes ×1,65. Si el objetivo no-jefe muere por ese golpe, inflige 60% del bruto ordinario a hasta 2 enemigos adicionales en radio 1,8. |

**Ejemplo:** un Orco físico fuerte puede ser Caballero o Berserker; elegir Mago sigue permitido, pero rendirá peor con poca magia. La decisión debe ser informada. El Clérigo ocupa una posición frente a cinco atacantes potenciales: interesa si su aura mejora el rendimiento del conjunto, no por ataque propio. Sus ramas ofrecen soporte puro o control de masas.

## 8. Objetos — catálogo completo de 100

### 8.1 Reglas de inventario

- Se compran en Taberna tantas copias como permita el oro. Cada compra crea una **instancia única** del item con UUID, aunque existan otras del mismo modelo.
- Un personaje tiene tres espacios: **arma**, **protección**, **accesorio**. Cada espacio admite un objeto, sin duplicar espacio. Una instancia solo puede estar equipada a un personaje. Los tres espacios son una propuesta de diseño V1; sin incompatibilidad por raza o clase para no penalizar tiradas.
- Equipar una copia libre la coloca en su ranura y devuelve al inventario la pieza que ocupaba ese hueco. Si la copia ya la lleva otro héroe, la pantalla pide confirmación: al aceptar se transfiere y la pieza sustituida queda libre; al cancelar no cambia nada. No se destruye ni se cobra de nuevo. Desequipar devuelve al inventario. Comprar no lo equipa automáticamente. Un perfil antiguo que apunte la misma copia desde dos héroes conserva al primero de la lista y suelta la otra referencia, sin borrar la compra.
- No hay desgaste, mejora de objetos, requisitos de nivel ni estrellas, límite de stock, venta, efectos aleatorios o rarezas con probabilidades en V1. Todas las piezas del catálogo están visibles desde el inicio y se pueden comprar si hay oro.
- F y M son bonus planos; R es alcance en casillas; C es reducción de recarga en puntos porcentuales positivos (8 significa −8%); 0 = sin bonus. Respeta los límites de alcance/recarga de §6. No hay stats de armadura personal inútiles.
- Armas físicas/mágicas no cambian el tipo de ataque: lo define la clase. Todos los objetos siempre suman F y M; el tipo de daño decide qué componentes se aprovechan. Los Clérigos aprovechan alcance, y recarga de equipo en su pulso únicamente si la habilidad define intervalo afectado: para V1 sus pulsos fijos de 5/6/4 s no se acortan por recarga; el alcance sí mejora su cobertura.
- La UI presenta F/M base, crecimiento, nivel calculado, suma de objetos, tipo de ataque, recarga y alcance finales. Filtro por tipo, coste y stats, equipados/disponibles.

### 8.2 Catálogo

Los precios y estadísticas son de equilibrio inicial; IDs son definitivos y no se reutilizan. Los primeros tres objetos conservan exactamente nombre, coste y bonus aportados por el diseñador. Todos los bonus omitidos son cero.

| ID | Objeto | Espacio | Tipo | Oro | F | M | R | C (%) |
|---|---|---|---|---:|---:|---:|---:|---:|
| I001 | Hoja de bronce | Arma | Espada | 8 | 4 | 0 | 0 | 0 |
| I002 | Foco rúnico | Arma | Foco | 8 | 0 | 4 | 0 | 0 |
| I003 | Amuleto del umbral | Accesorio | Amuleto | 12 | 2 | 2 | 0 | 0 |
| I004 | Daga de hierro | Arma | Daga | 14 | 3 | 0 | 0 | 5 |
| I005 | Espada de guardia | Arma | Espada | 24 | 8 | 0 | 0 | 0 |
| I006 | Cimitarra de las dunas | Arma | Espada | 38 | 10 | 0 | 0 | 4 |
| I007 | Estilete sombrío | Arma | Daga | 52 | 9 | 3 | 0 | 7 |
| I008 | Mandoble templado | Arma | Espada | 65 | 18 | 0 | 0 | 0 |
| I009 | Espada de la Vigilia | Arma | Espada | 90 | 19 | 4 | 0,2 | 0 |
| I010 | Hoja del juramento | Arma | Espada | 125 | 24 | 8 | 0 | 0 |
| I011 | Colmillo del verdugo | Arma | Daga | 170 | 30 | 2 | 0 | 8 |
| I012 | Espada de la cornisa | Arma | Espada | 220 | 42 | 0 | 0,3 | 0 |
| I013 | Maza de hierro | Arma | Maza | 12 | 5 | 0 | 0 | 0 |
| I014 | Hacha de cantería | Arma | Hacha | 20 | 7 | 0 | 0,1 | 0 |
| I015 | Martillo enano | Arma | Martillo | 35 | 12 | 0 | 0 | 0 |
| I016 | Hacha de guerra | Arma | Hacha | 50 | 15 | 0 | 0 | 2 |
| I017 | Maza de coral oscuro | Arma | Maza | 68 | 13 | 7 | 0 | 0 |
| I018 | Rompepiedras | Arma | Martillo | 85 | 22 | 0 | 0 | 0 |
| I019 | Hacha del jefe tribal | Arma | Hacha | 115 | 25 | 0 | 0 | 4 |
| I020 | Martillo de runas | Arma | Martillo | 145 | 24 | 12 | 0 | 0 |
| I021 | Maza de los ancestros | Arma | Maza | 185 | 33 | 8 | 0 | 2 |
| I022 | Quebrantamontañas | Arma | Martillo | 240 | 45 | 4 | 0 | 0 |
| I023 | Arco de avellano | Arma | Arco | 12 | 3 | 0 | 0,3 | 0 |
| I024 | Honda de cuero | Arma | Honda | 15 | 3 | 0 | 0,1 | 5 |
| I025 | Arco de cazador | Arma | Arco | 30 | 7 | 0 | 0,5 | 0 |
| I026 | Ballesta ligera | Arma | Ballesta | 42 | 11 | 0 | 0,4 | 0 |
| I027 | Arco de hoja clara | Arma | Arco | 58 | 11 | 3 | 0,5 | 3 |
| I028 | Arco de las alturas | Arma | Arco | 80 | 15 | 0 | 0,8 | 0 |
| I029 | Ballesta de acero | Arma | Ballesta | 110 | 23 | 0 | 0,5 | 0 |
| I030 | Arco de luna velada | Arma | Arco | 145 | 17 | 12 | 0,7 | 0 |
| I031 | Ballesta de precisión | Arma | Ballesta | 180 | 28 | 0 | 0,8 | 4 |
| I032 | Arco del horizonte | Arma | Arco | 235 | 34 | 4 | 1,0 | 3 |
| I033 | Lanza de fresno | Arma | Lanza | 12 | 4 | 0 | 0,2 | 0 |
| I034 | Pica del camino | Arma | Pica | 22 | 6 | 0 | 0,4 | 0 |
| I035 | Alabarda de milicia | Arma | Alabarda | 35 | 10 | 0 | 0,3 | 0 |
| I036 | Tridente de ribera | Arma | Tridente | 48 | 10 | 4 | 0,3 | 0 |
| I037 | Lanza de los estandartes | Arma | Lanza | 65 | 14 | 0 | 0,5 | 0 |
| I038 | Guadaña de obsidiana | Arma | Guadaña | 88 | 13 | 10 | 0,3 | 0 |
| I039 | Pica de la frontera | Arma | Pica | 115 | 24 | 0 | 0,5 | 0 |
| I040 | Alabarda de plata | Arma | Alabarda | 150 | 24 | 8 | 0,6 | 0 |
| I041 | Lanza del centinela | Arma | Lanza | 190 | 30 | 0 | 0,8 | 4 |
| I042 | Bidente del alba | Arma | Tridente | 230 | 33 | 11 | 0,5 | 0 |
| I043 | Vara de sauce | Arma | Bastón | 12 | 0 | 5 | 0,1 | 0 |
| I044 | Grimorio de iniciación | Arma | Grimorio | 20 | 0 | 7 | 0 | 0 |
| I045 | Bastón de ámbar | Arma | Bastón | 35 | 0 | 12 | 0 | 0 |
| I046 | Libro de conjuros | Arma | Grimorio | 48 | 0 | 13 | 0 | 4 |
| I047 | Bastón de raíces | Arma | Bastón | 65 | 3 | 15 | 0,4 | 0 |
| I048 | Grimorio del fanal | Arma | Grimorio | 88 | 0 | 22 | 0 | 0 |
| I049 | Cetro de tormentas | Arma | Cetro | 115 | 0 | 23 | 0,4 | 4 |
| I050 | Tomo del osario | Arma | Grimorio | 145 | 7 | 28 | 0 | 0 |
| I051 | Bastón de escarcha | Arma | Bastón | 185 | 0 | 34 | 0,6 | 0 |
| I052 | Grimorio del archimago | Arma | Grimorio | 240 | 0 | 45 | 0,3 | 0 |
| I053 | Cristal de rocío | Arma | Foco | 12 | 0 | 4 | 0,2 | 0 |
| I054 | Orbe de cobre | Arma | Orbe | 22 | 0 | 6 | 0 | 4 |
| I055 | Esfera de ceniza | Arma | Orbe | 35 | 3 | 8 | 0,2 | 0 |
| I056 | Talismán de raíces | Arma | Foco | 48 | 0 | 12 | 0,4 | 0 |
| I057 | Relicario de vigilia | Arma | Reliquia | 67 | 7 | 12 | 0,3 | 0 |
| I058 | Orbe de aether | Arma | Orbe | 88 | 0 | 19 | 0,5 | 0 |
| I059 | Foco de las corrientes | Arma | Foco | 115 | 0 | 22 | 0,7 | 0 |
| I060 | Relicario de dos mundos | Arma | Reliquia | 150 | 15 | 18 | 0 | 0 |
| I061 | Orbe de las estrellas | Arma | Orbe | 190 | 0 | 31 | 0,5 | 5 |
| I062 | Corazón rúnico de basalto | Arma | Foco | 235 | 10 | 37 | 0,2 | 0 |
| I063 | Jubón de cuero | Protección | Armadura | 8 | 2 | 0 | 0 | 0 |
| I064 | Túnica de aprendiz | Protección | Túnica | 8 | 0 | 2 | 0 | 0 |
| I065 | Cota de malla | Protección | Armadura | 20 | 5 | 0 | 0 | 0 |
| I066 | Manto de explorador | Protección | Capa | 25 | 2 | 1 | 0,3 | 0 |
| I067 | Túnica ritual | Protección | Túnica | 38 | 0 | 7 | 0 | 0 |
| I068 | Coraza de vigilia | Protección | Armadura | 50 | 9 | 0 | 0 | 0 |
| I069 | Manto de rapidez | Protección | Capa | 65 | 2 | 2 | 0 | 8 |
| I070 | Vestidura del fanal | Protección | Túnica | 85 | 0 | 11 | 0,4 | 0 |
| I071 | Placas de basalto | Protección | Armadura | 120 | 15 | 3 | 0 | 0 |
| I072 | Manto del guardián | Protección | Capa | 160 | 8 | 8 | 0,6 | 0 |
| I073 | Broquel de madera | Protección | Escudo | 8 | 2 | 0 | 0,1 | 0 |
| I074 | Escudo de hierro | Protección | Escudo | 18 | 4 | 0 | 0,2 | 0 |
| I075 | Rodillera de combate | Protección | Escudo/guardia | 25 | 3 | 0 | 0 | 5 |
| I076 | Égida de cobre | Protección | Escudo | 35 | 4 | 3 | 0 | 0 |
| I077 | Escudo del bastión | Protección | Escudo | 48 | 8 | 0 | 0,2 | 0 |
| I078 | Égida de cristal | Protección | Escudo | 65 | 2 | 9 | 0 | 0 |
| I079 | Escudo de la forja | Protección | Escudo | 85 | 12 | 0 | 0,3 | 0 |
| I080 | Égida del juramento | Protección | Escudo | 110 | 10 | 8 | 0 | 0 |
| I081 | Guardia de runas | Protección | Escudo | 145 | 9 | 12 | 0,2 | 0 |
| I082 | Escudo de la última puerta | Protección | Escudo | 190 | 18 | 6 | 0,4 | 0 |
| I083 | Diente de lobo | Accesorio | Amuleto | 8 | 2 | 0 | 0 | 0 |
| I084 | Colgante de cuarzo | Accesorio | Amuleto | 8 | 0 | 2 | 0 | 0 |
| I085 | Sello del rastreador | Accesorio | Talismán | 20 | 1 | 1 | 0,3 | 0 |
| I086 | Medallón de bruma | Accesorio | Amuleto | 35 | 0 | 5 | 0,3 | 0 |
| I087 | Amuleto de sangre pétrea | Accesorio | Amuleto | 50 | 9 | 0 | 0 | 0 |
| I088 | Talismán del cuervo | Accesorio | Talismán | 68 | 3 | 5 | 0,4 | 0 |
| I089 | Medallón del eco | Accesorio | Amuleto | 92 | 6 | 6 | 0 | 4 |
| I090 | Amuleto de luz antigua | Accesorio | Amuleto | 125 | 4 | 12 | 0,5 | 0 |
| I091 | Sello del umbral eterno | Accesorio | Talismán | 180 | 11 | 11 | 0,4 | 3 |
| I092 | Anillo de cobre | Accesorio | Anillo | 8 | 1 | 1 | 0 | 0 |
| I093 | Anillo de agilidad | Accesorio | Anillo | 18 | 0 | 0 | 0 | 6 |
| I094 | Brújula de exploración | Accesorio | Reliquia | 24 | 0 | 0 | 0,5 | 0 |
| I095 | Sortija de fuerza | Accesorio | Anillo | 35 | 6 | 0 | 0 | 0 |
| I096 | Sortija de saber | Accesorio | Anillo | 35 | 0 | 6 | 0 | 0 |
| I097 | Anillo de doble aliento | Accesorio | Anillo | 55 | 4 | 4 | 0 | 3 |
| I098 | Cronómetro alquímico | Accesorio | Artefacto | 80 | 0 | 3 | 0 | 12 |
| I099 | Brújula de las estrellas | Accesorio | Artefacto | 125 | 2 | 2 | 1,0 | 0 |
| I100 | Anillo de la fragua eterna | Accesorio | Anillo | 185 | 12 | 12 | 0 | 5 |

## 9. Enemigos, oleadas y progresión de dificultad

### 9.1 Catálogo base (compatible con los siete sprites del pack de arte)

| ID estable | Enemigo | Tipo | HP base | Velocidad (casillas/s) | RF | RM | Daño puerta |
|---|---|---|---:|---:|---:|---:|---:|
| raider | Saqueador | Terrestre | 12 | 0,85 | 0% | 0% | 1 |
| runner | Corredor | Terrestre | 8 | 1,35 | 0% | 0% | 1 |
| armored | Blindado | Terrestre | 25 | 0,65 | 45% | 5% | 2 |
| wraith | Espectro | Terrestre | 18 | 0,90 | 5% | 45% | 1 |
| harpy | Hostigador alado | Aéreo | 16 | 1,10 | 10% | 10% | 1 |
| chieftain | Caudillo | Terrestre, élite | 90 | 0,65 | 25% | 20% | 3 |
| siege | Coloso del Umbral | Terrestre, jefe | 400 | 0,50 | 25% | 25% | 20 |

Los valores de HP se escalan por oleada y ruta. El jefe final es el Coloso (puede variar visualmente por bioma, pero mismo ID/arquetipo V1). Si se fuga, derrota inmediata al restar 20 de puerta. Un caudillo es élite, no jefe (sí control y ejecución). El enemigo no ataca defensores; solo la puerta.

### 9.2 Algoritmo determinista de 100 oleadas por ruta

No hace falta crear 300 mapas de oleadas a mano. El generador produce las 300 oleadas versionadas de forma reproducible, con posibilidad posterior de sobrescribir balance por oleada explícita. Misma composición al repetir ruta/checkpoint en una versión de datos.

```
r = índice ruta 0, 1, 2
w = oleada de 1..100
d = (w-1)/99
N_regular = min(30, 5 + floor((w-1)/4))  # oleadas 1..99
K_HP = (1 + 0,24×(w-1) + 0,005×(w-1)^2) × HP_ruta[r]
HP_ruta = [1,00; 1,28; 1,65]
HP_enemigo = ceil(HP_base × K_HP)
velocidad = vel_base × (1 + 0,18×d) × velocidad_ruta[r]
velocidad_ruta = [1,00; 1,04; 1,08]
intervaloSpawn = max(0,45; 1,35 − 0,008×(w-1))
```

En oleada 100 no se usa N_regular: hay exactamente 1 jefe final (HP_base 400 según escalado). Su spawn es al inicio; mostrar aviso, barra de HP grande y progreso de ruta. Valores guía: HP de saqueador en Vigilia oleadas 1/50/99 ≈ 12/298/871; jefe 100 ≈ 29.500 HP. Esta curva es un punto de partida, la validación debe probar que 6 unidades adecuadamente entrenadas alcanzan al jefe sin exigir tirada perfecta. El número de monstruos puede cambiar mediante datos, no código.

**Composición de oleadas 1–99:** para cada posición de aparición i de 0 a N_regular−1, seleccionar un enemigo de la tabla de ciclo según (i+w−1) mod longitud del ciclo. Las oleadas 1–4 usan solo saqueador; en 5–9 se usa ciclo inicial. En múltiplos de diez entre 10 y 90, sustituir el último enemigo del grupo por un Caudillo (la cantidad total sigue siendo N_regular).

| Oleadas | Ciclo (orden estable) |
|---|---|
| 1–4 | raider |
| 5–9 | raider, raider, runner |
| 10–19 | raider, runner, armored, raider |
| 20–29 | raider, armored, runner, wraith |
| 30–49 | raider, runner, armored, wraith, harpy |
| 50–69 | armored, runner, wraith, harpy, raider, armored |
| 70–89 | wraith, armored, harpy, runner, armored, wraith |
| 90–99 | armored, harpy, wraith, runner, armored, harpy |

El primer enemigo aparece al iniciar la oleada; el resto a intervalos. Se gana cuando todos han sido derrotados **o han alcanzado la salida** y la puerta aún tiene vida; no debe quedar ningún spawn pendiente. La oleada 100 exige matar al jefe (fuga = derrota). La interfaz muestra pendientes, vivos y total; no avanzar mientras haya enemigos o apariciones pendientes.

Los nuevos arquetipos se descubren en el Códice al aparecer por primera vez y se guardan en el perfil; antes, mostrar silueta. Se avisan tipos de enemigo de la siguiente oleada. Todos los arquetipos y sus resistencias están en datos, no codificados en el render.

### 9.3 Objetivos de balance / validación de economía

- Un único recluta aleatorio debe poder ganar las primeras oleadas si está bien situado. Si una de las peores tiradas no consigue suficiente oro, ajustar HP/recompensa/primeras oleadas; no regalar reseteos ni rerolls.
- Los primeros ingresos permiten comprar el segundo recluta, o entrenar al primero: ambos deben ser estrategias viables. Alcanzar seis exige 10+15+23+34+51+76 = 209 oro de reclutamiento total.
- La dificultad no escala por nivel del jugador: depende únicamente de ruta y oleada. Entrenar, equipar y posicionar permiten superar un bloqueo.
- Los checkpoints sirven para retomadas y evitar repetir demasiadas oleadas; la repetición de oleadas vencidas para oro es deliberada. No existe pago por derrota, ni recompensa por dejar la partida cerrada.
- El jefe debe poder caer ante una compañía de seis especializada, con niveles/equipo razonables y buena distribución. No se exige tener la mejor tirada racial. Ajustar HP del jefe, velocidad, recarga, oro y coste de nivel mediante simulaciones.
- Medir tiempos por oleada, tasa de fuga, DPS por tipo, oro medio por minuto, nivel medio de compañía en oleadas 10/36/50/67/90/100, valor relativo de armas/recarga/alcance y utilidad del Clérigo. Evaluar semillas débiles, medias, fuertes y composiciones físicas/mágicas/mixtas. Probar máximo DPS con duplicados de raza y dos clérigos; auras no apilables.
- Comprobación preliminar realizada para este documento: simulación simplificada de las tres primeras oleadas de Vigilia sobre la geometría real existente, a 0,05 s/tick, un único recluta de nivel 1 sin equipo y los mínimos de F/M de cada una de las 10 razas. Probando las 16 peanas y conservando una posición fija durante las tres oleadas, la mejor posición de cada raza produjo de 0 a 4 fugas acumuladas (vida restante 16–20) y 21 oro; alcanza para el segundo recluta de 15. Esto verifica solo la viabilidad teórica del comienzo en posiciones favorables, no el motor Unity ni toda la curva.
- Antes de congelar balance, simular rutas completas y al menos 100 semillas de reclutamiento; luego validar manualmente jugabilidad en Unity. No afirmar victoria garantizada o balance final sin pruebas.

## 10. UI/UX y dirección artística

Mantener el estilo pictórico establecido para THARVOK: terreno orgánico detallado, camino de tierra contrastado, peanas/piedra, miniaturas medievales, metal bronce, negro pizarra y tipografía legible. HUD sin texto incrustado en sprites.

| Pantalla | Elementos esenciales |
|---|---|
| Inicio | Logotipo, Jugar, Taberna, Compañía, Códice, Ajustes; oro y estrellas |
| Selector rutas | 3 tarjetas con bioma/miniatura, progreso 0–100, 10 estrellas, bloqueos requisitos 5/10, checkpoint y continuar |
| Taberna reclutamiento | Coste siguiente, oro, tirada de raza y estadísticas, ver ficha; no «reroll» gratis |
| Taberna tienda | 100 objetos, filtros arma/protección/accesorio y subtipo, búsqueda, precio, F/M/R/C, cantidad, compra |
| Compañía | Lista de reclutas, equipo activo de seis, retrato, nivel, clase, F/M base y crecimiento, valores actuales, cooldown/alcance, entrenar, tres slots, estadísticas comparadas |
| Batalla | Mapa dominante, vidas 20, oro, oleada /100, enemigos pendientes, pausa/velocidad, auto, siguiente oleada, seis fichas, selección y rango, estado de fase, movimientos |
| Ascenso 36 | 12 clases con descripción, tipo, bonus, habilidad, comparación de daño; confirmación irreversible |
| Ascenso 67 | 2 especializaciones de la clase actual con comparación, confirmación irreversible |
| Resultado | Victoria/derrota, oleada alcanzada, estrellas nuevas, oro de sesión, récord, reintentar checkpoint/menú |

### 10.1 Interacción y accesibilidad

- Escritorio: ratón; arrastrar ficha a peana, selección por clic; Space pausa en combate, Esc pausa/cierra panel sin abandonar; atajos opcionales 1–6 para seleccionar, no activar compra.
- Móvil horizontal: touch, toque alternativo, objetivos táctiles al menos 44 dp, Safe Area, el panel lateral se convierte en panel plegable sin ocultar posiciones relevantes.
- Controles de inicio oleada, pausa y velocidad siempre accesibles. Durante fase activa el botón entrenar/equipar aparece deshabilitado con explicación. Con oro insuficiente se muestra coste exacto; confirmar irreversibles y abandono.
- Diferenciar estados por símbolo, contraste y texto, no solo color: aéreo, ralentizado, élite, jefe, peana válida/ocupada. Ofrecer reducción de VFX/partículas y ajuste separado de música/efectos.
- Preparación y combate deben distinguirse visualmente; autooleada muestra cuenta atrás, se detiene ante acciones de ficha.
- El mapa tiene cámara/encuadre fijo que muestra toda la ruta; si geometría de pantalla difiere, ajustar layout sin deformar el mapa ni recortar camino. Pruebas 16:9, 16:10, 20:9, 1366×768 y tablet.

### 10.2 Arte y activos existentes

Usar el pack THARVOK Art Pack v1 como base visual, no como fuente autoritativa de jugabilidad. Las 36 ilustraciones actuales (12 personajes × tres diseños) son diseños antiguos de héroes específicos; V1 ahora usa **10 razas procedurales y clase asignable**. Reutilizar sprites adecuados racialmente para placeholder fiel y generar más adelante capas de arma, insignia o variantes visuales según clase sin cambiar reglas. Mapear por raza primero; no asumir que cada sprite anterior implica esa clase. Los 7 enemigos y 3 fondos de ruta se reutilizan. Los rangos nuevos cambian a 36/67, no 15/35. El catálogo de 100 objetos requiere iconos originales, pudiendo reutilizar iconos genéricos por familia para V1 siempre que el nombre/stats sigan visibles.

No generar combinaciones de 10 razas × 12 clases × 24 ramas como assets obligatorios: usar variantes por raza, overlays de insignia y arma, y estética reproducible. En V1 funcional la clase se distingue por icono, nombre, efectos y, si existe arte válido, variante de sprite; no bloquear una clase por ausencia de ilustración específica.

## 11. Arquitectura de datos y persistencia

Unity 2D, lógica de dominio C# sin referencias al motor cuando sea posible, servicio de simulación determinista, UI/animación desacopladas. No red ni HTTP. La V1 debe funcionar sin assets finales.

### 11.1 Fuentes de datos (JSON/ScriptableObjects)

| Archivo | Campos principales |
|---|---|
| races.json | raceId, nameKey, min/max F/M y crecimiento, baseCooldown, baseRange |
| classes.json | classId, type, rank, parentId, branchIds, modifier, abilityId, parámetros tipados |
| items.json | itemId I001–I100, nameKey, slot, subtype, price, flatPhysical, flatMagic, rangeBonus, cooldownReduction |
| enemies.json | enemyId, type, baseHp, baseSpeed, resistances, gateDamage, elite/boss |
| routes.json | routeId, unlockStars, path, slots, width, height, biome, hp/gold/speed multipliers |
| waves.json | routeId, waveIndex, spawn sequence, interval, resolved enemy stats o receta versionada |
| economy.json | initialGold, recruit formula, training formula, reward algorithm, caps |
| art_catalog.json | stable raceId/classId/enemyId/itemId → sprites, retrato, iconos, audio; fallback explícito |

Preferir modificaciones de balance declarativas. IDs estables en inglés interno, nombres visibles en español. Los IDs de clase/especialización/objeto se conservan. Definir esquemas y validar: 10 razas, 12 clases I, 24 ramas, 100 objetos, 3 rutas, 100 oleadas cada una.

### 11.2 Perfil local (schemaVersion 1)

Campos mínimos:

- profileId, schemaVersion, dataVersion, profileSeed, name, createdAtUtc, updatedAtUtc.
- gold (entero largo no negativo), recruitsEver, roster (instancias únicas), activeCompanyIds (0–6).
- Para cada personaje: characterId, recruitIndex, raceId, name, level, basePhysical, physicalGrowth, baseMagic, magicGrowth, classId nullable, specializationId nullable, equipmentSlot→itemInstanceId; guardar la versión de catálogo que define recarga/alcance según política de migración.
- Inventario: itemInstanceId, itemModelId, propietario/slot (una única relación de equipamiento autoritativa; si se almacena propietario inverso, derivarlo o validar consistencia). No hay objetos duplicados por UUID.
- Progreso de rutas: routeId, highestClearedWave, checkpointsCleared (bits de hitos), starMilestones (bitset de 10), attempts, completions, continuousBest, discoveredEnemies.
- Sesión suspendida única: sessionId, routeId, nextWave, gateHp, assignedSlots, startWave, currentAttemptId, sessionGoldEarned, creditedWaveEvents, dataVersion. Seed lógica separada de reclutamiento si se usa.
- Settings (volumen, calidad, idioma, velocidad/auto por preferencia), contador o registro de transacciones para impedir doble pago por reentrada.
- Total de estrellas derivado de los conjuntos registrados, no de un contador libre que pueda divergir.

### 11.3 Seguridad del guardado (offline)

- Guardar tras nuevo perfil, reclutar, compra/equipamiento, entrenamiento/ascensión, victoria de oleada, derrota/victoria, suspensión y ajustes. En preparación, guardar tras cambio relevante o debounce corto; antes de oleada guardado seguro. No guardar cada frame.
- Escribir JSON en Application.persistentDataPath, temporal + flush + reemplazo atómico donde la plataforma lo permita, mantener backup válido anterior. Serializar mutaciones en una cola/hilo seguro. Si una operación falla, no confirmar cambio ni pago en UI (o mantener estado y reintentar con el mismo ID mientras bloquea nuevas mutaciones); evitar doble gasto y doble premio.
- Operación de victoria de oleada indivisible: saldo + recompensa, desbloquear hito/estrella/checkpoint, actualizar siguiente oleada/crónica y marcar evento pagado. ID de pago = sessionId + waveIndex (nueva sesión legítima = nuevo ID).
- Validar al cargar: oro >=0, todos los IDs conocidos o migrados, nivel 1..100, clase solo a partir de 36 y obligatoria desde 36, rama válida y obligatoria desde 67, 1 instancia por slot, máximo 6 compañía, peanas únicas, hits alcanzados compatibles con progreso. Si archivo corrupto, intentar backup; si no hay copia válida, informar y ofrecer recuperar/crear perfil previa confirmación. No borrar en silencio.
- No confiar en el cliente para anti-cheat online (no existe competición). Verificación y backup son para integridad de experiencia, no seguridad inviolable.
- Ajuste «Reiniciar progreso» pide doble confirmación, informa de pérdida irreversible y no actúa sobre otros perfiles/archivos.

### 11.4 Migración desde prototipo

Si existe una partida del prototipo 15 oleadas/50 niveles, **no interpretarla automáticamente** como una V1 con estrellas o clases 36/67. Crear namespace de guardado THARVOK V1 distinto, conservar backup del prototipo y documentar migración explícita si se decide posteriormente. Ninguna conversión destructiva automática. Reutilizar art y ruta, no importar automáticamente 600 filas antiguas de stats.

## 12. Pruebas de aceptación y definición de terminado

| ID | Requisito verificable |
|---|---|
| T01 | Perfil nuevo: 10 oro, 0 reclutas, 0 estrellas, solo pass desbloqueada. Selector accesible; inicio de ruta bloqueado hasta reclutar. |
| T02 | Primer recluta cuesta 10; siguientes costes 15, 23, 34, 51, 76, 114; sin saldo no altera RNG/contador. |
| T03 | Misma semilla/índice produce mismos atributos dentro de rangos; otra compra tiene identidad distinta; guardado conserva tiradas. |
| T04 | Fórmula de nivel exacta: elfo de ejemplo 7/10, 42/80 y 73/142. Costo de entrenamiento, límite 100, saldo nunca negativo. |
| T05 | Solo elección al llegar a 36; cancelar no paga ni sube; 12 clases válidas; rango II a 67 con exactamente 2 ramas de la clase elegida; no respec. |
| T06 | Clase y ramas alteran daño/alcance/recarga/habilidad, pero no los cuatro stats genéticos ni crecimiento; Clérigo nunca ataca y no apila aura. |
| T07 | Los 100 objetos son únicos por modelo y comprables múltiples veces; I001–I003 preservados; pieza única transferible entre reclutas; 3 slots y límites. |
| T08 | Rutas pass/forest/ridge: 100 oleadas; 16 peanas; movimiento solo a destino libre válido; no duplicar instancias ni superar 6. |
| T09 | Pausa y ×2 deterministas; inicio manual/auto, bloqueos correctos por fase; arrastrar durante combate preserva recarga. |
| T10 | Ola vencida cobra una vez; derrota no cobra ola activa; repetir oleada mediante nuevo intento cobra; no duplica por cerrar/reanudar. |
| T11 | 10 hitos de estrella por ruta, global máximo 30; oleadas repetidas no añaden estrella; 5 abre forest, 10 abre ridge; 99 solo checkpoint. |
| T12 | Tras cada checkpoint el jugador puede reintentar la oleada siguiente; 99 permite empezar 100; nueva sesión restaura 20 vida; continuar sesión conserva HP. |
| T13 | Puerta 0 implica derrota; jefe fugado siempre derrota; jefe eliminado permite victoria y 1 estrella nueva si es primera vez. |
| T14 | Resistencias, tipos, selección de objetivo, áreas, DoT, crítico, vulnerabilidad, aura y topes de control probados por clase/ramas. |
| T15 | Guardado y backup: cierre inesperado durante oleada/compra, carga corrupta, fallo de escritura, reentrada, recuperación sin doble premio/descuento. |
| T16 | UI: pantalla completa, ratón y toque; no se tapan controles, peanas ni ruta; legibilidad en 1366×768, 1920×1080 y dispositivos horizontales. |
| T17 | Prueba de inicio mínimo con semillas débiles; simulación de oleadas 1–100 en 3 rutas; informe balance con semillas, oro, niveles, DPS, fugas, tiempo. |
| T18 | Compilación limpia, EditMode/PlayMode sin regresiones; guardar y restaurar en builds offline Windows/Linux y Android/iOS cuando haya entorno disponible. |

## 13. Plan de implementación para Cursor + MCP Unity

1. **Dominio y datos:** congelar contratos/IDs; cargar catálogos; RNG, stats, progresión, clase, inventario, transacciones, estrellas/checkpoints. Tests EditMode antes de UI. Crear 300 waves deterministas.
2. **Perfil local + economía:** persistencia atómica y backup; compra/entrenamiento/equipamiento; migración no destructiva y menú.
3. **Motor de batalla:** rutas, spawn, selección de objetivo, daño físico/mágico, resistencia, temporizadores, 6 unidades, movimiento y gate, victoria/derrota; pausa ×2, checkpoint/auto.
4. **Clases y habilidades:** 12 kits I y 24 kits II en datos; efectos comunes reutilizables, pruebas de cada caso y de acumulación/topes. Integración elecciones 36/67.
5. **Interfaz y arte:** menú, Taberna, Compañía, Códice, selector, HUD, ascensos, resultados, móvil; importar arte y asignación por raza/clase. Integrar audio y VFX sin alterar dominio.
6. **Balance:** simulador headless determinista y pruebas PlayMode; pruebas de economía, jefe, farm y ruta desbloqueada. Ajustar datos y registrar parámetros finales.
7. **Release offline V1:** pruebas de guardado y dispositivos, accesibilidad, optimización, exportaciones objetivo; bloquear salida si progreso, economía o victoria/derrota fallan.

**Instrucción para Cursor:** este documento es la especificación V1. Antes de cambiar código, identificar estado real del proyecto THARVOK mediante MCP Unity, listar diferencias con V1 y preservar trabajo existente. Implementar por sprints, con pruebas y commits pequeños. No introducir servicios online ni usar datos anteriores como reglas si contradicen este documento. No marcar como probado ningún sistema no ejecutado. Las cifras propuestas son configurables y los cambios de balance deben informarse.

## 14. Decisiones de diseño pendientes de validación de balance

No son contradicciones bloqueantes: este documento fija una propuesta implementable para que el desarrollo avance.

- Se asume nivel máximo 100 (coherente con hitos 36/67), 12 clases I y 24 ramas definitivas, 100 oleadas por ruta, 3 slots de equipamiento y una sola moneda.
- El precio de reclutamiento aplica fórmula geométrica sobre coste teórico, de forma que coincide con toda la serie solicitada.
- Se conserva movimiento durante combate y se restringe entrenamiento/equipo a preparación entre oleadas, incluida la inicial; no se contradice la posibilidad de gastar oro dentro de la batalla.
- Inicialmente todos atacan tanto aire como tierra; las clases y tipos de daño generan diversidad sin bloquear el azar del primer recluta.
- HP, alcance, intervalos, recompensas, coste de entrenamiento, stats de objetos y habilidades son valores iniciales sujetos a simulación; no se afirma que el balance esté cerrado.
- Checkpoints persisten y restauran vida a 20 en nuevo intento; suspender no restaura vida. Estrellas no consumibles y sin duplicación.
- No existen tienda real, cuentas online, multijugador ni servidor. El Códice es informativo y los récords son privados/locales.
