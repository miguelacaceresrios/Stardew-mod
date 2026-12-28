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

        public int ButtonH => F.LineHeight + (Theme.Stardew ? 22 : 12);

        /// ¿Se muestran las descripciones debajo de cada opción? En el estilo stardew, solo si se activa.
        public static bool Hints => !Theme.Stardew || ModEntry.Cfg.ShowHints;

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
            if (Theme.Stardew)
            {
                StardewValley.Menus.IClickableMenu.drawHoverText(B, Game1.parseText(Tooltip, Game1.smallFont, 420), Game1.smallFont);
                return;
            }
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
        public void Title(string icon, string title, string subtitle, string item = null)
        {
            var tf = Theme.TitleFont ?? Theme.Bold;
            var r = Next(Math.Max(tf.LineHeight + 6, Theme.Stardew && item != null ? 40 : 0));
            float x = r.X + 4;
            if (Theme.Stardew && item != null)
            {
                Theme.ItemIcon(B, item, new Rectangle(r.X + 2, r.Y + (r.Height - 32) / 2, 32, 32));
                x += 44;
                Text(title, x, r.Y + (r.Height - tf.LineHeight) / 2f, P.Text, tf);
                title = null;
            }
            else if (!string.IsNullOrEmpty(icon) && Theme.HasGlyph(icon))
            {
                Text(icon, x, r.Y + 2, P.Accent, Theme.Bold);
                x += Theme.Bold.Measure(icon) + 8;
            }
            if (title != null) Text(title, x, r.Y + 2, P.Text, Theme.Bold);
            if (!string.IsNullOrEmpty(subtitle) && Hints)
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
            Y += Theme.Stardew ? 16 : 10;
            var r = Next(S.LineHeight + 4);
            string up = Theme.Stardew ? t : t.ToUpperInvariant();
            TextIn(new Rectangle(r.X, r.Y, r.Width, r.Height), up, P.Accent, S, -1, 4);
            float tw = S.Measure(up) + 14;
            if (tw < r.Width - 8) Theme.Rect(B, new Rectangle(r.X + (int)tw, r.Center.Y, r.Width - (int)tw - 4, Theme.Stardew ? 2 : 1), P.Overlay * (Theme.Stardew ? 0.6f : 0.45f));
        }

        public void Note(string t, Color? c = null)
        {
            var r = Next(S.LineHeight + 2);
            TextFit(t, r.X + 8, r.Y + 1, r.Width - 16, c ?? Theme.Sub, S);
        }

        /// Texto explicativo: solo se muestra si están activadas las descripciones.
        public void Hint(string t)
        {
            if (Hints) Note(t);
        }

        public void Divider()
        {
            var r = Next(5);
            Theme.Rect(B, new Rectangle(r.X + 6, r.Y + 2, r.Width - 12, 1), P.Overlay * 0.6f);
        }

        // ---------------- controles ----------------
        public bool Switch(string label, bool v, string hint = null) => SwitchPin(label, v, hint, null, out _);

        /// Interruptor con estrella para fijarlo en "inicio". <paramref name="pinned"/> null = sin estrella.
        public bool SwitchPin(string label, bool v, string hint, bool? pinned, out bool pinClicked)
        {
            pinClicked = false;
            string tip = null;
            if (!Hints && hint != null) { tip = hint; hint = null; }
            int baseH = F.LineHeight + (Theme.Stardew ? 18 : 12);
            int h = hint == null ? baseH : F.LineHeight + S.LineHeight + 14;
            var r = Next(h);
            bool hover = Hover(r);
            if (hover && tip != null) Tooltip = tip;
            if (hover) Theme.Round(B, r, 6, P.Surface * 0.55f);
            float tw = r.Width - (pinned.HasValue ? 92 : 64);
            if (pinned.HasValue)
            {
                var star = new Rectangle(r.Right - (Theme.Stardew ? 74 : 72), r.Y + (h - 22) / 2, 22, 22);
                bool sh = Hover(star);
                if (pinned.Value || hover)
                    Theme.Star(B, new Rectangle(star.X + 2, star.Y + 2, 18, 18), pinned.Value ? P.Yellow : sh ? P.Accent : P.Overlay * 0.8f);
                if (sh) Tooltip = pinned.Value ? "quitar de inicio" : "fijar en inicio";
                if (Click(star)) { pinClicked = true; Game1.playSound("smallSelect"); }
            }
            TextFit(label, r.X + 10, r.Y + (hint == null ? (h - F.LineHeight) / 2f : 6), tw, v || Theme.Stardew ? P.Text : Color.Lerp(P.Text, P.Sub, 0.25f));
            if (hint != null) TextFit(hint, r.X + 10, r.Y + 8 + F.LineHeight, tw, Theme.Sub, S);
            if (Theme.Stardew)
            {
                int cs = 36;
                Theme.Sprite(B, v ? Theme.SrcCheckOn : Theme.SrcCheckOff, new Rectangle(r.Right - cs - 12, r.Y + (h - cs) / 2, cs, cs), Enabled ? Color.White : Color.White * 0.45f);
            }
            else
            {
                var track = new Rectangle(r.Right - 46, r.Y + (h - 18) / 2, 34, 18);
                Theme.Round(B, track, 9, Dim(v ? P.Accent : P.Overlay));
                Theme.Round(B, new Rectangle(v ? track.Right - 16 : track.X + 2, track.Y + 2, 14, 14), 7, Dim(v ? P.Base : P.Text));
            }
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
            var r = Next(Theme.Stardew ? 26 : 16);
            var track = Theme.Stardew ? new Rectangle(r.X + 24, r.Y + 11, r.Width - 48, 4) : new Rectangle(r.X + 12, r.Y + 7, r.Width - 24, 3);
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
            if (Theme.Stardew)
            {
                Color tint = Enabled ? Color.White : Color.White * 0.45f;
                Theme.Box(B, new Rectangle(track.X - 12, r.Y + 1, track.Width + 24, 24), Theme.SrcSliderBar, 4f, tint);
                int hx = track.X + (int)(track.Width * tt) - 20;
                Theme.Sprite(B, Theme.SrcSliderHandle, new Rectangle(hx, r.Y + 1, 40, 24), tint);
                return v;
            }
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
            if (Theme.Stardew)
            {
                Color tint = on ? new Color(255, 190, 110) : held ? new Color(215, 190, 160) : hover ? new Color(255, 244, 222) : Color.White;
                Theme.Box(B, r, Theme.SrcButton, 4f, Enabled ? tint : tint * 0.5f);
                TextIn(new Rectangle(r.X, r.Y + (held ? 2 : 0), r.Width, r.Height), text, on ? P.Accent : color ?? P.Text, F, 0, 14);
            }
            else
            {
                Color bg = on ? P.Surface : held ? P.Accent : hover ? P.Overlay : P.Surface * 0.9f;
                Theme.Round(B, r, 6, Dim(bg));
                if (on) Theme.Ring(B, r, 6, Dim(P.Accent * 0.8f));
                TextIn(r, text, held ? P.Base : on ? P.Accent : color ?? P.Text, F, 0, 8);
            }
            if (hover && tooltip != null) Tooltip = tooltip;
            if (Click(r)) { Game1.playSound("smallSelect"); return true; }
            return false;
        }

        /// Botón que pide un segundo clic para confirmar (para acciones que no se pueden deshacer).
        public bool ConfirmButton(Rectangle r, string text, string id, string confirmText = "¿seguro? clic otra vez", string tooltip = null)
        {
            bool armed = _armedId == id;
            bool hover = Hover(r);
            if (Theme.Stardew)
            {
                Color tint = armed ? new Color(255, 120, 100) : hover ? new Color(255, 244, 222) : Color.White;
                Theme.Box(B, r, Theme.SrcButton, 4f, Enabled ? tint : tint * 0.5f);
                TextIn(r, armed ? confirmText : text, armed ? P.Red : P.Text, F, 0, 14);
            }
            else
            {
                Color bg = armed ? P.Red * 0.85f : hover ? P.Overlay : P.Surface * 0.9f;
                Theme.Round(B, r, 6, Dim(bg));
                if (armed) Theme.Ring(B, r, 6, P.Red);
                TextIn(r, armed ? confirmText : text, armed ? P.Base : P.Text, F, 0, 8);
            }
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
            int pad = Theme.Stardew ? 40 : 28;
            float widest = 0;
            foreach (var l in labels) widest = Math.Max(widest, F.Measure(l) + pad);
            int perRow = Math.Clamp((int)((W + 6) / (widest + 6)), 1, labels.Length);
            int rows = (labels.Length + perRow - 1) / perRow;
            perRow = (labels.Length + rows - 1) / rows;   // reparte parejo entre filas
            int hit = -1;
            for (int row = 0; row < rows; row++)
            {
                int start = row * perRow, n = Math.Min(perRow, labels.Length - start);
                var parts = Split(Next(ButtonH), perRow);
                for (int i = 0; i < n; i++)
                    if (Button(parts[i], labels[start + i])) hit = start + i;
            }
            return hit;
        }

        /// Opciones tipo "pestaña" que se reparten en varias líneas si no caben.
        public int Chips(string[] opts, int sel)
        {
            int h = F.LineHeight + (Theme.Stardew ? 16 : 10), x = X, y = Y, gap = 6;
            for (int i = 0; i < opts.Length; i++)
            {
                int w = (int)F.Measure(opts[i]) + (Theme.Stardew ? 32 : 24);
                if (x + w > X + W && x > X) { x = X; y += h + gap; }
                if (Button(new Rectangle(x, y, w, h), opts[i], i == sel)) sel = i;
                x += w + gap;
            }
            Y = y + h + Gap + 2;
            return sel;
        }

        public void Kv(string k, string v, Color? vc = null)
        {
            var r = Next(F.LineHeight + (Theme.Stardew ? 10 : 4));
            int kw = Math.Min(Theme.Stardew ? 230 : 190, r.Width / 2);
            float ty = r.Y + (r.Height - F.LineHeight) / 2f;
            TextFit(k, r.X + 10, ty, kw - 14, Theme.Sub, S);
            TextFit(v, r.X + kw, ty, r.Width - kw - 8, vc ?? P.Text);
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
            if (Theme.Stardew)
                Theme.Box(B, r, Theme.SrcDialog, 2f, focus ? new Color(255, 236, 200) : Hover(r) ? new Color(255, 246, 230) : Color.White);
            else
            {
                Theme.Round(B, r, 6, Dim(P.Surface * 0.95f));
                if (focus) Theme.Ring(B, r, 6, P.Accent);
                else if (Hover(r)) Theme.Ring(B, r, 6, P.Overlay);
            }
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
