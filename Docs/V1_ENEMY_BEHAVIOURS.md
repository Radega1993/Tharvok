# Comportamientos de los enemigos de campaña

Los objetos `effects` de `v1_waves.json` se copian al entrar en combate. No cambian el botín, la vida base ni el escalado de la oleada. Los puntos de resistencia del efecto son puntos porcentuales: 8 es 0,08. El tope de resistencia sigue en 90 %.

## Qué hace cada efecto

- `resistanceAura`: a los enemigos dentro del radio, salvo el emisor si `excludeSelf` es verdadero, les sube la resistencia física y mágica. Si hay varias auras, se queda la mayor, no la suma.
- `speedAura`: igual, con el multiplicador de velocidad. El estandarte no afecta a jefes cuando `excludeBosses` es verdadero.
- `hidden`: no se le puede apuntar ni salpicar hasta que la distancia recorrida, partida por el largo del camino, llega a `revealAtProgress`.
- `alternatingHidden`: alterna oculto y visible con los segundos escritos y se revela igual al cruzar el progreso.
- `selfHeal`: cada tick recupera `fractionMaxHpPerSecond / 20` de la vida máxima, sin pasar del máximo.
- `initialShield`: al aparecer absorbe una fracción de la vida máxima antes de perder vida.
- `splitOnDeath`: al morir deja el número de crías indicado. Su vida es la fracción de la vida máxima del padre. No heredan efectos. Su botín es 0.
- `summonAtHp`: al cruzar cada umbral aparecen las crías de ese umbral, también sin efecto y sin botín. Un golpe que salta varios umbrales los cruza todos. No se repiten.
- `healAura`: cada intervalo cura hasta `maxTargets` enemigos distintos del emisor, una fracción de la vida máxima de cada uno.
- `cleanseAura`: cada intervalo quita, por objetivo y hasta el límite, frenado, raíz, vulnerabilidad, rotura de resistencia y un veneno.
- `controlResistance`: el frenado dura la fracción escrita. Si `rootBecomesSlow` es mayor que cero, la raíz se convierte en un frenado del 25 %.
- `hpPhase`: al cruzar el umbral se suman las resistencias de la fase y, si viene, el multiplicador de velocidad. `thresholdInclusive` falso exige bajar del umbral, no quedar igual.
- `burnResistance`: el daño mágico de ese enemigo se multiplica por `damageMultiplier`. El daño físico no. Es la lectura de la coraza de ceniza mientras no exista un canal de quemadura distinto de la magia.
- `resistanceCycle`: la fase cambia al cumplirse `phaseSeconds`. La primera fase del JSON es la 0. `warningSeconds` se guarda y no retrasa el cambio. Si una fase dice `movement: air`, ese enemigo cuenta como volador mientras dure. `allDefendersEligible` deja que le golpeen también las unidades que no apuntan al aire.

Un jefe no puede ser rematado por la ejecución. Su frenado no pasa de 25 %, y una raíz sobre un jefe es ese frenado. Los minijefes son élite y no tienen esa inmunidad. Las crías no disparan otra división.

## Qué quedó comprobado

El 7 de diciembre de 2026, en EditMode, pasaron juntos `KitCombatTests` (8) y `V1RemainderTests` (9). De los enemigos, esos tests cubren el escudo, la ocultación, la división sin oro, la invocación sin oro, la fase de resistencia y la lectura del aura del caudillo (8 y 8 puntos). Curación, limpieza, estandarte, ciclo, coraza y resistencia al control usan el mismo paso y no tienen un test propio. La suite completa no se volvió a ejecutar.
