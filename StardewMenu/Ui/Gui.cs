using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace StardewMenu.Ui
{
    /// GUI en modo inmediato sobre SpriteBatch (al estilo de IMGUI): cada frame se recorre el layout,
    /// se dibuja y se responde al ratón en el mismo paso.
    internal sealed class Gui
    {
        public SpriteBatch B;
        public Point M;
        public bool Down, Pressed, Released;
        public string Active;            // control que se está arrastrando
        public bool Enabled = true;
        public Rectangle Clip;           // zona donde se aceptan clics
        public int X, W, Y, Gap = 4;
        public string Tooltip;           // se dibuja al final del frame, encima de todo

        private bool _wasDown;
        private string _armedId;         // botón de confirmación esperando el segundo clic
        private DateTime _armedAt;

        private static Theme.Palette P => Theme.P;
        private static UiFont F => Theme.Font;
        private static UiFont S => Theme.Small;

        public void Poll()
        {
            M = new Point(Game1.getMouseX(true), Game1.getMouseY(true));
            Down = Game1.input.GetMouseState().LeftButton == ButtonState.Pressed && Game1.game1.IsActive;
            Pressed = Down && !_wasDown;
            Released = !Down && _wasDown;
            _wasDown = Down;
            if (!Down && Released) Active = null;
            Tooltip = null;
            if (_armedId != null && (DateTime.UtcNow - _armedAt).TotalSeconds > 3) _armedId = null;
        }

        public Color Dim(Color c) => Enabled ? c : c * 0.4f;
        public bool Hover(Rectangle r) => Enabled && Clip.Contains(M) && r.Contains(M) && Active == null;
        public bool HoverAny(Rectangle r) => Clip.Contains(M) && r.Contains(M) && Active == null;
        public bool Click(Rectangle r)
        {
            if (!Pressed || !Hover(r)) return false;
            Pressed = false;
            return true;
        }

        public Rectangle Next(int h)
        {
            var r = new Rectangle(X, Y, W, h);
            Y += h + Gap;
            return r;
        }

        public static Rectangle[] Split(Rectangle r, int n, int gap = 6)
        {
            var res = new Rectangle[n];
            int w = (r.Width - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++) res[i] = new Rectangle(r.X + i * (w + gap), r.Y, i == n - 1 ? r.Right - (r.X + i * (w + gap)) : w, r.Height);
            return res;
        }

        public int ButtonH => F.LineHeight + 12;

        // ---------------- texto ----------------
        public void Text(string s, float x, float y, Color c, UiFont f = null) => (f ?? F).Draw(B, s, new Vector2(x, y), Dim(c));

        /// Recorta el texto con "…" para que quepa en <paramref name="maxW"/>.
        public static string Fit(string s, UiFont f, float maxW)
        {
            if (string.IsNullOrEmpty(s) || f.Measure(s) <= maxW) return s;
            const string dots = "…";
            float dw = f.Measure(dots);
            int lo = 0, hi = s.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (f.Measure(s.Substring(0, mid)) + dw <= maxW) lo = mid; else hi = mid - 1;
            }
            return s.Substring(0, lo).TrimEnd() + dots;
        }

        /// Texto recortado; si no cabe, al pasar el ratón se ve entero en un tooltip.
        public void TextFit(string s, float x, float y, float maxW, Color c, UiFont f = null)
        {
            f ??= F;
            string fit = Fit(s, f, maxW);
            f.Draw(B, fit, new Vector2(x, y), Dim(c));
            if (!ReferenceEquals(fit, s) && fit != s && HoverAny(new Rectangle((int)x, (int)y, (int)maxW, f.LineHeight))) Tooltip = s;
        }

        public void TextIn(Rectangle r, string s, Color c, UiFont f = null, int align = -1, int pad = 0)
        {
            f ??= F;
            string fit = Fit(s, f, r.Width - pad * 2);
            float w = f.Measure(fit);
            float x = align < 0 ? r.X + pad : align > 0 ? r.Right - pad - w : r.X + (r.Width - w) / 2f;
            f.Draw(B, fit, new Vector2(x, r.Y + (r.Height - f.LineHeight) / 2f), Dim(c));
            if (fit != s && HoverAny(r)) Tooltip = s;
        }

        /// Varios trozos de texto de distinto color en una línea. Devuelve el ancho total.
        public float Spans(float x, float y, UiFont f, params (string t, Color c)[] parts)
        {
            float x0 = x;
            foreach (var (t, c) in parts)
            {
                f.Draw(B, t, new Vector2(x, y), Dim(c));
                x += f.Measure(t);
            }
            return x - x0;
        }

        public static float SpansWidth(UiFont f, params (string t, Color c)[] parts)
        {
            float w = 0;
            foreach (var (t, _) in parts) w += f.Measure(t);
            return w;
        }

        public void DrawTooltip(Rectangle bounds)
        {
            if (string.IsNullOrEmpty(Tooltip)) return;
            var f = S;
            float maxW = Math.Min(460, bounds.Width - 40);
            var lines = Wrap(Tooltip, f, maxW);
            float w = 0;
            foreach (var l in lines) w = Math.Max(w, f.Measure(l));
            int h = lines.Length * (f.LineHeight + 2) + 12;
            int x = Math.Clamp(M.X + 16, bounds.X + 4, bounds.Right - (int)w - 24);
            int y = Math.Clamp(M.Y + 20, bounds.Y + 4, bounds.Bottom - h - 4);
            var r = new Rectangle(x, y, (int)w + 20, h);
            Theme.Round(B, new Rectangle(r.X + 2, r.Y + 3, r.Width, r.Height), 6, Color.Black * 0.3f);
            Theme.Round(B, r, 6, P.Mantle);
            Theme.Ring(B, r, 6, P.Accent * 0.5f);
            for (int i = 0; i < lines.Length; i++) f.Draw(B, lines[i], new Vector2(r.X + 10, r.Y + 6 + i * (f.LineHeight + 2)), P.Text);
        }

        private static string[] Wrap(string s, UiFont f, float maxW)
        {
            var words = s.Split(' ');
            var lines = new System.Collections.Generic.List<string>();
            string cur = "";
            foreach (var w in words)
            {
                string t = cur.Length == 0 ? w : cur + " " + w;
                if (f.Measure(t) > maxW && cur.Length > 0) { lines.Add(cur); cur = w; }
                else cur = t;
            }
            if (cur.Length > 0) lines.Add(cur);
            return lines.ToArray();
        }

        // ---------------- títulos y separadores ----------------
        public void Title(string icon, string title, string subtitle)
        {
            var r = Next(Theme.Bold.LineHeight + 4);
            float x = r.X + 4;
            if (!string.IsNullOrEmpty(icon) && Theme.HasGlyph(icon))
            {
                Text(icon, x, r.Y + 2, P.Accent, Theme.Bold);
                x += Theme.Bold.Measure(icon) + 8;
            }
            Text(title, x, r.Y + 2, P.Text, Theme.Bold);
            if (!string.IsNullOrEmpty(subtitle))
            {
                var s = Next(S.LineHeight);
                TextFit(subtitle, s.X + 4, s.Y, s.Width - 8, Theme.Sub, S);
            }
            Y += 2;
            var line = Next(2);
            Theme.Rect(B, new Rectangle(line.X + 4, line.Y, line.Width - 8, 1), P.Overlay * 0.7f);
        }

        public void Section(string t)
        {
            Y += 10;
            var r = Next(S.LineHeight + 4);
            string up = t.ToUpperInvariant();
            TextIn(new Rectangle(r.X, r.Y, r.Width, r.Height), up, P.Accent, S, -1, 4);
            float tw = S.Measure(up) + 14;
            if (tw < r.Width - 8) Theme.Rect(B, new Rectangle(r.X + (int)tw, r.Center.Y, r.Width - (int)tw - 4, 1), P.Overlay * 0.45f);
        }

        public void Note(string t, Color? c = null)
        {
            var r = Next(S.LineHeight + 2);
            TextFit(t, r.X + 8, r.Y + 1, r.Width - 16, c ?? Theme.Sub, S);
        }

        public void Divider()
        {
            var r = Next(5);
            Theme.Rect(B, new Rectangle(r.X + 6, r.Y + 2, r.Width - 12, 1), P.Overlay * 0.6f);
        }

        // ---------------- controles ----------------
        public bool Switch(string label, bool v, string hint = null)
        {
            int h = hint == null ? F.LineHeight + 12 : F.LineHeight + S.LineHeight + 14;
            var r = Next(h);
            bool hover = Hover(r);
            if (hover) Theme.Round(B, r, 6, P.Surface * 0.55f);
            float tw = r.Width - 64;
            TextFit(label, r.X + 10, r.Y + 6, tw, v ? P.Text : Color.Lerp(P.Text, P.Sub, 0.25f));
            if (hint != null) TextFit(hint, r.X + 10, r.Y + 8 + F.LineHeight, tw, Theme.Sub, S);
            var track = new Rectangle(r.Right - 46, r.Y + (h - 18) / 2, 34, 18);
            Theme.Round(B, track, 9, Dim(v ? P.Accent : P.Overlay));
            Theme.Round(B, new Rectangle(v ? track.Right - 16 : track.X + 2, track.Y + 2, 14, 14), 7, Dim(v ? P.Base : P.Text));
            if (Click(r)) { v = !v; Game1.playSound(v ? "drumkit6" : "drumkit5"); }
            return v;
        }

        public float Slider(string label, float v, float min, float max, string fmt = "0", string suffix = "")
        {
            var top = Next(S.LineHeight + 2);
            string val = v.ToString(fmt) + suffix;
            float vw = Theme.Bold.Measure(val);
            TextFit(label, top.X + 10, top.Y, top.Width - vw - 30, Theme.Sub, S);
            Text(val, top.Right - 12 - vw, top.Y - 1, P.Accent, Theme.Bold);
            var r = Next(16);
            var track = new Rectangle(r.X + 12, r.Y + 7, r.Width - 24, 3);
            string id = "slider:" + label;
            if (Enabled && Pressed && Clip.Contains(M) && new Rectangle(r.X, r.Y - 4, r.Width, r.Height + 8).Contains(M) && Active == null)
            {
                Active = id;
                Pressed = false;
            }
            if (Active == id && Down)
            {
                float t = MathHelper.Clamp((M.X - track.X) / (float)track.Width, 0f, 1f);
                v = min + (max - min) * t;
            }
            float tt = MathHelper.Clamp((v - min) / (max - min), 0f, 1f);
            Theme.Round(B, track, 1, Dim(P.Overlay));
            Theme.Round(B, new Rectangle(track.X, track.Y, Math.Max(2, (int)(track.Width * tt)), track.Height), 1, Dim(P.Accent));
            int kx = track.X + (int)(track.Width * tt);
            bool hot = Active == id || Hover(r);
            int ks = hot ? 14 : 12;
            Theme.Round(B, new Rectangle(kx - ks / 2, track.Center.Y - ks / 2, ks, ks), ks / 2, Dim(P.Accent));
            if (hot) Theme.Ring(B, new Rectangle(kx - ks / 2 - 3, track.Center.Y - ks / 2 - 3, ks + 6, ks + 6), ks / 2 + 3, P.Accent * 0.35f);
            return v;
        }

        public bool Button(Rectangle r, string text, bool on = false, Color? color = null, string tooltip = null)
        {
            bool hover = Hover(r);
            bool held = hover && Down;
            Color bg = on ? P.Surface : held ? P.Accent : hover ? P.Overlay : P.Surface * 0.9f;
            Theme.Round(B, r, 6, Dim(bg));
            if (on) Theme.Ring(B, r, 6, Dim(P.Accent * 0.8f));
            TextIn(r, text, held ? P.Base : on ? P.Accent : color ?? P.Text, F, 0, 8);
            if (hover && tooltip != null) Tooltip = tooltip;
            if (Click(r)) { Game1.playSound("smallSelect"); return true; }
            return false;
        }

        /// Botón que pide un segundo clic para confirmar (para acciones que no se pueden deshacer).
        public bool ConfirmButton(Rectangle r, string text, string id, string confirmText = "¿seguro? clic otra vez", string tooltip = null)
        {
            bool armed = _armedId == id;
            bool hover = Hover(r);
            Color bg = armed ? P.Red * 0.85f : hover ? P.Overlay : P.Surface * 0.9f;
            Theme.Round(B, r, 6, Dim(bg));
            if (armed) Theme.Ring(B, r, 6, P.Red);
            TextIn(r, armed ? confirmText : text, armed ? P.Base : P.Text, F, 0, 8);
            if (hover && tooltip != null && !armed) Tooltip = tooltip;
            if (!Click(r)) return false;
            if (armed)
            {
                _armedId = null;
                Game1.playSound("smallSelect");
                return true;
            }
            _armedId = id;
            _armedAt = DateTime.UtcNow;
            Game1.playSound("dwop");
            return false;
        }

        /// Fila de botones del mismo ancho. Devuelve el índice pulsado o -1.
        public int Buttons(params string[] labels)
        {
            var r = Next(ButtonH);
            var parts = Split(r, labels.Length);
            int hit = -1;
            for (int i = 0; i < labels.Length; i++)
                if (Button(parts[i], labels[i])) hit = i;
            return hit;
        }

        /// Opciones tipo "pestaña" que se reparten en varias líneas si no caben.
        public int Chips(string[] opts, int sel)
        {
            int h = F.LineHeight + 10, x = X, y = Y, gap = 6;
            for (int i = 0; i < opts.Length; i++)
            {
                int w = (int)F.Measure(opts[i]) + 24;
                if (x + w > X + W && x > X) { x = X; y += h + gap; }
                if (Button(new Rectangle(x, y, w, h), opts[i], i == sel)) sel = i;
                x += w + gap;
            }
            Y = y + h + Gap + 2;
            return sel;
        }

        public void Kv(string k, string v, Color? vc = null)
        {
            var r = Next(F.LineHeight + 4);
            int kw = Math.Min(190, r.Width / 2);
            TextFit(k, r.X + 10, r.Y + 3, kw - 14, Theme.Sub, S);
            TextFit(v, r.X + kw, r.Y + 2, r.Width - kw - 8, vc ?? P.Text);
        }

        public void ProgressBar(Rectangle r, float t, Color c, int thickness = 4)
        {
            var track = new Rectangle(r.X + 8, r.Y + (r.Height - thickness) / 2, r.Width - 16, thickness);
            Theme.Round(B, track, thickness / 2, Dim(P.Overlay));
            if (t > 0) Theme.Round(B, new Rectangle(track.X, track.Y, Math.Max(thickness, (int)(track.Width * Math.Clamp(t, 0f, 1f))), thickness), thickness / 2, Dim(c));
        }

        public void TextField(Rectangle r, TextInput input, string placeholder)
        {
            bool focus = input.Selected;
            Theme.Round(B, r, 6, Dim(P.Surface * 0.95f));
            if (focus) Theme.Ring(B, r, 6, P.Accent);
            else if (Hover(r)) Theme.Ring(B, r, 6, P.Overlay);
            string s = input.Text;
            bool hasClear = !string.IsNullOrEmpty(s);
            var textR = new Rectangle(r.X, r.Y, r.Width - (hasClear ? 30 : 0), r.Height);
            if (string.IsNullOrEmpty(s) && !focus) TextIn(textR, placeholder, Theme.Sub, F, -1, 12);
            else
            {
                bool caret = focus && DateTime.UtcNow.Millisecond < 530;
                TextIn(textR, s + (caret ? "|" : " "), P.Text, F, -1, 12);
            }
            if (hasClear)
            {
                var x = new Rectangle(r.Right - 28, r.Y + 4, 24, r.Height - 8);
                bool hx = Hover(x);
                TextIn(x, "×", hx ? P.Red : Theme.Sub, F, 0);
                if (Click(x)) { input.Text = ""; return; }
            }
            if (Click(r)) input.Focus();
            else if (Pressed && focus && !r.Contains(M)) input.Blur();
        }
    }

    /// Campo de texto que recibe teclado a través del despachador del juego.
    internal sealed class TextInput : IKeyboardSubscriber
    {
        public string Text = "";
        public bool Selected { get; set; }

        public void Focus()
        {
            Game1.keyboardDispatcher.Subscriber = this;
            Selected = true;
        }

        public void Blur()
        {
            if (Game1.keyboardDispatcher.Subscriber == this) Game1.keyboardDispatcher.Subscriber = null;
            Selected = false;
        }

        public void RecieveTextInput(char c) { if (!char.IsControl(c) && Text.Length < 40) Text += c; }
        public void RecieveTextInput(string t) { foreach (char c in t) RecieveTextInput(c); }
        public void RecieveCommandInput(char c)
        {
            if (c == '\b' && Text.Length > 0) Text = Text.Substring(0, Text.Length - 1);
            else if (c == '\r' || c == '\n') Blur();
        }
        public void RecieveSpecialInput(Keys key) { if (key == Keys.Escape) Blur(); }
    }
}
