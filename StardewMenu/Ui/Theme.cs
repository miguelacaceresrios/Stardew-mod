using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewMenu.Ui
{
    /// Estética "rice": paneles translúcidos, bordes finos, esquinas redondeadas, tipografía mono,
    /// un color de acento. Las texturas son blancas y se tiñen al dibujar.
    internal static class Theme
    {
        public sealed class Palette
        {
            public string Name;
            public Color Base, Mantle, Surface, Overlay, Text, Sub, Accent, Green, Red, Yellow, Blue;
        }

        private static Color Hex(string h)
        {
            uint v = uint.Parse(h.TrimStart('#'), NumberStyles.HexNumber);
            return new Color((int)(v >> 16) & 255, (int)(v >> 8) & 255, (int)v & 255);
        }

        public static readonly Palette[] Palettes =
        {
            new Palette { Name = "mocha",  Base = Hex("#1e1e2e"), Mantle = Hex("#181825"), Surface = Hex("#313244"), Overlay = Hex("#45475a"), Text = Hex("#cdd6f4"), Sub = Hex("#7f849c"), Accent = Hex("#cba6f7"), Green = Hex("#a6e3a1"), Red = Hex("#f38ba8"), Yellow = Hex("#f9e2af"), Blue = Hex("#89dceb") },
            new Palette { Name = "tokyo",  Base = Hex("#1a1b26"), Mantle = Hex("#16161e"), Surface = Hex("#292e42"), Overlay = Hex("#3b4261"), Text = Hex("#c0caf5"), Sub = Hex("#737aa2"), Accent = Hex("#7aa2f7"), Green = Hex("#9ece6a"), Red = Hex("#f7768e"), Yellow = Hex("#e0af68"), Blue = Hex("#7dcfff") },
            new Palette { Name = "nord",   Base = Hex("#2e3440"), Mantle = Hex("#272c36"), Surface = Hex("#3b4252"), Overlay = Hex("#4c566a"), Text = Hex("#eceff4"), Sub = Hex("#8a93a6"), Accent = Hex("#88c0d0"), Green = Hex("#a3be8c"), Red = Hex("#bf616a"), Yellow = Hex("#ebcb8b"), Blue = Hex("#81a1c1") },
            new Palette { Name = "gruvbox",Base = Hex("#282828"), Mantle = Hex("#1d2021"), Surface = Hex("#3c3836"), Overlay = Hex("#504945"), Text = Hex("#ebdbb2"), Sub = Hex("#928374"), Accent = Hex("#fe8019"), Green = Hex("#b8bb26"), Red = Hex("#fb4934"), Yellow = Hex("#fabd2f"), Blue = Hex("#83a598") },
            new Palette { Name = "rose",   Base = Hex("#191724"), Mantle = Hex("#13111c"), Surface = Hex("#26233a"), Overlay = Hex("#393552"), Text = Hex("#e0def4"), Sub = Hex("#6e6a86"), Accent = Hex("#ebbcba"), Green = Hex("#9ccfd8"), Red = Hex("#eb6f92"), Yellow = Hex("#f6c177"), Blue = Hex("#c4a7e7") },
            new Palette { Name = "pradera",Base = Hex("#2b2218"), Mantle = Hex("#231b13"), Surface = Hex("#3d3224"), Overlay = Hex("#54452f"), Text = Hex("#f2e5c9"), Sub = Hex("#a8977a"), Accent = Hex("#8fce5a"), Green = Hex("#a6d96a"), Red = Hex("#e8705a"), Yellow = Hex("#f4c95d"), Blue = Hex("#7cc3d6") },
        };

        private static ModConfig Cfg => ModEntry.Cfg;
        public static Palette P => Palettes[Math.Clamp(Cfg.Theme, 0, Palettes.Length - 1)];
        public static float Op => Math.Clamp(Cfg.Opacity, 0.35f, 1f);
        public static Color Sub => Color.Lerp(P.Sub, P.Text, 0.4f);

        public static Texture2D Pixel;
        private static readonly Dictionary<int, Texture2D> RoundTex = new Dictionary<int, Texture2D>();
        private static readonly Dictionary<int, Texture2D> RingTex = new Dictionary<int, Texture2D>();

        public static UiFont Font, Small, Bold;
        private static string _fontKey;

        // ---------------- fuentes ----------------
        private static string[] _fontNames;
        public static string[] FontNames
        {
            get
            {
                if (_fontNames != null) return _fontNames;
                string[] wanted = { "JetBrainsMono Nerd Font", "JetBrains Mono", "Cascadia Mono", "Cascadia Code", "Fira Code", "Consolas", "Segoe UI", "Lucida Console" };
                var installed = SkiaFont.Installed();
                _fontNames = new[] { "juego" }.Concat(wanted.Where(installed.Contains)).ToArray();
                return _fontNames;
            }
        }

        public static string CurrentFontName
        {
            get
            {
                var names = FontNames;
                if (!string.IsNullOrEmpty(Cfg.FontName) && names.Contains(Cfg.FontName)) return Cfg.FontName;
                return names.Length > 1 ? names[1] : "juego";
            }
        }

        public static void Ensure()
        {
            if (Pixel == null || Pixel.IsDisposed)
            {
                Pixel = new Texture2D(Game1.graphics.GraphicsDevice, 1, 1);
                Pixel.SetData(new[] { Color.White });
                RoundTex.Clear();
                RingTex.Clear();
            }

            int size = (int)Math.Round(Math.Clamp(Cfg.FontSize, 11f, 22f));
            string name = CurrentFontName;
            string key = $"{name}|{size}|{Cfg.BoldText}";
            if (key == _fontKey && Font != null) return;
            _fontKey = key;
            Font?.Dispose(); Small?.Dispose(); Bold?.Dispose();
            Font = Small = Bold = null;
            if (name != "juego")
            {
                Font = SkiaFont.TryCreate(name, size, Cfg.BoldText);
                Small = SkiaFont.TryCreate(name, size - 2, Cfg.BoldText);
                Bold = SkiaFont.TryCreate(name, size, true);
            }
            if (Font == null || Small == null || Bold == null)
            {
                Font = new GameFont(size);
                Small = new GameFont(size - 2);
                Bold = new GameFont(size);
            }
        }

        // ---------------- texturas ----------------
        /// Textura blanca de (2r+2)² con esquinas redondeadas (antialias simple). ring = solo el borde de 1 px.
        private static Texture2D Make(int r, bool ring)
        {
            int s = 2 * r + 2;
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = Math.Clamp(x + 0.5f, r, s - r), cy = Math.Clamp(y + 0.5f, r, s - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Math.Clamp(r - d + 0.5f, 0f, 1f);
                if (ring) a -= Math.Clamp(r - 1 - d + 0.5f, 0f, 1f);
                px[y * s + x] = Color.White * Math.Clamp(a, 0f, 1f);
            }
            var t = new Texture2D(Game1.graphics.GraphicsDevice, s, s);
            t.SetData(px);
            return t;
        }

        private static Texture2D Get(Dictionary<int, Texture2D> cache, int r, bool ring)
        {
            r = Math.Max(1, r);
            if (!cache.TryGetValue(r, out var t) || t.IsDisposed) cache[r] = t = Make(r, ring);
            return t;
        }

        /// True si la fuente actual puede dibujar todos los caracteres (para iconos opcionales).
        public static bool HasGlyph(string s) => Bold is SkiaFont sf && s.All(sf.Has);

        public static void Rect(SpriteBatch b, Rectangle r, Color c) => b.Draw(Pixel, r, c);

        public static void Round(SpriteBatch b, Rectangle r, int radius, Color c) => Nine(b, Get(RoundTex, radius, false), r, Math.Max(1, radius), c);
        public static void Ring(SpriteBatch b, Rectangle r, int radius, Color c) => Nine(b, Get(RingTex, radius, true), r, Math.Max(1, radius), c);

        private static void Nine(SpriteBatch b, Texture2D t, Rectangle r, int c, Color col)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            int s = t.Width, m = s - 2 * c;
            int k = Math.Min(c, Math.Min(r.Width / 2, r.Height / 2));
            int[] dx = { r.X, r.X + k, r.Right - k }, dw = { k, r.Width - 2 * k, k };
            int[] dy = { r.Y, r.Y + k, r.Bottom - k }, dh = { k, r.Height - 2 * k, k };
            int[] sx = { 0, c, s - c }, sw = { c, m, c };
            for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                if (dw[j] <= 0 || dh[i] <= 0) continue;
                b.Draw(t, new Rectangle(dx[j], dy[i], dw[j], dh[i]), new Rectangle(sx[j], sx[i], sw[j], sw[i]), col);
            }
        }
    }
}
