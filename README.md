# Stardew Menu

Menú de trucos para Stardew Valley 1.6 (SMAPI). Por defecto usa la estética del propio juego
(cajas de pergamino, botones, casillas y letra de Stardew); también tiene un estilo oscuro alternativo.
Los trucos solo funcionan en partidas de un jugador (o si eres el anfitrión sin nadie conectado).

## Instalar

1. Instala SMAPI: descárgalo de [smapi.io](https://smapi.io), descomprímelo y ejecuta `install on Windows.bat`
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

- **F1** o **Ctrl + M** abren y cierran el menú (dentro de una partida). **Tab / Shift+Tab** cambian de pestaña,
  **Ctrl + F** busca cualquier opción. Si las teclas no responden, escribe `menu` en la consola de SMAPI.
- No cierres la ventana negra de SMAPI: cierra el juego con ella.
- Arrastra la cabecera para mover la ventana y la esquina inferior derecha para cambiar su tamaño.
- Las teclas rápidas se cambian en la pestaña **ajustes** (clic en la tecla y pulsa la nueva).
- Los ajustes se guardan en `Mods\StardewMenu\config.json`.

| Grupo | Pestaña | Qué tiene |
| --- | --- | --- |
| inicio | inicio | favoritos fijados con la estrella, buscador y perfiles de un clic |
| personaje | jugador | modo dios, energía infinita, velocidad, imán, atravesar paredes, dinero, habilidades |
| | herramientas | kit cheto, despejar terreno (piedras, árboles, tocones, hierbas), modo área, regadera infinita |
| | amigos | corazones, cumpleaños, regalos favoritos, dónde está cada vecino y teletransporte |
| granja | granja | riego y cosecha automáticos, crecer cultivos, máquinas instantáneas, Robin y Clint, árboles, animales |
| | pesca | auto-pesca, picada y captura instantáneas, pesca perfecta, cofre asegurado |
| | minas | escalera al entrar, bajar pisos, ir a cualquier piso, matar de un golpe, kill aura |
| mundo | mundo | velocidad o congelación del reloj, clima, suerte, desbloqueos, teletransporte |
| | casino | monedas y gemas Qi, tarjeta del club, ganar siempre en Calico Jack y tragaperras, vidas infinitas en las recreativas, jugar desde cualquier sitio, estrellas de la feria |
| | radar | marca artefactos, recolectables, minerales, escaleras, monstruos, vecinos… |
| | spawn | cualquier objeto del juego, con favoritos y recientes |
| progreso | logros | progreso real de cada logro, qué falta y botones para cumplirlo |
| ajustes | ajustes | estilo, HUD, ventana, teclas rápidas y datos de la partida |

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
