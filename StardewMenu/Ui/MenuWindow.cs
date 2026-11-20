using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace StardewMenu.Ui
{
    internal sealed class MenuWindow : IClickableMenu
    {
        private sealed class TabDef
        {
            public string Group, Name, Icon, Sub;
            public Action Draw;
            public bool AlwaysEnabled;
        }

        private const int HeaderH = 44, SideW = 156, FooterH = 30, MinW = 660, MinH = 460;

        private static ModConfig Cfg => ModEntry.Cfg;
        private static Theme.Palette P => Theme.P;

        private readonly Gui _g = new Gui();
        private readonly TabDef[] _tabs;
        private readonly float[] _scroll;
        private float _contentH;
        private int _wheel;
        private bool _dragging, _resizing, _scrollDrag;
        private Point _dragOff;
        private Rectangle _area;
        private int _listen = -1;   // índice de tecla rápida esperando una pulsación

        // spawn
        private static readonly TextInput Search = new TextInput();
        private static readonly TextInput FriendSearch = new TextInput();
        private static int _spawnTab = Spawner.DefaultTab, _quality, _amountIdx;
        private static readonly int[] Amounts = { 1, 5, 10, 20, 50, 100, 999 };

        private static readonly RasterizerState Scissor = new RasterizerState { ScissorTestEnable = true, CullMode = CullMode.None };

        public bool Typing => Search.Selected || FriendSearch.Selected;
        public bool Listening => _listen >= 0;

        public MenuWindow() : base(Cfg.WinX, Cfg.WinY, Cfg.WinW, Cfg.WinH)
        {
            _tabs = new[]
            {
                new TabDef { Group = "personaje", Name = "jugador", Icon = "☺", Sub = "vida, energía, movimiento, dinero y habilidades", Draw = TabPlayer },
                new TabDef { Group = "personaje", Name = "herramientas", Icon = "⚒", Sub = "kit cheto, despejar el terreno y modo área", Draw = TabGear },
                new TabDef { Group = "personaje", Name = "amigos", Icon = "♥", Sub = "corazones, cumpleaños, regalos favoritos y dónde está cada uno", Draw = TabFriends },
                new TabDef { Group = "granja", Name = "granja", Icon = "✿", Sub = "cultivos, máquinas, edificios, árboles y animales", Draw = TabFarm },
                new TabDef { Group = "granja", Name = "pesca", Icon = "≈", Sub = "auto-pesca y ayudas para el minijuego", Draw = TabFishing },
                new TabDef { Group = "granja", Name = "minas", Icon = "◆", Sub = "pisos, escaleras y combate", Draw = TabMines },
                new TabDef { Group = "mundo", Name = "mundo", Icon = "☀", Sub = "reloj, clima, suerte, desbloqueos y teletransporte", Draw = TabWorld },
                new TabDef { Group = "mundo", Name = "radar", Icon = "◎", Sub = "qué marcar en pantalla mientras juegas", Draw = TabRadar },
                new TabDef { Group = "mundo", Name = "spawn", Icon = "✚", Sub = "cualquier objeto del juego, directo a tu inventario", Draw = TabSpawn },
                new TabDef { Group = "progreso", Name = "logros", Icon = "★", Sub = "progreso real de cada logro y qué te falta", Draw = TabAchievements },
                new TabDef { Group = "ajustes", Name = "visual", Icon = "◐", Sub = "tema, fuente, hud y ventana", Draw = TabVisual, AlwaysEnabled = true },
                new TabDef { Group = "ajustes", Name = "info", Icon = "⌨", Sub = "teclas rápidas y datos de la partida", Draw = TabInfo, AlwaysEnabled = true },
            };
            _scroll = new float[_tabs.Length];
            ClampToScreen();
        }

        private int CurTab => Math.Clamp(Cfg.Tab, 0, _tabs.Length - 1);

        private void ClampToScreen()
        {
            int vw = Game1.uiViewport.Width, vh = Game1.uiViewport.Height;
            width = Math.Clamp(Cfg.WinW, Math.Min(MinW, vw - 8), vw - 8);
            height = Math.Clamp(Cfg.WinH, Math.Min(MinH, vh - 8), vh - 8);
            xPositionOnScreen = Math.Clamp(xPositionOnScreen, 0, Math.Max(0, vw - width));
            yPositionOnScreen = Math.Clamp(yPositionOnScreen, 0, Math.Max(0, vh - height));
        }

        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => ClampToScreen();

        // ---------------- entrada ----------------
        public override void receiveLeftClick(int x, int y, bool playSound = true) { }
        public override void receiveRightClick(int x, int y, bool playSound = true) { }
        public override void receiveScrollWheelAction(int direction) => _wheel += direction;

        public override void receiveKeyPress(Keys key)
        {
            if (_listen >= 0) { Rebind(key); return; }
            if (Typing) return;
            if (key == Keys.Escape) exitThisMenu();
            else if (key == Keys.Tab)
            {
                var ks = Keyboard.GetState();
                bool back = ks.IsKeyDown(Keys.LeftShift) || ks.IsKeyDown(Keys.RightShift);
                SelectTab((CurTab + (back ? _tabs.Length - 1 : 1)) % _tabs.Length);
            }
        }

        private void Rebind(Keys key)
        {
            var hk = ModEntry.Hotkeys[_listen];
            if (key is Keys.LeftShift or Keys.RightShift or Keys.LeftControl or Keys.RightControl or Keys.LeftAlt or Keys.RightAlt) return;
            if (key == Keys.Escape) { _listen = -1; ModEntry.SetStatus("cambio de tecla cancelado"); return; }
            if (key is Keys.Delete or Keys.Back)
            {
                hk.Set(_listen == 0 ? KeybindList.Parse("F1") : new KeybindList());
                ModEntry.SetStatus(_listen == 0 ? "el menú vuelve a F1" : $"{hk.Name}: sin tecla");
            }
            else
            {
                var ks = Keyboard.GetState();
                var parts = new List<string>();
                if (ks.IsKeyDown(Keys.LeftControl) || ks.IsKeyDown(Keys.RightControl)) parts.Add("LeftControl");
                if (ks.IsKeyDown(Keys.LeftShift) || ks.IsKeyDown(Keys.RightShift)) parts.Add("LeftShift");
                if (ks.IsKeyDown(Keys.LeftAlt) || ks.IsKeyDown(Keys.RightAlt)) parts.Add("LeftAlt");
                parts.Add(key.ToString());
                try
                {
                    hk.Set(KeybindList.Parse(string.Join(" + ", parts)));
                    ModEntry.SetStatus($"{hk.Name}: {hk.Get()}");
                }
                catch { ModEntry.SetStatus("esa tecla no se puede usar"); }
            }
            _listen = -1;
            Game1.playSound("drumkit6");
            ModEntry.SaveConfig();
        }

        public override void receiveGamePadButton(Buttons b)
        {
            if (b == Buttons.B || b == Buttons.Start) exitThisMenu();
            else if (b == Buttons.RightShoulder) SelectTab((CurTab + 1) % _tabs.Length);
            else if (b == Buttons.LeftShoulder) SelectTab((CurTab + _tabs.Length - 1) % _tabs.Length);
        }

        private void SelectTab(int i)
        {
            if (i == Cfg.Tab) return;
            Cfg.Tab = i;
            Search.Blur();
            FriendSearch.Blur();
            _listen = -1;
            Game1.playSound("shwip");
        }

        protected override void cleanupBeforeExit()
        {
            Search.Blur();
            FriendSearch.Blur();
            Cfg.WinX = xPositionOnScreen;
            Cfg.WinY = yPositionOnScreen;
            Cfg.WinW = width;
            Cfg.WinH = height;
            ModEntry.SaveConfig();
            base.cleanupBeforeExit();
        }

        public override bool shouldDrawCloseButton() => false;

        // ---------------- dibujo ----------------
        public override void draw(SpriteBatch b)
        {
            Theme.Ensure();
            var g = _g;
            g.Poll();
            g.B = b;
            var full = Game1.graphics.GraphicsDevice.Viewport.Bounds;

            b.End();
            Begin(b, full);

            HandleDragAndResize();
            var win = new Rectangle(xPositionOnScreen, yPositionOnScreen, width, height);
            g.Clip = win;
            g.Enabled = true;

            float op = Theme.Op;
            Theme.Round(b, new Rectangle(win.X + 4, win.Y + 6, win.Width, win.Height), 14, Color.Black * 0.28f * op);
            Theme.Round(b, win, 14, P.Base * op);

            DrawHeader(win);
            DrawSidebar(win);
            DrawContent(win, full);
            DrawFooter(win);
            Theme.Ring(b, win, 14, P.Accent * 0.35f);

            g.Clip = full;
            g.DrawTooltip(new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height));

            b.End();
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
            drawMouse(b);
        }

        private static void Begin(SpriteBatch b, Rectangle clip)
        {
            var dev = Game1.graphics.GraphicsDevice;
            dev.ScissorRectangle = Rectangle.Intersect(clip, dev.Viewport.Bounds);
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, Scissor);
        }

        private Rectangle Grip => new Rectangle(xPositionOnScreen + width - 18, yPositionOnScreen + height - 18, 18, 18);

        private void HandleDragAndResize()
        {
            var g = _g;
            var header = new Rectangle(xPositionOnScreen, yPositionOnScreen, width, HeaderH);
            if (g.Pressed && Grip.Contains(g.M))
            {
                _resizing = true;
                _dragOff = new Point(xPositionOnScreen + width - g.M.X, yPositionOnScreen + height - g.M.Y);
                g.Pressed = false;
            }
            else if (g.Pressed && header.Contains(g.M))
            {
                _dragging = true;
                _dragOff = new Point(g.M.X - xPositionOnScreen, g.M.Y - yPositionOnScreen);
                g.Pressed = false;
            }

            if (_resizing && g.Down)
            {
                Cfg.WinW = g.M.X + _dragOff.X - xPositionOnScreen;
                Cfg.WinH = g.M.Y + _dragOff.Y - yPositionOnScreen;
                ClampToScreen();
            }
            else _resizing = false;

            if (_dragging && g.Down)
            {
                xPositionOnScreen = g.M.X - _dragOff.X;
                yPositionOnScreen = g.M.Y - _dragOff.Y;
                ClampToScreen();
            }
            else _dragging = false;
        }

        private void DrawHeader(Rectangle win)
        {
            var g = _g;
            var top = new Rectangle(win.X, win.Y, win.Width, HeaderH);
            float y = top.Y + (HeaderH - Theme.Bold.LineHeight) / 2f;
            g.Spans(top.X + 18, y, Theme.Bold, ("● ", P.Accent), ("sdv", P.Text), (" ~ menu", Theme.Sub));

            // insignia de modo + versión
            bool ok = Game.Allowed || !Context.IsWorldReady;
            string mode = !Context.IsWorldReady ? "sin partida" : Game.Allowed ? "un jugador ✓" : "multijugador · bloqueado";
            Color mc = !Context.IsWorldReady ? Theme.Sub : ok ? P.Green : P.Red;
            string ver = $"v{ModEntry.Version}";
            float vw = Theme.Small.Measure(ver);
            g.Text(ver, top.Right - 18 - vw, top.Y + (HeaderH - Theme.Small.LineHeight) / 2f, Theme.Sub, Theme.Small);
            float mw = Theme.Small.Measure(mode) + 20;
            var badge = new Rectangle((int)(top.Right - 30 - vw - mw), top.Y + (HeaderH - Theme.Small.LineHeight - 8) / 2, (int)mw, Theme.Small.LineHeight + 8);
            Theme.Round(g.B, badge, badge.Height / 2, mc * 0.15f);
            Theme.Ring(g.B, badge, badge.Height / 2, mc * 0.5f);
            g.TextIn(badge, mode, mc, Theme.Small, 0);

            // línea de acento que se desvanece
            int ly = win.Y + HeaderH;
            Theme.Rect(g.B, new Rectangle(win.X, ly, win.Width, 1), P.Overlay * 0.6f);
            int seg = Math.Max(1, win.Width / 3 / 24);
            for (int i = 0; i < 24; i++)
                Theme.Rect(g.B, new Rectangle(win.X + 14 + i * seg, ly, seg, 1), P.Accent * (0.9f * (1f - i / 24f)));
        }

        private void DrawSidebar(Rectangle win)
        {
            var g = _g;
            var side = new Rectangle(win.X + 1, win.Y + HeaderH + 1, SideW - 1, win.Height - HeaderH - FooterH - 2);
            Theme.Rect(g.B, side, P.Mantle * (Theme.Op * 0.55f));

            int lh = Theme.Font.LineHeight, sh = Theme.Small.LineHeight;
            int footH = sh * 2 + 16;
            int avail = side.Height - 12 - footH;
            int groups = _tabs.Select(t => t.Group).Distinct().Count();
            int th = lh + 12, gh = sh + 12;
            bool labels = true;
            if (_tabs.Length * (th + 2) + groups * gh > avail)
            {
                labels = false;
                gh = 8;
                if (_tabs.Length * (th + 2) + groups * gh > avail) th = Math.Max(lh + 4, (avail - groups * gh) / _tabs.Length - 2);
            }

            int y = side.Y + 6;
            string lastGroup = null;
            for (int i = 0; i < _tabs.Length; i++)
            {
                var t = _tabs[i];
                if (t.Group != lastGroup)
                {
                    if (labels) g.Text(t.Group.ToUpperInvariant(), side.X + 14, y + gh - sh - 3, Theme.Sub * 0.8f, Theme.Small);
                    y += gh;
                    lastGroup = t.Group;
                }
                var r = new Rectangle(win.X + 8, y, SideW - 16, th);
                bool on = i == CurTab, hover = g.Hover(r);
                if (on) Theme.Round(g.B, r, 6, P.Surface * 0.9f);
                else if (hover) Theme.Round(g.B, r, 6, P.Surface * 0.5f);
                if (on) Theme.Round(g.B, new Rectangle(r.X + 3, r.Y + 7, 3, r.Height - 14), 1, P.Accent);
                float x = r.X + 14;
                Color c = on ? P.Accent : hover ? P.Text : Theme.Sub;
                if (Theme.HasGlyph(t.Icon))
                {
                    g.Text(t.Icon, x, r.Y + (r.Height - lh) / 2f, on ? P.Accent : Theme.Sub);
                    x += 22;
                }
                g.Text(t.Name, x, r.Y + (r.Height - lh) / 2f, c);
                if (g.Click(r)) SelectTab(i);
                y += th + 2;
            }

            int fy = side.Bottom - footH + 4;
            Theme.Rect(g.B, new Rectangle(side.X + 12, fy - 6, side.Width - 24, 1), P.Overlay * 0.5f);
            g.Spans(side.X + 14, fy, Theme.Small, (Cfg.ToggleMenu.ToString().ToLower(), P.Accent), (" cerrar", Theme.Sub));
            g.Spans(side.X + 14, fy + sh + 4, Theme.Small, ("tab", P.Accent), (" cambiar pestaña", Theme.Sub));
            Theme.Rect(g.B, new Rectangle(win.X + SideW, win.Y + HeaderH + 1, 1, win.Height - HeaderH - FooterH - 1), P.Overlay * 0.6f);
        }

        private void DrawFooter(Rectangle win)
        {
            var g = _g;
            var r = new Rectangle(win.X, win.Bottom - FooterH, win.Width, FooterH);
            Theme.Rect(g.B, new Rectangle(r.X, r.Y, r.Width, 1), P.Overlay * 0.6f);

            string right = "";
            if (Context.IsWorldReady)
            {
                var parts = new[] { ($"{Game1.player.Money:N0}g", P.Yellow), ($"   {Game1.getTimeOfDayString(Game1.timeOfDay)} · día {Game1.dayOfMonth} de {SeasonName()}", Theme.Sub) };
                float w = Gui.SpansWidth(Theme.Small, parts);
                g.Spans(r.Right - 26 - w, r.Y + (FooterH - Theme.Small.LineHeight) / 2f, Theme.Small, parts);
                right = "x";
                r.Width -= (int)w + 40;
            }
            bool fresh = ModEntry.StatusFresh;
            string status = fresh ? ModEntry.StatusText : "listo · arrastra la cabecera para mover y la esquina para cambiar el tamaño";
            Theme.Round(g.B, new Rectangle(r.X + 16, r.Y + FooterH / 2 - 3, 6, 6), 3, fresh ? P.Green : P.Overlay);
            g.TextIn(new Rectangle(r.X + 28, r.Y, r.Width - 28, r.Height), status, fresh ? P.Text : Theme.Sub, Theme.Small, -1, 0);
            _ = right;

            // asa para redimensionar
            var gr = Grip;
            bool hot = gr.Contains(g.M) || _resizing;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j <= i; j++)
                    Theme.Rect(g.B, new Rectangle(gr.Right - 6 - j * 4, gr.Bottom - 6 - (i - j) * 4, 2, 2), hot ? P.Accent : P.Overlay);
        }

        private static string SeasonName() => Game1.season switch
        {
            StardewValley.Season.Spring => "primavera", StardewValley.Season.Summer => "verano", StardewValley.Season.Fall => "otoño", _ => "invierno",
        };

        private void DrawContent(Rectangle win, Rectangle full)
        {
            var g = _g;
            var area = new Rectangle(win.X + SideW + 14, win.Y + HeaderH + 8, win.Width - SideW - 26, win.Height - HeaderH - FooterH - 12);
            _area = area;
            int tab = CurTab;

            // scroll: rueda y arrastre de la barra
            if (_wheel != 0 && area.Contains(g.M)) _scroll[tab] -= _wheel / 120f * 56f;
            _wheel = 0;
            float maxScroll = Math.Max(0, _contentH - area.Height + 12);
            var track = new Rectangle(area.Right - 5, area.Y + 4, 5, area.Height - 8);
            int thumbH = _contentH > area.Height ? Math.Max(28, (int)(track.Height * (area.Height / _contentH))) : track.Height;
            if (maxScroll > 0 && g.Pressed && new Rectangle(track.X - 6, track.Y, track.Width + 10, track.Height).Contains(g.M))
            {
                _scrollDrag = true;
                g.Pressed = false;
            }
            if (_scrollDrag && g.Down && maxScroll > 0)
                _scroll[tab] = (g.M.Y - track.Y - thumbH / 2f) / Math.Max(1, track.Height - thumbH) * maxScroll;
            else _scrollDrag = false;
            _scroll[tab] = Math.Clamp(_scroll[tab], 0, maxScroll);

            g.B.End();
            Begin(g.B, area);
            g.Clip = area;
            g.X = area.X;
            g.W = area.Width - 16;
            g.Y = area.Y - (int)_scroll[tab];
            int startY = g.Y;

            var def = _tabs[tab];
            g.Title(def.Icon, def.Name, def.Sub);
            g.Enabled = def.AlwaysEnabled || Game.Allowed;
            if (!g.Enabled)
            {
                g.Enabled = true;
                g.Note(Context.IsWorldReady ? "en multijugador los trucos están bloqueados (solo el anfitrión, sin nadie conectado)" : "carga una partida para usar esta pestaña", P.Red);
                g.Enabled = false;
            }
            def.Draw();
            g.Enabled = true;
            g.Y += 10;
            _contentH = g.Y - startY;

            g.B.End();
            Begin(g.B, full);
            g.Clip = win;

            if (_contentH > area.Height)
            {
                Theme.Round(g.B, track, 2, P.Surface * 0.45f);
                int ty = track.Y + (int)((track.Height - thumbH) * (_scroll[tab] / Math.Max(1, maxScroll)));
                bool hot = _scrollDrag || new Rectangle(track.X - 6, track.Y, track.Width + 10, track.Height).Contains(g.M);
                Theme.Round(g.B, new Rectangle(track.X, ty, track.Width, thumbH), 2, hot ? P.Accent : P.Overlay);
            }
        }

        private void Status(string s) => ModEntry.SetStatus(s);

        /// Ejecuta la acción en el próximo tick del juego (no durante el dibujado).
        private static void Later(Func<string> a) => ModEntry.Defer(() => ModEntry.SetStatus(a()));

        private static string Area(float r) => $"{(int)r * 2 + 1}×{(int)r * 2 + 1}";

        // =============================== pestañas ===============================
        private void TabPlayer()
        {
            var g = _g;
            g.Section("supervivencia");
            Cfg.GodMode = g.Switch("modo dios", Cfg.GodMode, "sin daño · vida y energía siempre llenas");
            Cfg.InfiniteStamina = g.Switch("energía infinita", Cfg.InfiniteStamina, "usa herramientas sin cansarte");
            if (g.Buttons("rellenar vida y energía") == 0) Status(Cheats.RestoreAll());

            g.Section("movimiento");
            Cfg.Speed = g.Slider("velocidad extra", Cfg.Speed, 0f, 10f, "0.0", Cfg.Speed < 0.05f ? "  (normal)" : "");
            Cfg.MagnetRadius = g.Slider("radio de imán extra", Cfg.MagnetRadius, 0f, 20f, "0", Cfg.MagnetRadius < 0.5f ? "  (normal)" : " casillas");
            Cfg.Noclip = g.Switch("atravesar paredes", Cfg.Noclip, "camina sobre agua, muros y objetos");

            g.Section("dinero");
            if (Context.IsWorldReady) g.Note($"tienes {Game1.player.Money:N0}g · ganado en total {Game1.player.totalMoneyEarned:N0}g");
            switch (g.Buttons("+1.000", "+10.000", "+100.000", "+1.000.000"))
            {
                case 0: Status(Cheats.AddMoney(1000)); break;
                case 1: Status(Cheats.AddMoney(10000)); break;
                case 2: Status(Cheats.AddMoney(100000)); break;
                case 3: Status(Cheats.AddMoney(1000000)); break;
            }

            g.Section("habilidades");
            if (Context.IsWorldReady)
            {
                var p = Game1.player;
                g.Note($"cultivo {p.farmingLevel.Value} · pesca {p.fishingLevel.Value} · recolección {p.foragingLevel.Value} · minería {p.miningLevel.Value} · combate {p.combatLevel.Value}");
            }
            if (g.Buttons("todas al nivel 10") == 0) Status(Cheats.MaxSkills());
        }

        private void TabGear()
        {
            var g = _g;
            g.Section("kit cheto");
            g.Note("herramientas, caña y guadaña de iridio · mochila de 36 · espada galáctica · anillo de iridio · 20 aspersores de iridio · elixires · bombas");
            var row = g.Next(g.ButtonH + 4);
            if (g.Button(row, "★  dar kit completo", color: P.Yellow)) Later(Tools.Kit);
            switch (g.Buttons("solo herramientas a iridio", "solo mochila de 36"))
            {
                case 0: Later(Tools.UpgradeTools); break;
                case 1: Later(Tools.Backpack); break;
            }

            g.Section("despejar terreno");
            g.Note("rompe lo marcado a tu alrededor durante unos segundos · lo que suelta cae al suelo");
            Cfg.ClearRadius = (float)Math.Round(g.Slider("radio", Cfg.ClearRadius, 1f, 30f, "0", $" casillas  ({Area(Cfg.ClearRadius)})"));
            Cfg.ClearStones = g.Switch("piedras", Cfg.ClearStones);
            Cfg.ClearWeeds = g.Switch("malas hierbas y ramas", Cfg.ClearWeeds);
            Cfg.ClearStumps = g.Switch("tocones, troncos y rocas grandes", Cfg.ClearStumps);
            Cfg.ClearTrees = g.Switch("árboles", Cfg.ClearTrees, "también los que plantaste · frutales y árboles con grifo no se tocan");
            Cfg.ClearGrass = g.Switch("hierba", Cfg.ClearGrass, "ojo: es la comida de los animales");
            if (Clearer.Running)
            {
                g.Note("despejando…", P.Green);
                if (g.Buttons("detener") == 0) Clearer.Stop();
            }
            else
            {
                var parts = Gui.Split(g.Next(g.ButtonH), 2);
                if (g.Button(parts[0], $"despejar {Area(Cfg.ClearRadius)} a mi alrededor", color: P.Accent))
                {
                    int r = (int)Cfg.ClearRadius;
                    Later(() => Clearer.Start(r));
                    exitThisMenu();
                }
                if (g.ConfirmButton(parts[1], "despejar todo el lugar", "clear-all", tooltip: "rompe todo lo marcado en el mapa entero, árboles incluidos si están activados"))
                {
                    Later(() => Clearer.Start(250));
                    exitThisMenu();
                }
            }

            g.Section("modo área");
            Cfg.ToolArea = (float)Math.Round(g.Slider("azada y regadera", Cfg.ToolArea, 0f, 5f, "0", Cfg.ToolArea < 0.5f ? "  (normal)" : $"  ({Area(Cfg.ToolArea)})"));
            g.Note("cada uso ara o riega un cuadrado entero");
            Cfg.InfiniteWater = g.Switch("regadera infinita", Cfg.InfiniteWater, "nunca se vacía · ideal con el modo área");
        }

        private void TabFriends()
        {
            var g = _g;
            if (!Context.IsWorldReady) return;
            var top = Gui.Split(g.Next(g.ButtonH), 2);
            g.TextField(top[0], FriendSearch, "buscar vecino…");
            if (g.Button(top[1], "amistad máxima con todos")) Status(Cheats.MaxFriendship());

            string q = FriendSearch.Text.Trim().ToLowerInvariant();
            var list = Friends.All().Where(f => q.Length == 0 || f.Name.ToLowerInvariant().Contains(q)).ToList();
            g.Note($"{list.Count} vecinos · ir = teletransporte a su lado");
            int lh = Theme.Font.LineHeight;
            int rowH = lh + Theme.Small.LineHeight + 18;
            foreach (var f in list)
            {
                var r = g.Next(rowH);
                if (r.Bottom < _area.Top || r.Top > _area.Bottom) continue;
                if (g.Hover(r)) Theme.Round(g.B, r, 6, P.Surface * 0.55f);
                int hearts = f.Points / 250, maxHearts = f.Max / 250;
                int bw = 46, bh = lh + 8;
                int btnsW = bw * 3 + 18;
                g.TextFit(f.Name.ToLower(), r.X + 10, r.Y + 7, 120, P.Text, Theme.Bold);
                float hx = r.X + 140;
                string full = new string('♥', Math.Min(hearts, maxHearts)), empty = new string('♡', Math.Max(0, maxHearts - hearts));
                if (!Theme.HasGlyph("♡")) empty = new string('♥', Math.Max(0, maxHearts - hearts));
                g.Text(full, hx, r.Y + 7, P.Red);
                g.Text(empty, hx + Theme.Font.Measure(full), r.Y + 7, P.Overlay);
                g.TextFit($"en: {f.Where}  ·  {f.Birthday}  ·  le encanta: {f.Loves}", r.X + 10, r.Y + 10 + lh, r.Width - 20, Theme.Sub, Theme.Small);
                if (g.Button(new Rectangle(r.Right - btnsW, r.Y + 5, bw, bh), "ir", color: P.Accent, tooltip: $"teletransporte junto a {f.Name.ToLower()}"))
                {
                    string key = f.Key;
                    Later(() => Friends.Go(key));
                    exitThisMenu();
                }
                if (g.Button(new Rectangle(r.Right - bw * 2 - 12, r.Y + 5, bw, bh), "+♥", tooltip: "un corazón más")) Status(Friends.Add(f.Name, 250));
                if (g.Button(new Rectangle(r.Right - bw - 6, r.Y + 5, bw, bh), "máx", tooltip: "corazones al máximo")) Status(Friends.Add(f.Name, 9999));
            }
        }

        private void TabFarm()
        {
            var g = _g;
            g.Section("cultivos");
            Cfg.AutoWater = g.Switch("riego automático", Cfg.AutoWater, "riega todos los cultivos al empezar cada día");
            Cfg.AutoHarvest = g.Switch("cosecha automática", Cfg.AutoHarvest, "cosecha y recoge lo que esté listo a tu alrededor");
            if (Cfg.AutoHarvest) Cfg.HarvestRadius = g.Slider("radio de cosecha", Cfg.HarvestRadius, 1f, 10f, "0", $" casillas  ({Area(Cfg.HarvestRadius)})");
            switch (g.Buttons("regar todo", "crecer aquí", "crecer en todas partes"))
            {
                case 0: Status(Cheats.WaterAll()); break;
                case 1: Status(Cheats.GrowAll(false)); break;
                case 2: Status(Cheats.GrowAll(true)); break;
            }

            g.Section("máquinas");
            Cfg.InstantMachines = g.Switch("máquinas instantáneas", Cfg.InstantMachines, "barriles, toneles, hornos, colmenas… terminan al momento");
            switch (g.Buttons("terminar todas ahora", "recoger todo"))
            {
                case 0: Later(() => $"{Tools.FinishMachines()} máquinas terminadas"); break;
                case 1: Later(Tools.CollectMachines); break;
            }

            g.Section("construcción");
            switch (g.Buttons("terminar edificios de robin", "recoger herramienta de clint"))
            {
                case 0: Later(Tools.FinishBuildings); break;
                case 1: Later(Tools.FinishClint); break;
            }

            g.Section("árboles");
            switch (g.Buttons("crecer árboles aquí", "llenar frutales"))
            {
                case 0: Status(Cheats.GrowTrees()); break;
                case 1: Status(Cheats.FruitTreesFull()); break;
            }

            g.Section("animales");
            switch (g.Buttons("animales felices y llenos", "llenar silos de heno"))
            {
                case 0: Status(Cheats.HappyAnimals()); break;
                case 1: Status(Cheats.FillHay()); break;
            }
        }

        private void TabFishing()
        {
            var g = _g;
            g.Section("auto-pesca");
            Cfg.AutoFish = g.Switch("auto-pesca", Cfg.AutoFish, "caña en la mano, mirando al agua · lanza, engancha, saca y repite");
            if (Cfg.AutoFish) g.Note($"estado: {AutoFish.Describe()} · {AutoFish.Caught} peces esta sesión", P.Green);

            g.Section("minijuego");
            Cfg.InstantBite = g.Switch("picada instantánea", Cfg.InstantBite, "el pez muerde en cuanto cae el anzuelo");
            Cfg.InstantCatch = g.Switch("captura instantánea", Cfg.InstantCatch, "el minijuego termina nada más empezar");
            Cfg.AlwaysPerfect = g.Switch("siempre perfecto", Cfg.AlwaysPerfect, "la barra sigue al pez sola · captura perfecta");
            Cfg.AlwaysTreasure = g.Switch("cofre asegurado", Cfg.AlwaysTreasure, "si aparece un tesoro, es tuyo");
        }

        private void TabMines()
        {
            var g = _g;
            var mine = Mines.CurrentMine;
            if (Context.IsWorldReady)
            {
                int monsters = Game1.currentLocation?.characters.OfType<StardewValley.Monsters.Monster>().Count() ?? 0;
                g.Note(mine != null ? $"estás en: {Mines.FloorName(mine.mineLevel)} · {monsters} monstruos" : $"no estás en la mina · más profundo: piso {Game1.player.deepestMineLevel}",
                    mine != null ? P.Green : Theme.Sub);
            }

            g.Section("pisos");
            Cfg.AutoLadder = g.Switch("escalera al entrar", Cfg.AutoLadder, "cada piso nuevo aparece con una escalera junto a ti");
            switch (g.Buttons("escalera aquí", "bajar 1", "bajar 5", "bajar 10"))
            {
                case 0: Later(() => Mines.SpawnLadder()); break;
                case 1: Later(() => Mines.Down(1)); exitThisMenu(); break;
                case 2: Later(() => Mines.Down(5)); exitThisMenu(); break;
                case 3: Later(() => Mines.Down(10)); exitThisMenu(); break;
            }
            Cfg.MineTarget = (float)Math.Round(g.Slider("elegir piso", Cfg.MineTarget, 1f, 320f, "0", Cfg.MineTarget > 120 ? $"  (calavera {Math.Round(Cfg.MineTarget) - 120})" : ""));
            int target = (int)Cfg.MineTarget;
            switch (g.Buttons($"ir al {Mines.FloorName(target)}", "piso 40", "piso 80", "calavera 1"))
            {
                case 0: Later(() => Mines.GoTo(target)); exitThisMenu(); break;
                case 1: Later(() => Mines.GoTo(40)); exitThisMenu(); break;
                case 2: Later(() => Mines.GoTo(80)); exitThisMenu(); break;
                case 3: Later(() => Mines.GoTo(121)); exitThisMenu(); break;
            }

            g.Section("combate");
            Cfg.OneHitKill = g.Switch("matar de un golpe", Cfg.OneHitKill, "cualquier golpe acaba con el monstruo");
            Cfg.KillAura = g.Switch("kill aura", Cfg.KillAura, "mata sola a los monstruos que se acercan");
            if (Cfg.KillAura) Cfg.KillAuraRadius = g.Slider("radio del aura", Cfg.KillAuraRadius, 1f, 15f, "0", " casillas");
            if (Cfg.KillAura || Mines.Kills > 0) g.Note($"eliminados esta sesión: {Mines.Kills}");
            switch (g.Buttons("matar a todos aquí", "romper todas las piedras"))
            {
                case 0: Later(Mines.KillAll); break;
                case 1: Later(Mines.BreakStones); break;
            }
        }

        private void TabWorld()
        {
            var g = _g;
            g.Section("reloj");
            Cfg.FreezeTime = g.Switch("congelar el reloj", Cfg.FreezeTime, "el día no avanza");
            if (!Cfg.FreezeTime)
            {
                Cfg.TimeSpeed = (float)Math.Round(g.Slider("velocidad del reloj", Cfg.TimeSpeed, 0.1f, 3f, "0.00", Math.Abs(Cfg.TimeSpeed - 1f) < 0.01f ? "×  (normal)" : "×") * 20f) / 20f;
                if (Math.Abs(Cfg.TimeSpeed - 1f) > 0.01f && g.Buttons("volver a normal (1×)") == 0) Cfg.TimeSpeed = 1f;
            }
            switch (g.Buttons("+10 min", "+1 hora", "+3 horas"))
            {
                case 0: Later(() => Cheats.AdvanceTime(1)); break;
                case 1: Later(() => Cheats.AdvanceTime(6)); break;
                case 2: Later(() => Cheats.AdvanceTime(18)); break;
            }

            g.Section("clima");
            switch (g.Buttons("que llueva ahora", "despejar el cielo"))
            {
                case 0: Later(() => Cheats.RainToday(true)); break;
                case 1: Later(() => Cheats.RainToday(false)); break;
            }
            g.Note(Context.IsWorldReady ? $"mañana: {Weather(Game1.weatherForTomorrow)} · cambiar a:" : "mañana:");
            switch (g.Buttons("sol", "lluvia", "tormenta", "nieve", "viento"))
            {
                case 0: Status(Cheats.SetWeatherTomorrow(Game1.weather_sunny, "sol")); break;
                case 1: Status(Cheats.SetWeatherTomorrow(Game1.weather_rain, "lluvia")); break;
                case 2: Status(Cheats.SetWeatherTomorrow(Game1.weather_lightning, "tormenta")); break;
                case 3: Status(Cheats.SetWeatherTomorrow(Game1.weather_snow, "nieve")); break;
                case 4: Status(Cheats.SetWeatherTomorrow(Game1.weather_debris, "viento")); break;
            }

            g.Section("suerte");
            Cfg.MaxLuck = g.Switch("suerte máxima", Cfg.MaxLuck, "los espíritus siempre están muy contentos");

            g.Section("desbloqueos");
            if (Context.IsWorldReady) g.Note(Tools.WhatsUnlocked());
            if (g.ConfirmButton(g.Next(g.ButtonH), "desbloquear zonas y llaves", "unlock", tooltip: "autobús, isla, puente de la playa, cantera, vagonetas, caverna calavera, cloacas, gremio y llave del pueblo · no se puede deshacer"))
                Later(Tools.UnlockAll);

            g.Section("teletransporte");
            switch (g.Buttons("guardar punto aquí", Teleport.HasSaved ? "ir al punto guardado" : "(sin punto guardado)"))
            {
                case 0: Status(Teleport.Save()); break;
                case 1: if (Teleport.HasSaved) { Later(Teleport.Load); exitThisMenu(); } break;
            }
            var places = Teleport.Places;
            for (int i = 0; i < places.Length; i += 4)
            {
                var row = places.Skip(i).Take(4).ToArray();
                int hit = g.Buttons(row.Select(p => p.label).ToArray());
                if (hit >= 0)
                {
                    var dest = row[hit];
                    Later(() => Teleport.Go(dest.label, dest.loc));
                    exitThisMenu();
                }
            }
        }

        private static string Weather(string w) => w switch
        {
            "Sun" => "sol", "Rain" => "lluvia", "Storm" => "tormenta", "Snow" => "nieve", "Wind" => "viento", "Festival" => "festival", "GreenRain" => "lluvia verde",
            _ => (w ?? "-").ToLower(),
        };

        private void TabRadar()
        {
            var g = _g;
            Cfg.Radar = g.Switch("activar radar", Cfg.Radar, "marca cosas del lugar actual · flecha en el borde si están fuera de la vista");

            g.Section("qué mostrar");
            Cfg.RadarArtifacts = g.Switch("artefactos y semillas", Cfg.RadarArtifacts, "los gusanitos del suelo: cava con la azada");
            Cfg.RadarForage = g.Switch("recolectables", Cfg.RadarForage, "lo que puedes recoger del suelo");
            Cfg.RadarOres = g.Switch("minerales y gemas", Cfg.RadarOres, "vetas de cobre, hierro, oro, iridio, gemas, geodas…");
            Cfg.RadarLadders = g.Switch("escaleras y pozos", Cfg.RadarLadders, "en la mina, una vez descubiertos");
            Cfg.RadarMonsters = g.Switch("monstruos", Cfg.RadarMonsters, "con su vida");
            Cfg.RadarNpcs = g.Switch("vecinos", Cfg.RadarNpcs, "los de tu misma zona · para ir a por cualquiera: amigos → ir");
            Cfg.RadarSpecial = g.Switch("especiales", Cfg.RadarSpecial, "punto de bateo, burbujas de peces, musgo");

            g.Section("estilo");
            Cfg.RadarLabels = g.Switch("mostrar nombres", Cfg.RadarLabels);
            Cfg.RadarOffscreen = g.Switch("flechas en el borde", Cfg.RadarOffscreen, "las 8 más cercanas fuera de la pantalla");
        }

        private void TabSpawn()
        {
            var g = _g;
            var field = g.Next(g.ButtonH + 2);
            g.TextField(field, Search, "buscar por nombre o id…");
            _spawnTab = g.Chips(Spawner.Tabs, _spawnTab);

            var opts = Gui.Split(g.Next(Theme.Small.LineHeight + 2), 2);
            g.Text("cantidad", opts[0].X + 8, opts[0].Y, Theme.Sub, Theme.Small);
            g.Text("calidad", opts[1].X + 8, opts[1].Y, Theme.Sub, Theme.Small);
            int y0 = g.Y, x0 = g.X, w0 = g.W;
            g.W = opts[0].Width;
            _amountIdx = g.Chips(Amounts.Select(a => "×" + a).ToArray(), _amountIdx);
            int y1 = g.Y;
            g.Y = y0; g.X = opts[1].X; g.W = opts[1].Width;
            _quality = g.Chips(Spawner.Qualities, _quality);
            g.Y = Math.Max(y1, g.Y); g.X = x0; g.W = w0;

            var list = Spawner.Filter(_spawnTab, Search.Text);
            string hint = _spawnTab == 0 ? "marca favoritos con ☆ en cualquier lista" : _spawnTab == 1 ? "lo último que te diste" : "clic en un objeto para dártelo";
            g.Note($"{list.Count} objetos · {hint}");
            if (list.Count == 0) g.Note(_spawnTab == 0 ? "aún no tienes favoritos" : "sin resultados");

            int rowH = Math.Max(32, Theme.Font.LineHeight + 14);
            int amount = Amounts[_amountIdx];
            foreach (var e in list)
            {
                var r = new Rectangle(g.X, g.Y, g.W, rowH);
                g.Y += rowH + 1;
                if (r.Bottom < _area.Top || r.Top > _area.Bottom) continue; // fuera de la vista
                bool hover = g.Hover(r);
                if (hover) Theme.Round(g.B, r, 6, P.Surface * 0.6f);
                DrawIcon(e, new Rectangle(r.X + 8, r.Y + (rowH - 24) / 2, 24, 24));

                bool fav = Spawner.IsFavorite(e);
                var star = new Rectangle(r.Right - 30, r.Y + 4, 26, rowH - 8);
                bool starHover = g.Hover(star);
                string starGlyph = fav ? "★" : (Theme.HasGlyph("☆") ? "☆" : "★");
                if (fav || hover) g.TextIn(star, starGlyph, fav ? P.Yellow : starHover ? P.Yellow : P.Overlay, Theme.Font, 0);
                if (g.Click(star)) { Spawner.ToggleFavorite(e); continue; }

                string right = hover ? $"dar ×{amount}" : e.Id;
                float rw = Theme.Small.Measure(right);
                g.Text(right, star.X - 8 - rw, r.Y + (rowH - Theme.Small.LineHeight) / 2f, hover ? P.Accent : Theme.Sub, Theme.Small);
                g.TextFit(e.Name.ToLower(), r.X + 42, r.Y + (rowH - Theme.Font.LineHeight) / 2f, star.X - rw - 60 - r.X, hover ? P.Text : Color.Lerp(P.Text, P.Sub, 0.15f));
                if (g.Click(r)) Status(Spawner.Give(e, amount, _quality));
            }
        }

        private void DrawIcon(Spawner.Entry e, Rectangle dst)
        {
            try
            {
                var tex = e.Data.GetTexture();
                var src = e.Data.GetSourceRect();
                float s = Math.Min(dst.Width / (float)src.Width, dst.Height / (float)src.Height);
                int w = (int)(src.Width * s), h = (int)(src.Height * s);
                _g.B.Draw(tex, new Rectangle(dst.X + (dst.Width - w) / 2, dst.Y + (dst.Height - h) / 2, w, h), src, _g.Enabled ? Color.White : Color.White * 0.4f);
            }
            catch { /* icono no disponible */ }
        }

        private void TabAchievements()
        {
            var g = _g;
            if (!Context.IsWorldReady) return;
            var (earned, total) = Achievements.Count();

            var head = g.Next(Theme.Bold.LineHeight + 6);
            g.Spans(head.X + 8, head.Y + 2, Theme.Bold, ($"{earned}", P.Accent), ($" / {total} logros", P.Text));
            try { g.TextIn(head, $"perfección {Utility.percentGameComplete() * 100f:0.0}%", P.Yellow, Theme.Bold, 1, 10); } catch { }
            g.ProgressBar(g.Next(8), total > 0 ? earned / (float)total : 0, P.Accent, 6);

            var btns = Gui.Split(g.Next(g.ButtonH), 2);
            if (g.Button(btns[0], "comprobar logros ahora", tooltip: "hace que el juego revise todos tus logros en este momento")) Later(Achievements.CheckNow);
            if (g.Button(btns[1], "abrir colecciones")) Later(() => { Game1.activeClickableMenu = new GameMenu(GameMenu.collectionsTab); return ""; });
            Cfg.BlockAchievements = g.Switch("bloquear logros con trucos activos", Cfg.BlockAchievements, "el juego no da logros mientras haya trucos activos · los del menú sí");

            g.Section("filtros");
            Cfg.AchFilter = g.Chips(new[] { "pendientes", "conseguidos", "todos" }, Cfg.AchFilter);
            var groups = new[] { "todas" }.Concat(Achievements.Groups).ToArray();
            Cfg.AchGroup = g.Chips(groups, Math.Clamp(Cfg.AchGroup, 0, groups.Length - 1));
            g.Note("los logros también son de steam: lo que otorgues o completes aquí es permanente");

            bool Show(bool e) => Cfg.AchFilter == 2 || (Cfg.AchFilter == 0 ? !e : e);
            string lastGroup = null;
            int shown = 0;
            foreach (var goal in Achievements.Goals)
            {
                if (!Show(goal.Earned)) continue;
                if (Cfg.AchGroup > 0 && goal.Group != groups[Cfg.AchGroup]) continue;
                if (goal.Group != lastGroup) { g.Section(goal.Group); lastGroup = goal.Group; }
                GoalRow(goal);
                shown++;
            }

            if (Cfg.AchGroup == 0)
            {
                var others = Achievements.Others.Where(o => Show(o.Earned)).ToList();
                if (others.Count > 0)
                {
                    g.Section("otros");
                    foreach (var o in others) { OtherRow(o); shown++; }
                }
            }
            if (shown == 0) g.Note(Cfg.AchFilter == 0 ? "¡nada pendiente aquí!" : "nada que mostrar con estos filtros", P.Green);

            g.Section("recursos avanzados");
            switch (g.Buttons("+10 nueces doradas", "+50 gemas qi", "fragmento prismático"))
            {
                case 0: Later(() => Achievements.AddWalnuts(10)); break;
                case 1: Later(() => Achievements.AddQiGems(50)); break;
                case 2: Later(() => Achievements.Give("(O)74", 1, "fragmento prismático")); break;
            }
            switch (g.Buttons("fruta estelar", "50 lingotes de iridio", "10 cajas doradas"))
            {
                case 0: Later(() => Achievements.Give("(O)434", 1, "fruta estelar")); break;
                case 1: Later(() => Achievements.Give("(O)337", 50, "lingotes de iridio")); break;
                case 2: Later(() => Achievements.Give("(O)GoldenMysteryBox", 10, "cajas misteriosas doradas")); break;
            }
        }

        private void GoalRow(Achievements.Goal goal)
        {
            var g = _g;
            int lh = Theme.Font.LineHeight, sh = Theme.Small.LineHeight;
            bool hasMissing = !string.IsNullOrEmpty(goal.MissingText);
            int h = lh + sh + 24 + (hasMissing ? sh + 2 : 0);
            var r = g.Next(h);
            if (r.Bottom < _area.Top || r.Top > _area.Bottom) return;
            bool done = goal.Earned;
            if (g.Hover(r)) Theme.Round(g.B, r, 6, P.Surface * 0.5f);

            // botones a la derecha
            int bh = lh + 6, right = r.Right - 6;
            if (!done)
            {
                int gw = 80;
                var gr = new Rectangle(right - gw, r.Y + 5, gw, bh);
                if (g.ConfirmButton(gr, "otorgar", "grant:" + goal.Id, "¿seguro?", "da el logro directamente (también en steam)")) { var gg = goal; Later(() => Achievements.Grant(gg.Id, gg.Name)); }
                right = gr.X - 6;
                if (goal.Help != null)
                {
                    int hw = (int)Theme.Font.Measure(goal.HelpLabel) + 26;
                    var hr = new Rectangle(right - hw, r.Y + 5, hw, bh);
                    if (g.Button(hr, goal.HelpLabel, color: P.Accent, tooltip: "cumple el objetivo y deja que el juego otorgue el logro")) { var gg = goal; Later(() => Achievements.RunHelp(gg)); }
                    right = hr.X - 6;
                }
            }

            g.TextFit((done ? "✓ " : "") + goal.Name.ToLower(), r.X + 10, r.Y + 6, right - r.X - 16, done ? P.Green : P.Text, Theme.Bold);
            string prog = goal.Target > 1 ? $"{Fmt(goal.Cur)} / {Fmt(goal.Target)}" : (goal.Cur >= goal.Target ? "hecho" : "pendiente");
            float pw = Theme.Small.Measure(prog);
            g.TextFit(goal.Desc.ToLower(), r.X + 10, r.Y + 9 + lh, r.Width - pw - 36, Theme.Sub, Theme.Small);
            g.Text(prog, r.Right - 12 - pw, r.Y + 9 + lh, goal.Cur >= goal.Target || done ? P.Green : P.Yellow, Theme.Small);
            if (hasMissing) g.TextFit(goal.MissingText, r.X + 10, r.Y + 11 + lh + sh, r.Width - 20, Color.Lerp(P.Sub, P.Red, 0.35f), Theme.Small);
            float t = goal.Target > 0 ? goal.Cur / (float)goal.Target : 0f;
            g.ProgressBar(new Rectangle(r.X, r.Bottom - 8, r.Width, 6), done ? 1f : t, done ? P.Green : P.Accent);
        }

        private void OtherRow(Achievements.Other o)
        {
            var g = _g;
            int lh = Theme.Font.LineHeight, sh = Theme.Small.LineHeight;
            var r = g.Next(lh + sh + 16);
            if (r.Bottom < _area.Top || r.Top > _area.Bottom) return;
            if (g.Hover(r)) Theme.Round(g.B, r, 6, P.Surface * 0.5f);
            int right = r.Right - 6;
            if (!o.Earned)
            {
                var gr = new Rectangle(right - 80, r.Y + 5, 80, lh + 6);
                if (g.ConfirmButton(gr, "otorgar", "grant:" + o.Id, "¿seguro?", "da el logro directamente (también en steam)")) { var oo = o; Later(() => Achievements.Grant(oo.Id, oo.Name)); }
                right = gr.X - 6;
            }
            g.TextFit((o.Earned ? "✓ " : "") + o.Name.ToLower(), r.X + 10, r.Y + 6, right - r.X - 16, o.Earned ? P.Green : P.Text, Theme.Bold);
            g.TextFit(o.Desc.ToLower(), r.X + 10, r.Y + 9 + lh, r.Width - 20, Theme.Sub, Theme.Small);
        }

        private static string Fmt(long v) => v >= 100000 ? $"{v / 1000:N0}k" : v.ToString("N0");

        private void TabVisual()
        {
            var g = _g;
            g.Section("tema");
            Cfg.Theme = g.Chips(Theme.Palettes.Select(p => p.Name).ToArray(), Cfg.Theme);
            var sw = g.Next(16);
            var colors = new[] { P.Accent, P.Green, P.Yellow, P.Red, P.Blue, P.Text, P.Overlay };
            for (int i = 0; i < colors.Length; i++) Theme.Round(g.B, new Rectangle(sw.X + 10 + i * 22, sw.Y + 1, 14, 14), 7, colors[i]);
            Cfg.Opacity = g.Slider("opacidad", Cfg.Opacity, 0.35f, 1f, "0.00");

            g.Section("fuente");
            var fonts = Theme.FontNames;
            int cur = Array.IndexOf(fonts, Theme.CurrentFontName);
            int sel = g.Chips(fonts.Select(f => f.ToLower()).ToArray(), cur);
            if (sel != cur) Cfg.FontName = fonts[sel];
            Cfg.FontSize = (float)Math.Round(g.Slider("tamaño de texto", Cfg.FontSize, 11f, 22f));
            Cfg.BoldText = g.Switch("texto en negrita", Cfg.BoldText, "más legible sobre fondos claros");

            g.Section("hud");
            Cfg.ShowHud = g.Switch("módulos activos en pantalla", Cfg.ShowHud, "arriba a la izquierda, mientras juegas");
            if (Cfg.ShowHud) Cfg.HudCompact = g.Switch("hud compacto", Cfg.HudCompact, "todos en un recuadro, separados por puntos");

            g.Section("ventana");
            g.Note($"tamaño {width}×{height} · arrastra la esquina inferior derecha para cambiarlo");
            if (g.Buttons("restablecer tamaño y posición") == 0)
            {
                Cfg.WinW = 820; Cfg.WinH = 620;
                xPositionOnScreen = yPositionOnScreen = 60;
                ClampToScreen();
            }
        }

        private void TabInfo()
        {
            var g = _g;
            g.Section("teclas rápidas");
            g.Note("clic en una tecla y pulsa la nueva · supr = quitar · esc = cancelar");
            int lh = Theme.Font.LineHeight;
            for (int i = 0; i < ModEntry.Hotkeys.Length; i++)
            {
                var hk = ModEntry.Hotkeys[i];
                var r = g.Next(lh + 12);
                if (g.Hover(r)) Theme.Round(g.B, r, 6, P.Surface * 0.45f);
                g.TextFit(hk.Name, r.X + 10, r.Y + 6, r.Width - 220, P.Text);
                var kb = hk.Get();
                bool listening = _listen == i;
                string label = listening ? "pulsa una tecla…" : kb.IsBound ? kb.ToString() : "sin asignar";
                var br = new Rectangle(r.Right - 190, r.Y + 3, 184, r.Height - 6);
                if (listening)
                {
                    Theme.Round(g.B, br, 6, P.Accent * 0.25f);
                    Theme.Ring(g.B, br, 6, P.Accent);
                    g.TextIn(br, label, P.Accent, Theme.Font, 0);
                    if (g.Click(br)) _listen = -1;
                }
                else if (g.Button(br, label, color: kb.IsBound ? P.Accent : Theme.Sub)) _listen = i;
            }
            if (g.Buttons("restablecer teclas") == 0)
            {
                foreach (var hk in ModEntry.Hotkeys) hk.Set(new KeybindList());
                Cfg.ToggleMenu = KeybindList.Parse("F1");
                ModEntry.SaveConfig();
                Status("teclas restablecidas · menú en F1");
            }

            g.Section("partida");
            if (!Context.IsWorldReady) { g.Note("no hay partida cargada"); return; }
            var p = Game1.player;
            g.Kv("modo", Game.Allowed ? "un jugador" : "multijugador (trucos bloqueados)", Game.Allowed ? P.Green : P.Red);
            g.Kv("lugar", Game1.currentLocation?.DisplayName ?? "-");
            g.Kv("casilla", $"{p.TilePoint.X}, {p.TilePoint.Y}");
            g.Kv("vida / energía", $"{p.health}/{p.maxHealth} · {(int)p.Stamina}/{p.MaxStamina}");
            g.Kv("suerte de hoy", $"{p.DailyLuck:+0.000;-0.000}");
            g.Kv("clima de mañana", Weather(Game1.weatherForTomorrow));
            g.Kv("velocidad", $"{p.getMovementSpeed():0.0}");

            g.Section("acerca de");
            g.Kv("versión", $"stardew menu {ModEntry.Version}");
            g.Kv("ajustes", "Mods\\StardewMenu\\config.json");
            g.Note("tab / shift+tab o los gatillos del mando cambian de pestaña");
        }
    }
}
