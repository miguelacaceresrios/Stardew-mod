using System;
using StardewModdingAPI.Utilities;

namespace StardewMenu
{
    /// Todas las opciones del menú. Se guardan en Mods/StardewMenu/config.json al cerrar el menú.
    internal sealed class ModConfig
    {
        // ---- Teclas ----
        public int ConfigVersion { get; set; }        // para migrar ajustes viejos
        public KeybindList ToggleMenu { get; set; } = KeybindList.Parse("F1, LeftControl + M");
        public KeybindList ToggleGodMode { get; set; } = new KeybindList();
        public KeybindList ToggleFreezeTime { get; set; } = new KeybindList();
        public KeybindList ToggleNoclip { get; set; } = new KeybindList();
        public KeybindList ToggleAutoFish { get; set; } = new KeybindList();
        public KeybindList ToggleRadar { get; set; } = new KeybindList();
        public KeybindList ToggleKillAura { get; set; } = new KeybindList();
        public KeybindList ClearAround { get; set; } = new KeybindList();
        public KeybindList ToggleHud { get; set; } = new KeybindList();

        // ---- Jugador ----
        public bool GodMode { get; set; }
        public bool InfiniteStamina { get; set; }
        public bool Noclip { get; set; }
        public float Speed { get; set; }              // 0 = normal, suma velocidad como un buff
        public float MagnetRadius { get; set; }       // 0 = normal, radio extra de recogida en casillas

        // ---- Herramientas / pesca ----
        public bool InfiniteWater { get; set; }
        public bool InstantBite { get; set; }
        public bool InstantCatch { get; set; }
        public bool AlwaysPerfect { get; set; }
        public bool AlwaysTreasure { get; set; }
        public bool AutoFish { get; set; }

        // ---- Minas ----
        public bool AutoLadder { get; set; }          // escalera al entrar en cada piso
        public bool OneHitKill { get; set; }
        public bool KillAura { get; set; }
        public float KillAuraRadius { get; set; } = 3f;
        public float MineTarget { get; set; } = 40f;

        // ---- Radar ----
        public bool Radar { get; set; }
        public bool RadarArtifacts { get; set; } = true;
        public bool RadarForage { get; set; } = true;
        public bool RadarOres { get; set; } = true;
        public bool RadarLadders { get; set; } = true;
        public bool RadarMonsters { get; set; } = true;
        public bool RadarNpcs { get; set; } = true;
        public bool RadarSpecial { get; set; } = true;
        public bool RadarLabels { get; set; } = true;
        public bool RadarOffscreen { get; set; } = true;

        // ---- Herramientas ----
        public float ToolArea { get; set; }           // 0 = normal; radio del área de azada y regadera
        public float ClearRadius { get; set; } = 5f;
        public bool ClearStones { get; set; } = true;
        public bool ClearTrees { get; set; } = true;
        public bool ClearStumps { get; set; } = true;
        public bool ClearWeeds { get; set; } = true;
        public bool ClearGrass { get; set; }

        // ---- Granja ----
        public bool AutoWater { get; set; }           // riega todo al empezar el día
        public bool InstantMachines { get; set; }
        public bool AutoHarvest { get; set; }
        public float HarvestRadius { get; set; } = 3f;

        // ---- Mundo ----
        public bool FreezeTime { get; set; }
        public float TimeSpeed { get; set; } = 1f;    // 1 = normal
        public bool MaxLuck { get; set; }

        // ---- Casino y recreativas ----
        public bool CasinoWin { get; set; }      // calico jack y tragaperras siempre ganan
        public bool ArcadeLives { get; set; }    // vidas infinitas en prairie king y junimo kart

        // ---- Logros ----
        public bool BlockAchievements { get; set; }   // no dar logros mientras haya trucos activos
        public int AchFilter { get; set; }            // 0 pendientes, 1 conseguidos, 2 todos
        public int AchGroup { get; set; }             // 0 = todas las categorías

        // ---- Interfaz ----
        public int Style { get; set; }                // 0 = stardew (texturas del juego), 1 = rice
        public int Theme { get; set; }
        public string FontName { get; set; } = "";   // "" = automático, "juego" = fuente del juego
        public float FontSize { get; set; } = 15f;
        public bool BoldText { get; set; }
        public float Opacity { get; set; } = 0.9f;
        public bool ShowHud { get; set; } = true;
        public bool HudCompact { get; set; }
        public bool ShowHints { get; set; }           // descripciones bajo cada opción (si no, al pasar el ratón)
        public int WinW { get; set; } = 1040;
        public int WinH { get; set; } = 760;

        // ---- Inicio ----
        public System.Collections.Generic.List<string> Pinned { get; set; } = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>> Profiles { get; set; } = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>>();

        // ---- Spawner ----
        public System.Collections.Generic.List<string> Favorites { get; set; } = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.List<string> Recent { get; set; } = new System.Collections.Generic.List<string>();
        public int WinX { get; set; } = 60;
        public int WinY { get; set; } = 60;
        public int Tab { get; set; }

        public bool AnyCheatActive =>
            GodMode || InfiniteStamina || Noclip || Speed > 0.05f || MagnetRadius > 0.5f ||
            InfiniteWater || InstantBite || InstantCatch || AlwaysPerfect || AlwaysTreasure ||
            AutoWater || FreezeTime || MaxLuck || AutoFish || ToolArea > 0.5f || InstantMachines || AutoHarvest || Math.Abs(TimeSpeed - 1f) > 0.01f || AutoLadder || OneHitKill || KillAura || CasinoWin || ArcadeLives;
    }
}
