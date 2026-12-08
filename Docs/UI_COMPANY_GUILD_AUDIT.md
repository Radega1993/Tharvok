# Auditoría — Compañía y Gremio

Fecha: 8 de diciembre de 2026. Unity 6000.3.20f1 está abierto sobre este proyecto. El puente MCP de Cursor no ofreció herramientas; no hay capturas de Game View de esta pasada.

| Función | Estado | Fuente |
|---|---|---|
| Seis puestos de compañía, no los doce reclutados | PASS en código | `CompanyRoster`, `CompanyGuildScreens` |
| Gremio con búsqueda, raza, clase y orden | PASS en código | `CompanyGuildScreens.Filtered` |
| Entrenar +1/+5/+10/máximo sin saltar la clase ni la rama | PASS en código, fórmula intacta | `TavernBook.TryTrainMany` |
| Proyección 36/67/99 y potencial de tirada | PASS en tests de cifra | `TavernBook.PhysicalAt`, `TavernRules.Aptitude` |
| Una copia de objeto, un solo dueño | PASS en tests | `TryEquip` rechaza; `TryTransfer` confirma; `RepairGear` |
| Arte nuevo importado en `Assets/Tharvok/Art/UI/CompanyGuildV1` | PASS | 88 PNG enlazados en `CompanyGuildArt.asset` |
| Cabecera común y distribución 69/31 y 61/39 | PARTIAL | Construida con anclas. No comparada píxel a píxel con las referencias |
| DPS | PARTIAL | Es estimado: daño del `BattleSpec` partido por la recarga. El clérigo sale como soporte |
| Formaciones | PARTIAL | Siguen guardando la última colocación de batalla, o los héroes de la compañía si aún no hay peanas |
| Migración de perfiles viejos | PASS | Sin la clave `companyIds`, entran los seis primeros héroes. No se borra oro ni semilla. Tests 25/25 |
| QA visual 1920 y móvil | UNVERIFIED | El editor está abierto y el MCP no respondió en esta sesión |
| PlayMode de las pantallas nuevas | UNVERIFIED | No se lanzó PlayMode. El test viejo sigue buscando `CompanyBack` |
