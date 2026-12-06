# BASTIONES DEL UMBRAL — Starter Kit 0.1
**Título de trabajo (no aprobado)** · universo Gol’wark · Tower Defense RPG 2D original.

## Inicio (5 pasos)
1. En Unity Hub crea un proyecto NUEVO 2D (Unity 6 LTS instalada; apuntar versión exacta). No tocar KARVETH ni WARPAZ. Nombre técnico: BastionesDelUmbral.
2. Descomprime el ZIP fuera de Assets. Copia la carpeta `Assets/Umbral` a la raíz del nuevo proyecto (fusionar con Assets; no crear Assets/Assets). Copia `Docs`, `Tools`, `SourceArt`, `AGENTS.md` y `PROMPT_CURSOR.md` a la raíz.
3. Abre el proyecto en Unity y luego su carpeta raíz en Cursor. Conecta el MCP de Unity ya configurado en Cursor al proyecto nuevo; comprobar que el editor activo pertenece al proyecto correcto.
4. Abre `PROMPT_CURSOR.md` y pega el contenido íntegro en un chat Agent nuevo de Cursor. El primer objetivo es Sprint 0 y el vertical slice Sprint 1. No pedirle que implemente toda la V1 a la vez.
5. En Kubuntu: ejecutar `python3 Tools/validate_bundle.py` (solo Python estándar). Es una validación de datos, no significa que el juego ya esté hecho.

## Contenidos
- AGENTS.md: instrucciones persistentes de repositorio.
- PROMPT_CURSOR.md: prompt maestro, contrato MCP y criterios de aceptación.
- Docs/GDD.md: diseño de producto y jugabilidad.
- Docs/ARQUITECTURA.md: contratos, API, estructura, guardado, Unity y plataformas.
- Docs/SPRINTS_QA.md: roadmap, entregables y puertas de calidad.
- Docs/ASSETS_Y_PROMPTS.md: importación, identidad, inventario y prompts para arte definitivo.
- Docs/catalogo_unidades.csv: catálogo inicial exportado (UTF-8 BOM, separador ;).
- Assets/Umbral: sprites PNG, audio WAV PCM y cuatro JSON versionados.
- SourceArt/Portraits: 11 referencias raciales originales proporcionadas por el proyecto; no son retratos individuales exactos.
- Tools: generación reproducible de prototipo y validación estructural (Pillow solo para regenerar PNG/WAV; los assets ya están construidos).

## Alcance y estado
El paquete incluye los recursos funcionales necesarios para iniciar el desarrollo de un prototipo 2D. No es un proyecto Unity compilado, ni contiene assets ilustrados finales, animaciones completas, ejecutables ni certificados de plataforma. No hay editor Unity instalado en este entorno de preparación; Cursor debe ejecutar las pruebas y builds en tu equipo. El balance es inicial y deberá calibrarse simulando oleadas. Todos los personajes y nombres geográficos nuevos requieren revisión de canon. No sustituir el título ni el logo de KARVETH.
