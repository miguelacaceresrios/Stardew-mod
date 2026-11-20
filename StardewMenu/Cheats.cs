using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewMenu
{
    internal static class Game
    {
        /// Solo en partidas de un jugador, o si eres el anfitrión y no hay nadie más conectado.
        public static bool Allowed =>
            Context.IsWorldReady && (!Context.IsMultiplayer || (Context.IsMainPlayer && Game1.getOnlineFarmers().Count <= 1));
    }

    internal static class Cheats
    {
        private static ModConfig Cfg => ModEntry.Cfg;
        private const string BuffId = "local.stardew.menu/stats";
        private static (float speed, float magnet) _buffApplied = (-1, -1);

        public static void Tick()
        {
            if (!Context.IsWorldReady) return;
            var p = Game1.player;
            if (!Game.Allowed) { RemoveBuff(p); return; }

            if (Cfg.GodMode)
            {
                p.health = p.maxHealth;
                p.temporarilyInvincible = true;
                p.temporaryInvincibilityTimer = 0;
                p.flashDuringThisTemporaryInvincibility = false;
            }
            if (Cfg.GodMode || Cfg.InfiniteStamina) p.stamina = p.MaxStamina;

            UpdateBuff(p);

            if (Cfg.InfiniteWater && p.CurrentTool is WateringCan can) can.WaterLeft = can.waterCanMax;

            if (p.CurrentTool is FishingRod rod && Cfg.InstantBite &&
                rod.isFishing && !rod.isNibbling && !rod.hit && !rod.isReeling && !rod.pullingOutOfWater && !rod.fishCaught)
                rod.timeUntilFishingBite = Math.Min(rod.timeUntilFishingBite, rod.fishingBiteAccumulator + 1f);

            if (Game1.activeClickableMenu is BobberBar bar) TickBobber(bar);

            if (Cfg.FreezeTime) { Game1.gameTimeInterval = 0; _lastInterval = -1; }
            else if (Math.Abs(Cfg.TimeSpeed - 1f) > 0.01f) ScaleTime();
            else _lastInterval = -1;
            if (Cfg.MaxLuck) p.team.sharedDailyLuck.Value = 0.125;
        }

        // ---- velocidad del reloj: escala lo que avanza el contador de 10 minutos del juego ----
        private static int _lastInterval = -1;
        private static float _timeAcc;

        private static void ScaleTime()
        {
            int cur = Game1.gameTimeInterval;
            if (_lastInterval >= 0 && cur > _lastInterval)
            {
                _timeAcc += (cur - _lastInterval) * Cfg.TimeSpeed;
                int whole = (int)_timeAcc;
                _timeAcc -= whole;
                Game1.gameTimeInterval = _lastInterval + whole;
            }
            _lastInterval = Game1.gameTimeInterval;
        }

        private static void TickBobber(BobberBar bar)
        {
            if (Cfg.AlwaysTreasure && bar.treasure) bar.treasureCaught = true;
            if (Cfg.AlwaysPerfect) bar.perfect = true;
            if (Cfg.InstantCatch) bar.distanceFromCatching = 1f;
            else if (Cfg.AlwaysPerfect || AutoFish.PlaysMinigame)
            {
                // la barra sigue al pez: nunca se escapa y la captura es perfecta
                bar.bobberBarPos = MathHelper.Clamp(bar.bobberPosition - (bar.bobberBarHeight - 28) / 2f, 0, 568 - bar.bobberBarHeight);
                bar.bobberBarSpeed = 0;
            }
        }

        // ---- velocidad e imán como un buff invisible ----
        private static void UpdateBuff(Farmer p)
        {
            float speed = Cfg.Speed, magnet = Cfg.MagnetRadius;
            if (speed < 0.05f && magnet < 0.5f) { RemoveBuff(p); return; }
            if (_buffApplied == (speed, magnet) && p.buffs.IsApplied(BuffId)) return;
            var fx = new BuffEffects();
            fx.Speed.Value = (float)Math.Round(speed, 1);
            fx.MagneticRadius.Value = (float)Math.Round(magnet) * 64f;
            p.applyBuff(new Buff(BuffId, "Stardew Menu", "Stardew Menu", Buff.ENDLESS, effects: fx) { visible = false });
            _buffApplied = (speed, magnet);
        }

        private static void RemoveBuff(Farmer p)
        {
            if (_buffApplied.speed < 0) return;
            if (p != null && p.buffs.IsApplied(BuffId)) p.buffs.Remove(BuffId);
            _buffApplied = (-1, -1);
        }

        public static void Reset() => _buffApplied = (-1, -1);

        // ================= acciones =================
        public static string AddMoney(int n)
        {
            Game1.player.Money += n;
            Game1.playSound("purchaseClick");
            return $"+{n:N0}g";
        }

        public static string MaxSkills()
        {
            var p = Game1.player;
            for (int i = 0; i < 5; i++)
                if (p.experiencePoints[i] < 15000) p.gainExperience(i, 15000 - p.experiencePoints[i]);
            return "habilidades al 10 · elige profesiones al dormir";
        }

        public static string MaxFriendship()
        {
            int n = 0;
            foreach (var npc in Utility.getAllVillagers())
            {
                if (!npc.CanSocialize) continue;
                if (!Game1.player.friendshipData.ContainsKey(npc.Name)) Game1.player.friendshipData.Add(npc.Name, new Friendship());
                var f = Game1.player.friendshipData[npc.Name];
                int max = (f.IsDating() || f.IsMarried()) ? 3500 : 2500;
                if (f.Points < max) { f.Points = max; n++; }
            }
            return $"amistad máxima con {n} vecinos";
        }

        public static string RestoreAll()
        {
            var p = Game1.player;
            p.health = p.maxHealth;
            p.stamina = p.MaxStamina;
            return "vida y energía al máximo";
        }

        private static IEnumerable<HoeDirt> AllDirt(bool everywhere)
        {
            var locs = new List<GameLocation>();
            if (everywhere) Utility.ForEachLocation(l => { locs.Add(l); return true; });
            else if (Game1.currentLocation != null) locs.Add(Game1.currentLocation);
            foreach (var loc in locs)
            {
                foreach (var tf in loc.terrainFeatures.Values)
                    if (tf is HoeDirt d) yield return d;
                foreach (var obj in loc.objects.Values)
                    if (obj is IndoorPot pot && pot.hoeDirt.Value != null) yield return pot.hoeDirt.Value;
            }
        }

        public static string WaterAll(bool everywhere = true)
        {
            int n = 0;
            foreach (var d in AllDirt(everywhere).ToList())
                if (d.state.Value != HoeDirt.watered && d.state.Value != HoeDirt.invisible) { d.state.Value = HoeDirt.watered; n++; }
            return $"{n} casillas regadas";
        }

        public static string GrowAll(bool everywhere = false)
        {
            int n = 0;
            foreach (var d in AllDirt(everywhere).ToList())
                if (d.crop != null && !d.crop.dead.Value && !d.crop.fullyGrown.Value) { d.crop.growCompletely(); n++; }
            return $"{n} cultivos crecidos";
        }

        public static string GrowTrees()
        {
            var loc = Game1.currentLocation;
            if (loc == null) return "";
            int n = 0;
            foreach (var tf in loc.terrainFeatures.Values)
            {
                if (tf is FruitTree ft && ft.growthStage.Value < FruitTree.treeStage) { ft.growthStage.Value = FruitTree.treeStage; ft.daysUntilMature.Value = 0; n++; }
                else if (tf is Tree t && t.growthStage.Value < Tree.treeStage) { t.growthStage.Value = Tree.treeStage; n++; }
            }
            return $"{n} árboles crecidos aquí";
        }

        public static string FruitTreesFull()
        {
            int n = 0;
            Utility.ForEachLocation(loc =>
            {
                foreach (var tf in loc.terrainFeatures.Values)
                    if (tf is FruitTree ft && ft.growthStage.Value >= FruitTree.treeStage)
                        while (ft.fruit.Count < FruitTree.maxFruitsOnTrees && ft.TryAddFruit()) n++;
                return true;
            });
            return $"{n} frutas añadidas";
        }

        public static string HappyAnimals()
        {
            int n = 0;
            Utility.ForEachLocation(loc =>
            {
                foreach (var a in loc.animals.Values)
                {
                    a.friendshipTowardFarmer.Value = 1000;
                    a.happiness.Value = 255;
                    a.fullness.Value = 255;
                    a.wasPet.Value = true;
                    n++;
                }
                return true;
            });
            return $"{n} animales felices";
        }

        public static string FillHay()
        {
            var farm = Game1.getFarm();
            int cap = farm.GetHayCapacity();
            farm.piecesOfHay.Value = cap;
            return cap > 0 ? $"silos llenos ({cap} heno)" : "no tienes silos";
        }

        public static string AdvanceTime(int tenMinutes)
        {
            for (int i = 0; i < tenMinutes && Game1.timeOfDay < 2550; i++) Game1.performTenMinuteClockUpdate();
            return "hora: " + Game1.getTimeOfDayString(Game1.timeOfDay);
        }

        public static string SetWeatherTomorrow(string w, string name)
        {
            Game1.weatherForTomorrow = w;
            return $"mañana: {name}";
        }

        public static string RainToday(bool rain)
        {
            Game1.isRaining = rain;
            Game1.isLightning = false;
            if (Game1.currentLocation != null) Game1.currentLocation.GetWeather().IsRaining = rain;
            if (rain) WaterAll(false);
            return rain ? "lloviendo" : "cielo despejado";
        }
    }
}
