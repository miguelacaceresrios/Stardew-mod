# Stardew Menu

Menú de trucos para Stardew Valley 1.6 (SMAPI), con el mismo estilo que el menú de How to Fish:
ventana oscura translúcida, pestañas agrupadas, interruptores, temas y HUD de módulos activos.
Los trucos solo funcionan en partidas de un jugador (o si eres el anfitrión sin nadie conectado).

## Instalar

1. Instala SMAPI: descomprime `instalador-smapi/SMAPI-4.5.2-installer.zip` y ejecuta `install on Windows.bat`
   (o en PowerShell: `SMAPI.Installer.exe --install --game-path "<carpeta del juego>" --no-prompt` desde `internal\windows`).
2. Compila e instala el mod (necesitas el SDK de .NET 6 o superior y SMAPI ya instalado,
   porque el proyecto usa las DLL del juego y de SMAPI directamente desde la carpeta del juego):

   ```powershell
   cd "StardewMenu"; dotnet build -c Release
   ```

   Si el juego no está en la ruta de Steam por defecto:
   `dotnet build -c Release -p:GameDir="D:\Juegos\Stardew Valley"`.

   El build copia el mod a `Stardew Valley\Mods\StardewMenu`. Con el juego abierto no se puede copiar:
   ciérralo antes, o renombra el `StardewMenu.dll` de la carpeta Mods y vuelve a compilar.
3. Abre el juego con `StardewModdingAPI.exe` (o pon en Steam → Opciones de lanzamiento:
   `"C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\StardewModdingAPI.exe" %command%`).

## Uso

- **F1** abre y cierra el menú. **Tab / Shift+Tab** cambian de pestaña.
- Arrastra la cabecera para mover la ventana y la esquina inferior derecha para cambiar su tamaño.
- Las teclas rápidas se cambian en la pestaña **info** (clic en la tecla y pulsa la nueva).
- Los ajustes se guardan en `Mods\StardewMenu\config.json`.

| Grupo | Pestaña | Qué tiene |
| --- | --- | --- |
| personaje | jugador | modo dios, energía infinita, velocidad, imán, atravesar paredes, dinero, habilidades |
| | herramientas | kit cheto, despejar terreno (piedras, árboles, tocones, hierbas), modo área, regadera infinita |
| | amigos | corazones, cumpleaños, regalos favoritos, dónde está cada vecino y teletransporte |
| granja | granja | riego y cosecha automáticos, crecer cultivos, máquinas instantáneas, Robin y Clint, árboles, animales |
| | pesca | auto-pesca, picada y captura instantáneas, pesca perfecta, cofre asegurado |
| | minas | escalera al entrar, bajar pisos, ir a cualquier piso, matar de un golpe, kill aura |
| mundo | mundo | velocidad o congelación del reloj, clima, suerte, desbloqueos, teletransporte |
| | radar | marca artefactos, recolectables, minerales, escaleras, monstruos, vecinos… |
| | spawn | cualquier objeto del juego, con favoritos y recientes |
| progreso | logros | progreso real de cada logro, qué falta y botones para cumplirlo |
| ajustes | visual / info | tema, fuente, HUD, ventana, teclas y datos de la partida |

## Ojo

- Los logros de Stardew también son logros de Steam: lo que otorgues desde el menú es permanente.
  Los botones irreversibles ("otorgar", "despejar todo el lugar", "desbloquear zonas") piden un segundo clic.
- Si algo falla, el registro está en `%AppData%\StardewValley\ErrorLogs\SMAPI-latest.txt`.

## Documentación

- [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md): cómo está hecho por dentro y cómo añadir trucos o pestañas.
- [docs/CHANGELOG.md](docs/CHANGELOG.md): historial de versiones.

## Licencia

[MIT](LICENSE). Stardew Valley es de ConcernedApe y SMAPI de Pathoschild; este repositorio no incluye
archivos de ninguno de los dos.

## Estado

Probado: carga sin errores en Stardew Valley 1.6.15 + SMAPI 4.5.2, y el menú se usa con normalidad.
Sin probar a fondo en el juego: auto-pesca, despejar terreno, modo área y los botones de ayuda de logros.
