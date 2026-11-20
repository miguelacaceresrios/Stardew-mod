using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;

namespace StardewMenu
{
    internal static class Friends
    {
        public sealed class Info
        {
            public string Name, Key, Birthday, Loves, Where;
            public int Points, Max;
        }

        private static readonly Dictionary<string, string> LovesCache = new Dictionary<string, string>();
        private static List<Info> _cache;
        private static int _cacheTick = -999;

        private static string SeasonName(string s) => (s ?? "").ToLowerInvariant() switch
        {
            "spring" => "primavera", "summer" => "verano", "fall" => "otoño", "winter" => "invierno", _ => s ?? "?",
        };

        public static List<Info> All()
        {
            if (_cache != null && Game1.ticks - _cacheTick < 30) return _cache;
            _cacheTick = Game1.ticks;
            var p = Game1.player;
            _cache = Utility.getAllVillagers()
                .Where(n => n.CanSocialize)
                .GroupBy(n => n.Name).Select(gr => gr.First())
                .OrderBy(n => n.displayName, StringComparer.CurrentCultureIgnoreCase)
                .Select(n =>
                {
                    p.friendshipData.TryGetValue(n.Name, out var f);
                    bool partner = f != null && (f.IsDating() || f.IsMarried());
                    return new Info
                    {
                        Name = n.displayName,
                        Key = n.Name,
                        Where = n.currentLocation?.DisplayName?.ToLower() ?? "?",
                        Points = f?.Points ?? 0,
                        Max = partner ? 3500 : 2500,
                        Birthday = n.Birthday_Day > 0 ? $"cumple: {n.Birthday_Day} de {SeasonName(n.Birthday_Season)}" : "sin cumpleaños",
                        Loves = Loves(n.Name),
                    };
                }).ToList();
            return _cache;
        }

        private static string Loves(string npc)
        {
            if (LovesCache.TryGetValue(npc, out var s)) return s;
            s = "?";
            try
            {
                if (Game1.NPCGiftTastes.TryGetValue(npc, out var raw))
                {
                    var ids = raw.Split('/')[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Where(id => !id.StartsWith("-"))
                        .Select(id => ItemRegistry.GetData(id)?.DisplayName)
                        .Where(n => !string.IsNullOrEmpty(n))
                        .Take(4).Select(n => n.ToLower());
                    s = string.Join(", ", ids);
                }
            }
            catch { }
            LovesCache[npc] = s;
            return s;
        }

        /// Teletransporta al jugador junto al vecino, esté donde esté.
        public static string Go(string key)
        {
            var npc = Game1.getCharacterFromName(key);
            var loc = npc?.currentLocation;
            if (npc == null || loc == null) return "no se encuentra";
            var t = npc.TilePoint;
            var spot = new Microsoft.Xna.Framework.Point(t.X, t.Y + 1);
            foreach (var d in new[] { new Microsoft.Xna.Framework.Point(0, 1), new Microsoft.Xna.Framework.Point(0, -1), new Microsoft.Xna.Framework.Point(1, 0), new Microsoft.Xna.Framework.Point(-1, 0) })
            {
                var c = new Microsoft.Xna.Framework.Vector2(t.X + d.X, t.Y + d.Y);
                if (loc.isTilePassable(c) && !loc.IsTileOccupiedBy(c)) { spot = new Microsoft.Xna.Framework.Point((int)c.X, (int)c.Y); break; }
            }
            Game1.warpFarmer(loc.NameOrUniqueName, spot.X, spot.Y, false);
            return $"→ {npc.displayName.ToLower()} ({loc.DisplayName.ToLower()})";
        }

        public static string Add(string displayName, int points)
        {
            var npc = Utility.getAllVillagers().FirstOrDefault(n => n.displayName == displayName);
            if (npc == null) return "";
            var p = Game1.player;
            if (!p.friendshipData.ContainsKey(npc.Name)) p.friendshipData.Add(npc.Name, new Friendship());
            var f = p.friendshipData[npc.Name];
            int max = (f.IsDating() || f.IsMarried()) ? 3500 : 2500;
            f.Points = Math.Min(max, f.Points + points);
            _cache = null;
            Game1.playSound("give_gift");
            return $"{displayName.ToLower()}: {f.Points / 250} corazones";
        }
    }
}
