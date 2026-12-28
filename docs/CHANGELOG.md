# Historial de cambios

## 1.2.0 — 2026-11-22

**Estética nueva al estilo Stardew (predeterminada)**
- Caja de menú, botones, casillas, sliders, barra de scroll y tooltips con las texturas del juego.
- Título en pergamino con la fuente de títulos del juego, letra pixelada con sombra y pestañas con iconos de objetos.
- HUD y avisos en cajas de pergamino. El estilo oscuro anterior sigue disponible en ajustes → estilo.

**Nuevo**
- Pestaña **casino**: monedas y gemas Qi, tarjeta del club, Calico Jack y tragaperras amañados, vidas infinitas en Prairie King y Junimo Kart, abrir cualquiera de esos juegos desde donde estés y estrellas de la feria.
- El teletransporte a lugares sin punto de llegada (como el casino) aparece delante de su salida.
- Pestaña inicio: favoritos fijados con la ☆ de cualquier interruptor, buscador de opciones (ctrl+f),
  perfiles de un clic (todo apagado, granja relajada, minería, pesca) y perfiles propios.
- Ctrl+M también abre el menú, además de F1 (en portátiles F1 suele ser una tecla multimedia).
- Registro central de interruptores (`Toggles.cs`).
- Comando `menu` en la consola de SMAPI para abrir el menú, y el log anota por qué no se abre si algo lo impide.

**Legibilidad**
- Letra del juego a su tamaño real (nítida) y títulos de pestaña con la letra grande de los diálogos.
- Una línea por opción: las explicaciones salen al pasar el ratón (o debajo, con ajustes → mostrar descripciones).
- Corazones de amistad del juego, estrella pixelada para favoritos y textos sin símbolos que la letra del juego no tiene.
- Filas y botones más altos, botones que pasan a la fila siguiente si no caben, más contraste en el texto.
- HUD en una sola caja; visual e info unidas en la pestaña ajustes; nombres de teclas legibles (Ctrl + M).


## 1.1.0 — 2026-11-19

**Interfaz**
- Pestañas agrupadas (personaje, granja, mundo, progreso, ajustes) con iconos, título y descripción.
- Ventana redimensionable; recuerda tamaño y posición.
- Barra de scroll arrastrable; Tab / Shift+Tab (o los gatillos del mando) cambian de pestaña.
- Textos largos recortados con "…" y tooltip con el texto completo.
- Confirmación con doble clic para lo irreversible: otorgar logros, despejar todo el lugar, desbloquear zonas.
- Teclas rápidas configurables desde la pestaña info (9 acciones).
- HUD compacto opcional; muestras de color del tema; insignia de modo en la cabecera.

**Nuevo**
- Herramientas: kit cheto, mejora a iridio, mochila de 36, despejar terreno, modo área para azada y regadera.
- Granja: cosecha automática, máquinas instantáneas y recoger todo, terminar edificios de Robin, recoger herramienta de Clint.
- Mundo: velocidad del reloj, desbloqueo de zonas y llaves.
- Amigos: corazones, cumpleaños, regalos favoritos, dónde está cada vecino, teletransporte y buscador.
- Logros: progreso real, qué falta, botones de ayuda, comprobar ahora, bloqueo con trucos activos, recursos avanzados.
- Radar: vecinos.
- Spawner: favoritos y recientes.

**Proyecto**
- Las referencias se toman de la carpeta del juego (sin copiar DLL de SMAPI al repositorio); `GameDir` se puede cambiar.
- README, guía de arquitectura y este historial.

## 1.0.0 — 2026-11-19

- Primera versión: menú estilo rice con temas, fuentes del sistema y HUD de módulos activos.
- Jugador, pesca (auto-pesca y ayudas), granja, minas, mundo (reloj, clima, teletransporte), radar, spawner, visual e info.
- Trucos bloqueados en multijugador.
