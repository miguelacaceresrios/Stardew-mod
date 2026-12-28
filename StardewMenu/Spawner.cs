using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.ItemTypeDefinitions;

namespace StardewMenu
{
    internal static class Spawner
    {
        public sealed class Entry
        {
            public string Id, Name, Lower;
            public int Cat;
            public ParsedItemData Data;
        }

        public static readonly string[] Categories = { "todo", "objetos", "máquinas", "armas", "herramientas", "muebles", "ropa", "otros" };
        public static readonly string[] Qualities = { "normal", "plata", "oro", "iridio" };
        private static readonly int[] QualityValue = { 0, 1, 2, 4 };

        private static List<Entry> _catalog;
        private static string _lang;

        public static List<Entry> Catalog
        {
            get
            {
                string lang = LocalizedContentManager.CurrentLanguageCode.ToString();
                if (_catalog != null && _lang == lang) return _catalog;
                _lang = lang;
                _catalog = new List<Entry>();
                foreach (var def in ItemRegistry.ItemTypes)
                {
                    int cat = CategoryOf(def.Identifier);
                    foreach (string id in def.GetAllIds())
                    {
                        ParsedItemData data;
                        try { data = def.GetData(id); } catch { continue; }
                        if (data == null || data.IsErrorItem || string.IsNullOrWhiteSpace(data.DisplayName)) continue;
                        _catalog.Add(new Entry { Id = data.QualifiedItemId, Name = data.DisplayName, Lower = data.DisplayName.ToLowerInvariant(), Cat = cat, Data = data });
                    }
                }
                _catalog = _catalog.GroupBy(e => e.Id).Select(g => g.First()).OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                return _catalog;
            }
        }

        private static int CategoryOf(string typeId) => typeId switch
        {
            "(O)" => 1,
            "(BC)" => 2,
            "(W)" => 3,
            "(T)" => 4,
            "(F)" => 5,
            "(H)" or "(S)" or "(P)" or "(B)" => 6,
            _ => 7,
        };

        /// Pestañas del spawner: favoritos, recientes y luego las categorías.
        public static readonly string[] Tabs = new[] { "★ favoritos", "recientes" }.Concat(Categories).ToArray();
        public const int DefaultTab = 2;

        private static string _filterKey;
        private static List<Entry> _filtered = new List<Entry>();

        public static List<Entry> Filter(int tab, string query)
        {
            var cfg = ModEntry.Cfg;
            string q = (query ?? "").Trim().ToLowerInvariant();
            string key = $"{tab}|{q}|{Catalog.Count}|{string.Join(",", cfg.Favorites)}|{string.Join(",", cfg.Recent)}";
            if (key == _filterKey) return _filtered;
            _filterKey = key;

            IEnumerable<Entry> src;
            if (tab == 0) src = cfg.Favorites.Select(Find).Where(e => e != null);
            else if (tab == 1) src = cfg.Recent.Select(Find).Where(e => e != null);
            else
            {
                int cat = tab - 2;
                src = Catalog.Where(e => cat == 0 || e.Cat == cat);
            }
            _filtered = src.Where(e => q.Length == 0 || e.Lower.Contains(q) || e.Id.ToLowerInvariant().Contains(q)).ToList();
            return _filtered;
        }

        private static Dictionary<string, Entry> _byId;
        public static Entry Find(string id)
        {
            if (_byId == null || _byId.Count != Catalog.Count) _byId = Catalog.ToDictionary(e => e.Id);
            return _byId.TryGetValue(id, out var e) ? e : null;
        }

        public static bool IsFavorite(Entry e) => ModEntry.Cfg.Favorites.Contains(e.Id);

        public static void ToggleFavorite(Entry e)
        {
            var fav = ModEntry.Cfg.Favorites;
            if (!fav.Remove(e.Id)) fav.Insert(0, e.Id);
            ModEntry.SaveConfig();
        }

        private static void AddRecent(Entry e)
        {
            var rec = ModEntry.Cfg.Recent;
            rec.Remove(e.Id);
            rec.Insert(0, e.Id);
            if (rec.Count > 16) rec.RemoveRange(16, rec.Count - 16);
        }

        public static string Give(Entry e, int amount, int quality)
        {
            var p = Game1.player;
            int q = QualityValue[Math.Clamp(quality, 0, 3)];
            int given = 0, dropped = 0;
            while (given + dropped < amount)
            {
                var item = ItemRegistry.Create(e.Id, 1, q, allowNull: true);
                if (item == null) return $"no se pudo crear {e.Name}";
                int stack = Math.Min(amount - given - dropped, Math.Max(1, item.maximumStackSize()));
                item.Stack = stack;
                if (p.addItemToInventoryBool(item)) given += stack;
                else
                {
                    Game1.createItemDebris(item, p.getStandingPosition(), p.FacingDirection);
                    dropped += stack;
                }
            }
            Game1.playSound("coin");
            AddRecent(e);
            return dropped > 0 ? $"{e.Name.ToLower()} ×{amount} · {dropped} en el suelo (inventario lleno)" : $"{e.Name.ToLower()} ×{amount}";
        }
    }

    internal static class Teleport
    {
        public static readonly (string label, string loc)[] Places =
        {
            ("granja", "Farm"), ("casa", "FarmHouse"), ("pueblo", "Town"), ("playa", "Beach"),
            ("montaña", "Mountain"), ("bosque", "Forest"), ("minas", "Mine"), ("caverna calavera", "SkullCave"),
            ("desierto", "Desert"), ("isla jengibre", "IslandSouth"), ("bosque secreto", "Woods"), ("vías del tren", "Railroad"),
            ("pierre", "SeedShop"), ("salón", "Saloon"), ("herrería", "Blacksmith"), ("rancho marnie", "AnimalShop"),
            ("carpintería", "ScienceHouse"), ("torre del mago", "WizardHouse"), ("cloacas", "Sewer"), ("casino", "Club"),
        };

        public static string Go(string label, string loc)
        {
            if (loc == "FarmHouse")
            {
                var home = Utility.getHomeOfFarmer(Game1.player);
                var entry = home.getEntryLocation();
                Game1.warpFarmer(home.NameOrUniqueName, entry.X, entry.Y, false);
                return $"→ {label}";
            }
            if (Game1.getLocationFromName(loc) == null) return $"{label}: aún no disponible";
            int x = 0, y = 0;
            Utility.getDefaultWarpLocation(loc, ref x, ref y);
            if (x == 0 && y == 0)
            {
                // sin punto de llegada definido: aparece justo delante de la primera salida del lugar
                var w = Game1.getLocationFromName(loc).warps.FirstOrDefault();
                if (w == null) return $"{label}: sin punto de llegada";
                x = w.X; y = Math.Max(1, w.Y - 1);
            }
            Game1.warpFarmer(loc, x, y, false);
            return $"→ {label}";
        }

        private static (string loc, Point tile)? _saved;
        public static bool HasSaved => _saved.HasValue;

        public static string Save()
        {
            _saved = (Game1.currentLocation.NameOrUniqueName, Game1.player.TilePoint);
            return "punto guardado";
        }

        public static string Load()
        {
            if (!_saved.HasValue) return "";
            Game1.warpFarmer(_saved.Value.loc, _saved.Value.tile.X, _saved.Value.tile.Y, false);
            return "→ punto guardado";
        }
    }
}
