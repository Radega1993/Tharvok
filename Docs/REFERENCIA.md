# THARVOK — referencia de la partida

Cifras de la partida que se juega hoy: campaña de 300 oleadas, taberna, gremio, compañía y combate. Están leídas de los datos de la V1 y del código que las cobra. El documento de diseño `Docs/JUEGO.md` sigue describiendo algunas reglas anteriores; cuando discrepan, manda esta referencia.

El balance de las 300 oleadas está marcado como propuesta aún no jugada de punta a punta. Las fórmulas de oro y de nivel sí están cerradas en el código.

## 1. Qué se hace en una partida

THARVOK es una defensa de tres caminos de Gol’wark, a un jugador y sin red. El héroe ataca solo. El jugador decide a quién recluta, a quién sube de nivel, qué clase toma, qué se pone y en qué peana se coloca.

1. La primera vez, el menú explica el juego y pide confirmar.
2. Si nadie de la compañía puede golpear, la taberna se abre obligada y, si falta oro, completa justo el precio del siguiente recluta. Hay que reclutar a alguien que ataque. Un clérigo no cuenta.
3. En la taberna se recluta, se mira el precio del siguiente y se compran objetos. Diez pulsaciones en la línea de oro, una sola vez por perfil, sientan a la mesa un goblin de nivel 10 sin cobrar y sin gastar la tirada de recluta.
4. La compañía dice quién lucha y qué lleva puesto. Cada héroe tiene tres huecos: arma, protección y accesorio. Una pieza solo la lleva una persona.
5. El gremio es la lista completa: filtros, nombre y entrenamiento.
6. Jugar abre una ruta desbloqueada. En preparación se colocan hasta seis héroes. Si no hay ninguno reclutado, salen las fichas de catálogo.
7. La oleada corre sola. Se puede pausar, cambiar la velocidad de ×1 a ×4 y arrastrar a otra peana. Al moverse durante la oleada, ese héroe deja de atacar 0,75 s.
8. Cada baja ingresa su botín en el oro del perfil en el acto. Cerrar la oleada no añade otro pago. Morir o abandonar no devuelve el oro ya cobrado por las bajas de esa oleada, y tampoco paga un bonus de victoria.
9. La primera vez que se supera una oleada con estrella, se guarda la estrella. La primera vez que se supera un checkpoint, se guarda el hito. Repetir da oro de bajas otra vez, no otra estrella.
10. Si se pierde y la opción de autorepetir está activa, la ruta vuelve a empezar sola desde el último checkpoint o desde la oleada 1, con las mismas peanas.

El menú tiene Continuar, Taberna, Compañía, Gremio, Códice, Ajustes y Salir. El códice lista las doce fichas de catálogo y los enemigos del prototipo, no el bestiario de las 300 oleadas. Ajustes guarda el idioma, el sonido, la pausa y el autorepetir: no repetir, desde el checkpoint, o desde el principio. Borrar la partida pide confirmación doble.

La puerta empieza cada sesión con 20 de vida. Una sesión nueva, también la que sale de un checkpoint, no trae enemigos a medias. Salir a mitad de oleada abandona esa oleada. El perfil conserva oro, niveles, clases, objetos y estrellas.

## 2. Oro

| Concepto | Regla en la partida |
|---|---|
| Oro inicial | 10 |
| De dónde entra | El botín escrito en cada enemigo de la oleada, al matarlo |
| Bonus al cerrar la oleada | Está calculado en los datos y no se ingresa |
| Invocaciones extra | No dan oro |
| Dónde se gasta | Reclutar, comprar y entrenar. Es el mismo saldo en el menú y en la batalla |
| En combate | Se puede entrenar y cambiar el equipo que ya se posee. No se recluta ni se compra |
| Venta | No hay |

El archivo de oleadas reparte el oro de diseño en un 60 % de bajas y un 40 % de cierre. La partida cobra solo el de las bajas. Por eso el máximo que se puede sacar de una ruta limpiándola es la columna «oro de bajas», no la suma que incluye el bonus.

### Reclutar

Los seis primeros precios salen de redondear `10 × 1,5ⁿ`, con n empezando en 0, sin arrastrar el redondeo anterior. Del séptimo en adelante el precio es `100 + 25 × (ordinal − 7)`, con tope 500. Elegir la raza a mano cuesta una vez y media ese precio, redondeando hacia arriba al medio.

| Compra | Aleatoria | Raza elegida |
|---:|---:|---:|
| 1 | 10 | 15 |
| 2 | 15 | 23 |
| 3 | 23 | 35 |
| 4 | 34 | 51 |
| 5 | 51 | 77 |
| 6 | 76 | 114 |
| 7 | 100 | 150 |
| 8 | 125 | 188 |
| 9 | 150 | 225 |
| 10 | 175 | 263 |
| 11 | 200 | 300 |
| 12 | 225 | 338 |
| 13 | 250 | 375 |
| 14 | 275 | 413 |
| 15 | 300 | 450 |
| 16 | 325 | 488 |
| 17 | 350 | 525 |
| 18 | 375 | 563 |
| 19 | 400 | 600 |
| 20 | 425 | 638 |
| 21 | 450 | 675 |
| 22 | 475 | 713 |
| 23 | 500 | 750 |
| 24 y siguientes | 500 | 750 |

Si no hay saldo, no se tira la raza. Cada perfil tiene su propia semilla, así que dos cuentas no siguen el mismo orden de razas. La misma cuenta, con la misma semilla, repite la misma tirada. La raza sale al 10 % cada una. Luego se tiran, dentro de la banda de esa raza, la base física, el crecimiento físico, la base mágica y el crecimiento mágico.

## 3. Niveles

El nivel va de 1 a 99. No hay experiencia: cada subida se compra. El precio no depende de la raza ni de lo buena que haya salido la tirada.

```
coste(n) = 8 × (2 + floor((n − 1) / 8) + floor((n − 1)² / 500))
```

n es el nivel actual. Subir de 1 a 2 cuesta 16. En el 35, pasar al 36 cuesta 64 y obliga a elegir una de las doce clases. En el 66, pasar al 67 cuesta 144 y obliga a elegir una de las dos ramas de esa clase. Cancelar la elección no cobra. En el 99 el botón se apaga. Llevar un héroe del 1 al 99 cuesta 10 576 de oro.

| Nivel | Coste del siguiente | Nivel | Coste | Nivel | Coste | Nivel | Coste |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 16 | 26 | 48 | 51 | 104 | 76 | 176 |
| 2 | 16 | 27 | 48 | 52 | 104 | 77 | 176 |
| 3 | 16 | 28 | 48 | 53 | 104 | 78 | 176 |
| 4 | 16 | 29 | 48 | 54 | 104 | 79 | 184 |
| 5 | 16 | 30 | 48 | 55 | 104 | 80 | 184 |
| 6 | 16 | 31 | 48 | 56 | 112 | 81 | 192 |
| 7 | 16 | 32 | 48 | 57 | 120 | 82 | 200 |
| 8 | 16 | 33 | 64 | 58 | 120 | 83 | 200 |
| 9 | 24 | 34 | 64 | 59 | 120 | 84 | 200 |
| 10 | 24 | 35 clase | 64 | 60 | 120 | 85 | 208 |
| 11 | 24 | 36 | 64 | 61 | 128 | 86 | 208 |
| 12 | 24 | 37 | 64 | 62 | 128 | 87 | 208 |
| 13 | 24 | 38 | 64 | 63 | 128 | 88 | 216 |
| 14 | 24 | 39 | 64 | 64 | 128 | 89 | 224 |
| 15 | 24 | 40 | 72 | 65 | 144 | 90 | 224 |
| 16 | 24 | 41 | 80 | 66 rama | 144 | 91 | 232 |
| 17 | 32 | 42 | 80 | 67 | 144 | 92 | 232 |
| 18 | 32 | 43 | 80 | 68 | 144 | 93 | 232 |
| 19 | 32 | 44 | 80 | 69 | 152 | 94 | 240 |
| 20 | 32 | 45 | 80 | 70 | 152 | 95 | 240 |
| 21 | 32 | 46 | 88 | 71 | 152 | 96 | 248 |
| 22 | 32 | 47 | 88 | 72 | 160 | 97 | 256 |
| 23 | 32 | 48 | 88 | 73 | 168 | 98 | 256 |
| 24 | 40 | 49 | 96 | 74 | 168 |  |  |
| 25 | 48 | 50 | 96 | 75 | 168 |  |  |

El poder de ficha, antes de objetos y de clase, es:

```
F = base física + (nivel − 1) × crecimiento físico
M = base mágica + (nivel − 1) × crecimiento mágico
```

Un elfo de ejemplo con 7+1 físico y 10+2 mágico tiene 7/10 en el nivel 1, 42/80 en el 36 y 73/142 en el 67. Los objetos suman después, en plano. La clase no reescribe esos cuatro números.

## 4. Cómo pega un héroe

Sin clase, el golpe es la mitad del físico y la mitad del mágico. Una clase física usa todo el físico. Una mágica, toda la magia. Una mixta, la mitad de cada uno. El clérigo y sus dos ramas no golpean.

El bonus de daño de la clase multiplica ese golpe. La recarga queda en `recarga de la raza × (1 − recortes)`, con los recortes de clase y de objetos sumados y cortados al 40 %, y nunca por debajo de 0,35 s. El alcance es el de la raza más el de los objetos más el de la clase, entre 1 y 6.

Cada parte del golpe pasa por su resistencia. La resistencia de un enemigo, venga como venga en los datos, se corta al 90 % dentro del combate. El daño se redondea a tres decimales.

La ficha de clase y el botón de elección muestran el mismo kit que ejecuta el golpe: cada N ataques, salpicadura, veneno, crítico, remate, penetración, aura y pulso del clérigo. El orden y los topes están en `Docs/V1_COMBAT_SPEC.md`. Si un efecto pide objetivos extra y el dato trae radio 0, se usa 1,5 hasta el balance.

El dibujo del ataque lo decide el arma. Sin arma, lo decide la clase. Sin clase, la raza. Espada, daga, hacha, maza, martillo, guadaña, lanza, pica, alabarda y tridente cortan. Arco, ballesta y honda disparan. Bastón, grimorio, cetro, foco, orbe y reliquia usan la familia mágica. Elfo, korax y lincer disparan. Goblin y draxxis queman. El resto corta. Centinela dispara. Brujo y nigromante van en sombra. Druida envenena. Mago y chamán queman. El mago de escarcha dispara. Un clérigo, aunque lleve espada, no golpea.

## 5. Razas

Las diez salen con la misma probabilidad. Recarga y alcance no se tiran: son fijos de la raza. Los cuatro atributos salen enteros, inclusive el mínimo y el máximo.

| Id | Raza | Físico | Crec. físico | Mágico | Crec. mágico | Recarga | Alcance | Sin arma |
|---|---|---:|---:|---:|---:|---:|---:|---|
| dwarf | Enano | 8–14 | 2–3 | 1–5 | 0–1 | 1,25 s | 2,6 | Corte |
| elf | Elfo | 5–10 | 1–2 | 6–12 | 1–2 | 1 s | 3,4 | Proyectil |
| groshak | Groshak | 9–15 | 2–3 | 3–8 | 1–2 | 1,45 s | 2,7 | Corte |
| korax | Korax | 6–11 | 1–2 | 4–9 | 1–2 | 0,95 s | 3,5 | Proyectil |
| lincer | Lincer | 6–11 | 1–2 | 5–10 | 1–2 | 0,9 s | 3,1 | Proyectil |
| goblin | Goblin | 3–8 | 1–1 | 7–13 | 2–3 | 1,15 s | 3 | Quemadura |
| draxxis | Draxxis | 4–9 | 1–2 | 7–13 | 2–3 | 1,3 s | 3,2 | Quemadura |
| human | Humano | 5–11 | 1–2 | 5–11 | 1–2 | 1,1 s | 3 | Corte |
| orc | Orco | 10–16 | 2–3 | 1–5 | 0–1 | 1,2 s | 2,5 | Corte |
| gnoll | Gnoll | 7–13 | 1–2 | 2–7 | 1–1 | 0,85 s | 2,8 | Corte |

El goblin de regalo, el de las diez pulsaciones, es de nivel 10 con físico 8+1 y mágico 13+3, el techo legal de su banda. No vuelve a salir en ese perfil.

## 6. Clases

En el nivel 36 se elige una de las doce. No depende de la raza y no se puede cambiar. En el 67 se elige una de las dos ramas de esa clase. La rama sustituye a la clase, no se le suma. El precio del nivel es el de la tabla; la elección no cobra de más.

### Rango I, nivel 36

| Id | Clase | Lo que queda siempre | Habilidad escrita en el catálogo |
|---|---|---|---|
| assassin | Asesino | físico, recarga −12 % | cada 4 ataques; golpe ×1,75 |
| berserker | Berserker | físico, daño +12 % | cada 3 ataques; salpicadura 45 % a 2 más en 1,1 |
| warlock | Brujo | mágico, daño +10 % | cada 3 ataques; expone 12 % durante 3 s |
| knight | Caballero | físico, alcance +0,5 | cada 3 ataques; frena 25 % durante 1,5 s |
| sentinel | Centinela | físico, alcance +0,8, prioriza el aire, aire +25 % | sin habilidad periódica |
| shaman | Chamán | mágico, recarga −8 % | cada 3 ataques; salpicadura 55 % a 2 más en 1,8 |
| cleric | Clérigo | no golpea, aura +12 % | pulso cada 6 s, prisa 10 % |
| druid | Druida | mágico, alcance +0,5 | cada 4 ataques; frena 25 % durante 2 s; raíces 0,7 s |
| mage | Mago | mágico, daño +15 % | cada 4 ataques; salpicadura 60 % a 3 más en 1,4 |
| paladin | Paladín | físico, daño +8 % | cada 3 ataques; pulso mágico 45 % de la magia |
| templar | Templario | físico, daño +10 % | cada 3 ataques; rasga 15 % de resistencia física |
| necromancer | Nigromante | mixto, daño +8 % | cada 3 ataques; veneno 45 % durante 3 s |

### Rango II, nivel 67

| Id | Rama | Clase de origen | Lo que queda siempre | Habilidad escrita en el catálogo |
|---|---|---|---|---|
| assassin_shadow | Hoja de las Sombras | Asesino | físico, recarga −20 % | cada 3 ataques; crítico ×2 |
| assassin_executioner | Verdugo del Umbral | Asesino | físico, daño +22 % | cada 4 ataques; golpe ×1,5; remata por debajo del 20 % |
| berserker_ravager | Devastador | Berserker | físico, daño +22 % | cada 3 ataques; salpicadura 75 % a 4 más en 1,4 |
| berserker_frenzy | Heraldo de la Furia | Berserker | físico, recarga −18 % | cada 3 ataques; golpe ×1,7; 2 golpes extra |
| warlock_hex | Tejedor de Maldiciones | Brujo | mágico, alcance +0,7 | cada 2 ataques; expone 20 % durante 4 s |
| warlock_abyss | Invocador del Abismo | Brujo | mágico, daño +22 % | cada 3 ataques; veneno 55 % durante 4 s |
| knight_bastion | Guardián del Bastión | Caballero | físico, alcance +1 | cada 3 ataques; frena 40 % durante 2,5 s |
| knight_vanguard | Lanza de la Vanguardia | Caballero | físico, daño +20 % | cada 3 ataques; golpe ×1,5; salpicadura 50 % a 2 más en 1,5 |
| sentinel_sky | Vigía Celeste | Centinela | físico, alcance +1,2, prioriza el aire, aire +50 % | cada 3 ataques; salpicadura 50 % a 2 más en 1,8 si el objetivo vuela |
| sentinel_marksman | Tirador de Lindes | Centinela | físico, alcance +1, prioriza el aire | cada 3 ataques; golpe ×1,8 |
| shaman_storm | Portador de Tormentas | Chamán | mágico, recarga −15 % | cada 3 ataques; salpicadura 75 % a 4 más en 2,2 |
| shaman_totem | Custodio Totémico | Chamán | mágico, alcance +0,8 | cada 3 ataques; rasga 20 % de resistencia mágica |
| cleric_luminary | Luminaria del Alba | Clérigo | no golpea, aura +20 %, alcance de aura +0,5 | pulso cada 5 s, prisa 18 % |
| cleric_battle | Custodia de la Vigilia | Clérigo | no golpea, aura +12 % | pulso cada 4 s, frena 35 % a 6 |
| druid_roots | Guardián de las Raíces | Druida | mágico, alcance +0,9 | cada 3 ataques; frena 35 % durante 2 s; raíces 0,8 s |
| druid_thorns | Espina del Bosque | Druida | mágico, daño +18 % | cada 3 ataques; veneno 35 % durante 3 s |
| mage_archmage | Archimago Rúnico | Mago | mágico, daño +28 % | cada 3 ataques; salpicadura 80 % a 4 más en 1,8 |
| mage_frost | Tejedor de Escarcha | Mago | mágico, recarga −15 % | cada 3 ataques; salpicadura 45 % a 3 más en 1,6; frena 40 % durante 2,5 s |
| paladin_dawn | Justiciero del Alba | Paladín | físico, daño +18 % | cada 3 ataques; pulso mágico 80 % de la magia |
| paladin_oath | Guardián del Juramento | Paladín | físico, alcance +0,7 | cada 3 ataques; frena 25 % durante 2 s; pulso mágico 40 % de la magia |
| templar_inquisitor | Inquisidor del Sello | Templario | físico, daño +20 % | cada 2 ataques; rasga 25 % de resistencia física |
| templar_crusader | Cruzado de la Forja | Templario | físico, recarga −15 % | cada 3 ataques; salpicadura 50 % a 3 más en 1,4; rasga 18 % de resistencia física |
| necromancer_blight | Señor de la Pestilencia | Nigromante | mixto, daño +18 % | cada 3 ataques; veneno 50 % durante 4 s |
| necromancer_soul | Segador de Almas | Nigromante | mixto, recarga −15 % | cada 3 ataques; golpe ×1,65; al matar, 60 % a 2 cercanos |

## 7. Objetos

Hay 100 modelos. Se puede comprar el mismo varias veces: cada compra es una pieza distinta. No hay desgaste, mejora, requisito de nivel ni de estrellas, ni límite de stock. Comprar no equipa. Equipar en otra persona se lo quita a la anterior. F y M se suman siempre; el tipo de daño lo decide la clase, no el arma. C es la recarga que recorta, en puntos que luego se suman y se cortan al 40 %. R es alcance en las mismas unidades del mapa.

| Id | Nombre | Hueco | Tipo | Oro | F | M | Alcance | Recarga |
|---|---|---|---|---:|---:|---:|---:|---:|
| I001 | Hoja de bronce | Arma | Espada | 8 | 4 | 0 | 0 | 0 % |
| I002 | Foco rúnico | Arma | Foco | 8 | 0 | 4 | 0 | 0 % |
| I003 | Amuleto del umbral | Accesorio | Amuleto | 12 | 2 | 2 | 0 | 0 % |
| I004 | Daga de hierro | Arma | Daga | 14 | 3 | 0 | 0 | 5 % |
| I005 | Espada de guardia | Arma | Espada | 24 | 8 | 0 | 0 | 0 % |
| I006 | Cimitarra de las dunas | Arma | Espada | 38 | 10 | 0 | 0 | 4 % |
| I007 | Estilete sombrío | Arma | Daga | 52 | 9 | 3 | 0 | 7 % |
| I008 | Mandoble templado | Arma | Espada | 65 | 18 | 0 | 0 | 0 % |
| I009 | Espada de la Vigilia | Arma | Espada | 90 | 19 | 4 | 0,2 | 0 % |
| I010 | Hoja del juramento | Arma | Espada | 125 | 24 | 8 | 0 | 0 % |
| I011 | Colmillo del verdugo | Arma | Daga | 170 | 30 | 2 | 0 | 8 % |
| I012 | Espada de la cornisa | Arma | Espada | 220 | 42 | 0 | 0,3 | 0 % |
| I013 | Maza de hierro | Arma | Maza | 12 | 5 | 0 | 0 | 0 % |
| I014 | Hacha de cantería | Arma | Hacha | 20 | 7 | 0 | 0,1 | 0 % |
| I015 | Martillo enano | Arma | Martillo | 35 | 12 | 0 | 0 | 0 % |
| I016 | Hacha de guerra | Arma | Hacha | 50 | 15 | 0 | 0 | 2 % |
| I017 | Maza de coral oscuro | Arma | Maza | 68 | 13 | 7 | 0 | 0 % |
| I018 | Rompepiedras | Arma | Martillo | 85 | 22 | 0 | 0 | 0 % |
| I019 | Hacha del jefe tribal | Arma | Hacha | 115 | 25 | 0 | 0 | 4 % |
| I020 | Martillo de runas | Arma | Martillo | 145 | 24 | 12 | 0 | 0 % |
| I021 | Maza de los ancestros | Arma | Maza | 185 | 33 | 8 | 0 | 2 % |
| I022 | Quebrantamontañas | Arma | Martillo | 240 | 45 | 4 | 0 | 0 % |
| I023 | Arco de avellano | Arma | Arco | 12 | 3 | 0 | 0,3 | 0 % |
| I024 | Honda de cuero | Arma | Honda | 15 | 3 | 0 | 0,1 | 5 % |
| I025 | Arco de cazador | Arma | Arco | 30 | 7 | 0 | 0,5 | 0 % |
| I026 | Ballesta ligera | Arma | Ballesta | 42 | 11 | 0 | 0,4 | 0 % |
| I027 | Arco de hoja clara | Arma | Arco | 58 | 11 | 3 | 0,5 | 3 % |
| I028 | Arco de las alturas | Arma | Arco | 80 | 15 | 0 | 0,8 | 0 % |
| I029 | Ballesta de acero | Arma | Ballesta | 110 | 23 | 0 | 0,5 | 0 % |
| I030 | Arco de luna velada | Arma | Arco | 145 | 17 | 12 | 0,7 | 0 % |
| I031 | Ballesta de precisión | Arma | Ballesta | 180 | 28 | 0 | 0,8 | 4 % |
| I032 | Arco del horizonte | Arma | Arco | 235 | 34 | 4 | 1 | 3 % |
| I033 | Lanza de fresno | Arma | Lanza | 12 | 4 | 0 | 0,2 | 0 % |
| I034 | Pica del camino | Arma | Pica | 22 | 6 | 0 | 0,4 | 0 % |
| I035 | Alabarda de milicia | Arma | Alabarda | 35 | 10 | 0 | 0,3 | 0 % |
| I036 | Tridente de ribera | Arma | Tridente | 48 | 10 | 4 | 0,3 | 0 % |
| I037 | Lanza de los estandartes | Arma | Lanza | 65 | 14 | 0 | 0,5 | 0 % |
| I038 | Guadaña de obsidiana | Arma | Guadaña | 88 | 13 | 10 | 0,3 | 0 % |
| I039 | Pica de la frontera | Arma | Pica | 115 | 24 | 0 | 0,5 | 0 % |
| I040 | Alabarda de plata | Arma | Alabarda | 150 | 24 | 8 | 0,6 | 0 % |
| I041 | Lanza del centinela | Arma | Lanza | 190 | 30 | 0 | 0,8 | 4 % |
| I042 | Bidente del alba | Arma | Tridente | 230 | 33 | 11 | 0,5 | 0 % |
| I043 | Vara de sauce | Arma | Bastón | 12 | 0 | 5 | 0,1 | 0 % |
| I044 | Grimorio de iniciación | Arma | Grimorio | 20 | 0 | 7 | 0 | 0 % |
| I045 | Bastón de ámbar | Arma | Bastón | 35 | 0 | 12 | 0 | 0 % |
| I046 | Libro de conjuros | Arma | Grimorio | 48 | 0 | 13 | 0 | 4 % |
| I047 | Bastón de raíces | Arma | Bastón | 65 | 3 | 15 | 0,4 | 0 % |
| I048 | Grimorio del fanal | Arma | Grimorio | 88 | 0 | 22 | 0 | 0 % |
| I049 | Cetro de tormentas | Arma | Cetro | 115 | 0 | 23 | 0,4 | 4 % |
| I050 | Tomo del osario | Arma | Grimorio | 145 | 7 | 28 | 0 | 0 % |
| I051 | Bastón de escarcha | Arma | Bastón | 185 | 0 | 34 | 0,6 | 0 % |
| I052 | Grimorio del archimago | Arma | Grimorio | 240 | 0 | 45 | 0,3 | 0 % |
| I053 | Cristal de rocío | Arma | Foco | 12 | 0 | 4 | 0,2 | 0 % |
| I054 | Orbe de cobre | Arma | Orbe | 22 | 0 | 6 | 0 | 4 % |
| I055 | Esfera de ceniza | Arma | Orbe | 35 | 3 | 8 | 0,2 | 0 % |
| I056 | Talismán de raíces | Arma | Foco | 48 | 0 | 12 | 0,4 | 0 % |
| I057 | Relicario de vigilia | Arma | Reliquia | 67 | 7 | 12 | 0,3 | 0 % |
| I058 | Orbe de aether | Arma | Orbe | 88 | 0 | 19 | 0,5 | 0 % |
| I059 | Foco de las corrientes | Arma | Foco | 115 | 0 | 22 | 0,7 | 0 % |
| I060 | Relicario de dos mundos | Arma | Reliquia | 150 | 15 | 18 | 0 | 0 % |
| I061 | Orbe de las estrellas | Arma | Orbe | 190 | 0 | 31 | 0,5 | 5 % |
| I062 | Corazón rúnico de basalto | Arma | Foco | 235 | 10 | 37 | 0,2 | 0 % |
| I063 | Jubón de cuero | Protección | Armadura | 8 | 2 | 0 | 0 | 0 % |
| I064 | Túnica de aprendiz | Protección | Túnica | 8 | 0 | 2 | 0 | 0 % |
| I065 | Cota de malla | Protección | Armadura | 20 | 5 | 0 | 0 | 0 % |
| I066 | Manto de explorador | Protección | Capa | 25 | 2 | 1 | 0,3 | 0 % |
| I067 | Túnica ritual | Protección | Túnica | 38 | 0 | 7 | 0 | 0 % |
| I068 | Coraza de vigilia | Protección | Armadura | 50 | 9 | 0 | 0 | 0 % |
| I069 | Manto de rapidez | Protección | Capa | 65 | 2 | 2 | 0 | 8 % |
| I070 | Vestidura del fanal | Protección | Túnica | 85 | 0 | 11 | 0,4 | 0 % |
| I071 | Placas de basalto | Protección | Armadura | 120 | 15 | 3 | 0 | 0 % |
| I072 | Manto del guardián | Protección | Capa | 160 | 8 | 8 | 0,6 | 0 % |
| I073 | Broquel de madera | Protección | Escudo | 8 | 2 | 0 | 0,1 | 0 % |
| I074 | Escudo de hierro | Protección | Escudo | 18 | 4 | 0 | 0,2 | 0 % |
| I075 | Rodillera de combate | Protección | Escudo | 25 | 3 | 0 | 0 | 5 % |
| I076 | Égida de cobre | Protección | Escudo | 35 | 4 | 3 | 0 | 0 % |
| I077 | Escudo del bastión | Protección | Escudo | 48 | 8 | 0 | 0,2 | 0 % |
| I078 | Égida de cristal | Protección | Escudo | 65 | 2 | 9 | 0 | 0 % |
| I079 | Escudo de la forja | Protección | Escudo | 85 | 12 | 0 | 0,3 | 0 % |
| I080 | Égida del juramento | Protección | Escudo | 110 | 10 | 8 | 0 | 0 % |
| I081 | Guardia de runas | Protección | Escudo | 145 | 9 | 12 | 0,2 | 0 % |
| I082 | Escudo de la última puerta | Protección | Escudo | 190 | 18 | 6 | 0,4 | 0 % |
| I083 | Diente de lobo | Accesorio | Amuleto | 8 | 2 | 0 | 0 | 0 % |
| I084 | Colgante de cuarzo | Accesorio | Amuleto | 8 | 0 | 2 | 0 | 0 % |
| I085 | Sello del rastreador | Accesorio | Talismán | 20 | 1 | 1 | 0,3 | 0 % |
| I086 | Medallón de bruma | Accesorio | Amuleto | 35 | 0 | 5 | 0,3 | 0 % |
| I087 | Amuleto de sangre pétrea | Accesorio | Amuleto | 50 | 9 | 0 | 0 | 0 % |
| I088 | Talismán del cuervo | Accesorio | Talismán | 68 | 3 | 5 | 0,4 | 0 % |
| I089 | Medallón del eco | Accesorio | Amuleto | 92 | 6 | 6 | 0 | 4 % |
| I090 | Amuleto de luz antigua | Accesorio | Amuleto | 125 | 4 | 12 | 0,5 | 0 % |
| I091 | Sello del umbral eterno | Accesorio | Talismán | 180 | 11 | 11 | 0,4 | 3 % |
| I092 | Anillo de cobre | Accesorio | Anillo | 8 | 1 | 1 | 0 | 0 % |
| I093 | Anillo de agilidad | Accesorio | Anillo | 18 | 0 | 0 | 0 | 6 % |
| I094 | Brújula de exploración | Accesorio | Reliquia | 24 | 0 | 0 | 0,5 | 0 % |
| I095 | Sortija de fuerza | Accesorio | Anillo | 35 | 6 | 0 | 0 | 0 % |
| I096 | Sortija de saber | Accesorio | Anillo | 35 | 0 | 6 | 0 | 0 % |
| I097 | Anillo de doble aliento | Accesorio | Anillo | 55 | 4 | 4 | 0 | 3 % |
| I098 | Cronómetro alquímico | Accesorio | Artefacto | 80 | 0 | 3 | 0 | 12 % |
| I099 | Brújula de las estrellas | Accesorio | Artefacto | 125 | 2 | 2 | 1 | 0 % |
| I100 | Anillo de la fragua eterna | Accesorio | Anillo | 185 | 12 | 12 | 0 | 5 % |

## 8. Enemigos de la campaña

Estos 24 son los que salen en las 100 oleadas. La vida y la velocidad de la ficha son la base. Cada oleada las multiplica. La resistencia está en puntos porcentuales y el combate la usa como fracción, con tope 90 %. La puerta pierde la vida indicada si el enemigo llega al final del camino. El oro de la ficha no es el botín: el botín va escrito en cada aparición de la oleada. El efecto especial de cada ficha también se ejecuta: aura, ocultación, cura, escudo, división, limpieza, resistencia al control, fase, coraza, estandarte, ciclo e invocación. Las crías de la colmena y de los jefes no heredan el efecto y su botín es 0. El detalle está en `Docs/V1_ENEMY_BEHAVIOURS.md`.

| Id | Nombre | Rango | Vida | Velocidad | Res. física | Res. mágica | Movimiento | Daño a la puerta |
|---|---|---|---:|---:|---:|---:|---|---:|
| raider | Saqueador | Normal | 12 | 0,85 | 0 % | 0 % | Suelo | 1 |
| runner | Corredor | Normal | 8 | 1,35 | 0 % | 0 % | Suelo | 1 |
| armored | Blindado | Normal | 25 | 0,65 | 45 % | 5 % | Suelo | 2 |
| wraith | Espectro | Normal | 18 | 0,9 | 5 % | 45 % | Suelo | 1 |
| harpy | Hostigador alado | Normal | 16 | 1,1 | 10 % | 10 % | Aire | 1 |
| chieftain | Caudillo | Élite | 90 | 0,65 | 25 % | 20 % | Suelo | 3 |
| stalker | Acechador | Normal | 14 | 1,05 | 10 % | 10 % | Suelo | 1 |
| regenerating | Regenerador | Normal | 24 | 0,8 | 10 % | 20 % | Suelo | 1 |
| rune_bearer | Portador de runas | Normal | 22 | 0,8 | 15 % | 20 % | Suelo | 1 |
| brood | Colmena | Normal | 26 | 0,65 | 10 % | 10 % | Suelo | 2 |
| purifier | Purificador | Normal | 20 | 0,8 | 15 % | 15 % | Suelo | 1 |
| abyssal | Abisario | Normal | 30 | 0,75 | 20 % | 20 % | Suelo | 2 |
| stone_guard | Guardián pétreo | Normal | 34 | 0,55 | 65 % | 5 % | Suelo | 2 |
| rage | Berserker enemigo | Normal | 22 | 0,9 | 20 % | 5 % | Suelo | 1 |
| ash_shell | Coraza de ceniza | Normal | 26 | 0,75 | 15 % | 35 % | Suelo | 2 |
| healer | Chamán enemigo | Normal | 19 | 0,8 | 5 % | 15 % | Suelo | 1 |
| mist_beast | Bestia de niebla | Normal | 24 | 0,9 | 10 % | 20 % | Suelo | 1 |
| banner | Portador del estandarte | Normal | 25 | 0,75 | 20 % | 10 % | Suelo | 2 |
| mini_vigilia | Varkhul, Bastión de hierro | Élite | 135 | 0,65 | 45 % | 10 % | Suelo | 4 |
| mini_fanal | Mordraíz, Guardián del sotobosque | Élite | 135 | 0,65 | 25 % | 20 % | Suelo | 4 |
| mini_basalt | Azhrak, Centinela de escoria | Élite | 135 | 0,65 | 35 % | 10 % | Suelo | 4 |
| siege | Ghar’Vok, Coloso de la Vigilia | Jefe | 400 | 0,5 | 40 % | 15 % | Suelo | 20 |
| boss_fanal | Thal’Ruun, Corazón Corrupto | Jefe | 400 | 0,5 | 25 % | 25 % | Suelo | 20 |
| boss_basalt | Kharzeth, Devorador de Cenizas | Jefe | 400 | 0,5 | 45 % | 15 % | Suelo | 20 |

## 9. Fichas de catálogo

Un perfil nuevo guarda tres fichas de apoyo, defensor, arquera y maestra rúnica, con 10 de oro y sin héroes. La compañía solo enseña héroes reclutados, así que al empezar se ve vacía. En batalla, si ya hay un héroe, luchan los héroes, hasta seis. Si no hay ninguno, se pueden desplegar estas fichas. Su daño es el número de la tabla, no la fórmula de físico y mágico.

| Id | Nombre | Raza | Clase | Daño | Cada | Alcance | Tipo | Aire | Efecto | Coste de despliegue |
|---|---|---|---|---:|---:|---:|---|---|---|---:|
| defender | Defensor del Bastión | Enano | Guerrero | 18 | 1,1 s | 1,7 | physical | no | none | 55 |
| archer | Arquera de Hoja Clara | Elfo | Explorador | 13 | 0,7 s | 3,8 | physical | sí | none | 65 |
| runemage | Maestra Rúnica Enana | Enano | Mago | 22 | 1,2 s | 3 | magic | no | splash 0,9 | 85 |
| groshak | Escaladora de Basalto | Groshak | Guerrero | 40 | 1,5 s | 1,8 | physical | no | slow 0,25 / 1,8 s | 95 |
| korax | Arquera de Pluma Azur | Korax | Explorador | 22 | 0,8 s | 4,4 | physical | sí | none | 100 |
| lincer | Tiradora del Farol Azul | Lincer | Explorador | 30 | 1,4 s | 5 | physical | sí | none | 90 |
| alchemist | Destilador de Aceite | Goblin | Pícaro | 9 | 1,2 s | 3,1 | magic | no | slow 0,35 / 2,5 s | 70 |
| bard | Baladista de la Brasa | Draxxis | Bardo | 0 | 1 s | 2,8 | none | no | hasteAura 0,18 | 80 |
| cleric | Centinela de la Primera Luz | Humano | Clérigo | 0 | 1 s | 2,8 | none | no | damageAura 0,18 | 90 |
| necromancer | Tejedora de Lamentos | Orco | Nigromante | 26 | 1,4 s | 3,1 | magic | no | splash 1,2 | 100 |
| gnoll | Guardián del Cubil | Gnoll | Guerrero | 14 | 0,8 s | 1,8 | physical | no | none | 65 |
| orc | Chocador de Sangre | Orco | Guerrero | 37 | 1,4 s | 1,9 | physical | no | none | 90 |

El coste de despliegue de estas fichas pertenece al prototipo. En la campaña el oro del perfil no se descuenta al colocar un héroe.

## 10. Las tres rutas

Cada ruta tiene 100 oleadas, 10 estrellas y los checkpoints de después de las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90 y 99. La estrella de la 100 es la del jefe. El checkpoint 99 no da estrella y permite empezar en la 100. Hacen falta 0 estrellas para el Paso, 5 para el Bosque y 10 para la Cornisa. Las estrellas no se gastan: cuentan las de todas las rutas.

El mapa pintado mide 24 × 16. Hay 16 peanas. El camino es el de los puntos pintados, no el del prototipo de 15 oleadas. Un saqueador de campaña camina a 0,85.

| Ruta | Estrellas | Longitud del camino | Tiempo del saqueador a ×1 | A ×4 | Oro de todas las bajas | Bonus de cierre, no cobrado | Oro de diseño | Vida del jefe | Invocaciones extra |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Paso de la Vigilia | 0 | 61,26 | 72,1 s | 18 s | 1569 | 1184 | 2753 | 29506 | 0 |
| Bosque del Fanal | 5 | 56,01 | 65,9 s | 16,5 s | 1866 | 1397 | 3263 | 37768 | 440 |
| Cornisa de Basalto | 10 | 61,08 | 71,9 s | 18 s | 2180 | 1633 | 3813 | 48685 | 0 |

En cada ruta hay 1 672 enemigos escritos en el calendario. El Bosque es el único con invocaciones extra previstas, 440, y esas no pagan. La vida del jefe ya incluye el multiplicador de su oleada.

Doce peanas del Paso, quince del Bosque y trece de la Cornisa quedan a más de 1,7 del camino, que es el alcance del defensor de catálogo. Un héroe usa el alcance de su raza, de 2,5 a 3,5. El orco y el enano no alcanzan una peana en cada ruta: la 16 del Paso, la 4 del Bosque y la 9 de la Cornisa.

## 11. Oleadas

La oleada 100 es un solo jefe. Las oleadas 25, 50 y 75 llevan un minijefe en el grupo. El intervalo es el hueco entre apariciones. La vida total es la suma de las vidas ya escaladas de los enemigos escritos; no incluye las invocaciones que algún enemigo pueda llamar después.

### Paso de la Vigilia

Multiplicadores de ruta: vida ×1, velocidad ×1, oro de diseño ×1. La vida y la velocidad de cada oleada ya vienen aplicadas en la tabla. El oro de bajas es la suma de los botines de esa oleada.

Estrellas en las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90, 100. Checkpoints tras las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90, 99.

| Oleada | Tipo | Enemigos | Oro de bajas | Bonus no cobrado | Vida total | Intervalo | Estreno |
|---:|---|---|---:|---:|---:|---:|---|
| 1 | Normal | 5 Saqueador | 4 | 3 | 60 | 1350 ms | Saqueador |
| 2 | Normal | 5 Saqueador | 4 | 3 | 75 | 1342 ms |  |
| 3 | Normal | 5 Saqueador | 4 | 3 | 90 | 1334 ms |  |
| 4 | Normal | 5 Saqueador | 4 | 4 | 110 | 1326 ms |  |
| 5 | Normal | 4 Saqueador · 2 Corredor | 4 | 4 | 134 | 1318 ms | Corredor |
| 6 | Normal | 2 Corredor · 4 Saqueador | 4 | 4 | 150 | 1310 ms |  |
| 7 | Normal | 4 Saqueador · 2 Corredor | 5 | 4 | 170 | 1302 ms |  |
| 8 | Normal | 4 Saqueador · 2 Corredor | 5 | 4 | 192 | 1294 ms |  |
| 9 | Normal | 3 Corredor · 4 Saqueador | 5 | 4 | 234 | 1286 ms |  |
| 10 | Hito · estrella, checkpoint | 2 Corredor · 2 Blindado · 2 Saqueador · 1 Caudillo | 10 | 8 | 645 | 1278 ms | Blindado, Caudillo |
| 11 | Normal | 3 Guardián pétreo · 4 Saqueador | 6 | 4 | 587 | 1270 ms | Guardián pétreo |
| 12 | Normal | 5 Saqueador · 2 Corredor | 6 | 4 | 323 | 1262 ms |  |
| 13 | Normal | 4 Blindado · 2 Saqueador · 2 Corredor | 7 | 5 | 646 | 1254 ms |  |
| 14 | Normal | 4 Portador de runas · 2 Saqueador · 2 Corredor | 7 | 5 | 640 | 1246 ms | Portador de runas |
| 15 | Normal | 4 Corredor · 4 Saqueador | 7 | 5 | 432 | 1238 ms |  |
| 16 | Normal | 2 Guardián pétreo · 2 Portador de runas · 2 Blindado · 2 Saqueador | 7 | 6 | 1068 | 1230 ms |  |
| 17 | Normal | 7 Saqueador · 2 Corredor | 7 | 6 | 616 | 1222 ms |  |
| 18 | Normal | 3 Blindado · 4 Guardián pétreo · 2 Saqueador | 7 | 6 | 1538 | 1214 ms |  |
| 19 | Normal | 5 Corredor · 2 Guardián pétreo · 2 Saqueador | 8 | 6 | 920 | 1206 ms |  |
| 20 | Hito · estrella, checkpoint | 2 Blindado · 2 Espectro · 2 Portador de runas · 2 Saqueador · 1 Caudillo | 13 | 9 | 1803 | 1198 ms | Espectro |
| 21 | Normal | 6 Guardián pétreo · 2 Blindado · 2 Saqueador | 8 | 6 | 2174 | 1190 ms |  |
| 22 | Normal | 6 Corredor · 4 Saqueador | 9 | 6 | 792 | 1182 ms |  |
| 23 | Normal | 3 Portador de runas · 3 Espectro · 2 Blindado · 2 Saqueador | 9 | 6 | 1693 | 1174 ms |  |
| 24 | Normal | 3 Saqueador · 3 Guardián pétreo · 2 Portador de runas · 2 Corredor | 9 | 6 | 1818 | 1166 ms |  |
| 25 | Minijefe | 3 Guardián pétreo · 3 Portador de runas · 2 Blindado · 2 Saqueador · 1 Varkhul, Bastión de hierro | 9 | 7 | 3639 | 1158 ms | Varkhul, Bastión de hierro |
| 26 | Normal | 5 Berserker enemigo · 3 Saqueador · 3 Corredor | 9 | 7 | 1724 | 1150 ms | Berserker enemigo |
| 27 | Normal | 3 Saqueador · 6 Corredor · 2 Berserker enemigo | 9 | 7 | 1362 | 1142 ms |  |
| 28 | Normal | 3 Blindado · 3 Guardián pétreo · 3 Portador de runas · 2 Berserker enemigo | 10 | 7 | 3199 | 1134 ms |  |
| 29 | Normal | 3 Portador del estandarte · 6 Saqueador · 3 Corredor | 10 | 8 | 1995 | 1126 ms | Portador del estandarte |
| 30 | Hito · estrella, checkpoint | 3 Hostigador alado · 3 Saqueador · 3 Portador del estandarte · 2 Espectro · 1 Caudillo | 15 | 11 | 3471 | 1118 ms | Hostigador alado |
| 31 | Normal | 3 Hostigador alado · 3 Saqueador · 6 Corredor | 11 | 8 | 1683 | 1110 ms |  |
| 32 | Normal | 6 Blindado · 3 Guardián pétreo · 3 Hostigador alado | 11 | 8 | 3981 | 1102 ms |  |
| 33 | Normal | 7 Portador de runas · 3 Espectro · 3 Hostigador alado | 11 | 8 | 3538 | 1094 ms |  |
| 34 | Normal | 4 Berserker enemigo · 6 Corredor · 3 Portador del estandarte | 12 | 8 | 3038 | 1086 ms |  |
| 35 | Normal | 4 Saqueador · 3 Espectro · 6 Hostigador alado | 12 | 8 | 2967 | 1078 ms |  |
| 36 | Normal | 4 Guardián pétreo · 3 Portador del estandarte · 3 Blindado · 3 Saqueador | 12 | 8 | 5007 | 1070 ms |  |
| 37 | Normal | 11 Corredor · 3 Berserker enemigo | 12 | 9 | 2484 | 1062 ms |  |
| 38 | Normal | 4 Blindado · 4 Portador de runas · 3 Espectro · 3 Hostigador alado | 12 | 9 | 4858 | 1054 ms |  |
| 39 | Normal | 4 Guardián pétreo · 4 Saqueador · 3 Portador del estandarte · 3 Hostigador alado | 12 | 9 | 5332 | 1046 ms |  |
| 40 | Hito · estrella, checkpoint | 4 Espectro · 3 Portador de runas · 3 Hostigador alado · 3 Blindado · 1 Caudillo | 18 | 12 | 6315 | 1038 ms |  |
| 41 | Normal | 4 Corredor · 4 Berserker enemigo · 4 Portador del estandarte · 3 Saqueador | 13 | 9 | 4768 | 1030 ms |  |
| 42 | Normal | 8 Guardián pétreo · 7 Blindado | 13 | 9 | 8614 | 1022 ms |  |
| 43 | Normal | 8 Espectro · 4 Portador de runas · 3 Blindado | 13 | 10 | 6118 | 1014 ms |  |
| 44 | Normal | 8 Hostigador alado · 4 Berserker enemigo · 3 Corredor | 13 | 10 | 4947 | 1006 ms |  |
| 45 | Normal | 4 Portador del estandarte · 8 Saqueador · 4 Corredor | 14 | 10 | 4844 | 998 ms |  |
| 46 | Normal | 8 Berserker enemigo · 4 Guardián pétreo · 4 Corredor | 15 | 10 | 7552 | 990 ms |  |
| 47 | Normal | 8 Blindado · 4 Espectro · 4 Portador de runas | 15 | 10 | 8152 | 982 ms |  |
| 48 | Normal | 8 Hostigador alado · 4 Corredor · 4 Portador del estandarte | 15 | 10 | 6076 | 974 ms |  |
| 49 | Normal | 5 Guardián pétreo · 4 Portador de runas · 4 Blindado · 4 Portador del estandarte | 15 | 11 | 11014 | 966 ms |  |
| 50 | Minijefe · estrella, checkpoint | 4 Guardián pétreo · 4 Blindado · 4 Portador de runas · 4 Espectro · 1 Varkhul, Bastión de hierro | 20 | 14 | 13160 | 958 ms |  |
| 51 | Normal | 5 Acechador · 8 Saqueador · 4 Corredor | 15 | 11 | 5049 | 950 ms | Acechador |
| 52 | Normal | 5 Guardián pétreo · 4 Blindado · 4 Acechador · 4 Portador de runas | 16 | 11 | 10877 | 942 ms |  |
| 53 | Normal | 6 Espectro · 6 Portador de runas · 6 Hostigador alado | 16 | 11 | 9072 | 934 ms |  |
| 54 | Normal | 5 Blindado · 5 Corredor · 4 Acechador · 4 Berserker enemigo | 16 | 11 | 8590 | 926 ms |  |
| 55 | Normal | 5 Portador del estandarte · 5 Acechador · 4 Saqueador · 4 Corredor | 16 | 12 | 7858 | 918 ms |  |
| 56 | Normal | 9 Hostigador alado · 9 Acechador | 16 | 12 | 7929 | 910 ms |  |
| 57 | Normal | 10 Guardián pétreo · 5 Portador de runas · 4 Blindado | 16 | 12 | 16577 | 902 ms |  |
| 58 | Normal | 10 Corredor · 5 Berserker enemigo · 4 Portador del estandarte | 17 | 12 | 8981 | 894 ms |  |
| 59 | Normal | 5 Espectro · 5 Acechador · 5 Portador de runas · 4 Hostigador alado | 17 | 12 | 10612 | 886 ms |  |
| 60 | Hito · estrella, checkpoint | 5 Guardián pétreo · 5 Acechador · 4 Blindado · 4 Portador del estandarte · 1 Caudillo | 22 | 15 | 17271 | 878 ms |  |
| 61 | Normal | 5 Berserker enemigo · 10 Corredor · 5 Acechador | 18 | 13 | 8695 | 870 ms |  |
| 62 | Normal | 10 Guardián pétreo · 5 Portador de runas · 5 Blindado | 18 | 13 | 19705 | 862 ms |  |
| 63 | Normal | 5 Hostigador alado · 5 Portador de runas · 10 Espectro | 18 | 13 | 12995 | 854 ms |  |
| 64 | Normal | 5 Acechador · 5 Portador del estandarte · 10 Corredor | 19 | 13 | 9900 | 846 ms |  |
| 65 | Normal | 6 Blindado · 5 Guardián pétreo · 10 Acechador | 19 | 13 | 16951 | 838 ms |  |
| 66 | Normal | 6 Corredor · 5 Portador del estandarte · 5 Berserker enemigo · 5 Hostigador alado | 19 | 13 | 13702 | 830 ms |  |
| 67 | Normal | 6 Espectro · 10 Portador de runas · 5 Blindado | 19 | 14 | 17506 | 822 ms |  |
| 68 | Normal | 6 Guardián pétreo · 5 Acechador · 5 Corredor · 5 Hostigador alado | 19 | 14 | 15584 | 814 ms |  |
| 69 | Normal | 6 Portador del estandarte · 6 Blindado · 5 Saqueador · 5 Corredor | 19 | 14 | 16182 | 806 ms |  |
| 70 | Hito · estrella, checkpoint | 6 Guardián pétreo · 5 Portador de runas · 5 Espectro · 5 Acechador · 1 Caudillo | 25 | 17 | 23345 | 798 ms |  |
| 71 | Normal | 12 Acechador · 10 Corredor | 20 | 14 | 10506 | 790 ms |  |
| 72 | Normal | 12 Guardián pétreo · 5 Blindado · 5 Portador de runas | 20 | 14 | 27822 | 782 ms |  |
| 73 | Normal | 6 Hostigador alado · 6 Espectro · 6 Berserker enemigo · 5 Portador de runas | 21 | 14 | 19727 | 774 ms |  |
| 74 | Normal | 6 Portador del estandarte · 12 Berserker enemigo · 5 Corredor | 21 | 14 | 20518 | 766 ms |  |
| 75 | Minijefe | 6 Acechador · 6 Guardián pétreo · 5 Corredor · 5 Portador del estandarte · 1 Varkhul, Bastión de hierro | 21 | 14 | 27139 | 758 ms |  |
| 76 | Normal | 6 Abisario · 6 Portador de runas · 6 Hostigador alado · 5 Blindado | 21 | 15 | 25125 | 750 ms | Abisario |
| 77 | Normal | 12 Espectro · 6 Portador de runas · 6 Guardián pétreo | 22 | 15 | 26580 | 742 ms |  |
| 78 | Normal | 12 Guardián pétreo · 6 Acechador · 6 Portador de runas | 22 | 15 | 30666 | 734 ms |  |
| 79 | Normal | 6 Abisario · 6 Hostigador alado · 6 Portador del estandarte · 6 Corredor | 22 | 16 | 23784 | 726 ms |  |
| 80 | Hito · estrella, checkpoint | 6 Guardián pétreo · 6 Acechador · 6 Blindado · 5 Portador de runas · 1 Caudillo | 27 | 19 | 32657 | 718 ms |  |
| 81 | Normal | 7 Berserker enemigo · 6 Guardián pétreo · 6 Acechador · 6 Corredor | 22 | 16 | 25587 | 710 ms |  |
| 82 | Normal | 7 Portador de runas · 12 Guardián pétreo · 6 Blindado | 23 | 16 | 37928 | 702 ms |  |
| 83 | Normal | 13 Hostigador alado · 6 Acechador · 6 Portador de runas | 23 | 16 | 23033 | 694 ms |  |
| 84 | Normal | 7 Portador del estandarte · 6 Berserker enemigo · 6 Corredor · 6 Guardián pétreo | 23 | 16 | 30965 | 686 ms |  |
| 85 | Normal | 7 Blindado · 7 Guardián pétreo · 6 Acechador · 6 Hostigador alado | 24 | 16 | 33480 | 678 ms |  |
| 86 | Normal | 7 Abisario · 7 Guardián pétreo · 12 Saqueador | 24 | 16 | 34066 | 670 ms |  |
| 87 | Normal | 13 Corredor · 7 Abisario · 6 Acechador | 24 | 16 | 23336 | 662 ms |  |
| 88 | Normal | 7 Portador de runas · 7 Guardián pétreo · 6 Espectro · 6 Abisario | 24 | 17 | 40623 | 654 ms |  |
| 89 | Normal | 7 Abisario · 7 Berserker enemigo · 7 Portador del estandarte · 6 Corredor | 24 | 17 | 35724 | 646 ms |  |
| 90 | Hito · estrella, checkpoint | 7 Guardián pétreo · 7 Abisario · 6 Acechador · 6 Portador de runas · 1 Caudillo | 29 | 20 | 46731 | 638 ms |  |
| 91 | Normal | 7 Corredor · 7 Acechador · 7 Berserker enemigo · 6 Abisario | 25 | 17 | 30804 | 630 ms |  |
| 92 | Normal | 14 Guardián pétreo · 7 Portador de runas · 6 Abisario | 25 | 17 | 52056 | 622 ms |  |
| 93 | Normal | 14 Acechador · 14 Hostigador alado | 25 | 18 | 27482 | 614 ms |  |
| 94 | Normal | 7 Portador de runas · 14 Espectro · 7 Abisario | 26 | 18 | 41020 | 606 ms |  |
| 95 | Normal | 7 Portador del estandarte · 14 Corredor · 7 Berserker enemigo | 26 | 18 | 29883 | 598 ms |  |
| 96 | Normal | 7 Guardián pétreo · 7 Portador de runas · 7 Abisario · 7 Blindado | 26 | 18 | 53571 | 590 ms |  |
| 97 | Normal | 8 Hostigador alado · 7 Acechador · 7 Corredor · 7 Portador del estandarte | 27 | 18 | 32048 | 582 ms |  |
| 98 | Normal | 15 Abisario · 7 Guardián pétreo · 7 Portador de runas | 27 | 18 | 60072 | 574 ms |  |
| 99 | Checkpoint | 8 Espectro · 7 Blindado · 7 Guardián pétreo · 7 Abisario | 27 | 18 | 55654 | 566 ms |  |
| 100 | Jefe · estrella | 1 Ghar’Vok, Coloso de la Vigilia | 28 | 94 | 29506 | 0 ms | Ghar’Vok, Coloso de la Vigilia |

### Bosque del Fanal

Multiplicadores de ruta: vida ×1,28, velocidad ×1,04, oro de diseño ×1,2. La vida y la velocidad de cada oleada ya vienen aplicadas en la tabla. El oro de bajas es la suma de los botines de esa oleada.

Estrellas en las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90, 100. Checkpoints tras las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90, 99.

| Oleada | Tipo | Enemigos | Oro de bajas | Bonus no cobrado | Vida total | Intervalo | Estreno |
|---:|---|---|---:|---:|---:|---:|---|
| 1 | Normal | 5 Saqueador | 4 | 4 | 80 | 1350 ms | Saqueador |
| 2 | Normal | 5 Saqueador | 4 | 4 | 100 | 1342 ms |  |
| 3 | Normal | 4 Saqueador · 1 Corredor | 4 | 4 | 112 | 1334 ms | Corredor |
| 4 | Normal | 3 Saqueador · 2 Corredor | 5 | 4 | 122 | 1326 ms |  |
| 5 | Normal | 4 Corredor · 2 Saqueador | 5 | 4 | 148 | 1318 ms |  |
| 6 | Normal | 4 Saqueador · 2 Corredor | 5 | 4 | 192 | 1310 ms |  |
| 7 | Normal | 2 Blindado · 2 Corredor · 2 Saqueador | 6 | 4 | 304 | 1302 ms | Blindado |
| 8 | Normal | 2 Blindado · 3 Saqueador · 1 Corredor | 6 | 4 | 353 | 1294 ms |  |
| 9 | Normal | 4 Corredor · 2 Blindado · 1 Saqueador | 6 | 4 | 394 | 1286 ms |  |
| 10 | Hito · estrella, checkpoint | 2 Blindado · 2 Corredor · 2 Saqueador · 1 Caudillo | 12 | 9 | 825 | 1278 ms | Caudillo |
| 11 | Normal | 2 Regenerador · 5 Saqueador | 7 | 5 | 540 | 1270 ms | Regenerador |
| 12 | Normal | 3 Corredor · 4 Saqueador | 7 | 5 | 396 | 1262 ms |  |
| 13 | Normal | 4 Regenerador · 2 Blindado · 2 Saqueador | 8 | 6 | 1006 | 1254 ms |  |
| 14 | Normal | 2 Colmena · 4 Saqueador · 2 Corredor | 8 | 6 | 742 | 1246 ms | Colmena |
| 15 | Normal | 4 Corredor · 2 Colmena · 2 Saqueador | 8 | 6 | 742 | 1238 ms |  |
| 16 | Normal | 4 Regenerador · 2 Colmena · 2 Blindado | 9 | 6 | 1454 | 1230 ms |  |
| 17 | Normal | 5 Saqueador · 2 Corredor · 2 Colmena | 9 | 6 | 1009 | 1222 ms |  |
| 18 | Normal | 3 Regenerador · 4 Espectro · 2 Saqueador | 9 | 6 | 1409 | 1214 ms | Espectro |
| 19 | Normal | 3 Corredor · 2 Colmena · 2 Regenerador · 2 Saqueador | 9 | 7 | 1320 | 1206 ms |  |
| 20 | Hito · estrella, checkpoint | 2 Blindado · 2 Espectro · 2 Regenerador · 2 Colmena · 1 Caudillo | 15 | 11 | 2607 | 1198 ms |  |
| 21 | Normal | 5 Regenerador · 3 Blindado · 2 Colmena | 9 | 7 | 2470 | 1190 ms |  |
| 22 | Normal | 6 Corredor · 2 Colmena · 2 Saqueador | 10 | 8 | 1314 | 1182 ms |  |
| 23 | Normal | 3 Colmena · 3 Regenerador · 2 Blindado · 2 Espectro | 10 | 8 | 2634 | 1174 ms |  |
| 24 | Normal | 3 Regenerador · 3 Colmena · 2 Espectro · 2 Corredor | 10 | 8 | 2376 | 1166 ms |  |
| 25 | Minijefe | 3 Blindado · 5 Regenerador · 2 Colmena · 1 Mordraíz, Guardián del sotobosque | 11 | 8 | 4720 | 1158 ms | Mordraíz, Guardián del sotobosque |
| 26 | Normal | 5 Chamán enemigo · 3 Saqueador · 3 Corredor | 11 | 8 | 2015 | 1150 ms | Chamán enemigo |
| 27 | Normal | 3 Colmena · 3 Corredor · 3 Regenerador · 2 Saqueador | 11 | 8 | 2698 | 1142 ms |  |
| 28 | Normal | 3 Blindado · 3 Colmena · 3 Regenerador · 2 Chamán enemigo | 12 | 8 | 3749 | 1134 ms |  |
| 29 | Normal | 3 Bestia de niebla · 6 Saqueador · 3 Corredor | 12 | 9 | 2508 | 1126 ms | Bestia de niebla |
| 30 | Hito · estrella, checkpoint | 3 Hostigador alado · 3 Bestia de niebla · 3 Regenerador · 2 Espectro · 1 Caudillo | 18 | 13 | 4958 | 1118 ms | Hostigador alado |
| 31 | Normal | 3 Hostigador alado · 3 Bestia de niebla · 6 Corredor | 13 | 9 | 2742 | 1110 ms |  |
| 32 | Normal | 6 Regenerador · 3 Colmena · 3 Blindado | 13 | 9 | 5037 | 1102 ms |  |
| 33 | Normal | 7 Espectro · 3 Chamán enemigo · 3 Regenerador | 13 | 9 | 4506 | 1094 ms |  |
| 34 | Normal | 7 Bestia de niebla · 6 Corredor | 14 | 10 | 3982 | 1086 ms |  |
| 35 | Normal | 4 Saqueador · 3 Regenerador · 3 Hostigador alado · 3 Colmena | 14 | 10 | 4709 | 1078 ms |  |
| 36 | Normal | 4 Chamán enemigo · 6 Regenerador · 3 Blindado | 14 | 10 | 5865 | 1070 ms |  |
| 37 | Normal | 8 Corredor · 3 Colmena · 3 Bestia de niebla | 15 | 10 | 4427 | 1062 ms |  |
| 38 | Normal | 4 Blindado · 4 Espectro · 3 Colmena · 3 Chamán enemigo | 15 | 10 | 6580 | 1054 ms |  |
| 39 | Normal | 4 Regenerador · 4 Bestia de niebla · 6 Hostigador alado | 15 | 10 | 6400 | 1046 ms |  |
| 40 | Hito · estrella, checkpoint | 4 Regenerador · 3 Chamán enemigo · 3 Espectro · 3 Bestia de niebla · 1 Caudillo | 21 | 15 | 8487 | 1038 ms |  |
| 41 | Normal | 7 Corredor · 4 Colmena · 4 Bestia de niebla | 15 | 11 | 6105 | 1030 ms |  |
| 42 | Normal | 8 Regenerador · 4 Blindado · 3 Colmena | 15 | 11 | 9123 | 1022 ms |  |
| 43 | Normal | 8 Espectro · 4 Regenerador · 3 Chamán enemigo | 16 | 11 | 7572 | 1014 ms |  |
| 44 | Normal | 4 Hostigador alado · 8 Bestia de niebla · 3 Corredor | 16 | 11 | 7377 | 1006 ms |  |
| 45 | Normal | 4 Chamán enemigo · 4 Colmena · 8 Saqueador | 16 | 12 | 7512 | 998 ms |  |
| 46 | Normal | 8 Regenerador · 4 Colmena · 4 Chamán enemigo | 18 | 12 | 10448 | 990 ms |  |
| 47 | Normal | 4 Blindado · 4 Espectro · 4 Regenerador · 4 Colmena | 18 | 12 | 10776 | 982 ms |  |
| 48 | Normal | 8 Hostigador alado · 4 Bestia de niebla · 4 Corredor | 18 | 12 | 7648 | 974 ms |  |
| 49 | Normal | 5 Regenerador · 4 Blindado · 4 Chamán enemigo · 4 Bestia de niebla | 18 | 13 | 12071 | 966 ms |  |
| 50 | Minijefe · estrella, checkpoint | 4 Bestia de niebla · 4 Regenerador · 4 Colmena · 4 Espectro · 1 Mordraíz, Guardián del sotobosque | 24 | 16 | 15952 | 958 ms |  |
| 51 | Normal | 5 Purificador · 4 Regenerador · 8 Saqueador | 18 | 13 | 9537 | 950 ms | Purificador |
| 52 | Normal | 5 Regenerador · 4 Blindado · 4 Purificador · 4 Chamán enemigo | 19 | 13 | 12639 | 942 ms |  |
| 53 | Normal | 5 Bestia de niebla · 5 Espectro · 4 Regenerador · 4 Chamán enemigo | 19 | 13 | 13213 | 934 ms |  |
| 54 | Normal | 5 Colmena · 5 Corredor · 4 Purificador · 4 Regenerador | 19 | 13 | 12306 | 926 ms |  |
| 55 | Normal | 5 Chamán enemigo · 5 Regenerador · 4 Bestia de niebla · 4 Corredor | 19 | 14 | 12540 | 918 ms |  |
| 56 | Normal | 9 Hostigador alado · 9 Bestia de niebla | 19 | 14 | 13518 | 910 ms |  |
| 57 | Normal | 5 Colmena · 5 Regenerador · 5 Blindado · 4 Purificador | 19 | 14 | 17553 | 902 ms |  |
| 58 | Normal | 10 Corredor · 5 Bestia de niebla · 4 Colmena | 20 | 14 | 12045 | 894 ms |  |
| 59 | Normal | 5 Espectro · 5 Purificador · 5 Regenerador · 4 Chamán enemigo | 20 | 14 | 15693 | 886 ms |  |
| 60 | Hito · estrella, checkpoint | 5 Regenerador · 5 Colmena · 4 Blindado · 4 Purificador · 1 Caudillo | 26 | 18 | 21685 | 878 ms |  |
| 61 | Normal | 10 Bestia de niebla · 5 Corredor · 5 Colmena | 22 | 15 | 17545 | 870 ms |  |
| 62 | Normal | 10 Regenerador · 5 Colmena · 5 Blindado | 22 | 15 | 21710 | 862 ms |  |
| 63 | Normal | 5 Hostigador alado · 5 Chamán enemigo · 5 Espectro · 5 Regenerador | 22 | 15 | 17305 | 854 ms |  |
| 64 | Normal | 5 Bestia de niebla · 5 Purificador · 5 Colmena · 5 Corredor | 22 | 16 | 17960 | 846 ms |  |
| 65 | Normal | 6 Regenerador · 5 Blindado · 10 Purificador | 22 | 16 | 22127 | 838 ms |  |
| 66 | Normal | 6 Corredor · 5 Colmena · 5 Bestia de niebla · 5 Hostigador alado | 22 | 16 | 18262 | 830 ms |  |
| 67 | Normal | 6 Espectro · 10 Regenerador · 5 Chamán enemigo | 23 | 16 | 21910 | 822 ms |  |
| 68 | Normal | 6 Purificador · 5 Colmena · 5 Regenerador · 5 Bestia de niebla | 23 | 16 | 24802 | 814 ms |  |
| 69 | Normal | 6 Chamán enemigo · 6 Regenerador · 5 Corredor · 5 Colmena | 23 | 16 | 22167 | 806 ms |  |
| 70 | Hito · estrella, checkpoint | 6 Regenerador · 5 Chamán enemigo · 5 Espectro · 5 Purificador · 1 Caudillo | 30 | 20 | 27487 | 798 ms |  |
| 71 | Normal | 6 Bestia de niebla · 6 Colmena · 10 Corredor | 24 | 16 | 20588 | 790 ms |  |
| 72 | Normal | 11 Regenerador · 6 Blindado · 5 Colmena | 24 | 16 | 30123 | 782 ms |  |
| 73 | Normal | 6 Hostigador alado · 6 Espectro · 6 Chamán enemigo · 5 Purificador | 25 | 17 | 23660 | 774 ms |  |
| 74 | Normal | 6 Chamán enemigo · 6 Purificador · 6 Colmena · 5 Corredor | 25 | 17 | 24875 | 766 ms |  |
| 75 | Minijefe | 6 Bestia de niebla · 6 Colmena · 5 Regenerador · 5 Purificador · 1 Mordraíz, Guardián del sotobosque | 25 | 17 | 38697 | 758 ms |  |
| 76 | Normal | 6 Acechador · 6 Regenerador · 6 Hostigador alado · 5 Chamán enemigo | 25 | 18 | 25289 | 750 ms | Acechador |
| 77 | Normal | 6 Espectro · 12 Regenerador · 6 Purificador | 26 | 18 | 31794 | 742 ms |  |
| 78 | Normal | 6 Colmena · 6 Regenerador · 6 Bestia de niebla · 6 Purificador | 26 | 18 | 35478 | 734 ms |  |
| 79 | Normal | 6 Portador del estandarte · 6 Bestia de niebla · 6 Chamán enemigo · 6 Colmena | 27 | 18 | 36210 | 726 ms | Portador del estandarte |
| 80 | Hito · estrella, checkpoint | 6 Purificador · 6 Regenerador · 6 Chamán enemigo · 5 Bestia de niebla · 1 Caudillo | 33 | 22 | 38517 | 718 ms |  |
| 81 | Normal | 7 Colmena · 6 Bestia de niebla · 6 Regenerador · 6 Chamán enemigo | 27 | 18 | 39034 | 710 ms |  |
| 82 | Normal | 13 Regenerador · 6 Blindado · 6 Purificador | 27 | 19 | 39676 | 702 ms |  |
| 83 | Normal | 7 Hostigador alado · 12 Bestia de niebla · 6 Chamán enemigo | 27 | 19 | 35745 | 694 ms |  |
| 84 | Normal | 7 Corredor · 6 Colmena · 6 Purificador · 6 Chamán enemigo | 27 | 19 | 31617 | 686 ms |  |
| 85 | Normal | 7 Regenerador · 7 Colmena · 6 Purificador · 6 Bestia de niebla | 28 | 20 | 44365 | 678 ms |  |
| 86 | Normal | 7 Acechador · 7 Regenerador · 12 Saqueador | 28 | 20 | 30201 | 670 ms |  |
| 87 | Normal | 7 Corredor · 7 Colmena · 6 Acechador · 6 Bestia de niebla | 28 | 20 | 34976 | 662 ms |  |
| 88 | Normal | 7 Regenerador · 7 Purificador · 6 Acechador · 6 Bestia de niebla | 29 | 20 | 40984 | 654 ms |  |
| 89 | Normal | 7 Portador del estandarte · 7 Colmena · 7 Corredor · 6 Chamán enemigo | 29 | 20 | 41052 | 646 ms |  |
| 90 | Hito · estrella, checkpoint | 7 Portador del estandarte · 7 Regenerador · 6 Bestia de niebla · 6 Acechador · 1 Caudillo | 34 | 24 | 52438 | 638 ms |  |
| 91 | Normal | 7 Acechador · 7 Bestia de niebla · 7 Corredor · 6 Colmena | 30 | 20 | 38619 | 630 ms |  |
| 92 | Normal | 7 Regenerador · 7 Purificador · 7 Colmena · 6 Chamán enemigo | 30 | 20 | 49684 | 622 ms |  |
| 93 | Normal | 7 Acechador · 14 Hostigador alado · 7 Bestia de niebla | 30 | 21 | 41034 | 614 ms |  |
| 94 | Normal | 7 Colmena · 7 Espectro · 7 Chamán enemigo · 7 Regenerador | 31 | 21 | 51898 | 606 ms |  |
| 95 | Normal | 7 Portador del estandarte · 7 Bestia de niebla · 14 Corredor | 31 | 21 | 39459 | 598 ms |  |
| 96 | Normal | 7 Regenerador · 7 Chamán enemigo · 7 Blindado · 7 Purificador | 31 | 21 | 54362 | 590 ms |  |
| 97 | Normal | 8 Bestia de niebla · 7 Colmena · 7 Acechador · 7 Corredor | 32 | 22 | 47410 | 582 ms |  |
| 98 | Normal | 8 Acechador · 7 Purificador · 7 Regenerador · 7 Portador del estandarte | 32 | 22 | 54339 | 574 ms |  |
| 99 | Checkpoint | 8 Espectro · 7 Regenerador · 7 Colmena · 7 Purificador | 32 | 22 | 58890 | 566 ms |  |
| 100 | Jefe · estrella | 1 Thal’Ruun, Corazón Corrupto | 33 | 113 | 37768 | 0 ms | Thal’Ruun, Corazón Corrupto |

### Cornisa de Basalto

Multiplicadores de ruta: vida ×1,65, velocidad ×1,08, oro de diseño ×1,4. La vida y la velocidad de cada oleada ya vienen aplicadas en la tabla. El oro de bajas es la suma de los botines de esa oleada.

Estrellas en las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90, 100. Checkpoints tras las oleadas 10, 20, 30, 40, 50, 60, 70, 80, 90, 99.

| Oleada | Tipo | Enemigos | Oro de bajas | Bonus no cobrado | Vida total | Intervalo | Estreno |
|---:|---|---|---:|---:|---:|---:|---|
| 1 | Normal | 5 Saqueador | 5 | 4 | 100 | 1350 ms | Saqueador |
| 2 | Normal | 5 Saqueador | 5 | 4 | 125 | 1342 ms |  |
| 3 | Normal | 3 Corredor · 2 Saqueador | 5 | 4 | 120 | 1334 ms | Corredor |
| 4 | Normal | 3 Saqueador · 2 Corredor | 6 | 5 | 153 | 1326 ms |  |
| 5 | Normal | 2 Blindado · 3 Saqueador · 1 Corredor | 6 | 5 | 320 | 1318 ms | Blindado |
| 6 | Normal | 3 Blindado · 2 Corredor · 1 Saqueador | 6 | 5 | 397 | 1310 ms |  |
| 7 | Normal | 4 Corredor · 1 Blindado · 1 Saqueador | 7 | 5 | 301 | 1302 ms |  |
| 8 | Normal | 3 Blindado · 2 Saqueador · 1 Corredor | 7 | 5 | 518 | 1294 ms |  |
| 9 | Normal | 2 Blindado · 3 Saqueador · 2 Corredor | 7 | 5 | 549 | 1286 ms |  |
| 10 | Hito · estrella, checkpoint | 2 Blindado · 2 Corredor · 2 Saqueador · 1 Caudillo | 15 | 10 | 1064 | 1278 ms | Caudillo |
| 11 | Normal | 2 Coraza de ceniza · 5 Saqueador | 8 | 6 | 726 | 1270 ms | Coraza de ceniza |
| 12 | Normal | 5 Corredor · 2 Saqueador | 8 | 6 | 455 | 1262 ms |  |
| 13 | Normal | 4 Coraza de ceniza · 2 Blindado · 2 Saqueador | 9 | 7 | 1356 | 1254 ms |  |
| 14 | Normal | 2 Guardián pétreo · 4 Saqueador · 2 Corredor | 9 | 7 | 1086 | 1246 ms | Guardián pétreo |
| 15 | Normal | 4 Corredor · 2 Guardián pétreo · 2 Saqueador | 9 | 7 | 1096 | 1238 ms |  |
| 16 | Normal | 2 Coraza de ceniza · 2 Guardián pétreo · 2 Blindado · 2 Saqueador | 10 | 8 | 1838 | 1230 ms |  |
| 17 | Normal | 5 Saqueador · 2 Corredor · 2 Coraza de ceniza | 10 | 8 | 1298 | 1222 ms |  |
| 18 | Normal | 3 Blindado · 4 Coraza de ceniza · 2 Saqueador | 10 | 8 | 2190 | 1214 ms |  |
| 19 | Normal | 3 Espectro · 2 Coraza de ceniza · 2 Corredor · 2 Saqueador | 11 | 8 | 1677 | 1206 ms | Espectro |
| 20 | Hito · estrella, checkpoint | 2 Espectro · 4 Coraza de ceniza · 2 Blindado · 1 Caudillo | 18 | 12 | 3404 | 1198 ms |  |
| 21 | Normal | 3 Guardián pétreo · 5 Blindado · 2 Coraza de ceniza | 11 | 8 | 3594 | 1190 ms |  |
| 22 | Normal | 6 Corredor · 2 Coraza de ceniza · 2 Saqueador | 12 | 9 | 1690 | 1182 ms |  |
| 23 | Normal | 3 Coraza de ceniza · 3 Guardián pétreo · 2 Espectro · 2 Blindado | 12 | 9 | 3825 | 1174 ms |  |
| 24 | Normal | 3 Guardián pétreo · 3 Coraza de ceniza · 2 Espectro · 2 Corredor | 12 | 9 | 3515 | 1166 ms |  |
| 25 | Minijefe | 6 Guardián pétreo · 2 Blindado · 2 Coraza de ceniza · 1 Azhrak, Centinela de escoria | 13 | 9 | 7018 | 1158 ms | Azhrak, Centinela de escoria |
| 26 | Normal | 5 Portador de runas · 3 Corredor · 3 Coraza de ceniza | 13 | 9 | 3547 | 1150 ms | Portador de runas |
| 27 | Normal | 3 Coraza de ceniza · 3 Guardián pétreo · 3 Corredor · 2 Saqueador | 13 | 9 | 4001 | 1142 ms |  |
| 28 | Normal | 3 Blindado · 3 Portador de runas · 3 Espectro · 2 Guardián pétreo | 13 | 10 | 4832 | 1134 ms |  |
| 29 | Normal | 3 Hostigador alado · 6 Saqueador · 3 Corredor | 15 | 10 | 2772 | 1126 ms | Hostigador alado |
| 30 | Hito · estrella, checkpoint | 3 Hostigador alado · 3 Portador de runas · 3 Coraza de ceniza · 2 Espectro · 1 Caudillo | 21 | 15 | 6389 | 1118 ms |  |
| 31 | Normal | 3 Hostigador alado · 6 Corredor · 3 Coraza de ceniza | 15 | 11 | 3651 | 1110 ms |  |
| 32 | Normal | 6 Guardián pétreo · 3 Coraza de ceniza · 3 Blindado | 15 | 11 | 7812 | 1102 ms |  |
| 33 | Normal | 7 Espectro · 3 Portador de runas · 3 Coraza de ceniza | 15 | 11 | 6152 | 1094 ms |  |
| 34 | Normal | 4 Coraza de ceniza · 6 Corredor · 3 Portador de runas | 16 | 12 | 5174 | 1086 ms |  |
| 35 | Normal | 4 Saqueador · 9 Hostigador alado | 16 | 12 | 4739 | 1078 ms |  |
| 36 | Normal | 4 Guardián pétreo · 3 Portador de runas · 3 Blindado · 3 Coraza de ceniza | 16 | 12 | 9100 | 1070 ms |  |
| 37 | Normal | 14 Corredor | 17 | 12 | 2982 | 1062 ms |  |
| 38 | Normal | 4 Blindado · 4 Portador de runas · 3 Espectro · 3 Coraza de ceniza | 17 | 12 | 8837 | 1054 ms |  |
| 39 | Normal | 4 Hostigador alado · 4 Coraza de ceniza · 3 Guardián pétreo · 3 Portador de runas | 17 | 12 | 9617 | 1046 ms |  |
| 40 | Hito · estrella, checkpoint | 4 Espectro · 3 Portador de runas · 3 Guardián pétreo · 3 Coraza de ceniza · 1 Caudillo | 25 | 17 | 12100 | 1038 ms |  |
| 41 | Normal | 7 Corredor · 4 Portador de runas · 4 Coraza de ceniza | 18 | 12 | 7618 | 1030 ms |  |
| 42 | Normal | 8 Guardián pétreo · 4 Coraza de ceniza · 3 Blindado | 18 | 12 | 14326 | 1022 ms |  |
| 43 | Normal | 8 Espectro · 4 Portador de runas · 3 Coraza de ceniza | 19 | 13 | 10190 | 1014 ms |  |
| 44 | Normal | 8 Hostigador alado · 4 Corredor · 3 Coraza de ceniza | 19 | 13 | 8081 | 1006 ms |  |
| 45 | Normal | 4 Coraza de ceniza · 4 Guardián pétreo · 8 Saqueador | 19 | 14 | 11784 | 998 ms |  |
| 46 | Normal | 8 Portador de runas · 4 Guardián pétreo · 4 Corredor | 21 | 14 | 12448 | 990 ms |  |
| 47 | Normal | 8 Blindado · 4 Coraza de ceniza · 4 Espectro | 21 | 14 | 14044 | 982 ms |  |
| 48 | Normal | 8 Hostigador alado · 8 Corredor | 21 | 14 | 7392 | 974 ms |  |
| 49 | Normal | 5 Guardián pétreo · 4 Portador de runas · 4 Coraza de ceniza · 4 Blindado | 21 | 15 | 18333 | 966 ms |  |
| 50 | Minijefe · estrella, checkpoint | 4 Guardián pétreo · 4 Coraza de ceniza · 4 Portador de runas · 4 Espectro · 1 Azhrak, Centinela de escoria | 28 | 19 | 21869 | 958 ms |  |
| 51 | Normal | 5 Berserker enemigo · 4 Saqueador · 4 Corredor · 4 Coraza de ceniza | 21 | 15 | 12374 | 950 ms | Berserker enemigo |
| 52 | Normal | 5 Guardián pétreo · 4 Coraza de ceniza · 4 Portador de runas · 4 Berserker enemigo | 22 | 15 | 19493 | 942 ms |  |
| 53 | Normal | 6 Espectro · 6 Portador de runas · 6 Hostigador alado | 22 | 15 | 14976 | 934 ms |  |
| 54 | Normal | 5 Abisario · 5 Corredor · 4 Berserker enemigo · 4 Portador de runas | 22 | 15 | 16774 | 926 ms | Abisario |
| 55 | Normal | 5 Portador de runas · 5 Guardián pétreo · 4 Berserker enemigo · 4 Corredor | 23 | 16 | 18851 | 918 ms |  |
| 56 | Normal | 5 Abisario · 5 Guardián pétreo · 8 Saqueador | 23 | 16 | 20138 | 910 ms |  |
| 57 | Normal | 5 Guardián pétreo · 5 Abisario · 5 Coraza de ceniza · 4 Corredor | 23 | 16 | 23962 | 902 ms |  |
| 58 | Normal | 10 Corredor · 5 Berserker enemigo · 4 Abisario | 24 | 16 | 15829 | 894 ms |  |
| 59 | Normal | 5 Espectro · 5 Portador de runas · 5 Coraza de ceniza · 4 Abisario | 24 | 16 | 23578 | 886 ms |  |
| 60 | Hito · estrella, checkpoint | 5 Guardián pétreo · 5 Portador de runas · 4 Abisario · 4 Berserker enemigo · 1 Caudillo | 30 | 21 | 31066 | 878 ms |  |
| 61 | Normal | 5 Berserker enemigo · 10 Corredor · 5 Abisario | 25 | 18 | 18745 | 870 ms |  |
| 62 | Normal | 10 Guardián pétreo · 5 Portador de runas · 5 Coraza de ceniza | 25 | 18 | 32790 | 862 ms |  |
| 63 | Normal | 5 Hostigador alado · 5 Portador de runas · 10 Espectro | 25 | 18 | 21440 | 854 ms |  |
| 64 | Normal | 5 Abisario · 5 Berserker enemigo · 10 Corredor | 26 | 18 | 20185 | 846 ms |  |
| 65 | Normal | 6 Coraza de ceniza · 5 Guardián pétreo · 10 Abisario | 26 | 18 | 38061 | 838 ms |  |
| 66 | Normal | 6 Corredor · 5 Portador de runas · 5 Berserker enemigo · 5 Hostigador alado | 26 | 18 | 21668 | 830 ms |  |
| 67 | Normal | 6 Espectro · 5 Coraza de ceniza · 10 Portador de runas | 27 | 19 | 29193 | 822 ms |  |
| 68 | Normal | 6 Guardián pétreo · 5 Portador de runas · 5 Abisario · 5 Hostigador alado | 27 | 19 | 35488 | 814 ms |  |
| 69 | Normal | 6 Coraza de ceniza · 6 Blindado · 5 Berserker enemigo · 5 Corredor | 27 | 19 | 30434 | 806 ms |  |
| 70 | Hito · estrella, checkpoint | 6 Guardián pétreo · 5 Coraza de ceniza · 5 Espectro · 5 Abisario · 1 Caudillo | 34 | 24 | 45329 | 798 ms |  |
| 71 | Normal | 6 Berserker enemigo · 6 Abisario · 10 Corredor | 28 | 19 | 27370 | 790 ms |  |
| 72 | Normal | 6 Coraza de ceniza · 11 Guardián pétreo · 5 Portador de runas | 28 | 19 | 45683 | 782 ms |  |
| 73 | Normal | 6 Hostigador alado · 6 Espectro · 6 Berserker enemigo · 5 Portador de runas | 29 | 20 | 32535 | 774 ms |  |
| 74 | Normal | 6 Coraza de ceniza · 6 Berserker enemigo · 6 Abisario · 5 Corredor | 29 | 20 | 37869 | 766 ms |  |
| 75 | Minijefe | 6 Guardián pétreo · 6 Abisario · 5 Corredor · 5 Coraza de ceniza · 1 Azhrak, Centinela de escoria | 29 | 20 | 52466 | 758 ms |  |
| 76 | Normal | 6 Chamán enemigo · 6 Corredor · 6 Hostigador alado · 5 Blindado | 30 | 20 | 29796 | 750 ms | Chamán enemigo |
| 77 | Normal | 12 Espectro · 6 Portador de runas · 6 Coraza de ceniza | 30 | 21 | 40032 | 742 ms |  |
| 78 | Normal | 6 Guardián pétreo · 6 Chamán enemigo · 6 Abisario · 6 Portador de runas | 30 | 21 | 51078 | 734 ms |  |
| 79 | Normal | 6 Purificador · 6 Berserker enemigo · 6 Abisario · 6 Corredor | 31 | 22 | 39720 | 726 ms | Purificador |
| 80 | Hito · estrella, checkpoint | 6 Purificador · 6 Abisario · 6 Portador de runas · 5 Coraza de ceniza · 1 Caudillo | 38 | 26 | 55054 | 718 ms |  |
| 81 | Normal | 7 Berserker enemigo · 6 Coraza de ceniza · 6 Abisario · 6 Corredor | 31 | 22 | 46349 | 710 ms |  |
| 82 | Normal | 7 Portador del estandarte · 12 Guardián pétreo · 6 Blindado | 32 | 22 | 64417 | 702 ms | Portador del estandarte |
| 83 | Normal | 13 Hostigador alado · 6 Coraza de ceniza · 6 Portador de runas | 32 | 22 | 44454 | 694 ms |  |
| 84 | Normal | 7 Berserker enemigo · 6 Abisario · 6 Corredor · 6 Guardián pétreo | 32 | 22 | 53538 | 686 ms |  |
| 85 | Normal | 7 Coraza de ceniza · 7 Guardián pétreo · 6 Abisario · 6 Hostigador alado | 33 | 23 | 64833 | 678 ms |  |
| 86 | Normal | 7 Chamán enemigo · 7 Guardián pétreo · 6 Coraza de ceniza · 6 Saqueador | 33 | 23 | 56866 | 670 ms |  |
| 87 | Normal | 7 Corredor · 7 Abisario · 6 Chamán enemigo · 6 Coraza de ceniza | 33 | 23 | 51850 | 662 ms |  |
| 88 | Normal | 7 Portador de runas · 7 Guardián pétreo · 6 Chamán enemigo · 6 Abisario | 34 | 23 | 67620 | 654 ms |  |
| 89 | Normal | 7 Purificador · 7 Berserker enemigo · 7 Abisario · 6 Corredor | 34 | 23 | 55427 | 646 ms |  |
| 90 | Hito · estrella, checkpoint | 7 Purificador · 7 Guardián pétreo · 6 Coraza de ceniza · 6 Portador de runas · 1 Caudillo | 40 | 28 | 77310 | 638 ms |  |
| 91 | Normal | 7 Corredor · 7 Abisario · 7 Berserker enemigo · 6 Chamán enemigo | 34 | 24 | 55610 | 630 ms |  |
| 92 | Normal | 14 Guardián pétreo · 7 Portador de runas · 6 Purificador | 34 | 24 | 79527 | 622 ms |  |
| 93 | Normal | 14 Coraza de ceniza · 14 Hostigador alado | 36 | 24 | 63462 | 614 ms |  |
| 94 | Normal | 7 Portador de runas · 14 Espectro · 7 Abisario | 36 | 25 | 67662 | 606 ms |  |
| 95 | Normal | 7 Portador del estandarte · 14 Corredor · 7 Berserker enemigo | 36 | 25 | 49308 | 598 ms |  |
| 96 | Normal | 7 Guardián pétreo · 7 Portador de runas · 7 Abisario · 7 Blindado | 36 | 25 | 88375 | 590 ms |  |
| 97 | Normal | 8 Hostigador alado · 7 Chamán enemigo · 7 Corredor · 7 Portador del estandarte | 37 | 26 | 56942 | 582 ms |  |
| 98 | Normal | 15 Abisario · 7 Guardián pétreo · 7 Portador de runas | 37 | 26 | 99109 | 574 ms |  |
| 99 | Checkpoint | 8 Espectro · 7 Blindado · 7 Guardián pétreo · 7 Abisario | 37 | 26 | 91818 | 566 ms |  |
| 100 | Jefe · estrella | 1 Kharzeth, Devorador de Cenizas | 39 | 131 | 48685 | 0 ms | Kharzeth, Devorador de Cenizas |

## 12. Límites que usa el combate

| Límite | Valor |
|---|---|
| Compañía en el mapa | 6 |
| Peanas pintadas | 16 |
| Vida de la puerta | 20 |
| Simulación | 20 pasos por segundo, con semilla explícita |
| Velocidad de batalla | ×1, ×2, ×3 y ×4 |
| Espera de la autooleada | 5 s, también en la primera |
| Bloqueo de ataque tras moverse en combate | 0,75 s |
| Recarga mínima | 0,35 s |
| Recorte máximo de recarga | 40 % |
| Alcance | entre 1 y 6 |
| Resistencia | tope 90 % |
| Ralentización | tope 50 %, y 25 % en jefes, en las reglas de diseño |
| Nivel máximo | 99 |
| Clase | al pasar de 35 a 36 |
| Rama | al pasar de 66 a 67 |

