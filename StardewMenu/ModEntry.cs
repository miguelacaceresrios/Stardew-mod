using System;
using System.Collections.Generic;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewMenu.Ui;
using StardewValley;

namespace StardewMenu
{
    public sealed class ModEntry : Mod
    {
        internal static ModEntry Instance;
        internal static ModConfig Cfg;
        internal static IMonitor Log;
        internal static string Version => Instance.ModManifest.Version.ToString();

        internal static string StatusText = "";
        private static DateTime _statusTime;

        /// Teclas rápidas configurables (también desde la pestaña info del menú).
        internal sealed class Hotkey
        {
            public string Name;
            public Func<KeybindList> Get;
            public Action<KeybindList> Set;
            public Action Run;
        }

        internal static readonly Hotkey[] Hotkeys =
        {
            new Hotkey { Name = "abrir / cerrar menú", Get = () => Cfg.ToggleMenu, Set = k => Cfg.ToggleMenu = k },
            new Hotkey { Name = "modo dios", Get = () => Cfg.ToggleGodMode, Set = k => Cfg.ToggleGodMode = k, Run = () => Toggle("modo dios", Cfg.GodMode = !Cfg.GodMode) },
            new Hotkey { Name = "congelar reloj", Get = () => Cfg.ToggleFreezeTime, Set = k => Cfg.ToggleFreezeTime = k, Run = () => Toggle("reloj congelado", Cfg.FreezeTime = !Cfg.FreezeTime) },
            new Hotkey { Name = "atravesar paredes", Get = () => Cfg.ToggleNoclip, Set = k => Cfg.ToggleNoclip = k, Run = () => Toggle("atravesar paredes", Cfg.Noclip = !Cfg.Noclip) },
            new Hotkey { Name = "auto-pesca", Get = () => Cfg.ToggleAutoFish, Set = k => Cfg.ToggleAutoFish = k, Run = () => Toggle("auto-pesca", Cfg.AutoFish = !Cfg.AutoFish) },
            new Hotkey { Name = "radar", Get = () => Cfg.ToggleRadar, Set = k => Cfg.ToggleRadar = k, Run = () => Toggle("radar", Cfg.Radar = !Cfg.Radar) },
            new Hotkey { Name = "kill aura", Get = () => Cfg.ToggleKillAura, Set = k => Cfg.ToggleKillAura = k, Run = () => Toggle("kill aura", Cfg.KillAura = !Cfg.KillAura) },
            new Hotkey { Name = "despejar alrededor", Get = () => Cfg.ClearAround, Set = k => Cfg.ClearAround = k, Run = () => SetStatus(Clearer.Running ? StopClear() : Clearer.Start((int)Cfg.ClearRadius)) },
            new Hotkey { Name = "mostrar / ocultar hud", Get = () => Cfg.ToggleHud, Set = k => Cfg.ToggleHud = k, Run = () => Toggle("hud", Cfg.ShowHud = !Cfg.ShowHud), },
        };

        private static string StopClear() { Clearer.Stop(); return "despejar: detenido"; }

        public override void Entry(IModHelper helper)
        {
            Instance = this;
            Log = Monitor;
            Cfg = helper.ReadConfig<ModConfig>();
            if (Cfg.ConfigVersion < 2)
            {
                // v1.2: además de F1, Ctrl+M abre el menú (en portátiles F1 suele ser una tecla multimedia)
                if (Cfg.ToggleMenu.ToString() == "F1") Cfg.ToggleMenu = KeybindList.Parse("F1, LeftControl + M");
                Cfg.ConfigVersion = 2;
                helper.WriteConfig(Cfg);
            }

            helper.Events.Input.ButtonsChanged += OnButtonsChanged;
            helper.Events.GameLoop.UpdateTicking += (_, _) => AutoFish.PreTick();
            helper.Events.GameLoop.UpdateTicked += (_, _) => { RunDeferred(); Cheats.Tick(); AutoFish.Tick(); Mines.Tick(); Radar.Tick(); Tools.Tick(); Casino.Tick(); };
            helper.Events.Player.Warped += Mines.OnWarped;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.GameLoop.ReturnedToTitle += (_, _) => { Cheats.Reset(); AutoFish.Stop(); Clearer.Stop(); StatusText = ""; };
            helper.Events.Display.RenderedHud += (_, e) => { Radar.Draw(e.SpriteBatch); Hud.Draw(e.SpriteBatch); };

            helper.ConsoleCommands.Add("menu", "Abre el menú de Stardew Menu (necesita una partida cargada).", (_, _) => Defer(() => OpenMenu("consola")));

            Patches.Apply(ModManifest.UniqueID);
            Monitor.Log($"Stardew Menu {Version} cargado. Pulsa {Cfg.ToggleMenu} para abrir el menú.", LogLevel.Info);
        }

        // ---------------- acciones diferidas ----------------
        private static readonly Queue<Action> Pending = new Queue<Action>();
        internal static void Defer(Action a) => Pending.Enqueue(a);

        private static void RunDeferred()
        {
            while (Pending.Count > 0)
            {
                var a = Pending.Dequeue();
                try { a(); }
                catch (Exception e) { Log.Log($"Error en acción del menú: {e}", LogLevel.Error); SetStatus("error: " + e.Message); }
            }
        }

        internal static void SaveConfig() => Instance.Helper.WriteConfig(Cfg);

        internal static void SetStatus(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            StatusText = s;
            _statusTime = DateTime.UtcNow;
        }

        internal static bool StatusVisible => !string.IsNullOrEmpty(StatusText) && (DateTime.UtcNow - _statusTime).TotalSeconds < 2.5;
        internal static bool StatusFresh => !string.IsNullOrEmpty(StatusText) && (DateTime.UtcNow - _statusTime).TotalSeconds < 8;

        private void OnDayStarted(object sender, DayStartedEventArgs e)
        {
            if (Cfg.AutoWater && Game.Allowed) SetStatus("riego automático: " + Cheats.WaterAll());
            Achievements.Invalidate();
        }

        private void OnButtonsChanged(object sender, ButtonsChangedEventArgs e)
        {
            if (!Context.IsWorldReady) return;
            var open = Game1.activeClickableMenu as MenuWindow;
            if (open != null && (open.Typing || open.Listening)) return;

            if (Cfg.ToggleMenu.JustPressed())
            {
                if (open != null) open.exitThisMenu();
                else OpenMenu(Cfg.ToggleMenu.ToString());
                Helper.Input.SuppressActiveKeybinds(Cfg.ToggleMenu);
                return;
            }

            if (!Game.Allowed) return;
            foreach (var hk in Hotkeys)
            {
                if (hk.Run == null || !hk.Get().JustPressed()) continue;
                hk.Run();
                Helper.Input.SuppressActiveKeybinds(hk.Get());
            }
        }

        /// Abre el menú y deja constancia en el log (y del motivo si no se puede).
        internal static void OpenMenu(string source)
        {
            if (!Context.IsWorldReady) { Log.Log($"menú ({source}): no hay partida cargada", LogLevel.Info); return; }
            if (Game1.activeClickableMenu is MenuWindow) return;
            if (!Context.IsPlayerFree)
            {
                string why = Game1.activeClickableMenu != null ? $"hay otro menú abierto ({Game1.activeClickableMenu.GetType().Name})"
                    : Game1.eventUp ? "hay un evento en curso" : Game1.dialogueUp ? "hay un diálogo abierto" : "el jugador no está libre";
                Log.Log($"menú ({source}): no se abre porque {why}", LogLevel.Info);
                SetStatus("cierra lo que tengas abierto y vuelve a intentarlo");
                return;
            }
            try
            {
                Game1.activeClickableMenu = new MenuWindow();
                Game1.playSound("bigSelect");
                Log.Log($"menú abierto ({source})", LogLevel.Trace);
            }
            catch (Exception e)
            {
                Log.Log($"No se pudo abrir el menú: {e}", LogLevel.Error);
            }
        }

        private static void Toggle(string name, bool on)
        {
            SetStatus($"{name}: {(on ? "activado" : "desactivado")}");
            Game1.playSound(on ? "drumkit6" : "drumkit5");
            SaveConfig();
        }
    }
}
