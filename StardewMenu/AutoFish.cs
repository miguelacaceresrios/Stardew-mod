using System;
using System.Linq;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Tools;

namespace StardewMenu
{
    /// Auto-pesca: lanza, engancha, juega el minijuego, recoge el pez (y el cofre) y vuelve a lanzar.
    /// Solo actúa mientras tengas la caña en la mano y estés mirando al agua.
    internal static class AutoFish
    {
        public enum State { Off, Waiting, Casting, InWater, Hooking, Minigame, Holding, Treasure }

        private static ModConfig Cfg => ModEntry.Cfg;
        public static State Current = State.Off;
        public static int Caught;
        private static int _ticksInState, _cooldown;
        private static bool _wasCaught;

        public static string Describe() => Current switch
        {
            State.Off => "apagada",
            State.Waiting => "esperando",
            State.Casting => "lanzando",
            State.InWater => "esperando picada",
            State.Hooking => "enganchando",
            State.Minigame => "luchando",
            State.Holding => "sacando el pez",
            State.Treasure => "abriendo cofre",
            _ => "",
        };

        private static void Set(State s)
        {
            if (Current != s) _ticksInState = 0;
            Current = s;
        }

        public static void Stop()
        {
            Set(State.Off);
            _cooldown = 0;
        }

        /// Antes de que el juego actualice: fija la potencia del lanzamiento al máximo.
        public static void PreTick()
        {
            if (!Cfg.AutoFish || !Game.Allowed) return;
            if (Game1.player.CurrentTool is FishingRod rod && rod.isTimingCast) rod.castingPower = 1.01f;
        }

        public static void Tick()
        {
            if (!Cfg.AutoFish || !Game.Allowed || !Context.IsWorldReady) { if (Current != State.Off) Stop(); return; }
            var p = Game1.player;
            _ticksInState++;

            // cofre del tesoro: todo al inventario (o al suelo) y cerrar
            if (Game1.activeClickableMenu is ItemGrabMenu grab && grab.source == ItemGrabMenu.source_fishingChest)
            {
                Set(State.Treasure);
                if (_ticksInState < 20) return;
                foreach (var item in grab.ItemsToGrabMenu.actualInventory.Where(i => i != null).ToList())
                    if (!p.addItemToInventoryBool(item)) Game1.createItemDebris(item, p.getStandingPosition(), p.FacingDirection);
                grab.ItemsToGrabMenu.actualInventory.Clear();
                grab.exitThisMenu(false);
                _cooldown = 30;
                return;
            }

            if (Game1.activeClickableMenu is BobberBar) { Set(State.Minigame); return; }

            if (p.CurrentTool is not FishingRod rod) { Set(State.Waiting); return; }
            if (Game1.activeClickableMenu != null) return;

            if (rod.fishCaught)
            {
                Set(State.Holding);
                if (!_wasCaught) { Caught++; _wasCaught = true; }
                if (_ticksInState > 45)
                {
                    rod.doneHoldingFish(p);
                    _cooldown = 25;
                }
                return;
            }
            _wasCaught = false;

            if (rod.isNibbling && !rod.isReeling && !rod.hit && !rod.pullingOutOfWater)
            {
                Set(State.Hooking);
                if (_ticksInState > 4) rod.DoFunction(p.currentLocation, (int)rod.bobber.X, (int)rod.bobber.Y, 1, p);
                return;
            }

            if (rod.isTimingCast)
            {
                Set(State.Casting);
                rod.castingPower = 1.01f;
                if (_ticksInState > 6) p.EndUsingTool();
                return;
            }

            if (rod.isFishing || rod.castedButBobberStillInAir || rod.pullingOutOfWater || rod.isReeling || rod.hit || p.UsingTool)
            {
                Set(rod.isFishing ? State.InWater : State.Casting);
                return;
            }

            // listo para lanzar
            Set(State.Waiting);
            if (_cooldown > 0) { _cooldown--; return; }
            if (!Context.CanPlayerMove || p.isRidingHorse()) return;
            if (!Cfg.InfiniteStamina && !Cfg.GodMode && p.Stamina < 8f)
            {
                Cfg.AutoFish = false;
                ModEntry.SetStatus("auto-pesca detenida: sin energía");
                Stop();
                return;
            }
            p.BeginUsingTool();
            _cooldown = 20;
        }

        /// Juega el minijuego sola: la barra sigue al pez.
        public static bool PlaysMinigame => Cfg.AutoFish && Game.Allowed;
    }
}
