# Integridad del equipo

Cada héroe lleva como mucho un arma, una protección y un accesorio. La ranura sale de la categoría del catálogo (`weapon`, `armor` o el accesorio), no del nombre del objeto.

- `OwnedItem.Id` es la copia comprada. Dos compras del mismo modelo son dos identificadores.
- `TryEquip` no roba. Si otro héroe ya lleva esa copia, el equipo no cambia.
- `TryTransfer` la suelta de todos y la asigna al destino. La pieza que ocupaba ese hueco vuelve al inventario, sin dueño y sin oro.
- Equipar o transferir no cobra.
- `RepairGear` se ejecuta al cargar. Si dos héroes apuntan a la misma copia, se queda el que aparece antes en la lista y se borra la otra referencia. Si la ranura no coincide o el identificador no existe, se quita la referencia. La copia comprada no se borra ni se inventan objetos.
- Un perfil sin la clave `companyIds` prepara los seis primeros héroes. Una lista vacía guardada se queda vacía. El recluta nuevo entra en la compañía mientras quede sitio.
- La batalla usa esos seis preparados. Si no hay ninguno, mantiene el comportamiento anterior de unidades de catálogo.

Los tests de esta regla están en `V1RemainderTests` y hay que ejecutarlos con el editor ya compilado. Hasta esa ejecución el resultado es UNVERIFIED.
