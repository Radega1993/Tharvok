# Mapa de arte — Compañía y Gremio

Base: `Assets/Tharvok/Art/UI/CompanyGuildV1/`. El enlace en tiempo de ejecución es `Assets/Umbral/Resources/Umbral/CompanyGuildArt.asset`, cargado con `Resources.Load("Umbral/CompanyGuildArt")`. El menú `Umbral/Art/Bind Company Guild` lo rellenó con 88 sprites. No usa `AssetDatabase` en el juego.

| Carpeta | Archivos | Nombre en el recurso |
|---|---|---|
| Icons | 18 | `icon_*` |
| Races | 10 | `race_{raceId}` para dwarf, elf, groshak, korax, lincer, goblin, draxxis, human, orc, gnoll |
| Classes | 36 | `class_{classId}` y `class_{branchId}` |
| Effects | 18 | `effect_*` |
| Grades | 6 | `grade_D`, `grade_C`, `grade_B`, `grade_A`, `grade_S`, `grade_S_plus` |

Los retratos de héroe no salen de esta carpeta. Siguen en `ArtBindings.Character` con el rango efectivo: rama solo si su padre es la clase actual; si no, rango I o la base de la raza. No hay sustituto de otra raza.

Los marcos, botones, fondo y logo siguen en el catálogo `UmbralAssetCatalog`. Ese archivo se restauró después de que un guardado global, durante la importación, le quitara sprites de unidad. El enlace nuevo ya no llama a `SaveAssets` sobre todo el proyecto.

Los SVG están en `Source/SVG/` y no entran en `Assets`. El manifiesto está en `Docs/manifest_ui_company_guild.json`. Las referencias visuales están en `Docs/Reference/`.
