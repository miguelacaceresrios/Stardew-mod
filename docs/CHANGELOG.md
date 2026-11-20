# Historial de cambios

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
