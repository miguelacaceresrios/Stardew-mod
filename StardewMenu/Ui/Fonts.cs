using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;
using StardewValley;

namespace StardewMenu.Ui
{
    internal abstract class UiFont : IDisposable
    {
        public abstract int LineHeight { get; }
        public abstract float Measure(string s);
        /// Dibuja el texto con la esquina superior izquierda de la línea en <paramref name="pos"/>.
        public abstract void Draw(SpriteBatch b, string s, Vector2 pos, Color c);
        public virtual void Dispose() { }
    }

    /// Fuente del sistema rasterizada en una textura con SkiaSharp (que ya viene con el juego).
    internal sealed class SkiaFont : UiFont
    {
        private struct Glyph { public Rectangle Src; public float Adv; }

        private const string Extra = "áéíóúÁÉÍÓÚñÑüÜ¿¡°·•●○✓✗×…—–→←↑↓★☆♥♡☺⚒✿≈◆☀◎✚◐ℹ⌨⚙✦⚡";
        private readonly Dictionary<char, Glyph> _glyphs = new Dictionary<char, Glyph>();
        private readonly Texture2D _tex;
        private readonly int _line;
        private readonly Glyph _missing;

        public override int LineHeight => _line;

        public static SkiaFont TryCreate(string family, int px, bool bold)
        {
            try { return new SkiaFont(family, px, bold); }
            catch (Exception e)
            {
                ModEntry.Log?.Log($"No se pudo cargar la fuente '{family}': {e.Message}", StardewModdingAPI.LogLevel.Warn);
                return null;
            }
        }

        private SkiaFont(string family, int px, bool bold)
        {
            var style = bold ? SKFontStyle.Bold : SKFontStyle.Normal;
            var faces = new List<SKTypeface>();
            var tf = SKTypeface.FromFamilyName(family, style) ?? SKTypeface.Default;
            faces.Add(tf);
            using var paint = new SKPaint { Typeface = tf, TextSize = px, IsAntialias = true, Color = SKColors.White, SubpixelText = true };
            var m = paint.FontMetrics;
            int ascent = (int)Math.Ceiling(-m.Ascent), descent = (int)Math.Ceiling(m.Descent);
            _line = ascent + descent;
            int cellH = _line + 2;

            var chars = Enumerable.Range(32, 95).Select(i => (char)i).Concat(Extra).Distinct();
            const int W = 512;
            int x = 0, y = 0;
            var plan = new List<(char c, SKTypeface face, float adv, int x, int y, int w)>();
            foreach (char c in chars)
            {
                var face = tf;
                string s = c.ToString();
                paint.Typeface = tf;
                if (!paint.ContainsGlyphs(s))
                {
                    var fb = SKFontManager.Default.MatchCharacter(family, style, null, c);
                    if (fb == null) continue;
                    faces.Add(fb);
                    face = fb;
                    paint.Typeface = fb;
                }
                float adv = paint.MeasureText(s);
                int w = (int)Math.Ceiling(adv) + 3;
                if (x + w > W) { x = 0; y += cellH; }
                plan.Add((c, face, adv, x, y, w));
                x += w;
            }
            int h = y + cellH;

            using (var bmp = new SKBitmap(new SKImageInfo(W, h, SKColorType.Rgba8888, SKAlphaType.Premul)))
            {
                using (var canvas = new SKCanvas(bmp))
                {
                    canvas.Clear(SKColors.Transparent);
                    foreach (var p in plan)
                    {
                        paint.Typeface = p.face;
                        canvas.DrawText(p.c.ToString(), p.x + 1, p.y + 1 + ascent, paint);
                        _glyphs[p.c] = new Glyph { Src = new Rectangle(p.x, p.y, p.w, cellH), Adv = p.adv };
                    }
                }
                _tex = new Texture2D(Game1.graphics.GraphicsDevice, W, h);
                _tex.SetData(bmp.Bytes);
            }
            foreach (var f in faces.Distinct()) f.Dispose();
            _missing = _glyphs.TryGetValue('?', out var q) ? q : _glyphs.Values.First();
        }

        public bool Has(char c) => _glyphs.ContainsKey(c);

        public override float Measure(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            float w = 0;
            foreach (char c in s) w += (_glyphs.TryGetValue(c, out var g) ? g : _missing).Adv;
            return w;
        }

        public override void Draw(SpriteBatch b, string s, Vector2 pos, Color c)
        {
            if (string.IsNullOrEmpty(s)) return;
            float cx = pos.X;
            float py = (float)Math.Round(pos.Y) - 1;
            foreach (char ch in s)
            {
                var g = _glyphs.TryGetValue(ch, out var gg) ? gg : _missing;
                if (ch != ' ') b.Draw(_tex, new Vector2((float)Math.Round(cx) - 1, py), g.Src, c);
                cx += g.Adv;
            }
        }

        public override void Dispose() => _tex?.Dispose();

        /// Familias instaladas en el sistema.
        public static HashSet<string> Installed()
        {
            try { return new HashSet<string>(SKFontManager.Default.FontFamilies, StringComparer.OrdinalIgnoreCase); }
            catch { return new HashSet<string>(); }
        }
    }

    /// La fuente pixelada del propio juego, escalada.
    internal sealed class GameFont : UiFont
    {
        private readonly SpriteFont _f;
        private readonly float _scale;
        private readonly HashSet<char> _chars;

        /// La fuente a una escala fija (usa 1 para que los píxeles queden nítidos).
        public GameFont(SpriteFont font, float scale)
        {
            _f = font;
            _scale = scale;
            _chars = new HashSet<char>(_f.Characters);
        }

        public GameFont(int px)
        {
            _f = Game1.smallFont;
            _scale = px * 1.45f / _f.LineSpacing;
            _chars = new HashSet<char>(_f.Characters);
        }

        public override int LineHeight => (int)Math.Ceiling(_f.LineSpacing * _scale * 0.8f);

        private string San(string s)
        {
            if (s == null) return "";
            StringBuilder sb = null;
            for (int i = 0; i < s.Length; i++)
            {
                if (_chars.Contains(s[i])) { sb?.Append(s[i]); continue; }
                sb ??= new StringBuilder(s, 0, i, s.Length);
                string r = s[i] switch
                {
                    '●' or '•' => _chars.Contains('·') ? "·" : "-",
                    '·' => "-", '×' => "x", '✓' => "", '✗' => "x", '→' => "->", '←' => "<-", '↑' => "^", '↓' => "v",
                    '—' or '–' => "-", '…' => "...", '★' or '☆' or '✦' => "*", '♥' or '♡' => "", '∞' => "inf",
                    _ => "?",
                };
                foreach (char rc in r) sb.Append(_chars.Contains(rc) ? rc : ' ');
            }
            return sb?.ToString() ?? s;
        }

        public override float Measure(string s) => _f.MeasureString(San(s)).X * _scale;

        public override void Draw(SpriteBatch b, string s, Vector2 pos, Color c)
        {
            var p = new Vector2((float)Math.Round(pos.X), (float)Math.Round(pos.Y - LineHeight * 0.12f));
            if (Theme.Stardew && c.A > 40)
                Utility.drawTextWithShadow(b, San(s), _f, p, c, _scale, 1f, -1, -1, c.A / 255f * 0.9f);
            else
                b.DrawString(_f, San(s), p, c, 0f, Vector2.Zero, _scale, SpriteEffects.None, 1f);
        }
    }
}
