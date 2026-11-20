using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewMenu.Ui;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;

namespace StardewMenu
{
    /// Marca en pantalla cosas interesantes del lugar actual; si están fuera de la vista, flecha en el borde.
    internal static class Radar
    {
        private enum Kind { Artifact, Forage, Ore, Gem, Ladder, Shaft, Monster, Special, Npc }

        private struct Target
        {
            public Vector2 World;   // centro en píxeles del mundo
            public string Label;
            public Kind Kind;
        }

        private static ModConfig Cfg => ModEntry.Cfg;
        private static readonly List<Target> Targets = new List<Target>();
        private static int _tick;
        private static GameLocation _lastLoc;

        private static readonly Dictionary<string, (string name, bool gem)> Nodes = new Dictionary<string, (string, bool)>
        {
            ["751"] = ("cobre", false), ["849"] = ("cobre", false), ["290"] = ("hierro", false), ["850"] = ("hierro", false),
            ["764"] = ("oro", false), ["765"] = ("iridio", false), ["95"] = ("radiactivo", false), ["843"] = ("ceniza", false),
            ["844"] = ("ceniza", false), ["25"] = ("mejillón", false), ["75"] = ("geoda", false), ["76"] = ("geoda helada", false),
            ["77"] = ("geoda magma", false), ["819"] = ("omni geoda", false), ["BasicCoalNode0"] = ("carbón", false), ["BasicCoalNode1"] = ("carbón", false),
            ["VolcanoCoalNode0"] = ("carbón", false), ["VolcanoCoalNode1"] = ("carbón", false), ["VolcanoGoldNode"] = ("oro", false),
            ["CalicoEggStone_0"] = ("huevo calico", true), ["CalicoEggStone_1"] = ("huevo calico", true), ["CalicoEggStone_2"] = ("huevo calico", true),
            ["2"] = ("diamante", true), ["4"] = ("rubí", true), ["6"] = ("jade", true), ["8"] = ("amatista", true), ["10"] = ("topacio", true),
            ["12"] = ("esmeralda", true), ["14"] = ("aguamarina", true), ["44"] = ("gema", true), ["46"] = ("místico", true),
        };

        public static void Tick()
        {
            if (!Cfg.Radar || !Context.IsWorldReady || !Game.Allowed) { Targets.Clear(); return; }
            var loc = Game1.currentLocation;
            if (loc != _lastLoc) { _lastLoc = loc; _tick = 0; }
            if (_tick++ % 15 != 0) return;
            Scan(loc);
        }

        private static Vector2 TileCenter(Vector2 tile) => tile * 64f + new Vector2(32f, 32f);

        private static void Scan(GameLocation loc)
        {
            Targets.Clear();
            if (loc == null) return;
            Theme.Ensure();

            foreach (var pair in loc.objects.Pairs)
            {
                var o = pair.Value;
                var pos = TileCenter(pair.Key);
                if (Cfg.RadarArtifacts && o.QualifiedItemId == "(O)590") Targets.Add(new Target { World = pos, Label = "artefacto", Kind = Kind.Artifact });
                else if (Cfg.RadarArtifacts && o.QualifiedItemId == "(O)SeedSpot") Targets.Add(new Target { World = pos, Label = "semillas", Kind = Kind.Artifact });
                else if (Cfg.RadarForage && o.IsSpawnedObject && !o.bigCraftable.Value) Targets.Add(new Target { World = pos, Label = o.DisplayName.ToLower(), Kind = Kind.Forage });
                else if (Cfg.RadarOres && Nodes.TryGetValue(o.ItemId, out var n)) Targets.Add(new Target { World = pos, Label = n.name, Kind = n.gem ? Kind.Gem : Kind.Ore });
            }

            if (Cfg.RadarLadders && loc is MineShaft && loc.Map?.GetLayer("Buildings") is { } layer)
            {
                for (int x = 0; x < layer.LayerWidth; x++)
                for (int y = 0; y < layer.LayerHeight; y++)
                {
                    int idx = layer.Tiles[x, y]?.TileIndex ?? -1;
                    if (idx == 173) Targets.Add(new Target { World = TileCenter(new Vector2(x, y)), Label = "escalera", Kind = Kind.Ladder });
                    else if (idx == 174) Targets.Add(new Target { World = TileCenter(new Vector2(x, y)), Label = "pozo", Kind = Kind.Shaft });
                }
            }

            if (Cfg.RadarSpecial)
            {
                if (loc.orePanPoint.Value != Point.Zero)
                    Targets.Add(new Target { World = TileCenter(loc.orePanPoint.Value.ToVector2()), Label = "bateo", Kind = Kind.Special });
                if (loc.fishSplashPoint.Value != Point.Zero)
                    Targets.Add(new Target { World = TileCenter(loc.fishSplashPoint.Value.ToVector2()), Label = "burbujas", Kind = Kind.Special });
                foreach (var tf in loc.terrainFeatures.Pairs)
                    if (tf.Value is StardewValley.TerrainFeatures.Tree t && t.hasMoss.Value) Targets.Add(new Target { World = TileCenter(tf.Key), Label = "musgo", Kind = Kind.Special });
            }
        }

        private static Color ColorOf(Kind k)
        {
            var p = Theme.P;
            return k switch
            {
                Kind.Artifact => p.Yellow,
                Kind.Forage => p.Green,
                Kind.Ore => p.Blue,
                Kind.Gem => p.Accent,
                Kind.Ladder => p.Green,
                Kind.Shaft => p.Yellow,
                Kind.Monster => p.Red,
                Kind.Npc => p.Text,
                _ => p.Blue,
            };
        }

        private static Vector2 ToUi(Vector2 world)
        {
            var local = Game1.GlobalToLocal(Game1.viewport, world);
            return local * Game1.options.zoomLevel / Game1.options.uiScale;
        }

        public static void Draw(SpriteBatch b)
        {
            if (!Cfg.Radar || !Context.IsWorldReady || !Game.Allowed || Game1.eventUp) return;
            var loc = Game1.currentLocation;
            if (loc == null) return;
            Theme.Ensure();

            var all = new List<Target>(Targets);
            if (Cfg.RadarMonsters)
                foreach (var m in loc.characters.OfType<Monster>())
                    if (m.Health > 0 && !m.IsInvisible)
                        all.Add(new Target { World = m.getStandingPosition(), Label = $"{m.displayName.ToLower()} {m.Health}", Kind = Kind.Monster });
            if (Cfg.RadarNpcs)
                foreach (var n in loc.characters)
                    if (n is not Monster && n.IsVillager && !n.IsInvisible)
                        all.Add(new Target { World = n.getStandingPosition(), Label = n.displayName.ToLower(), Kind = Kind.Npc });
            if (all.Count == 0) return;

            var vp = new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);
            var me = Game1.player.getStandingPosition();
            var meUi = ToUi(me);
            var font = Theme.Small;
            var p = Theme.P;
            float op = Math.Min(Theme.Op, 0.85f);

            var offscreen = new List<(Target t, float dist)>();
            int drawn = 0;
            foreach (var t in all.OrderBy(t => Vector2.DistanceSquared(t.World, me)))
            {
                var ui = ToUi(t.World);
                if (vp.Contains((int)ui.X, (int)ui.Y))
                {
                    if (drawn++ > 80) continue;
                    var c = ColorOf(t.Kind);
                    Theme.Round(b, new Rectangle((int)ui.X - 5, (int)ui.Y - 5, 10, 10), 5, c);
                    Theme.Ring(b, new Rectangle((int)ui.X - 6, (int)ui.Y - 6, 12, 12), 6, p.Base * 0.8f);
                    if (Cfg.RadarLabels)
                    {
                        float w = font.Measure(t.Label) + 12;
                        var r = new Rectangle((int)(ui.X - w / 2), (int)ui.Y - 12 - font.LineHeight - 6, (int)w, font.LineHeight + 4);
                        Theme.Round(b, r, 4, p.Base * op);
                        font.Draw(b, t.Label, new Vector2(r.X + 6, r.Y + 2), c);
                    }
                }
                else if (Cfg.RadarOffscreen && offscreen.Count < 8)
                    offscreen.Add((t, Vector2.Distance(t.World, me) / 64f));
            }

            // fuera de la vista: etiqueta pegada al borde en la dirección del objetivo
            var inner = new Rectangle(vp.X + 16, vp.Y + 16, vp.Width - 32, vp.Height - 32);
            foreach (var (t, dist) in offscreen)
            {
                var dir = ToUi(t.World) - meUi;
                if (dir.LengthSquared() < 1) continue;
                dir.Normalize();
                float sx = dir.X != 0 ? (dir.X > 0 ? inner.Right - meUi.X : inner.Left - meUi.X) / dir.X : float.MaxValue;
                float sy = dir.Y != 0 ? (dir.Y > 0 ? inner.Bottom - meUi.Y : inner.Top - meUi.Y) / dir.Y : float.MaxValue;
                var edge = meUi + dir * Math.Max(0, Math.Min(sx, sy));
                string arrow = Math.Abs(dir.X) > Math.Abs(dir.Y) ? (dir.X > 0 ? "→" : "←") : (dir.Y > 0 ? "↓" : "↑");
                string text = $"{arrow} {t.Label} {dist:0}";
                float w = font.Measure(text) + 14;
                int h = font.LineHeight + 6;
                int x = (int)Math.Clamp(edge.X - w / 2, inner.Left, inner.Right - w);
                int y = (int)Math.Clamp(edge.Y - h / 2f, inner.Top, inner.Bottom - h);
                var r = new Rectangle(x, y, (int)w, h);
                var c = ColorOf(t.Kind);
                Theme.Round(b, r, 5, p.Base * op);
                Theme.Ring(b, r, 5, c * 0.6f);
                font.Draw(b, text, new Vector2(r.X + 7, r.Y + 3), c);
            }
        }
    }
}
