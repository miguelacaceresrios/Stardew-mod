using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewMenu
{
    /// Kit cheto, mejoras de herramientas, despejar área, máquinas, construcción y desbloqueos.
    internal static class Tools
    {
        private static ModConfig Cfg => ModEntry.Cfg;

        // ================= kit cheto =================
        private static readonly (string id, int amount)[] KitItems =
        {
            ("(W)4", 1),        // espada galáctica
            ("(O)527", 1),      // anillo de iridio
            ("(O)645", 20),     // aspersores de iridio
            ("(O)773", 10),     // elixir de vida
            ("(O)287", 20),     // bombas
        };

        public static string Kit()
        {
            var parts = new List<string> { UpgradeTools(), Backpack() };
            var p = Game1.player;
            int given = 0;
            foreach (var (id, amount) in KitItems)
            {
                if (!ItemRegistry.Exists(id)) continue;
                if (amount == 1 && p.Items.Any(i => i?.QualifiedItemId == id)) continue;
                var item = ItemRegistry.Create(id, amount);
                if (!p.addItemToInventoryBool(item)) Game1.createItemDebris(item, p.getStandingPosition(), p.FacingDirection);
                given++;
            }
            parts.Add($"{given} objetos");
            Game1.playSound("achievement");
            return "kit: " + string.Join(" · ", parts);
        }

        private static readonly Dictionary<Type, string> IridiumIds = new Dictionary<Type, string>
        {
            [typeof(Axe)] = "(T)IridiumAxe",
            [typeof(Pickaxe)] = "(T)IridiumPickaxe",
            [typeof(Hoe)] = "(T)IridiumHoe",
            [typeof(WateringCan)] = "(T)IridiumWateringCan",
        };

        public static string UpgradeTools()
        {
            var p = Game1.player;
            int n = 0;
            for (int i = 0; i < p.Items.Count; i++)
            {
                var item = p.Items[i];
                string newId = null;
                if (item is Tool t && IridiumIds.TryGetValue(t.GetType(), out var iid) && t.UpgradeLevel < 4) newId = iid;
                else if (item is FishingRod rod && rod.QualifiedItemId != "(T)AdvancedIridiumRod")
                {
                    newId = ItemRegistry.Exists("(T)AdvancedIridiumRod") ? "(T)AdvancedIridiumRod" : "(T)IridiumRod";
                    foreach (var att in rod.attachments.Where(a => a != null).ToList())
                        if (!p.addItemToInventoryBool(att)) Game1.createItemDebris(att, p.getStandingPosition(), p.FacingDirection);
                }
                else if (item?.QualifiedItemId == "(W)47" || item?.QualifiedItemId == "(W)53") newId = "(W)66"; // guadaña de iridio
                if (newId == null || !ItemRegistry.Exists(newId)) continue;
                var created = ItemRegistry.Create(newId);
                if (created is Tool nt && item is Tool ot)
                    foreach (var e in ot.enchantments) nt.AddEnchantment(e);
                p.Items[i] = created;
                n++;
            }
            p.trashCanLevel = 4;
            return $"{n} herramientas a iridio";
        }

        public static string Backpack()
        {
            var p = Game1.player;
            if (p.MaxItems >= 36) return "mochila ya al máximo";
            p.increaseBackpackSize(36 - p.MaxItems);
            return "mochila de 36";
        }

        public static string FinishClint()
        {
            var p = Game1.player;
            var tool = p.toolBeingUpgraded.Value;
            if (tool == null) return "clint no tiene nada tuyo";
            p.toolBeingUpgraded.Value = null;
            p.daysLeftForToolUpgrade.Value = 0;
            if (!p.addItemToInventoryBool(tool)) Game1.createItemDebris(tool, p.getStandingPosition(), p.FacingDirection);
            return $"{tool.DisplayName.ToLower()} recogida de clint";
        }

        public static string FinishBuildings()
        {
            int n = 0;
            Utility.ForEachBuilding(b =>
            {
                if (b.daysOfConstructionLeft.Value > 0 || b.daysUntilUpgrade.Value > 0) { b.FinishConstruction(); n++; }
                return true;
            });
            var p = Game1.player;
            string house = "";
            if (p.daysUntilHouseUpgrade.Value > 1) { p.daysUntilHouseUpgrade.Value = 1; house = " · casa lista mañana"; }
            return $"{n} edificios terminados{house}";
        }

        // ================= máquinas =================
        private static IEnumerable<StardewValley.Object> AllMachines()
        {
            var list = new List<StardewValley.Object>();
            Utility.ForEachLocation(loc => { list.AddRange(loc.objects.Values.Where(o => o.heldObject.Value != null)); return true; });
            return list;
        }

        public static int FinishMachines()
        {
            int n = 0;
            foreach (var o in AllMachines())
            {
                if (o.readyForHarvest.Value || o.MinutesUntilReady <= 0) continue;
                o.minutesElapsed(o.MinutesUntilReady);
                n++;
            }
            return n;
        }

        public static string CollectMachines()
        {
            var p = Game1.player;
            int n = 0, full = 0;
            foreach (var o in AllMachines().ToList())
            {
                if (!o.readyForHarvest.Value || o.heldObject.Value == null) continue;
                if (!p.couldInventoryAcceptThisItem(o.heldObject.Value)) { full++; continue; }
                if (o.checkForAction(p)) n++;
            }
            return full > 0 ? $"{n} máquinas recogidas · inventario lleno ({full} sin recoger)" : $"{n} máquinas recogidas";
        }

        private static int _tick;

        public static void Tick()
        {
            if (!Game.Allowed) return;
            _tick++;
            if (Cfg.InstantMachines && _tick % 60 == 0) FinishMachines();
            if (Cfg.AutoHarvest && _tick % 20 == 0) Harvest(Cfg.HarvestRadius);
            Clearer.Tick();
        }

        // ================= cosecha y recolección =================
        public static int Harvest(float radiusTiles)
        {
            var loc = Game1.currentLocation;
            var p = Game1.player;
            if (loc == null) return 0;
            var me = p.Tile;
            int n = 0;
            bool InRange(Vector2 t) => Math.Abs(t.X - me.X) <= radiusTiles && Math.Abs(t.Y - me.Y) <= radiusTiles;

            foreach (var pair in loc.terrainFeatures.Pairs.ToList())
            {
                if (pair.Value is not HoeDirt d || d.crop == null || !InRange(pair.Key) || !d.readyForHarvest()) continue;
                if (d.crop.harvest((int)pair.Key.X, (int)pair.Key.Y, d)) d.destroyCrop(true);
                n++;
            }
            foreach (var pair in loc.objects.Pairs.ToList())
            {
                var o = pair.Value;
                if (!InRange(pair.Key)) continue;
                if (o.IsSpawnedObject && !o.bigCraftable.Value && p.couldInventoryAcceptThisItem(o))
                {
                    loc.objects.Remove(pair.Key);
                    p.addItemToInventoryBool(o);
                    n++;
                }
            }
            return n;
        }

        // ================= desbloqueos =================
        private static readonly string[] UnlockMail =
        {
            "ccVault",                 // autobús al desierto
            "ccCraftsRoom",            // puente a la cantera
            "ccBoilerRoom",            // vagonetas
            "beachBridgeFixed",        // puente de la playa
            "willyBoatFixed", "willyBoatHull", "willyBoatAnchor", "willyBoatTicketMachine", // barco a la isla
            "guildMember",             // gremio de aventureros
            "landslideDone",           // derrumbe de la mina
        };

        public static string UnlockAll()
        {
            var p = Game1.player;
            var master = Game1.MasterPlayer;
            int n = 0;
            foreach (string m in UnlockMail)
            {
                if (!master.mailReceived.Contains(m)) { master.mailReceived.Add(m); n++; }
                if (!p.mailReceived.Contains(m)) p.mailReceived.Add(m);
            }
            if (Game1.getLocationFromName("Beach") is Beach beach && !beach.bridgeFixed.Value) beach.bridgeFixed.Value = true;
            p.hasSkullKey = true;
            p.hasRustyKey = true;
            p.hasClubCard = true;
            p.hasDarkTalisman = true;
            p.hasMagicInk = true;
            p.hasSpecialCharm = true;
            p.HasTownKey = true;
            return $"zonas y llaves desbloqueadas ({n} nuevas) · algunas se aplican al dormir";
        }

        public static string WhatsUnlocked()
        {
            var m = Game1.MasterPlayer.mailReceived;
            var p = Game1.player;
            var open = new List<string>();
            var closed = new List<string>();
            void Add(bool ok, string name) => (ok ? open : closed).Add(name);
            Add(m.Contains("ccVault") || m.Contains("jojaVault"), "bus");
            Add(m.Contains("willyBoatFixed"), "isla");
            Add(p.hasSkullKey, "calavera");
            Add(p.hasRustyKey, "cloacas");
            Add(p.HasTownKey, "llave del pueblo");
            if (closed.Count == 0) return "todo desbloqueado";
            return $"falta: {string.Join(", ", closed)}" + (open.Count > 0 ? $"  ·  ya tienes: {string.Join(", ", open)}" : "");
        }
    }

    /// Despeja un área alrededor del jugador golpeando con herramientas de iridio invisibles durante unos segundos.
    internal static class Clearer
    {
        private static ModConfig Cfg => ModEntry.Cfg;
        private static int _ticksLeft, _hits;
        private static Vector2 _center;
        private static int _radius;
        private static GameLocation _loc;
        private static Axe _axe;
        private static Pickaxe _pick;

        public static bool Running => _ticksLeft > 0;

        public static string Start(int radius)
        {
            _loc = Game1.currentLocation;
            if (_loc == null) return "";
            _center = Game1.player.Tile;
            _radius = radius;
            _ticksLeft = 60 * 15;
            _hits = 0;
            _axe ??= ItemRegistry.Create("(T)IridiumAxe") as Axe ?? new Axe { UpgradeLevel = 4 };
            _pick ??= ItemRegistry.Create("(T)IridiumPickaxe") as Pickaxe ?? new Pickaxe { UpgradeLevel = 4 };
            return radius >= 200 ? "despejando todo el lugar…" : $"despejando {radius * 2 + 1}×{radius * 2 + 1}…";
        }

        public static void Stop() => _ticksLeft = 0;

        public static void Tick()
        {
            if (_ticksLeft <= 0) return;
            _ticksLeft--;
            if (Game1.currentLocation != _loc) { _ticksLeft = 0; return; }
            if (_ticksLeft % 4 != 0) return;

            var p = Game1.player;
            float stamina = p.Stamina;
            bool any = false;
            bool InRange(Vector2 t) => Math.Abs(t.X - _center.X) <= _radius && Math.Abs(t.Y - _center.Y) <= _radius;

            foreach (var pair in _loc.objects.Pairs.ToList())
            {
                if (!InRange(pair.Key)) continue;
                var o = pair.Value;
                Tool tool = null;
                if (Cfg.ClearStones && o.IsBreakableStone()) tool = _pick;
                else if (Cfg.ClearWeeds && o.IsWeeds()) tool = _axe;
                else if (Cfg.ClearWeeds && o.IsTwig()) tool = _axe;
                if (tool == null) continue;
                Hit(tool, pair.Key);
                any = true;
            }

            foreach (var pair in _loc.terrainFeatures.Pairs.ToList())
            {
                if (!InRange(pair.Key)) continue;
                if (Cfg.ClearTrees && pair.Value is Tree t && !t.tapped.Value)
                {
                    Hit(_axe, pair.Key);
                    any = true;
                }
                else if (Cfg.ClearGrass && pair.Value is Grass)
                {
                    _loc.terrainFeatures.Remove(pair.Key);
                    any = true;
                }
            }

            if (Cfg.ClearStumps)
            {
                foreach (var c in _loc.resourceClumps.ToList())
                {
                    if (!InRange(c.Tile)) continue;
                    Tool tool = c.parentSheetIndex.Value is ResourceClump.stumpIndex or ResourceClump.hollowLogIndex ? _axe : _pick;
                    tool.lastUser = p;
                    if (c.performToolAction(tool, 1, c.Tile)) _loc.resourceClumps.Remove(c);
                    _hits++;
                    any = true;
                }
            }

            p.Stamina = stamina;
            if (!any)
            {
                _ticksLeft = 0;
                ModEntry.SetStatus($"área despejada · {_hits} golpes");
            }
        }

        private static void Hit(Tool tool, Vector2 tile)
        {
            tool.lastUser = Game1.player;
            tool.DoFunction(_loc, (int)tile.X * 64, (int)tile.Y * 64, 1, Game1.player);
            _hits++;
        }
    }
}
