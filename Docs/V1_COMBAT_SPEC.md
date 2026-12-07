# THARVOK — reglas del golpe con clase

Lo que aplica la simulación cuando un héroe tiene clase. Los números salen de `v1_classes.json`. La presentación no calcula daño.

## Orden de un golpe

1. Se mira la vida que le queda al objetivo, en fracción de su vida máxima.
2. El bruto es el físico y el mágico de la ficha, ya con objetos y con el bonus permanente de la clase. Si el objetivo vuela y la clase tiene bonus de aire, se multiplica. El aura de daño aliada más alta, como máximo 25 %, entra aquí. Un clérigo no se buffa a sí mismo ni a otro clérigo.
3. Si este golpe es uno de los siguientes a una habilidad de «golpes extra», el bruto directo se multiplica por `1 + followUpDamage`. Esos golpes sí cuentan para el siguiente «cada N».
4. Si el número de golpe es múltiplo de N, se aplica el multiplicador directo y, si existe, el crítico. El crítico no pasa a la salpicadura, al veneno ni al pulso mágico.
5. Cada parte pasa por su resistencia, recortada por la penetración ya activa y nunca por encima del 90 % ni por debajo de 0. Después se multiplica por la vulnerabilidad activa, como máximo +25 %.
6. El pulso mágico de la habilidad suma `poder mágico × magicFromStat`, con aura y con resistencia mágica, sin crítico.
7. Si la fracción del paso 1 está por debajo del umbral y el enemigo no es jefe, la vida queda en 0.
8. Después del golpe se aplican frenado, raíces, vulnerabilidad, penetración y veneno. No cambian el golpe que los acaba de causar.
9. La salpicadura usa el bruto del paso 2, sin el multiplicador directo ni el crítico, y no incluye al objetivo principal. Si el radio del dato es 0 y aun así pide objetivos extra, se usa 1,5 hasta que el balance lo rellene.
10. Si el objetivo muere por ese golpe y la clase tiene daño al matar, ese daño no vuelve a disparar la habilidad.

Los objetivos extra se eligen por el que va más avanzado en el camino y, si empatan, por el id más bajo.

## Límites

| Efecto | Regla |
|---|---|
| Recarga del héroe | Suelo 0,35 s. Recortes de equipo, clase y prisa sumados, tope 40 % |
| Alcance | Entre 1 y 6, aura de clérigo incluida |
| Frenado | El más alto. Tope 50 %. Un jefe, 25 % |
| Raíces | El enemigo no avanza. Tope 0,8 s. Un jefe recibe frenado del 25 % en lugar de raíces |
| Vulnerabilidad | La más alta. Tope +25 %. Se renueva si el nuevo valor es mayor o dura más |
| Penetración | La más alta de cada tipo. Tope 25 puntos |
| Veneno | Como máximo tres fuentes. El mismo héroe renueva la suya. Tick cada 0,5 s. Es daño mágico, sin crítico y sin disparar otra habilidad |
| Aura de daño | La más alta dentro del alcance |
| Prisa del clérigo | La más alta. Empieza cuando pasa el intervalo, no al colocarlo |
| Salpicadura y extras | No disparan «cada N» |

## Lo que esta entrega no hace

Los comportamientos escritos en `effects` de `v1_waves.json` sí se ejecutan. El detalle está en `Docs/V1_ENEMY_BEHAVIOURS.md`. El bonus de cierre de oleada sigue sin cobrarse.
