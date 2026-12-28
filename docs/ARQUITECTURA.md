# Arquitectura

Guía rápida de cómo está hecho el mod y de cómo añadirle cosas sin romper nada.

## Cómo encaja todo

```
SMAPI ──► ModEntry.Entry()
            │
            ├─ UpdateTicking ──► AutoFish.PreTick()            (antes de que el juego actualice)
            ├─ UpdateTicked  ──► RunDeferred()                  (acciones pedidas desde el menú)
            │                    Cheats / AutoFish / Mines / Radar / Tools .Tick()
            ├─ ButtonsChanged ─► abrir menú (F1) y teclas rápidas (ModEntry.Hotkeys)
            ├─ Warped ─────────► Mines.OnWarped (escalera al entrar)
            ├─ DayStarted ─────► riego automático
            ├─ RenderedHud ────► Radar.Draw + Hud.Draw
            └─ Patches.Apply() ► parches de Harmony (noclip, modo área, bloqueo de logros)

F1 ──► Game1.activeClickableMenu = new MenuWindow()   (el juego se pausa mientras está abierto)
```

Todas las opciones viven en **`ModConfig`** (`ModEntry.Cfg`). Se leen al cargar y se guardan en
`Mods/StardewMenu/config.json` al cerrar el menú o al usar una tecla rápida.

Los trucos solo actúan si **`Game.Allowed`** es verdadero: partida de un jugador, o anfitrión sin nadie conectado.

## Archivos

| Archivo | Qué hace |
|---|---|
| `ModEntry.cs` | Punto de entrada, eventos, tabla de teclas rápidas, cola de acciones diferidas, mensaje de estado. |
| `ModConfig.cs` | Todas las opciones (trucos, radar, interfaz, teclas, favoritos). |
| `Cheats.cs` | Trucos continuos del jugador (modo dios, velocidad e imán vía un buff invisible, reloj, pesca) y acciones de granja y mundo. |
| `Tools.cs` | Kit cheto, mejoras a iridio, máquinas, cosecha, construcción, desbloqueos y `Clearer` (despejar terreno). |
| `AutoFish.cs` | Máquina de estados de la auto-pesca: lanzar → esperar → enganchar → minijuego → sacar → cofre. |
| `Mines.cs` | Pisos, escaleras, matar de un golpe, kill aura, romper piedras. |
| `Radar.cs` | Escanea el lugar actual cada 15 ticks y dibuja marcadores y flechas en el borde. |
| `Friends.cs` | Datos de vecinos (corazones, cumpleaños, regalos) y teletransporte junto a ellos. |
| `Achievements.cs` | Seguimiento de logros: progreso, lo que falta y acciones de ayuda. |
| `Spawner.cs` | Catálogo de objetos (`ItemRegistry`), filtros, favoritos y recientes; también `Teleport`. |
| `Casino.cs` | Casino y recreativas: Calico Jack y tragaperras amañados, vidas infinitas, monedas Qi y abrir minijuegos. |
| `Patches.cs` | Harmony: `isCollidingPosition` (noclip), `Tool.tilesAffected` (modo área), `Game1.getAchievement` (bloqueo), `Slots.setSlotResults` (tragaperras). |
| `Hud.cs` | Módulos activos, estado de auto-pesca y despejar, y aviso de la última acción. |
| `Ui/MenuWindow.cs` | La ventana: cabecera, barra lateral agrupada, contenido con scroll, pie y todas las pestañas. |
| `Ui/Gui.cs` | Controles en modo inmediato: interruptor, slider, botones, chips, confirmación, campo de texto, tooltip. |
| `Toggles.cs` | Registro de interruptores: favoritos de inicio, buscador y perfiles. |
| `Ui/Theme.cs` | Estilo stardew (texturas del juego de `LooseSprites/Cursors`, letra del juego a tamaño real) y estilo rice (paletas, texturas redondeadas generadas en memoria). |
| `Ui/Fonts.cs` | `SkiaFont` (fuente del sistema rasterizada con el SkiaSharp que trae el juego) y `GameFont` (la del juego). |

## La interfaz (modo inmediato)

No hay objetos de botón guardados. En cada frame `MenuWindow.draw()`:

1. `Gui.Poll()` lee el ratón (posición, pulsado este frame, soltado).
2. Se recorre la pestaña actual. Cada control reserva su espacio con `g.Next(alto)`, se dibuja y
   devuelve el valor nuevo, por ejemplo `Cfg.GodMode = g.Switch("modo dios", Cfg.GodMode)`.
3. El contenido se recorta con un *scissor* y se desplaza restando `_scroll` a `g.Y`.
   La altura final de `g.Y` sirve para saber cuánto se puede desplazar.
4. Al final se dibuja el tooltip, si algún texto recortado lo pidió, y el cursor del juego.

Reglas útiles:

- `g.Click(rect)` **consume** el clic, así que dos controles superpuestos no reaccionan a la vez.
  Dibuja primero el que está encima (por ejemplo la ☆ antes que la fila del spawner).
- Para listas largas, sigue avanzando `g.Y` pero sáltate el dibujo de las filas fuera de `_area`.
- Usa `g.TextFit` o `g.TextIn` para textos que puedan ser largos: recortan con "…" y muestran el tooltip.
- Las acciones que no se pueden deshacer van con `g.ConfirmButton` (doble clic).

### Acciones diferidas

Cualquier cosa que cambie de lugar al jugador, avance el tiempo o abra otro menú **no** se hace
durante el dibujado. Se encola con `Later(() => ...)`, que se ejecuta en el siguiente `UpdateTicked`
y pone su texto de retorno como mensaje de estado:

```csharp
if (g.Buttons("ir al pueblo") == 0) { Later(() => Teleport.Go("pueblo", "Town")); exitThisMenu(); }
```

Los cambios simples de estado (sumar dinero, regar) se pueden hacer directamente con `Status(...)`.

## Recetas

### Añadir un truco con interruptor

1. **Opción**: `public bool MiTruco { get; set; }` en `ModConfig` (y añádelo a `AnyCheatActive`).
2. **Lógica**: en el `Tick()` que corresponda (`Cheats`, `Tools`, `Mines`…): `if (Cfg.MiTruco) { ... }`.
3. **Registro**: añade una línea en `Toggles.All` (`Toggles.cs`) con id, nombre, descripción, pestaña,
   si es truco (para los perfiles) y cómo leer y escribir la opción.
4. **Interfaz**: en la pestaña adecuada de `MenuWindow`, `Sw("MiTruco");`. Así sale con su estrella para
   fijarlo en inicio y aparece en el buscador.
5. **HUD**: añade `("mi truco", () => Cfg.MiTruco)` a `Hud.Modules`.
6. **Tecla rápida** (opcional): un `KeybindList` en `ModConfig` y una entrada en `ModEntry.Hotkeys`.
   Aparece sola en la pestaña ajustes para configurarla.

### Añadir una pestaña

Añade un `TabDef` en el constructor de `MenuWindow`, con grupo, nombre, icono, subtítulo y el método que la dibuja.
La barra lateral se agrupa y se ajusta sola. Si usas un icono nuevo, añádelo a `Extra` en `Fonts.cs`;
si la fuente no lo tiene, simplemente no se muestra.

### Añadir un logro con seguimiento

En `Achievements.Define()`, añade un `Goal` con `Key` (el nombre en inglés tal como aparece en los
datos del juego), un `Progress` que devuelva `(actual, objetivo)`, y opcionalmente `Missing`
(qué falta) y `Help` (una acción que cumpla el objetivo). Después de `Help` se llama a `CheckNow()`,
que ejecuta las comprobaciones de logros del propio juego.

## Depurar

- Registro: `%AppData%\StardewValley\ErrorLogs\SMAPI-latest.txt`. Los errores de acciones del menú
  aparecen como `Error en acción del menú`.
- Con el juego abierto la DLL está bloqueada: renómbrala (por ejemplo a `.prev`) y copia la nueva.
  Se cargará la próxima vez que abras el juego.
- APIs del juego: `Stardew Valley.xml` en la carpeta del juego tiene parte de la documentación.
  Lo más rápido es escribir el código y dejar que el compilador diga qué no existe.
