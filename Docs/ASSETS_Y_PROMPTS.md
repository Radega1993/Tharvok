# Dirección artística, assets e instrucciones para generación final
El material ya incluido es propio o reutilizado de los archivos del universo. Los sprites originales de prototipo son miniaturas procedurales sencillas, no arte final. No usar capturas de otros juegos como atlas. La imagen `SourceArt/Concept/Battle_ArtDirection.png` es una referencia conceptual de estilo (las cifras, oleadas, iconos y nombres dibujados NO son especificación). No recortar la imagen para fabricar sprites o usarla de fondo con UI incrustada.

## Inventario e importación
| Carpeta | Cantidad | Formato | Uso |
|---|---:|---|---|
| SourceArt/Portraits | 11 | PNG 1024×1536 | referencias raciales, selección y códice; copiar solo los usados al runtime |
| SourceArt/Concept | 1 | PNG | dirección de arte, fuera de Assets |
| Art/Units | 12 | PNG RGBA 96×96 | miniatura provisional, pivote inferior centro |
| Art/Enemies | 7 | PNG RGBA 96×96 | enemigos provisionales, pivote inferior centro |
| Art/Terrain | 6 + 6 | PNG 64×64 tiles y 128×128 props | terreno, peana, puerta, árbol, roca, cajón, puente |
| Art/UI | 20 | PNG RGBA 64×64 | iconos oro/vida/ataque/rango/velocidad/armadura/magia/slow/air/upgrade/pause/play/double/lock/star/shield/settings/back/check/sell |
| Art/FX | 4 | PNG RGBA 64×64 | projectile/impact/aura/target |
| Audio | 8 | WAV PCM mono 48 kHz 16-bit | click/place/hit/kill/upgrade/wave/victory/defeat |
| Resources/Umbral/Data | 4 | JSON | units/enemies/routes/balance |

Importar sprites Single, Mesh Full Rect para UI y tiles, pivot center para iconos/UI/FX/tiles y bottom center (0.5,0.1 si la sombra ocupa 10%) para unidades/props. Filter Bilinear para estilo ilustrado, Clamp, alpha transparency, sin mipmaps; compresión por destino tras QA. Tiles terreno PPU64, unidad PPU96, prop PPU128. PPU no debe obligar a unidad ocupar toda la casilla; escala visual configurable. Usar atlas separados Terrain/Units/Enemies/UI/FX. No usar textura de terreno desplazada artísticamente como definición de ruta.

## Especificaciones de producción (siguiente fase, no incluidas como arte definitivo)
- Personajes: 12 bases, 12 variantes de ascenso cosmético (recolor autorizado), idle 4–6 frames, attack 4–6, hit 2, muerte/disolución 4 opcional. Para minimizar tiempo: un único sprite por orientación derecha, mirror horizontal cuando no haya insignias asimétricas; armas y VFX separados. 512×512 PNG transparente maestro, export individual 256×256 para runtime; pie en el mismo punto x=50%, y=12% desde abajo; sin texto, sombra o peana incrustada en el arte final. La sombra y peana se dibujan aparte. El prototipo sí incorpora pequeña peana visual y sombra; al colocarlo usar la peana de mapa debajo.
- Enemigos: 7 arquetipos, mismas proporciones y orientación. Jefe 512 PNG con silueta más amplia (sin afectar hitbox).
- Retratos: conservar las referencias del proyecto; 512×768 maestros nuevos por unidad si se desea retrato único. No presentar el retrato genérico racial como el personaje oficial.
- Mapas: 3 biomas; tiles grass/dirt/stone/water/snow/ash, caminos rectos/curvas/transiciones y props independientes. La geometría ortogonal viene exclusivamente de JSON. No generar rutas pintadas para usarlas como lógica. Componer con tilemap. Bordes tileable sin costuras y sin perspectiva inconsistente.
- UI: marcos 9-slice 256×256 (borde 24 px); normal/hover/pressed/disabled/focus; panels 512×512 9-slice; fondos decorativos de menú 1920×1080, sin texto/logo; tipografía TMP legible y licencia compatible. Botón presenta texto dinámico de Unity, nunca incrustar palabras en PNG.
- FX: 4–8 frames opcionales de 128×128 por proyectil/impacto/ralentizar/aura/golpe. Transparencias contenidas, sin destello rápido; opción reducir.
- Audio final: WAV mono 48k cues cortas y originales, música ambiental original o con licencia válida; no extraer audio de otros juegos. Loop sin corte; música estéreo 44.1/48k. Incluir atribución y licencia de toda fuente externa.
- Branding: logotipo independiente (sin KARVETH ni WARPAZ), icono 1024×1024 maestro, iconos Windows/Linux/Android e iOS generados según plataforma, splash original; título de trabajo pendiente de aprobación.

## Prompts para generación (usar referencias raciales proporcionadas cuando estén disponibles)
Regla común: crear cada asset por separado, original del universo Gol’wark, no sprites de franquicias, sin watermark, sin palabras, sin marco no solicitado. Mantener paleta, cámara y escala del concept. Para assets transparentes pedir canal alfa verdadero. Verificar pies, manos, armas y silueta. El arte no implementa gameplay. Cualquier atlas deberá tener separación y slicing exactos; evitar hojas generadas con márgenes inconsistentes.

### A. Miniatura de unidad (repetir por cada fila del catálogo)
"Create one original hand-painted 2D fantasy strategy game unit sprite, 512x512 transparent PNG. Character: [nombre], [raza], [clase], [equipo], based on supplied racial reference only. Orthographic top-down three-quarter camera, facing screen-right, readable silhouette at 96 px, muted bronze and desaturated fantasy colors, clear weapon, feet fully shown centered at 50% x and 12% y from bottom. Single character in neutral ready stance, no pedestal, no environmental background, no text, no glow outside silhouette, no cropping. Same lighting and scale as the project's concept art. No imitation of another game's art assets."

| id | Equipo / pose |
|---|---|
| defender | Enano con escudo redondo y arma corta, postura firme |
| archer | Elfa arquera con arco largo y capa verde |
| runemage | Enana maga, bastón rúnico, armadura ligera |
| groshak | Groshak azul de montaña, musculatura y runas, martillo |
| korax | Humanoide ave Kórax alado, arco, plumaje oscuro |
| lincer | Lincer exploradora, ballesta, postura de tiradora |
| alchemist | Goblin alquimista, frascos, máscara de taller |
| bard | Draxxis alado, instrumento de cuerda, capa de brasa |
| cleric | Humano clérigo, bastón y farol protector |
| necromancer | Orco nigromante, báculo del osario, tonos espectrales |
| gnoll | Gnoll guerrero, lanza corta y protecciones de cuero |
| orc | Orco guerrero pesado, hacha de dos manos |

### B. Enemigo
"Single original enemy game sprite, [Saqueador con daga / Corredor con capucha / Coraza errante con placas / Espectro translúcido / Hostigador alado / Caudillo del paso / Coloso del Umbral]. 512x512 transparent, orthographic three-quarter, facing right. Same camera and ground pivot as allies. Distinct red muted accents, simple readable silhouette, full body; boss larger and intimidating without visual gore. No pedestal, no text."

### C. Terreno
"One seamless orthographic top-down terrain texture, [grass with tiny moss / packed ochre dirt / slate stone / dark calm water / compact snow / volcanic ash], 256x256 square tileable, same medieval fantasy concept art palette. Flat gameplay-reading surface without cast shadows, paths, characters, structures or letters. Seamless all four edges." Props aparte: "Single isolated [stone defense platform / reinforced fortress gate / pine tree / basalt boulder / supply crate / wooden bridge], top-down three-quarter at matching scale, transparent PNG, separated from ground, no UI".

### D. UI
"Original elegant medieval strategy game UI material, isolated rectangular dark charcoal panel, thin warm bronze border, restrained etched corner accents, clean empty interior, perfectly symmetrical, transparent outside, 512x512, suitable for nine-slice resizing; no text, glyphs, icons or graphics inside." Repetir con button variants y estado focus; mantener dimensiones de marco. Iconos: "Single simplified [symbol], 128×128 transparent, bronze line art, 3–5 px visually legible stroke at small size, no text."

### E. Fondo menú y campaña
"1920×1080 original dark medieval fantasy landscape of a fortified pass at dawn, painterly atmospheric lighting, reserved empty dark left-center and clear silhouette of fortress on right, no text, no UI, no logo." Campaña: "Original parchment campaign map of three fantasy biomes forest, mountain pass, volcanic ridge, decorative coastline and terrain only, no route lines, text or nodes; Unity renders those dynamically."

### F. Logo/app icon
"Original medieval strategy RPG logo emblem: monumental stone bastion gate and a vertical fractured rune, antique bronze and dark teal, bold readable silhouette at 48px, square 1024x1024, clean centered composition, no text, no visual similarity to KARVETH logo, no external game branding."
