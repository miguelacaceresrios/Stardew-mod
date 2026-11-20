using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;

namespace StardewMenu
{
    internal static class Mines
    {
        private static ModConfig Cfg => ModEntry.Cfg;
        public static int Kills;
        private static int _tick;

        public static MineShaft CurrentMine => Game1.currentLocation as MineShaft;

        public static string FloorName(int level) =>
            level > 120 ? $"caverna calavera {level - 120}" : $"piso {level}";

        public static void Tick()
        {
            if (!Game.Allowed || Game1.currentLocation == null) return;
            var loc = Game1.currentLocation;
            var p = Game1.player;

            if (Cfg.OneHitKill)
                foreach (var m in loc.characters.OfType<Monster>())
                    if (m.Health > 1 && !m.IsInvisible) m.Health = 1;

            if (Cfg.KillAura && ++_tick % 10 == 0)
            {
                float r = Cfg.KillAuraRadius * 64f;
                var me = p.getStandingPosition();
                foreach (var m in loc.characters.OfType<Monster>().ToList())
                {
                    if (m.Health <= 0 || m.IsInvisible || Vector2.Distance(m.getStandingPosition(), me) > r) continue;
                    if (loc.damageMonster(m.GetBoundingBox(), 9999, 9999, false, p)) Kills++;
                }
            }
        }

        /// Al entrar en un piso de la mina: escalera junto al jugador.
        public static void OnWarped(object sender, WarpedEventArgs e)
        {
            if (!e.IsLocalPlayer || !Cfg.AutoLadder || !Game.Allowed) return;
            if (e.NewLocation is not MineShaft mine) return;
            if (mine.mineLevel == MineShaft.bottomOfMineLevel || mine.mineLevel == MineShaft.quarryMineShaft) return;
            ModEntry.Defer(() => SpawnLadder(mine, silent: true));
        }

        public static string SpawnLadder(MineShaft mine = null, bool silent = false)
        {
            mine ??= CurrentMine;
            if (mine == null) return "no estás en la mina";
            var p = Game1.player;
            var start = p.Tile;
            // busca en espiral una casilla libre cerca del jugador
            for (int radius = 1; radius <= 6; radius++)
            for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius) continue;
                var t = start + new Vector2(dx, dy);
                if (!mine.isTileClearForMineObjects(t)) continue;
                mine.createLadderAt(t, silent ? "hoeHit" : "stairsdown");
                return $"escalera en {t.X}, {t.Y}";
            }
            return "no hay sitio libre para la escalera";
        }

        public static string GoTo(int level)
        {
            level = Math.Clamp(level, 1, 999);
            Game1.enterMine(level);
            return "→ " + FloorName(level);
        }

        public static string Down(int floors)
        {
            var mine = CurrentMine;
            if (mine == null) return "no estás en la mina";
            return GoTo(mine.mineLevel + floors);
        }

        public static string KillAll()
        {
            var loc = Game1.currentLocation;
            int n = 0;
            foreach (var m in loc.characters.OfType<Monster>().ToList())
                if (m.Health > 0 && loc.damageMonster(m.GetBoundingBox(), 9999, 9999, false, Game1.player)) n++;
            Kills += n;
            return $"{n} monstruos eliminados";
        }

        public static string BreakStones()
        {
            var loc = Game1.currentLocation;
            var p = Game1.player;
            int n = 0;
            foreach (var pair in loc.objects.Pairs.ToList())
            {
                var o = pair.Value;
                if (!o.IsBreakableStone()) continue;
                loc.objects.Remove(pair.Key);
                loc.OnStoneDestroyed(o.ItemId, (int)pair.Key.X, (int)pair.Key.Y, p);
                n++;
            }
            if (n > 0) Game1.playSound("boulderBreak");
            return $"{n} piedras rotas";
        }
    }
}
