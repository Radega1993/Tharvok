# THARVOK — integración del logo, icono e intro

Actúa como responsable UI/UX y programador Unity de THARVOK. Utiliza MCP Unity para inspeccionar y modificar el proyecto real, no reconstruirlo. Importa el pack Branding V1.1.

## Recursos
- `Assets/Tharvok/Art/Branding/V1_1/THARVOK_Logo.png`: logotipo transparente.
- `Assets/Tharvok/Art/Branding/V1_1/THARVOK_Icon_1024.png` y variantes de tamaño: icono cuadrado opaco sin esquinas premarcadas.
- `Assets/Tharvok/Video/THARVOK_Intro_1080p.mp4`: escritorio 1920×1080, 30 fps, 6,4 s, audio AAC.
- `Assets/Tharvok/Video/THARVOK_Intro_720p.mp4`: alternativa móvil, 1280×720, misma intro.
- `Assets/Tharvok/Art/Branding/V1_1/THARVOK_Intro_Fallback.jpg`: fotograma estático con logo y subtítulo.

## Flujo
Made with Unity (splash nativo, según configuración/licencia del proyecto)
→ Intro THARVOK (escena inicial propia o bootstrap existente)
→ Menú principal.

No insertar ni recrear el logo de Unity dentro del MP4. No modificar la configuración de branding de Unity sin necesidad. Mantener el menú y el guardado existentes.

1. Fusionar la carpeta Assets/Tharvok. No sobrescribir los recursos V1 ni eliminar GUID. Sustituir las referencias visuales antiguas en las vistas reales y mantener tamaño/aspecto del nuevo logo. Ajustar sprite importer por calidad/transparencia; tamaño máximo suficiente, no deformar o recortar logo.
2. Configurar Product Name = THARVOK y los iconos del Player Settings para plataformas objetivo, confirmando tamaños y máscaras reales. En Android usar el icono convencional donde se requiera; si el proyecto necesita adaptive icon, preparar y verificar capas independientes según configuración real, no afirmar que este PNG opaco es foreground transparente. En iOS usar icono cuadrado opaco de 1024 sin esquinas horneadas.
3. Reutilizar bootstrap existente o añadir escena StartupIntro como primera escena de Build Profile, preservando inicializadores. El splash nativo termina antes de arrancar esta pantalla. No volver a reproducir intro al regresar desde batalla/taberna al menú.
4. Mostrar Canvas de pantalla completa negro, VideoPlayer no looping, PlayOnAwake false, salida a RenderTexture y RawImage con relación 16:9 Fit Inside, sin estirar, bandas negras si es necesario. En móvil horizontal respetar Safe Area para controles. Preparar clip con Prepare(); comenzar después de prepareCompleted; WaitForFirstFrame. Usar solo una variante de vídeo en cada build si es posible; no duplicar recursos innecesarios.
5. Audio a AudioSource/Mixer si existe, respetar volumen general y mute guardados; evitar audio simultáneo del menú. Intro sin Internet.
6. Permitir omitir mediante Esc/Space o botón táctil discreto «Omitir» tras 0,6 s; no forzar 6,4 s en cada arranque. Al recibir loopPointReached, skip o error, entrar al menú exactamente una vez mediante guardia idempotente. Cargar escena de menú real asíncronamente. Desregistrar eventos, stop, liberar RT temporal y AudioSource.
7. Fallback: si codec/VideoPlayer falla o preparación no concluye en 3 s, mostrar fotograma estático 1,5 s y entrar al menú (también se puede omitir). Timeout absoluto de startup de 11 s como red de seguridad. En suspensión/reanudación garantizar transición y audio sin duplicación. No cambiar el perfil.
8. Verificar Build Profile y PlayMode, 1280×720, 1920×1080, 2560×1440 y móvil horizontal, funcionamiento del icono en build real, legibilidad, audio, omitir, error de video, entrada una única vez. Probar Linux/Windows/Android/iOS disponibles; marcar NOT RUN si faltan dispositivos. No afirmar que un codec de video funciona en todas las plataformas sin prueba.
9. Entregar capturas, paths reales, configuración y resultados de tests. No declarar PASS de Unity sin evidencia.

El texto de la intro ya está renderizado exactamente como pidió el usuario: «un juego del universo gol’wark». No añadir otras frases ni logos.
