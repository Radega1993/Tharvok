# Informe de pruebas — Compañía y Gremio

Ejecutado en el editor abierto, Unity 6000.3.20f1, EditMode, el 8 de diciembre de 2026.

| Grupo | Resultado |
|---|---|
| `V1RemainderTests` + `KitCombatTests` | 25 de 25 en verde, 0,75 s |

Los cinco casos nuevos cubren: una copia no se equipa en dos héroes hasta la transferencia; dos copias del mismo modelo sí; la reparación deja la copia en el primer héroe; la compañía para en seis y sustituye; la aptitud perfecta del orco es 1 y la calidad S+; un guardado sin `companyIds` prepara los seis primeros.

No se ejecutó la batería EditMode completa, ni PlayMode, ni el seguimiento de camino pintado, ni las resoluciones 1920×1080, 1600×900, 1280×720, 2560×1440 ni el móvil. Esas comprobaciones quedan UNVERIFIED. La consola del editor, después de compilar, no mostraba errores.

El catálogo general de arte perdió referencias de unidad al guardar todos los assets sucios durante la importación. Se restauró desde Git y se volvió a cargar en el editor: 48 unidades y 128 entradas de interfaz, sin marcar como modificado.
