# Compañía y Gremio — comportamiento real

Las dos pantallas las construye `CompanyGuildScreens` sobre el Canvas del menú. No usan la captura como fondo. El fondo sigue siendo `menu_background` cuando el catálogo de arte lo tiene.

## Compañía

Seis puestos en tres columnas y dos filas. El contador es el de `CompanyRoster`, con tope 6. Un puesto vacío dice «Añadir héroe» y abre el Gremio. Pulsar un héroe lo selecciona. El inspector muestra físico y mágico ya con el equipo, la recarga y el alcance de la tirada, y un DPS estimado. Si la clase no ataca, dice «Soporte».

«Editar equipo» abre las tres ranuras y el inventario de esa categoría. Si la copia es de otro héroe, pregunta antes de transferir. Cancelar no cambia nada.

La barra inferior cicla las formaciones guardadas, guarda la colocación de la batalla si existe y, si no, los identificadores de la compañía. «Volver» es el botón `CompanyBack`.

## Gremio

Lista con scroll de los héroes reclutados, no de ejemplos. Busca por nombre sin distinguir mayúsculas, filtra raza y clase, y ordena por nivel, nombre, calidad, físico o mágico. El inspector muestra el crecimiento de la tirada, no el del equipo, y el potencial respecto a la raza. Entrenar +1, +5, +10 o hasta el tope usa el coste ya existente. En el nivel 35 y en el 66 con clase se abre la elección de siempre; cancelar no cobra ese paso.

«Añadir a compañía» falla en silencio de dominio si ya hay seis; entonces el botón pasa a pedir un sustituto. «En compañía» permite quitarlo.

## Calidad

La letra no cambia al equipar ni al subir de nivel. S+ solo si los atributos variables están en el máximo de su raza. La insignia usa `grade_D` … `grade_S_plus` cuando el recurso está enlazado; si no, muestra la letra.

## Lo que no cambia

Fórmula de entrenamiento, precios, probabilidades, oleadas, oro por baja y el bonus de ruta que no se paga.
