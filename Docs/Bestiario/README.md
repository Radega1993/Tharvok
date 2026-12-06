# THARVOK — Bestiario y recursos visuales V1.1

Ampliación visual del Art Pack v1 para los datos `THARVOK_1.1_campaign_001`. Mantiene el estilo de miniatura pictórica medieval de Gol'wark, orientación hacia la derecha y fondo transparente. No cambia sprites, reglas, escenas ni guardados de la V1.

## Instalación
1. Copiar solamente `Assets/Tharvok` al proyecto Unity, fusionando carpetas y **sin borrar ni sustituir** los recursos base. Los recursos nuevos están en subcarpetas V1_1.
2. Copiar `sprite_manifest.json`, `visual_bindings.json` y este documento a Docs o al catálogo de datos habitual. Conservar `Source` fuera de Assets.
3. Reutilizar el importador TharvokArtImporter existente. Los PNG son sprites Single, alpha, filtros bilinear, sin mipmaps; pivote de miniaturas (0.5,0.21), 256 PPU; iconos/FX centrados, 100 PPU. Los iconos empiezan por icon_, sin bordes 9-slice.
4. Conectar IDs del catálogo de enemigos a los paths en visual_bindings.json. No generar un segundo catálogo lógico ni depender de nombres visibles. Mantener raider, runner, armored, wraith, harpy y chieftain del pack anterior.
5. El sprite siege de V1_1 se ofrece como identidad renovada de Ghar’Vok; el antiguo se mantiene intacto como fallback. No mezclar estética pictórica y 3D Blender.
6. Conservar hitboxes, escala de daño, selección y movimiento lógicos; las variaciones de tamaño visual no alteran estas reglas.
7. Importar audio PCM WAV mono 48 kHz, no usarlo como música ni disparar cues por enemigo cada tick. Limitar repetición y volumen.

## Contenido previsto
- 12 enemigos de V1.1 (384 px).
- Tres minijefes, tres jefes finales (512 px).
- Dos criaturas invocadas, dos estados visuales de jefe, un husk de colmena y una variante alternativa (sin uso lógico obligatorio).
- 12 iconos de estados de enemigos, 6 iconos de terreno y 6 marcadores de modos/jerarquía.
- 6 overlays VFX transparentes estáticos y 12 clips SFX sintetizados originales.
- Los atlas maestros están en Source/Atlases. Exportación de sprites mediante Tools/export_atlases.py; WAV mediante Tools/generate_audio.py.

## Animación y estados
El pack entrega arte 2D estático; no incluye rig, animación esquelética ni secuencias de fotogramas dibujados a mano. Para mantener la estética pictórica,
utiliza tween de desplazamiento/rotación y squash suave en un GameObject visual hijo, independientemente del GameObject lógico:
- Caminata: bob de 2–4% de altura, 2 ciclos/s, solo cuando se mueve; flipX según dirección.
- Hit: flash de material o sacudida visual 0.10 s; no mover collider/posición lógica.
- Muerte: fade 0.2 s y pool; no retrasar pago ni spawn de invocaciones por VFX.
- Jefe: aviso de fase visible en barra + icono/sonido. El cambio de sprite no reinicia temporizador, HP ni camino.
- Escudo/runa: overlay ligado a estado real, retirar cuando se rompe, sonido una sola vez.
- Ocultación: bajar alpha sin hacer invisible el acceso a información; shimmer al revelar, no confundir transparencia con elegibilidad del motor.
- Purificación, curación, crías y transición: burst único con escala/fade por animación de Unity; no hacer loop por cada enemigo.
- Auras (estandarte y caudillo): reutilizar aura/heal V1, tintar; mantener icono y limitar instancias.
- Los overlays tienen transparencia suave y bordes difusos; si el límite rectangular de alguna textura se aprecia en el mapa, usar fade suave de borde en material de partículas, sin modificar el arte de base.
- Pausa y x1–x4: sincronizar con reloj de simulación sin alterar resultados; respetar opción de efectos reducidos.

Las caras, estilos, nombres y paleta respetan el universo original; las variantes de jefe son ilustraciones independientes, no un rig o morph exacto. Si el cambio de apariencia distrae, conservar miniatura base y usar el overlay de fase.

## Verificación
El manifiesto incluye IDs, rutas, dimensiones, pivotes, atlas fuente y SHA-256. Se comprueba integridad PNG/RGBA, transparencia, IDs únicos, cobertura de los 24 IDs de catálogo (18 por este pack, 6 por V1) y audio PCM. No se ha ejecutado Unity ni ajustado escala visual en una partida real.
