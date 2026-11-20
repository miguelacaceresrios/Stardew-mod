using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using StardewValley;
using StardewValley.Locations;

namespace StardewMenu
{
    /// Seguimiento de logros: progreso real calculado con los mismos datos que usa el juego,
    /// lo que falta en detalle y acciones que cumplen el objetivo para que el juego otorgue el logro.
    internal static class Achievements
    {
        public sealed class Goal
        {
            public string Key;          // nombre en inglés, para encontrarlo en los datos del juego
            public int FallbackId;
            public string Group;
            public Func<(long cur, long target)> Progress;
            public Func<string> Missing;
            public string HelpLabel;
            public Func<string> Help;

            // resuelto en tiempo de ejecución
            public int Id = -1;
            public string Name, Desc;
            public long Cur, Target;
            public string MissingText;
            public bool Earned;
        }

        public sealed class Other
        {
            public int Id;
            public string Name, Desc;
            public bool Earned;
        }

        private static Farmer P => Game1.player;
        private static List<Goal> _goals;
        private static List<Other> _others;
        private static int _lastRefresh = -999;
        internal static bool Granting;

        public static readonly string[] Groups = { "dinero", "amistad", "cocina", "fabricación", "pesca", "envíos", "museo", "pedidos", "casa", "habilidades", "familia", "secretos" };

        private static List<Goal> Define()
        {
            var g = new List<Goal>();
            void Money(string key, int id, long target) => g.Add(new Goal
            {
                Key = key, FallbackId = id, Group = "dinero",
                Progress = () => (P.totalMoneyEarned, target),
                HelpLabel = "ganar lo que falta",
                Help = () =>
                {
                    long gap = target - P.totalMoneyEarned;
                    if (gap <= 0) return "ya está";
                    P.Money += (int)Math.Min(gap, int.MaxValue - P.Money);
                    P.totalMoneyEarned += (uint)gap;
                    return $"+{gap:N0}g ganados";
                },
            });
            Money("Greenhorn", 0, 15000);
            Money("Cowpoke", 1, 50000);
            Money("Homesteader", 2, 250000);
            Money("Millionaire", 3, 1000000);
            Money("Legend", 4, 10000000);

            void Friend(string key, int id, int hearts, int people) => g.Add(new Goal
            {
                Key = key, FallbackId = id, Group = "amistad",
                Progress = () => (P.friendshipData.Values.Count(f => f.Points >= hearts * 250), people),
                Missing = () =>
                {
                    var below = P.friendshipData.Pairs.Where(kv => kv.Value.Points < hearts * 250)
                        .OrderByDescending(kv => kv.Value.Points).Take(6).Select(kv => $"{kv.Key.ToLower()} {kv.Value.Points / 250}♥");
                    return "más cerca: " + string.Join(", ", below);
                },
                HelpLabel = "amistad máxima", Help = Cheats.MaxFriendship,
            });
            Friend("A New Friend", 6, 5, 1);
            Friend("Cliques", 9, 5, 4);
            Friend("Networking", 10, 5, 10);
            Friend("Popular", 11, 5, 20);
            Friend("Best Friends", 7, 10, 1);
            Friend("The Beloved Farmer", 8, 10, 8);

            void Cook(string key, int id, int? target) => g.Add(new Goal
            {
                Key = key, FallbackId = id, Group = "cocina",
                Progress = () => { var (done, all) = CookingCount(); return (done, target ?? all); },
                Missing = () => "faltan: " + string.Join(", ", CookingMissing().Take(8)),
                HelpLabel = "marcar recetas cocinadas", Help = CookAll,
            });
            Cook("Cook", 12, 10);
            Cook("Sous Chef", 13, 25);
            Cook("Gourmet Chef", 14, null);

            void Craft(string key, int id, int? target) => g.Add(new Goal
            {
                Key = key, FallbackId = id, Group = "fabricación",
                Progress = () => { var (done, all) = CraftingCount(); return (done, target ?? all); },
                Missing = () => "faltan: " + string.Join(", ", CraftingMissing().Take(8)),
                HelpLabel = "marcar objetos fabricados", Help = CraftAll,
            });
            Craft("D.I.Y.", 17, 15);
            Craft("Artisan", 18, 30);
            Craft("Craft Master", 19, null);

            void Fish(string key, int id, int? target) => g.Add(new Goal
            {
                Key = key, FallbackId = id, Group = "pesca",
                Progress = () => { var all = AllFish(); return (all.Count(f => P.fishCaught.ContainsKey(f)), target ?? all.Count); },
                Missing = () => "faltan: " + string.Join(", ", AllFish().Where(f => !P.fishCaught.ContainsKey(f)).Select(NameOf).Take(8)),
                HelpLabel = "registrar peces", Help = () => CatchAll(target),
            });
            Fish("Fisherman", 20, 10);
            Fish("Ol' Mariner", 21, 24);
            Fish("Master Angler", 22, null);
            g.Add(new Goal
            {
                Key = "Mother Catch", FallbackId = 23, Group = "pesca",
                Progress = () => (Game1.stats.FishCaught, 100),
                HelpLabel = "sumar capturas", Help = () => { Game1.stats.FishCaught = Math.Max(Game1.stats.FishCaught, 100u); return "100 peces capturados"; },
            });

            g.Add(new Goal
            {
                Key = "Polyculture", FallbackId = 31, Group = "envíos",
                Progress = () => { var c = Crops(); return (c.Count(id => Shipped(id) >= 15), c.Count); },
                Missing = () => "faltan: " + string.Join(", ", Crops().Where(id => Shipped(id) < 15).Select(id => $"{NameOf(id)} {Shipped(id)}/15").Take(8)),
                HelpLabel = "enviar 15 de cada", Help = () => ShipCrops(15),
            });
            g.Add(new Goal
            {
                Key = "Monoculture", FallbackId = 32, Group = "envíos",
                Progress = () => (Crops().Select(Shipped).DefaultIfEmpty(0).Max(), 300),
                HelpLabel = "enviar 300 chirivías", Help = () => { P.basicShipped["24"] = Math.Max(Shipped("24"), 300); return "300 chirivías enviadas"; },
            });

            g.Add(new Goal
            {
                Key = "Treasure Trove", FallbackId = 24, Group = "museo",
                Progress = () => (MuseumCount(), 40),
            });
            g.Add(new Goal
            {
                Key = "A Complete Collection", FallbackId = 5, Group = "museo",
                Progress = () => (MuseumCount(), 95),
            });

            void Quests(string key, int id, uint target) => g.Add(new Goal
            {
                Key = key, FallbackId = id, Group = "pedidos",
                Progress = () => (Game1.stats.QuestsCompleted, target),
                HelpLabel = "contar pedidos", Help = () => { Game1.stats.QuestsCompleted = Math.Max(Game1.stats.QuestsCompleted, target); return $"{target} pedidos completados"; },
            });
            Quests("Gofer", 25, 10);
            Quests("A Big Help", 26, 40);

            void House(string key, int id, int level) => g.Add(new Goal
            {
                Key = key, FallbackId = id, Group = "casa",
                Progress = () => (P.HouseUpgradeLevel, level),
                HelpLabel = "ampliar casa mañana",
                Help = () =>
                {
                    if (P.HouseUpgradeLevel >= level) return "ya está";
                    P.daysUntilHouseUpgrade.Value = 1;
                    return "la casa sube un nivel al dormir";
                },
            });
            House("Moving Up", 27, 1);
            House("Living Large", 28, 2);

            g.Add(new Goal
            {
                Key = "Singular Talent", FallbackId = 34, Group = "habilidades",
                Progress = () => (Skills().Max(), 10),
                HelpLabel = "habilidades al máximo", Help = Cheats.MaxSkills,
            });
            g.Add(new Goal
            {
                Key = "Master Of The Five Ways", FallbackId = 35, Group = "habilidades",
                Progress = () => (Skills().Count(l => l >= 10), 5),
                Missing = () => "niveles: " + string.Join(" · ", new[] { "cultivo", "pesca", "recolección", "minería", "combate" }.Zip(Skills(), (n, l) => $"{n} {l}")),
                HelpLabel = "habilidades al máximo", Help = Cheats.MaxSkills,
            });

            g.Add(new Goal
            {
                Key = "Full House", FallbackId = 30, Group = "familia",
                Progress = () => ((P.isMarriedOrRoommates() ? 1 : 0) + Math.Min(2, P.getChildrenCount()), 3),
                Missing = () => P.isMarriedOrRoommates() ? $"hijos: {P.getChildrenCount()}/2" : "primero cásate (ramo + colgante de sirena)",
            });

            g.Add(new Goal
            {
                Key = "Mystery Of The Stardrops", FallbackId = 36, Group = "secretos",
                Progress = () => (Stardrops.Count(s => Game1.player.mailReceived.Contains(s.flag)), Stardrops.Length),
                Missing = () => "faltan: " + string.Join(", ", Stardrops.Where(s => !Game1.player.mailReceived.Contains(s.flag)).Select(s => s.where)),
            });
            g.Add(new Goal
            {
                Key = "Local Legend", FallbackId = 33, Group = "secretos",
                Progress = () => (Game1.MasterPlayer.hasCompletedCommunityCenter() ? 1 : 0, 1),
            });
            return g;
        }

        private static readonly (string flag, string where)[] Stardrops =
        {
            ("CF_Fair", "feria de otoño"), ("CF_Mines", "mina piso 100"), ("CF_Spouse", "pareja 12.5♥"),
            ("CF_Sewer", "krobus"), ("CF_Statue", "caverna calavera 100"), ("CF_Fish", "colección de peces"), ("museumComplete", "museo completo"),
        };

        // ================= datos =================
        private static string NameOf(string id) => (ItemRegistry.GetData(id)?.DisplayName ?? id).ToLower();

        private static IEnumerable<int> Skills() => new[] { P.farmingLevel.Value, P.fishingLevel.Value, P.foragingLevel.Value, P.miningLevel.Value, P.combatLevel.Value };

        private static List<(string key, string output)> CookingRecipes() =>
            CraftingRecipe.cookingRecipes.Select(kv => (kv.Key, kv.Value.Split('/').ElementAtOrDefault(2)?.Split(' ').FirstOrDefault() ?? "")).ToList();

        private static (int done, int all) CookingCount()
        {
            var r = CookingRecipes();
            return (r.Count(x => P.recipesCooked.ContainsKey(x.output)), r.Count);
        }

        private static IEnumerable<string> CookingMissing() =>
            CookingRecipes().Where(x => !P.recipesCooked.ContainsKey(x.output)).Select(x => NameOf(x.output));

        private static string CookAll()
        {
            int n = 0;
            foreach (var (key, output) in CookingRecipes())
            {
                if (!P.cookingRecipes.ContainsKey(key)) P.cookingRecipes.Add(key, 0);
                if (!P.recipesCooked.ContainsKey(output)) { P.recipesCooked.Add(output, 1); n++; }
            }
            return $"{n} recetas marcadas como cocinadas";
        }

        private static List<string> CraftingKeys() => CraftingRecipe.craftingRecipes.Keys.Where(k => k != "Wedding Ring").ToList();

        private static (int done, int all) CraftingCount()
        {
            var k = CraftingKeys();
            return (k.Count(x => P.craftingRecipes.TryGetValue(x, out int n) && n > 0), k.Count);
        }

        private static IEnumerable<string> CraftingMissing() =>
            CraftingKeys().Where(x => !(P.craftingRecipes.TryGetValue(x, out int n) && n > 0)).Select(x => x.ToLower());

        private static string CraftAll()
        {
            int n = 0;
            foreach (var key in CraftingKeys())
            {
                if (!P.craftingRecipes.TryGetValue(key, out int c)) { P.craftingRecipes.Add(key, 1); n++; }
                else if (c <= 0) { P.craftingRecipes[key] = 1; n++; }
            }
            return $"{n} objetos marcados como fabricados";
        }

        private static List<string> _fish;
        private static List<string> AllFish() => _fish ??= Game1.objectData
            .Where(kv => kv.Value.Category == StardewValley.Object.FishCategory && !kv.Value.ExcludeFromFishingCollection)
            .Select(kv => "(O)" + kv.Key).ToList();

        private static string CatchAll(int? target)
        {
            int n = 0, have = AllFish().Count(f => P.fishCaught.ContainsKey(f));
            foreach (var f in AllFish().Where(f => !P.fishCaught.ContainsKey(f)))
            {
                if (target.HasValue && have + n >= target.Value) break;
                P.caughtFish(f, 20);
                n++;
            }
            return $"{n} peces registrados";
        }

        private static List<string> _crops;
        private static List<string> Crops() => _crops ??= Game1.cropData.Values
            .Select(c => ItemRegistry.GetData(c.HarvestItemId))
            .Where(d => d != null && (d.Category == StardewValley.Object.VegetableCategory || d.Category == StardewValley.Object.FruitsCategory))
            .Select(d => d.ItemId).Distinct().ToList();

        private static int Shipped(string id) => P.basicShipped.TryGetValue(id, out int n) ? n : 0;

        private static string ShipCrops(int amount)
        {
            int n = 0;
            foreach (var id in Crops())
                if (Shipped(id) < amount) { P.basicShipped[id] = amount; n++; }
            return $"{n} cultivos enviados ×{amount}";
        }

        private static int MuseumCount() => (Game1.getLocationFromName("ArchaeologyHouse") as LibraryMuseum)?.museumPieces.Count() ?? 0;

        // ================= estado =================
        public static List<Goal> Goals { get { Refresh(); return _goals; } }
        public static List<Other> Others { get { Refresh(); return _others; } }

        public static void Invalidate() => _lastRefresh = -999;

        private static void Refresh()
        {
            if (_goals != null && Game1.ticks - _lastRefresh < 60) return;
            _lastRefresh = Game1.ticks;
            _goals ??= Define();

            var data = Game1.achievements ?? new Dictionary<int, string>();
            var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in data) byName[kv.Value.Split('^')[0]] = kv.Key;

            var used = new HashSet<int>();
            foreach (var g in _goals)
            {
                g.Id = byName.TryGetValue(g.Key, out int id) ? id : g.FallbackId;
                used.Add(g.Id);
                var parts = data.TryGetValue(g.Id, out var raw) ? raw.Split('^') : new[] { g.Key, "" };
                g.Name = parts[0];
                g.Desc = parts.Length > 1 ? parts[1] : "";
                g.Earned = P.achievements.Contains(g.Id);
                try { (g.Cur, g.Target) = g.Progress(); } catch { g.Cur = 0; g.Target = 1; }
                try { g.MissingText = g.Earned || g.Missing == null || g.Cur >= g.Target ? null : g.Missing(); } catch { g.MissingText = null; }
            }

            _others = data.Where(kv => !used.Contains(kv.Key)).OrderBy(kv => kv.Key).Select(kv =>
            {
                var parts = kv.Value.Split('^');
                return new Other { Id = kv.Key, Name = parts[0], Desc = parts.ElementAtOrDefault(1) ?? "", Earned = P.achievements.Contains(kv.Key) };
            }).ToList();
        }

        public static (int earned, int total) Count()
        {
            var data = Game1.achievements;
            if (data == null) return (0, 0);
            return (data.Keys.Count(id => P.achievements.Contains(id)), data.Count);
        }

        /// Ejecuta todas las comprobaciones de logros del propio juego (Stats.checkFor…Achievements).
        public static string CheckNow()
        {
            int before = P.achievements.Count;
            int calls = 0;
            void Run(Type t, object target, BindingFlags flags)
            {
                foreach (var m in t.GetMethods(flags))
                {
                    if (!m.Name.StartsWith("checkFor", StringComparison.OrdinalIgnoreCase) || !m.Name.EndsWith("Achievements", StringComparison.OrdinalIgnoreCase)) continue;
                    if (m.GetParameters().Any(p => !p.IsOptional)) continue;
                    try { m.Invoke(target, m.GetParameters().Select(p => p.DefaultValue).ToArray()); calls++; }
                    catch (Exception e) { ModEntry.Log.Log($"{t.Name}.{m.Name}: {e.InnerException?.Message ?? e.Message}", StardewModdingAPI.LogLevel.Trace); }
                }
            }
            Granting = true;
            try
            {
                Run(typeof(Stats), Game1.stats, BindingFlags.Instance | BindingFlags.Public);
                Run(typeof(Farmer), P, BindingFlags.Instance | BindingFlags.Public);
                Run(typeof(Game1), null, BindingFlags.Static | BindingFlags.Public);
            }
            finally { Granting = false; }
            Invalidate();
            int gained = P.achievements.Count - before;
            return gained > 0 ? $"¡{gained} logros nuevos!" : $"comprobado ({calls} reglas) · nada nuevo todavía";
        }

        public static string Grant(int id, string name)
        {
            Granting = true;
            try { Game1.getAchievement(id); }
            finally { Granting = false; }
            Invalidate();
            return $"logro: {name}";
        }

        public static string RunHelp(Goal g)
        {
            string r = g.Help();
            string check = CheckNow();
            return $"{r} · {check}";
        }

        // ================= recursos avanzados =================
        public static string AddWalnuts(int n)
        {
            Game1.netWorldState.Value.GoldenWalnuts += n;
            return $"+{n} nueces doradas";
        }

        public static string AddQiGems(int n)
        {
            P.QiGems += n;
            return $"+{n} gemas qi";
        }

        public static string Give(string id, int n, string label)
        {
            var item = ItemRegistry.Create(id, n);
            if (!P.addItemToInventoryBool(item)) Game1.createItemDebris(item, P.getStandingPosition(), P.FacingDirection);
            return $"+{n} {label}";
        }
    }
}
