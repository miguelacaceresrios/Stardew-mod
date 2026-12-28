using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewMenu.Ui;
using StardewValley;

namespace StardewMenu
{
    /// Módulos activos (arriba a la izquierda), estado de auto-pesca / despejar (abajo a la izquierda)
    /// y aviso de la última acción (abajo al centro).
    internal static class Hud
    {
        private static ModConfig Cfg => ModEntry.Cfg;

        public static readonly (string name, Func<bool> on)[] Modules =
        {
            ("modo dios", () => Cfg.GodMode), ("energía infinita", () => Cfg.InfiniteStamina && !Cfg.GodMode),
            ("velocidad", () => Cfg.Speed > 0.05f), ("noclip", () => Cfg.Noclip), ("imán", () => Cfg.MagnetRadius > 0.5f),
            ("auto-pesca", () => Cfg.AutoFish), ("picada instantánea", () => Cfg.InstantBite),
            ("captura instantánea", () => Cfg.InstantCatch), ("pesca perfecta", () => Cfg.AlwaysPerfect),
            ("cofre asegurado", () => Cfg.AlwaysTreasure), ("regadera infinita", () => Cfg.InfiniteWater),
            ("herramientas en área", () => Cfg.ToolArea > 0.5f), ("riego automático", () => Cfg.AutoWater),
            ("cosecha automática", () => Cfg.AutoHarvest), ("máquinas instantáneas", () => Cfg.InstantMachines),
            ("escalera al entrar", () => Cfg.AutoLadder), ("one-hit", () => Cfg.OneHitKill), ("kill aura", () => Cfg.KillAura),
            ("reloj congelado", () => Cfg.FreezeTime), ("reloj ×", () => !Cfg.FreezeTime && Math.Abs(Cfg.TimeSpeed - 1f) > 0.01f),
            ("suerte máxima", () => Cfg.MaxLuck), ("casino amañado", () => Cfg.CasinoWin), ("vidas infinitas", () => Cfg.ArcadeLives), ("radar", () => Cfg.Radar),
        };

        public static void Draw(SpriteBatch b)
        {
            if (!Context.IsWorldReady || Game1.activeClickableMenu is MenuWindow) return;
            Theme.Ensure();
            var p = Theme.P;
            float op = Math.Min(Theme.Op, 0.85f);

            if (Cfg.ShowHud && Game.Allowed && !Game1.eventUp)
            {
                var names = Modules.Where(m => m.on()).Select(m => m.name == "reloj ×" ? $"reloj ×{Cfg.TimeSpeed:0.##}" : m.name).ToList();
                if (Cfg.HudCompact) DrawCompact(b, names, p, op);
                else DrawList(b, names, p, op);
            }

            // abajo a la izquierda: tareas en curso
            int by = Game1.uiViewport.Height - 14;
            if (Cfg.AutoFish && Game.Allowed)
                by = Pill(b, by, ("● ", p.Accent), ("auto-pesca  ", p.Text), (AutoFish.Describe(), Theme.Sub), ($"  {AutoFish.Caught} peces", p.Green));
            if (Clearer.Running)
                by = Pill(b, by, ("● ", p.Yellow), ("despejando…", p.Text));

            if (ModEntry.StatusVisible)
            {
                string s = ModEntry.StatusText;
                var f = Theme.Font;
                float w = f.Measure(s) + 32;
                var vp = Game1.uiViewport;
                var r = new Rectangle((int)((vp.Width - w) / 2), vp.Height - 150, (int)w, f.LineHeight + 12);
                if (Theme.Stardew)
                {
                    var rs = new Rectangle(r.X - 8, r.Y - 8, r.Width + 16, r.Height + 16);
                    Theme.Box(b, rs, Theme.SrcDialog, 3f, Color.White, true);
                    f.Draw(b, s, new Vector2(r.X + 16, r.Y + 6), p.Text);
                    return;
                }
                Theme.Round(b, new Rectangle(r.X + 2, r.Y + 3, r.Width, r.Height), 7, Color.Black * 0.25f);
                Theme.Round(b, r, 7, p.Base * op);
                Theme.Ring(b, r, 7, p.Accent * 0.45f);
                f.Draw(b, s, new Vector2(r.X + 16, r.Y + 6), p.Text);
            }
        }

        private static void DrawList(SpriteBatch b, System.Collections.Generic.List<string> names, Theme.Palette p, float op)
        {
            var font = Theme.Bold;
            if (Theme.Stardew)
            {
                if (names.Count == 0) return;
                int lh = font.LineHeight + 6;
                float widest = names.Max(n => font.Measure(n));
                var box = new Rectangle(12, 12, (int)widest + 40, names.Count * lh + 30);
                Theme.Box(b, box, Theme.SrcDialog, 2f, Color.White);
                for (int i = 0; i < names.Count; i++)
                    font.Draw(b, names[i], new Vector2(box.X + 20, box.Y + 15 + i * lh), p.Text);
                return;
            }
            int y = 12, h = font.LineHeight + 6;
            foreach (var (name, w) in names.Select(n => (n, w: font.Measure(n) + 22)).OrderByDescending(x => x.w))
            {
                if (Theme.Stardew)
                {
                    var rs = new Rectangle(12, y, (int)w + 16, h + 14);
                    Theme.Box(b, rs, Theme.SrcDialog, 2f, Color.White);
                    font.Draw(b, name, new Vector2(rs.X + 16, rs.Y + 10), p.Text);
                    y += rs.Height;
                    continue;
                }
                var r = new Rectangle(12, y, (int)w, h);
                Theme.Round(b, r, 5, p.Base * op);
                Theme.Rect(b, new Rectangle(r.X + 4, r.Y + 5, 2, r.Height - 10), p.Accent);
                font.Draw(b, name, new Vector2(r.X + 12, r.Y + 3), p.Text);
                y += h + 2;
            }
        }

        private static void DrawCompact(SpriteBatch b, System.Collections.Generic.List<string> names, Theme.Palette p, float op)
        {
            if (names.Count == 0) return;
            var f = Theme.Small;
            float maxW = Math.Min(560, Game1.uiViewport.Width * 0.45f);
            int x = 20, y = 12, lh = f.LineHeight + 4, lines = 1;
            float lineW = 0, widest = 0;
            foreach (var n in names)
            {
                float w = f.Measure(n) + 14;
                if (lineW + w > maxW && lineW > 0) { lines++; widest = Math.Max(widest, lineW); lineW = 0; }
                lineW += w;
            }
            widest = Math.Max(widest, lineW);
            var bg = new Rectangle(12, y, (int)widest + 16, lines * lh + 8);
            if (Theme.Stardew)
            {
                bg = new Rectangle(12, y, (int)widest + 28, lines * lh + 22);
                Theme.Box(b, bg, Theme.SrcDialog, 2f, Color.White);
                x = 24; y += 6;
            }
            else
            {
                Theme.Round(b, bg, 6, p.Base * op);
                Theme.Rect(b, new Rectangle(bg.X + 4, bg.Y + 6, 2, bg.Height - 12), p.Accent);
            }
            float cx = x;
            int cy = y + 5;
            foreach (var n in names)
            {
                float w = f.Measure(n) + 14;
                if (cx - x + w > maxW && cx > x) { cx = x; cy += lh; }
                f.Draw(b, n, new Vector2(cx, cy), p.Text);
                if (n != names.Last()) f.Draw(b, "·", new Vector2(cx + w - 10, cy), p.Accent);
                cx += w;
            }
        }

        private static int Pill(SpriteBatch b, int bottom, params (string t, Color c)[] parts)
        {
            var f = Theme.Font;
            var p = Theme.P;
            float w = Gui.SpansWidth(f, parts) + 28;
            int h = f.LineHeight + 12;
            var r = new Rectangle(12, bottom - h, (int)w, h);
            if (Theme.Stardew)
            {
                r = new Rectangle(12, bottom - h - 12, (int)w + 8, h + 12);
                Theme.Box(b, r, Theme.SrcDialog, 2f, Color.White);
                float sx = r.X + 18;
                foreach (var (t, c) in parts) { f.Draw(b, t, new Vector2(sx, r.Y + 12), c); sx += f.Measure(t); }
                return r.Y - 4;
            }
            Theme.Round(b, r, 7, p.Base * Math.Min(Theme.Op, 0.85f));
            float x = r.X + 14;
            foreach (var (t, c) in parts) { f.Draw(b, t, new Vector2(x, r.Y + 6), c); x += f.Measure(t); }
            return r.Y - 6;
        }
    }
}
