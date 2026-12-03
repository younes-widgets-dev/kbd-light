using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Text;
using System.Windows.Forms;
namespace KbdLight
{
    class EffInfo { public string Name, Ar, Icon, Cats; public int Hw = -1; public bool Off; }

    partial class MainForm
    {
        // ---- effect catalogue (hardware tiles first, then every app-made effect)
        static List<EffInfo> cat;
        static EffInfo E(string n, string ar, string icon, string cats, int hw = -1) { EffInfo e = new EffInfo(); e.Name = n; e.Ar = ar; e.Icon = icon; e.Cats = cats; e.Hw = hw; return e; }
        public static List<EffInfo> Catalogue()
        {
            if (cat != null) return cat; cat = new List<EffInfo>();
            cat.Add(E("Static", "ثابت", "dot", "Armoury,Keyboard", 0)); cat.Add(E("Breathing", "تنفس", "pulse", "Armoury,Keyboard", 1)); cat.Add(E("Strobing", "وميض", "bolt", "Armoury,Keyboard", 3)); cat.Add(E("Colour cycle", "تدوير الألوان", "cycle", "Armoury,Keyboard", 2));
            string[][] a = {
                new[]{"Rainbow","قوس قزح","rainbow","Armoury,Classic"}, new[]{"Starry night","ليلة النجوم","stars","Armoury,Nature"}, new[]{"Music (audio level)","موسيقى","bars","Armoury,Reactive"}, new[]{"Smart","ذكي","temp","Armoury,Reactive"}, new[]{"Adaptive Color","لون الشاشة","screen","Armoury,Reactive"}, new[]{"Immersion","انغماس","ripple","Armoury,Reactive"}, new[]{"Dark (Off)","مظلم (إيقاف)","off","Armoury"}, new[]{"AI Aura Lighting","إضاءة ذكية","light","Armoury,Reactive"},
                new[]{"Pulse","نبض","pulse","Classic"}, new[]{"Heartbeat","نبض القلب","heart","Classic"}, new[]{"Police","شرطة","alert","Classic"}, new[]{"Strobe soft","وميض ناعم","bolt","Classic"}, new[]{"Gradient","تدرج","wave","Classic"}, new[]{"Keyframes","إطارات مخصصة","list","Classic"}, new[]{"Breathe 2 colours","تنفس بلونين","pulse","Classic"}, new[]{"Colour wheel","عجلة الألوان","wheel","Classic"}, new[]{"Gradient sweep","مسح التدرج","rainbow","Classic"}, new[]{"Palette cycle","دورة اللوحة","cycle","Classic"}, new[]{"Pendulum","بندول","wave","Classic"}, new[]{"Hypnotic","تنويم","cycle","Classic"}, new[]{"Playlist","قائمة تشغيل","list","Classic"}, new[]{"Rainbow pulse","قوس قزح نابض","rainbow","Classic"}, new[]{"Flash","ومضة","bolt","Classic"}, new[]{"Laser","ليزر","bolt","Classic"}, new[]{"Alarm","إنذار","alert","Classic"}, new[]{"Traffic light","إشارة مرور","dot","Classic"}, new[]{"Glitch","خلل","key","Classic"}, new[]{"Comet","مذنب","light","Classic"}, new[]{"Meteor","شهاب","light","Classic"}, new[]{"Wave","موجة","wave","Classic"}, new[]{"Ripple","تموج","ripple","Classic"}, new[]{"Twinkle","تلألؤ","stars","Classic"},
                new[]{"Fire","نار","flame","Nature"}, new[]{"Candle","شمعة","flame","Nature"}, new[]{"Campfire","نار المخيم","flame","Nature"}, new[]{"Aurora","شفق","wave","Nature"}, new[]{"Lightning","برق","bolt","Nature"}, new[]{"Sunrise","شروق","sun","Nature"}, new[]{"Ocean","محيط","wave","Nature"}, new[]{"Lava","حمم","flame","Nature"}, new[]{"Forest","غابة","tree","Nature"}, new[]{"Ice","جليد","snow","Nature"}, new[]{"Sunset","غروب","sun","Nature"}, new[]{"Rain","مطر","drops","Nature"}, new[]{"Waterfall","شلال","drops","Nature"}, new[]{"Plasma","بلازما","wave","Nature"}, new[]{"Gold shimmer","ذهب لامع","sun","Nature"}, new[]{"Time of day","وقت اليوم","sun","Nature"},
                new[]{"Disco","ديسكو","wheel","Party"}, new[]{"Candy","حلوى","heart","Party"}, new[]{"Neon","نيون","light","Party"}, new[]{"Christmas","كريسماس","tree","Party"}, new[]{"Valentine","فالنتاين","heart","Party"}, new[]{"Matrix","ماتريكس","key","Party"}, new[]{"Sonar","سونار","ripple","Party"},
                new[]{"CPU load","حمل المعالج","bars","Reactive"}, new[]{"CPU temperature","حرارة المعالج","temp","Reactive"}, new[]{"RAM use","استخدام الذاكرة","bars","Reactive"}, new[]{"Battery level","مستوى البطارية","bars","Reactive"}, new[]{"Typing","الكتابة","key","Reactive"}, new[]{"Mic in use","الميكروفون","note","Reactive"}
            };
            foreach (var x in a) cat.Add(E(x[0], x[1], x[2], x[3]));
            return cat;
        }
        public static List<string> MissingFromCatalogue() { List<string> l = new List<string>(); var c = Catalogue(); foreach (string n in Fx.Names) if (!c.Exists(x => x.Name == n && x.Hw < 0)) l.Add(n); return l; }

        // ---- build blocks
        Dictionary<string, List<Control>> optRows = new Dictionary<string, List<Control>>();
        List<Tile> tiles = new List<Tile>(); Lbl fxInfo, fxHelp, hwL, countL; Wheel wheel; Sld vSld, sR, sG, sB; Field hexF; Sw swMain, swMine; Grid tileGrid; Field searchF; Choice catC; Tgl startupT; Lbl armSt;
        public int ControlCount; public static string DbgFile; public static void Dbg(string m) { if (DbgFile != null) try { System.IO.File.AppendAllText(DbgFile, DateTime.Now.ToString("HH:mm:ss.fff") + " " + m + "\n"); } catch { } }

        Stk Card(string en, string ar, bool dim = false)
        {
            Stk s = new Stk(Th.Dp(16), Th.Dp(10), true); s.Controls.Add(new Lbl(en + "   |   " + ar, 16, true)); ControlCount++; return s;
        }
        Stk PageStk() { return new Stk(Th.Dp(16), Th.Dp(14)); }
        T Reg<T>(string optKey, T c) where T : Control { if (optKey != null) foreach (string k in optKey.Split(' ')) { List<Control> l; if (!optRows.TryGetValue(k, out l)) optRows[k] = l = new List<Control>(); l.Add(c); } return c; }
        Sld S(Stk p, string label, string key, int min, int max, int def, string suffix = "", string opt = null, Func<int, string> fmt = null)
        {
            Sld s = new Sld(label, min, max, Cfg.I(key, def)); s.Suffix = suffix; s.Fmt = fmt; s.Changed += delegate { Cfg.Set(key, s.Val); Engine.Update(); }; s.Committed += delegate { Cfg.Save(); }; p.Controls.Add(s); ControlCount++; Reg(opt, s); return s;
        }
        Tgl Tg(Stk p, string label, string key, bool def, Action<bool> after = null)
        {
            Tgl t = new Tgl(label, Cfg.B(key, def)); t.Changed += delegate { Cfg.Set(key, t.Checked); Engine.Update(); Cfg.Save(); if (after != null) after(t.Checked); }; p.Controls.Add(t); ControlCount++; return t;
        }
        Choice Ch(Stk p, string[] items, string key, int def, string opt = null, Action after = null)
        {
            Choice c = new Choice(items, Math.Max(0, Math.Min(items.Length - 1, Cfg.I(key, def)))); c.Changed += delegate { Cfg.Set(key, c.Selected); Engine.Update(); Cfg.Save(); if (after != null) after(); }; p.Controls.Add(c); ControlCount++; Reg(opt, c); return c;
        }
        Btn B(string t, EventHandler h, int kind = 0) { Btn b = new Btn(t, kind); b.Pressed += h; ControlCount++; return b; }
        Row Rw(params Control[] cs) { Row r = new Row(Th.Dp(10)); foreach (Control c in cs) { double w = 1; if (c is Btn && ((Btn)c).Tag is double) w = (double)((Btn)c).Tag; r.Add(c, w); } return r; }
        Row BtnRow(params Btn[] bs) { Row r = new Row(Th.Dp(10)); foreach (Btn b in bs) r.Add(b, 1); return r; }
        Lbl Note(string t, bool warn = false) { return new Lbl(t, 13, false, warn ? Th.Warn : Th.Dim); }
        string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        Row ColorRow(Stk p, string text, string kr, string kg, string kb, Color def, string opt = null)
        {
            Color c0 = Color.FromArgb(Cfg.I(kr, def.R), Cfg.I(kg, def.G), Cfg.I(kb, def.B)); Sw sw = new Sw(new Color[] { c0 }); sw.Cell = 38; sw.Cursor = Cursors.Default; Field hf = new Field(Hex(c0));
            Action<Color> set = delegate (Color c) { sw.Cols[0] = c; sw.Invalidate(); hf.T.Text = Hex(c); Cfg.Set(kr, c.R); Cfg.Set(kg, c.G); Cfg.Set(kb, c.B); Cfg.Save(); Engine.Update(); if (kr == "r") RefreshColorUi(); };
            Btn b = B(text, delegate { using (ColorDialog d = new ColorDialog()) { d.Color = sw.Cols[0]; d.FullOpen = true; if (d.ShowDialog() == DialogResult.OK) set(d.Color); } }); b.Tag = 2.2;
            hf.T.Leave += delegate { Color c = Snap.Hex(hf.T.Text, sw.Cols[0]); set(c); }; hf.T.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { Color c = Snap.Hex(hf.T.Text, sw.Cols[0]); set(c); e.SuppressKeyPress = true; } };
            Row r = new Row(Th.Dp(10)); r.Add(b, 2.2); r.Add(hf, 1.2); r.Add(sw, -Th.Dp(44)); ControlCount += 2; Reg(opt, r); p.Controls.Add(r); return r;
        }

        // ---- main UI
        void BuildUi()
        {
            if (built) return; Th.Sc = ScaleNow(this); optRows.Clear(); tiles.Clear(); ControlCount = 0; SuspendLayout();
            titleL = new Lbl("Keyboard Light   |   إضاءة الكيبورد", 20, true); titleL.Wrap = false; Controls.Add(titleL);
            strip = new Strip(); strip.Source = delegate { return Engine.Active ? Engine.Current : Fx.Scale(Cur(), Math.Max(0.15, Cfg.I("bright", 3) / 3.0)); }; strip.Caption = delegate { string fx = Cfg.S("fx", ""); return fx != "" ? "Now: " + fx + (Engine.Paused ? "  (paused)" : "") : "Now: " + ModeNames[Math.Max(0, Math.Min(3, Cfg.I("mode", 0)))] + "   " + Hex(Cur()); }; Controls.Add(strip);
            nav = new Nav(new[] { "Colour", "Effects", "Reactive", "Playlist", "Profiles", "Options" }, new[] { "اللون", "التأثيرات", "تفاعلي", "قائمة", "ملفات", "خيارات" }); nav.Selected = Math.Max(0, Math.Min(5, curPage)); nav.Changed += delegate { ShowPage(nav.Selected); }; Controls.Add(nav);
            statusL = new Lbl(status.Text, 13, false, Th.Dim); statusL.Wrap = false; Controls.Add(statusL);
            Dbg("build colour"); Scr p0 = PgColour(); Dbg("build effects"); Scr p1 = PgEffects(); Dbg("build reactive"); Scr p2 = PgReactive(); Dbg("build playlist"); Scr p3 = PgPlaylist(); Dbg("build profiles"); Scr p4 = PgProfiles(); Dbg("build options"); Scr p5 = PgOptions(); Dbg("built pages"); pages = new Scr[] { p0, p1, p2, p3, p4, p5 }; foreach (Scr s in pages) { s.Visible = false; Controls.Add(s); }
            built = true; ResumeLayout(false); Dbg("layout main"); LayoutMain(); Dbg("show page"); ShowPage(nav.Selected); RefreshTiles(); UpdateOpts(); RefreshColorUi(); FilterTiles(); Timers(); strip.Tick(); Dbg("ui ready");
        }
        void ShowPage(int i) { curPage = i; for (int k = 0; k < pages.Length; k++) pages[k].Visible = k == i; pages[i].Fit(); pages[i].Inner.PerformLayout(); pages[i].Invalidate(true); }
        public void RefreshUi()
        {
            if (!built) return; int keep = curPage; SuspendLayout(); uiT.Stop(); liveT.Stop();
            foreach (Control c in new List<Control>(Controls.Cast<Control>())) { Controls.Remove(c); c.Dispose(); }
            built = false; curPage = keep; ResumeLayout(false); BuildUi();
        }
        void LayoutMain()
        {
            if (!built) return; int p = Th.Dp(18), W = ClientSize.Width, y = Th.Dp(12); titleL.SetBounds(p, y, W - 2 * p, titleL.HeightFor(W - 2 * p)); y += titleL.Height + Th.Dp(6);
            strip.SetBounds(p, y, W - 2 * p, strip.HeightFor(W)); y += strip.Height + Th.Dp(10); nav.SetBounds(p, y, W - 2 * p, nav.HeightFor(W)); y += nav.Height + Th.Dp(6);
            int sh = Th.Dp(30); statusL.SetBounds(p, ClientSize.Height - sh, W - 2 * p, sh - Th.Dp(4));
            foreach (Scr s in pages) s.SetBounds(0, y, W, Math.Max(50, ClientSize.Height - y - sh));
            if (curPage >= 0 && curPage < pages.Length && pages[curPage].Visible) pages[curPage].Fit();
        }
        void SetHw(string t) { if (hwL != null) { hwL.Text = t; Scr.Relayout(hwL); } }

        // ---- colour state sync
        bool syncing;
        public void RefreshColorUi()
        {
            if (!built || wheel == null) return; syncing = true; Color c = Cur(); double h, s, v; Fx2.Rgb2Hsv(c, out h, out s, out v); if (s > 0.001 && v > 0.001) wheel.H = h; wheel.S = s; wheel.Set(wheel.H, s, Math.Max(0.0, v)); vSld.SetSilently((int)Math.Round(v * 100));
            sR.SetSilently(c.R); sG.SetSilently(c.G); sB.SetSilently(c.B); hexF.T.Text = Hex(c); swMain.Current = c; swMain.Invalidate(); swMine.Current = c; swMine.Invalidate(); syncing = false; if (strip != null) strip.Tick();
        }
        void ColorPicked(Color c, bool apply = false) { if (syncing) return; StoreColor(c); RefreshColorUi(); livePending = true; }
        void FromWheel() { if (syncing) return; ColorPicked(Fx.Hsv(wheel.H, wheel.S, vSld.Val / 100.0)); }

        static readonly Color[] Base24 = { Color.Red, Color.OrangeRed, Color.Orange, Color.Gold, Color.Yellow, Color.GreenYellow, Color.Lime, Color.SpringGreen, Color.Cyan, Color.DeepSkyBlue, Color.DodgerBlue, Color.Blue, Color.BlueViolet, Color.Purple, Color.Magenta, Color.DeepPink, Color.HotPink, Color.White, Color.FromArgb(255, 214, 170), Color.FromArgb(255, 244, 229), Color.FromArgb(180, 220, 255), Color.Teal, Color.Crimson, Color.Chocolate };

        Scr PgColour()
        {
            Stk pg = PageStk(); Scr scr = new Scr(pg);
            Stk c0 = Card("Is it working?", "هل يعمل؟"); c0.Controls.Add(Note("Nothing is sent to the keyboard until you press Apply (or switch on Live). This version is NOT tested on your laptop until you confirm the lights change.", true));
            hwL = new Lbl("Press the button to read your keyboard (read-only, changes nothing).", 13, false, Th.Dim); c0.Controls.Add(hwL); c0.Controls.Add(Rw(B("Check my keyboard (read-only)  |  افحص الكيبورد", delegate { Detect(); }))); pg.Controls.Add(c0);

            Stk c1 = Card("Colour", "اللون"); Row top = new Row(Th.Dp(16)); wheel = new Wheel(); wheel.Changed += delegate { FromWheel(); }; wheel.Committed += delegate { Cfg.Save(); };
            Stk side = new Stk(0, Th.Dp(10)); hexF = new Field("#FF0000"); hexF.T.Leave += delegate { ColorPicked(Snap.Hex(hexF.T.Text, Cur())); }; hexF.T.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { ColorPicked(Snap.Hex(hexF.T.Text, Cur())); e.SuppressKeyPress = true; } };
            side.Controls.Add(new Lbl("Hex colour  |  رمز اللون", 13, false, Th.Dim)); side.Controls.Add(hexF);
            vSld = new Sld("Brightness of colour  |  سطوع اللون", 0, 100, 100); vSld.Suffix = "%"; vSld.A = Color.Black; vSld.B = Color.White; vSld.Changed += delegate { FromWheel(); }; vSld.Committed += delegate { Cfg.Save(); }; side.Controls.Add(vSld);
            sR = new Sld("Red  |  أحمر", 0, 255, 255); sR.A = Color.Black; sR.B = Color.Red; sG = new Sld("Green  |  أخضر", 0, 255, 0); sG.A = Color.Black; sG.B = Color.Lime; sB = new Sld("Blue  |  أزرق", 0, 255, 0); sB.A = Color.Black; sB.B = Color.Blue;
            EventHandler rgb = delegate { if (!syncing) ColorPicked(Color.FromArgb(sR.Val, sG.Val, sB.Val)); }; foreach (Sld s in new Sld[] { sR, sG, sB }) { s.Changed += rgb; s.Committed += delegate { Cfg.Save(); }; side.Controls.Add(s); }
            top.Add(wheel, 1.15); top.Add(side, 1); c1.Controls.Add(top); ControlCount += 6;
            swMain = new Sw(Base24); swMain.Picked += delegate (Color c) { ColorPicked(c); Cfg.Save(); }; c1.Controls.Add(new Lbl("Quick colours  |  ألوان سريعة", 13, false, Th.Dim)); c1.Controls.Add(swMain); ControlCount += 24;
            swMine = new Sw(MyColours()); swMine.Picked += delegate (Color c) { ColorPicked(c); Cfg.Save(); }; Lbl myL = new Lbl("My colours  |  ألواني (up to 12)", 13, false, Th.Dim); c1.Controls.Add(myL); c1.Controls.Add(swMine);
            c1.Controls.Add(Rw(B("Save this colour  |  احفظ اللون", delegate { SaveMine(Cur()); }), B("Clear my colours  |  مسح", delegate { Cfg.Set("mycol", ""); swMine.Cols.Clear(); swMine.Cols.Add(Color.FromArgb(40, 44, 58)); swMine.Invalidate(); Scr.Relayout(swMine); }), B("More colours...  |  المزيد", delegate { using (ColorDialog d = new ColorDialog()) { d.Color = Cur(); d.FullOpen = true; if (d.ShowDialog() == DialogResult.OK) { ColorPicked(d.Color); Cfg.Save(); } } })));
            pg.Controls.Add(c1);

            Stk c2 = Card("Smooth colour changes", "انتقال ناعم"); Tg(c2, "Fade smoothly from the old colour to the new one when I press Apply  |  تلاشي ناعم", "fade", true);
            S(c2, "Fade time  |  مدة الانتقال", "fadems", 0, 5000, 600, " ms"); S(c2, "Steps in a fade (more = smoother)  |  عدد الخطوات", "fadesteps", 10, 100, 60);
            Tg(c2, "Live: the keyboard follows while I pick a colour (sends about 10 changes a second at most)  |  مباشر", "live", false); c2.Controls.Add(Note("The laptop may limit how fast it accepts colours. If it does, lower the steps. Not measured on hardware.")); pg.Controls.Add(c2);

            Stk c3 = Card("Keyboard mode (built into the laptop)", "وضع الكيبورد"); Choice mc = new Choice(new[] { "Static", "Breathing", "Colour cycle", "Strobe" }, Math.Max(0, Math.Min(3, Cfg.I("mode", 0)))); mc.Changed += delegate { Cfg.Set("mode", mc.Selected); Cfg.Save(); RefreshTiles(); }; c3.Controls.Add(mc);
            c3.Controls.Add(new Lbl("Speed  |  السرعة", 13, false, Th.Dim)); Ch(c3, new[] { "Slow", "Normal", "Fast" }, "speed", 1);
            Sld br = S(c3, "Brightness (0 = off, 3 = full)  |  السطوع", "bright", 0, 3, 3); br.Committed += delegate { }; ControlCount += 1;
            c3.Controls.Add(Rw(B("Apply  |  تطبيق", delegate { SetFx(""); Apply(); }, 1), B("Reset (white, full)  |  إعادة", delegate { SetFx(""); StoreColor(Color.White); Cfg.Set("mode", 0); Cfg.Set("bright", 3); Cfg.Save(); Apply(); RefreshUi(); }), B("Lights off  |  إطفاء", delegate { SetFx(""); status.Text = Atk.Brightness(0) ? "Lights off." : "Failed: " + Atk.Last; })));
            pg.Controls.Add(c3);

            Stk c4 = Card("Quick app effects", "تأثيرات سريعة"); Flow f = new Flow(Th.Dp(8), Th.Dp(40)); foreach (string n in new[] { "Rainbow", "Pulse", "Police", "Fire" }) { string nn = n; Btn b = B(n, delegate { SetFx(nn); }); b.Width = b.NaturalW(); f.Controls.Add(b); }
            Btn stop = B("Stop  |  إيقاف", delegate { SetFx(""); status.Text = "Animation stopped."; }, 3); stop.Width = stop.NaturalW(); f.Controls.Add(stop); c4.Controls.Add(f);
            Sld sw = S(c4, "Animation speed  |  سرعة التحريك", "fxspeed", 1, 10, 5); c4.Controls.Add(Note("More than 60 effects are on the Effects tab.")); pg.Controls.Add(c4);

            Stk c5 = Card("Keep the lights on when", "إبقاء الإضاءة عند"); Flow pf = new Flow(Th.Dp(8), Th.Dp(34)); Tgl tb = new Tgl("Starting up", Cfg.B("boot", true)), ta = new Tgl("Awake", Cfg.B("awake", true)), ts = new Tgl("Sleeping", Cfg.B("sleep", false)), th = new Tgl("Shut down", Cfg.B("shut", false)); foreach (Tgl q0 in new Tgl[] { tb, ta, ts, th }) q0.Width = q0.NaturalW();
            foreach (var pair in new[] { new KeyValuePair<Tgl, string>(tb, "boot"), new KeyValuePair<Tgl, string>(ta, "awake"), new KeyValuePair<Tgl, string>(ts, "sleep"), new KeyValuePair<Tgl, string>(th, "shut") }) { Tgl t = pair.Key; string k = pair.Value; t.Width = t.NaturalW(); t.Changed += delegate { Cfg.Set(k, t.Checked); Cfg.Save(); }; pf.Controls.Add(t); ControlCount++; }
            c5.Controls.Add(pf); c5.Controls.Add(Rw(B("Apply power-state setting  |  تطبيق", delegate { status.Text = Atk.Power(tb.Checked, ta.Checked, ts.Checked, th.Checked) ? "Power-state setting sent." : "Failed: " + Atk.Last; })));
            startupT = new Tgl("Apply my colour and effect when I sign in to Windows  |  عند تسجيل الدخول", Startup()); startupT.Changed += delegate { SetStartup(startupT.Checked); Cfg.Save(); }; c5.Controls.Add(startupT); ControlCount++;
            c5.Controls.Add(Note("Armoury Crate / Aura Service can overwrite these lights while they run. If the colour does not change, close Armoury Crate (Options tab has a Pause button) and press Apply again.")); pg.Controls.Add(c5);
            scr.Fit(); RefreshColorUi(); return scr;
        }
        List<Color> MyColours() { List<Color> l = new List<Color>(); foreach (string x in Cfg.S("mycol", "").Split(',')) if (x.Length == 6) l.Add(Snap.Hex(x, Color.Black)); if (l.Count == 0) l.Add(Color.FromArgb(40, 44, 58)); return l; }
        void SaveMine(Color c) { List<string> l = new List<string>(); foreach (string x in Cfg.S("mycol", "").Split(',')) if (x.Length == 6) l.Add(x); string h = Hex(c).Substring(1); l.Remove(h); l.Insert(0, h); if (l.Count > 12) l.RemoveRange(12, l.Count - 12); Cfg.Set("mycol", string.Join(",", l.ToArray())); Cfg.Save(); swMine.Cols = MyColours(); swMine.Invalidate(); Scr.Relayout(swMine); }

        // ---- effects
        public void RefreshTiles()
        {
            if (!built) return; string fx = Cfg.S("fx", ""); int mode = Cfg.I("mode", 0);
            foreach (Tile t in tiles) { EffInfo e = (EffInfo)t.Tag; bool sel = e.Hw >= 0 ? (fx == "" && mode == (e.Hw == 3 ? 3 : e.Hw)) : e.Name == fx; if (t.Sel != sel) { t.Sel = sel; t.Invalidate(); } }
            if (fxHelp != null) { int i = Array.IndexOf(Fx.Names, fx); fxHelp.Text = i >= 0 ? Fx.Help[i] : "No app-made effect is running. Pick a tile to start one."; Scr.Relayout(fxHelp); }
        }
        public void UpdateOpts()
        {
            if (!built) return; string fx = Cfg.S("fx", ""); string uses = Fx2.Uses(fx); string[] all = { "c1", "c2", "pal", "speed", "int", "rand", "dir", "trans" };
            foreach (string k in all) { List<Control> l; if (!optRows.TryGetValue(k, out l)) continue; bool on = uses == null || (" " + uses + " ").Contains(" " + k + " ") || fx == ""; foreach (Control c in l) c.Enabled = on; }
        }
        void PickTile(EffInfo e)
        {
            if (e.Hw >= 0) { Cfg.Set("mode", e.Hw); Cfg.Save(); SetFx(""); Apply(); }
            else if (e.Name == "Dark (Off)") { SetFx(""); status.Text = Atk.Brightness(0) ? "Dark (lights off). Pick any tile or press Apply on the Colour tab to bring them back." : "Failed: " + Atk.Last; Cfg.Set("mode", Cfg.I("mode", 0)); }
            else { if (Cfg.I("bright", 3) == 0) Cfg.Set("bright", 3); SetFx(e.Name); }
            RefreshTiles();
        }
        void FilterTiles()
        {
            string q = searchF.Text.Trim().ToLowerInvariant(); string c = catC.Items[catC.Selected]; int shown = 0;
            foreach (Tile t in tiles) { EffInfo e = (EffInfo)t.Tag; bool ok = (c == "All" || ("," + e.Cats + ",").Contains("," + c + ",")) && (q == "" || e.Name.ToLowerInvariant().Contains(q) || e.Ar.Contains(q)); t.Visible = ok; if (ok) shown++; }
            countL.Text = shown + " of " + tiles.Count + " effects  |  " + shown + " من " + tiles.Count; tileGrid.PerformLayout(); Scr.Relayout(tileGrid);
        }
        class Preset { public string Name, Ar, Fx; public string[] KV; public Preset(string n, string ar, string fx, params string[] kv) { Name = n; Ar = ar; Fx = fx; KV = kv; } }
        static readonly Preset[] Presets = {
            new Preset("Gaming red", "أحمر للألعاب", "", "r=255", "g=0", "b=0", "mode=0", "bright=3"), new Preset("Chill ocean", "محيط هادئ", "Ocean", "fxspeed=3"), new Preset("Focus white", "تركيز أبيض", "", "r=255", "g=244", "b=229", "mode=0", "bright=2"),
            new Preset("Party", "حفلة", "Disco", "fxspeed=8", "fxrand=80", "fxtrans=2"), new Preset("Movie night", "ليلة فيلم", "Starry night", "fxspeed=3"), new Preset("Sunset", "غروب", "Sunset", "fxspeed=3"),
            new Preset("Music reactive", "تفاعل مع الموسيقى", "Immersion", "imsens=25", "imdecay=20", "immode=2"), new Preset("Screen sync (experimental)", "مزامنة الشاشة", "Adaptive Color", "adrate=3"), new Preset("Coder green", "أخضر المبرمج", "Matrix", "fxspeed=4"),
            new Preset("Calm purple pulse", "نبض بنفسجي", "Breathe 2 colours", "r=70", "g=40", "b=255", "c2r=200", "c2g=40", "c2b=255", "fxspeed=3")
        };
        void RunPreset(Preset p) { foreach (string kv in p.KV) { int i = kv.IndexOf('='); Cfg.Set(kv.Substring(0, i), int.Parse(kv.Substring(i + 1))); } Cfg.Save(); if (p.Fx == "") { SetFx(""); Apply(); } else SetFx(p.Fx); RefreshUi(); status.Text = "Preset: " + p.Name; }

        Scr PgEffects()
        {
            Stk pg = PageStk(); Scr scr = new Scr(pg);
            Stk cf = Card("Find an effect", "ابحث عن تأثير"); searchF = new Field(""); catC = new Choice(new[] { "All", "Armoury", "Keyboard", "Classic", "Nature", "Party", "Reactive" }, 0); countL = new Lbl("", 13, false, Th.Dim);
            cf.Controls.Add(new Lbl("Search by name (English or Arabic)  |  بحث", 13, false, Th.Dim)); cf.Controls.Add(searchF); cf.Controls.Add(catC); cf.Controls.Add(countL); ControlCount += 2; searchF.T.TextChanged += delegate { FilterTiles(); }; catC.Changed += delegate { FilterTiles(); }; pg.Controls.Add(cf);

            Stk ct = Card("Effects", "التأثيرات"); ct.Controls.Add(Note("Armoury Crate's effects are all here, plus more. The first four tiles run inside the keyboard. All other tiles are drawn by this app (they run while it is open, also in the tray). UNTESTED on your keyboard.", true));
            tileGrid = new Grid(Th.Dp(118), Th.Dp(104), Th.Dp(10)); foreach (EffInfo e in Catalogue()) { EffInfo ee = e; Tile t = new Tile(e.Name, e.Ar, e.Icon); t.Tag = e; t.Pressed += delegate { PickTile(ee); }; tiles.Add(t); tileGrid.Controls.Add(t); ControlCount++; }
            ct.Controls.Add(tileGrid); pg.Controls.Add(ct);

            Stk cp = Card("Ready-made looks", "إعدادات جاهزة"); Grid pgr = new Grid(Th.Dp(210), Th.Dp(40), Th.Dp(8)); foreach (Preset p in Presets) { Preset pp = p; pgr.Controls.Add(B(p.Name + "  |  " + p.Ar, delegate { RunPreset(pp); })); } cp.Controls.Add(pgr); pg.Controls.Add(cp);

            Stk cs = Card("Effect settings", "إعدادات التأثير"); fxHelp = new Lbl("", 13, false, Th.Accent2); cs.Controls.Add(fxHelp);
            Btn stop = B("Stop effect  |  إيقاف", delegate { SetFx(""); }, 3), pause = B("Pause / resume  |  إيقاف مؤقت", delegate { Engine.Paused = !Engine.Paused; status.Text = Engine.Paused ? "Effect paused." : "Effect resumed."; }), prev = B("Previous  |  السابق", delegate { StepFx(-1); }), next = B("Next  |  التالي", delegate { StepFx(1); }), rnd = B("Random  |  عشوائي", delegate { SetFx(Fx.Names[new Random().Next(Fx.Names.Length)]); });
            Grid bg = new Grid(Th.Dp(150), Th.Dp(40), Th.Dp(8)); foreach (Btn b in new[] { stop, pause, prev, next, rnd }) bg.Controls.Add(b); cs.Controls.Add(bg);
            ColorRow(cs, "Colour 1  |  اللون ١", "r", "g", "b", Color.Red, "c1"); ColorRow(cs, "Colour 2  |  اللون ٢", "c2r", "c2g", "c2b", Color.FromArgb(0, 120, 255), "c2");
            cs.Controls.Add(Reg("pal", new Lbl("Palette (used by many effects)  |  اللوحة", 13, false, Th.Dim))); Pick pk = new Pick(Fx2.PalNames, Math.Max(0, Math.Min(Fx2.PalNames.Length - 1, Cfg.I("fxpal", 11)))); PalStrip ps = new PalStrip(); ps.Pal = delegate { return Fx2.PalOf(Snap.Pull(), Cfg.I("fxpal", 11)); };
            pk.Changed += delegate { Cfg.Set("fxpal", pk.Selected); Engine.Update(); Cfg.Save(); ps.Invalidate(); }; cs.Controls.Add(Reg("pal", pk)); cs.Controls.Add(Reg("pal", ps)); ControlCount++;
            Field pal = new Field(Cfg.S("pal", "").Replace("|", ", "), 2); pal.T.Leave += delegate { Cfg.Set("pal", pal.T.Text.Replace("\r\n", ",").Replace("\n", ",").Replace(",,", ",")); Cfg.Save(); Engine.Update(); ps.Invalidate(); }; cs.Controls.Add(Reg("pal", new Lbl("My own palette: hex colours separated by commas, for example #FF0000, #00FF00, #0000FF  |  لوحتي", 13, false, Th.Dim))); cs.Controls.Add(Reg("pal", pal)); ControlCount++;
            S(cs, "Speed (1 slow - 10 fast)  |  السرعة", "fxspeed", 1, 10, 5, "", "speed"); S(cs, "Intensity (tail length, richness)  |  الشدة", "fxint", 1, 10, 5, "", "int"); S(cs, "Randomness  |  العشوائية", "fxrand", 0, 100, 30, "%", "rand");
            cs.Controls.Add(Reg("dir", new Lbl("Direction  |  الاتجاه", 13, false, Th.Dim))); Ch(cs, new[] { "Forward", "Reverse", "Ping-pong" }, "fxdir", 0, "dir");
            S(cs, "Transition time between colours / steps  |  زمن الانتقال", "fxtrans", 0, 100, 20, " s", "trans", delegate (int v) { return (v / 10.0).ToString("0.0") + " s"; });
            cs.Controls.Add(new Lbl("Fade curve  |  منحنى التلاشي", 13, false, Th.Dim)); Ch(cs, new[] { "Smooth (sine)", "Linear", "Soft ease" }, "fxcurve", 0);
            S(cs, "Brightness of effect  |  سطوع التأثير", "fxbright", 5, 100, 100, "%"); S(cs, "Lowest brightness (floor)  |  أدنى سطوع", "fxmin", 0, 50, 0, "%"); S(cs, "Sunrise length  |  مدة الشروق", "sunmin", 1, 60, 10, " min");
            Tg(cs, "Fade in when an effect starts  |  ظهور تدريجي", "smooth", true); pg.Controls.Add(cs);

            Stk ci = Card("Immersion (sound)", "انغماس (الصوت)"); ci.Controls.Add(new Lbl("Colour  |  اللون", 13, false, Th.Dim)); Ch(ci, new[] { "Colour 1", "Colour cycle", "Gradient (palette)" }, "immode", 0); S(ci, "Sensitivity  |  الحساسية", "imsens", 1, 100, 25, "%"); S(ci, "Decay rate (0 = instant, 100 = slow)  |  معدل التلاشي", "imdecay", 0, 100, 0, "%"); ci.Controls.Add(Note("Reads only the loudness of the sound playing on this laptop. It records nothing.")); pg.Controls.Add(ci);
            Stk cd = Card("Screen colour (experimental)", "لون الشاشة (تجريبي)"); cd.Controls.Add(Note("Used by Adaptive Color and AI Aura Lighting. The screen is sampled in one tiny 16 x 9 grab a few times a second, kept only in memory. Protected video may read black.", true)); S(cd, "Samples per second  |  عينات في الثانية", "adrate", 1, 10, 3); S(cd, "Smoothing  |  النعومة", "adsmooth", 0, 100, 40, "%"); S(cd, "Colour boost  |  تعزيز اللون", "adboost", 0, 100, 30, "%"); pg.Controls.Add(cd);
            Stk cc = Card("Smoothness and CPU use", "النعومة واستهلاك المعالج"); S(cc, "Update every  |  التحديث كل", "tick", 40, 500, 100, " ms"); S(cc, "Max colour changes per second  |  أقصى تغييرات في الثانية", "maxcps", 1, 30, 8); cc.Controls.Add(Note("Lower numbers = smoother but more CPU. Colour changes smaller than a few steps are skipped, so a steady colour uses almost no CPU.")); pg.Controls.Add(cc);
            scr.Fit(); return scr;
        }
        void StepFx(int d) { string[] n = Fx.Names; int i = Array.IndexOf(n, Cfg.S("fx", "")); i = i < 0 ? (d > 0 ? 0 : n.Length - 1) : (i + d + n.Length) % n.Length; SetFx(n[i]); }

        Scr PgReactive()
        {
            Stk pg = PageStk(); Scr scr = new Scr(pg);
            Stk c1 = Card("Music (audio level)", "موسيقى"); S(c1, "Sensitivity  |  الحساسية", "gain", 20, 400, 100, "%"); fxInfo = new Lbl("Reads only the loudness of the sound playing on this laptop. It records nothing.", 13, false, Th.Dim); c1.Controls.Add(fxInfo); pg.Controls.Add(c1);
            Stk c2 = Card("CPU temperature and Smart", "حرارة المعالج"); S(c2, "Cool at  |  بارد عند", "templo", 30, 70, 45, " °C"); S(c2, "Hot at  |  ساخن عند", "temphi", 60, 105, 90, " °C"); pg.Controls.Add(c2);
            Stk c3 = Card("Typing", "الكتابة"); S(c3, "Fade-out time  |  زمن التلاشي", "typedecay", 100, 3000, 500, " ms"); c3.Controls.Add(Note("Only the time of a key press is used. Which key is never read or stored.")); pg.Controls.Add(c3);
            Stk c4 = Card("Keyframes (your own colour list)", "إطارات مخصصة"); c4.Controls.Add(new Lbl("One line per step: #RRGGBB,seconds. Example: #FF0000,2", 13, false, Th.Dim)); Field kf = new Field(Cfg.S("keys", "#FF0000,1|#0000FF,1|#00FF00,1").Replace("|", "\r\n"), 5); c4.Controls.Add(kf); ControlCount++;
            c4.Controls.Add(Rw(B("Save and play  |  احفظ وشغل", delegate { Cfg.Set("keys", kf.T.Text.Replace("\r\n", "|").Replace("\n", "|")); Cfg.Save(); SetFx("Keyframes"); }, 1))); Tg(c4, "Fade between steps  |  تلاشي بين الخطوات", "keyfade", true); pg.Controls.Add(c4);
            scr.Fit(); return scr;
        }

        Scr PgPlaylist()
        {
            Stk pg = PageStk(); Scr scr = new Scr(pg);
            Stk c1 = Card("Effect playlist", "قائمة تشغيل التأثيرات"); c1.Controls.Add(Note("Plays effects one after another and fades between them. One step per line: Effect name, seconds. Example: Aurora,20"));
            Field pl = new Field(Cfg.S("playlist", "Aurora,20|Ocean,20|Sunset,20").Replace("|", "\r\n"), 8); c1.Controls.Add(pl); ControlCount++; Lbl cnt = new Lbl("", 13, false, Th.Dim); c1.Controls.Add(cnt);
            Action upd = delegate { int n = Fx2.ParsePlay(pl.T.Text.Replace("\r\n", "|")).Count; cnt.Text = n + " valid step(s)."; }; pl.T.TextChanged += delegate { upd(); }; upd();
            Pick add = new Pick(Fx.Names, 0); Choice dur = new Choice(new[] { "10 s", "20 s", "30 s", "60 s" }, 1); c1.Controls.Add(new Lbl("Add a step  |  أضف خطوة", 13, false, Th.Dim)); c1.Controls.Add(add); c1.Controls.Add(dur); ControlCount += 2;
            c1.Controls.Add(Rw(B("Add step  |  إضافة", delegate { string[] s = { "10", "20", "30", "60" }; string cur = pl.T.Text.TrimEnd(); string line = Fx.Names[add.Selected] + "," + s[dur.Selected]; if (Fx.Names[add.Selected] == "Playlist") return; pl.T.Text = (cur == "" ? "" : cur + "\r\n") + line; }), B("Save and play  |  احفظ وشغل", delegate { Cfg.Set("playlist", pl.T.Text.Replace("\r\n", "|").Replace("\n", "|")); Cfg.Save(); SetFx("Playlist"); }, 1), B("Stop  |  إيقاف", delegate { SetFx(""); }, 3)));
            S(c1, "Crossfade between steps  |  تلاشي بين الخطوات", "fxtrans", 0, 100, 20, " s", null, delegate (int v) { return (v / 10.0).ToString("0.0") + " s"; }); pg.Controls.Add(c1);
            Stk c2 = Card("Ready-made playlists", "قوائم جاهزة"); Grid g = new Grid(Th.Dp(220), Th.Dp(40), Th.Dp(8));
            foreach (var p in new[] { new KeyValuePair<string, string>("Chill  |  هادئ", "Aurora,30|Ocean,30|Sunset,30|Starry night,30"), new KeyValuePair<string, string>("Party  |  حفلة", "Disco,20|Rainbow pulse,20|Laser,15|Neon,20"), new KeyValuePair<string, string>("Nature  |  طبيعة", "Forest,30|Rain,30|Campfire,30|Ice,30"), new KeyValuePair<string, string>("Night  |  ليل", "Starry night,40|Moon,10") })
            { string txt = p.Value; if (txt.Contains("Moon")) txt = "Starry night,40|Sonar,20|Candle,30"; g.Controls.Add(B(p.Key, delegate { pl.T.Text = txt.Replace("|", "\r\n"); })); }
            c2.Controls.Add(g); pg.Controls.Add(c2); scr.Fit(); return scr;
        }

        Pick profPick; Field profName;
        Scr PgProfiles()
        {
            Stk pg = PageStk(); Scr scr = new Scr(pg);
            Stk c1 = Card("Profiles (saved looks)", "ملفات (إعدادات محفوظة)"); List<string> names = ProfileNames(); profPick = new Pick(names.Count > 0 ? names.ToArray() : new[] { "(none saved yet)" }, 0); profName = new Field(""); c1.Controls.Add(profPick); c1.Controls.Add(new Lbl("Name for a new profile  |  اسم الملف", 13, false, Th.Dim)); c1.Controls.Add(profName); ControlCount += 2;
            c1.Controls.Add(Rw(B("Save current as  |  احفظ", delegate { string n = profName.T.Text.Trim().Replace(",", " ").Replace("=", " "); if (n == "") return; SaveProfile(n); RefreshUi(); status.Text = "Saved profile " + n; }), B("Load selected  |  تحميل", delegate { if (ProfileNames().Count > 0) ApplyProfile(ProfileNames()[profPick.Selected]); }, 1), B("Delete selected  |  حذف", delegate { if (ProfileNames().Count > 0) { DeleteProfile(ProfileNames()[profPick.Selected]); RefreshUi(); } }, 3))); pg.Controls.Add(c1);
            Stk c2 = Card("Different look for each program", "مظهر مختلف لكل برنامج"); c2.Controls.Add(Note("One per line: program.exe=ProfileName. When that program is in front, the look changes; when you leave it, your previous look returns.")); Field am = new Field(Cfg.S("appmap", "").Replace(";", "\r\n"), 4); am.T.Leave += delegate { Cfg.Set("appmap", am.T.Text.Replace("\r\n", ";").Replace("\n", ";")); Cfg.Save(); }; c2.Controls.Add(am); ControlCount++; pg.Controls.Add(c2);
            Stk c3 = Card("Schedule (switch profile at set times)", "جدول زمني"); for (int i = 1; i <= 3; i++) { int ii = i; Tgl on = new Tgl("On " + i, Cfg.B("sch" + i + "on", false)); on.Changed += delegate { Cfg.Set("sch" + ii + "on", on.Checked); Cfg.Save(); }; Field f = new Field(Cfg.S("sch" + i + "from", "22:00")), t = new Field(Cfg.S("sch" + i + "to", "07:00")), pn = new Field(Cfg.S("sch" + i + "prof", "")); f.T.Leave += delegate { Cfg.Set("sch" + ii + "from", f.T.Text); Cfg.Save(); }; t.T.Leave += delegate { Cfg.Set("sch" + ii + "to", t.T.Text); Cfg.Save(); }; pn.T.Leave += delegate { Cfg.Set("sch" + ii + "prof", pn.T.Text); Cfg.Save(); };
                c3.Controls.Add(new Lbl("Schedule " + i + ": from, to, profile name  |  من، إلى، اسم الملف", 13, false, Th.Dim)); Row r = new Row(Th.Dp(8)); r.Add(on, -Th.Dp(86)); r.Add(f, 1); r.Add(t, 1); r.Add(pn, 1.6); c3.Controls.Add(r); ControlCount += 4; } pg.Controls.Add(c3);
            Stk c4 = Card("Night dimming", "تعتيم ليلي"); Tg(c4, "Cap brightness at night  |  حد السطوع ليلاً", "nighton", false); S(c4, "Night cap  |  الحد الأقصى", "nightcap", 5, 100, 40, "%"); Sld sh = S(c4, "Starts (hour)  |  يبدأ", "nightfromh", 0, 23, 22); sh.Changed += delegate { Cfg.Set("nightfrom", sh.Val * 60); }; Sld eh = S(c4, "Ends (hour)  |  ينتهي", "nighttoh", 0, 23, 7); eh.Changed += delegate { Cfg.Set("nightto", eh.Val * 60); }; pg.Controls.Add(c4);
            scr.Fit(); return scr;
        }

        Scr PgOptions()
        {
            Stk pg = PageStk(); Scr scr = new Scr(pg);
            Stk c1 = Card("Hotkeys", "اختصارات"); Tg(c1, "Turn hotkeys on (Ctrl + Alt + ...)  |  تفعيل الاختصارات", "hotkeys", true, delegate (bool on) { SetHotkeys(on); }); c1.Controls.Add(Note("L = lights on/off,  Up / Down = brightness,  Right = next effect,  P = next profile")); pg.Controls.Add(c1);
            Stk c2 = Card("Behaviour", "السلوك"); Tg(c2, "Closing the window keeps KbdLight in the tray  |  الإغلاق يبقيه في الدرج", "closetotray", true); Tg(c2, "Dim to half on battery  |  تعتيم على البطارية", "batdim", false); Tg(c2, "Caps Lock turns the lights to a chosen colour  |  كابس لوك", "capsind", false); ColorRow(c2, "Caps colour  |  لون كابس", "ccr", "ccg", "ccb", Color.White); S(c2, "Switch off after idle (0 = never)  |  إطفاء عند الخمول", "idleoff", 0, 60, 0, " min"); pg.Controls.Add(c2);
            Stk c3 = Card("Armoury Crate (pause, not uninstall)", "أرموري كرات (إيقاف مؤقت)"); armSt = new Lbl(ArmCtl.Describe(), 13, false, Th.Accent2); c3.Controls.Add(armSt); c3.Controls.Add(Note(ArmCtl.Warning, true)); Tgl persist = new Tgl(ArmCtl.PersistText, ArmCtl.Persist); c3.Controls.Add(persist); ControlCount++;
            c3.Controls.Add(Rw(B("Pause Armoury Crate  |  إيقاف مؤقت", delegate { armSt.Text = ArmCtl.Paused ? "Already paused." : "Working..."; Application.DoEvents(); if (!ArmCtl.Paused) { ArmCtl.Exec(ArmCtl.PauseCmds(persist.Checked)); Thread.Sleep(1500); armSt.Text = ArmCtl.Describe(); } }), B("Resume Armoury Crate  |  استئناف", delegate { armSt.Text = "Working..."; Application.DoEvents(); ArmCtl.Exec(ArmCtl.ResumeCmds()); Thread.Sleep(2500); armSt.Text = ArmCtl.Describe(); }, 1))); pg.Controls.Add(c3);
            Stk c4 = Card("Experiments", "تجارب"); c4.Controls.Add(Note("Armoury Crate offers a native Rainbow mode, but the keyboard-lighting tool g-helper only offers it for per-key and multi-zone keyboards, not for 1-zone TUF ones. This button sends mode 3 once. It may do nothing on your laptop. Use the app-made Rainbow effect for a rainbow that works.", true));
            c4.Controls.Add(Rw(B("Try native Rainbow (mode 3)  |  جرّب", delegate { bool ok = Atk.Rgb(3, Cur(), 0xeb); status.Text = ok ? "Mode 3 accepted by the laptop. Look at the keyboard: is it a rainbow? (Press Apply to go back to a normal mode.)" : "Mode 3 was not accepted (" + Atk.Last + ")."; }))); pg.Controls.Add(c4);
            Stk c5 = Card("Reset", "إعادة الضبط"); c5.Controls.Add(Rw(B("Reset all KbdLight settings  |  إعادة ضبط كل شيء", delegate { if (MessageBox.Show("Reset every KbdLight setting and profile to default?", "KbdLight", MessageBoxButtons.OKCancel) == DialogResult.OK) { SetFx(""); Cfg.D.Clear(); Cfg.Save(); Atk.Brightness(3); Atk.Rgb(0, Color.White, 0xeb); lastSent = Color.White; RefreshUi(); status.Text = "All settings reset. Lights set to white."; } }, 3))); pg.Controls.Add(c5);
            scr.Fit(); return scr;
        }

        // ---- test / screenshot helpers
        public void ShotAll(string prefix)
        {
            Dbg("show"); Show(); Application.DoEvents(); Thread.Sleep(300); Application.DoEvents(); Dbg("shown");
            for (int i = 0; i < pages.Length; i++)
            {
                Dbg("page " + i);
                nav.Selected = i; Application.DoEvents(); Thread.Sleep(200); Application.DoEvents(); pages[i].Fit(); Application.DoEvents();
                using (Bitmap bm = new Bitmap(Width, Height)) { DrawToBitmap(bm, new Rectangle(0, 0, Width, Height)); bm.Save(prefix + "_win" + i + ".png"); }
                Stk inner = pages[i].Inner; if (inner.Height > 0 && inner.Height < 12000) using (Bitmap bm = new Bitmap(inner.Width, inner.Height)) { inner.DrawToBitmap(bm, new Rectangle(0, 0, inner.Width, inner.Height)); bm.Save(prefix + "_full" + i + ".png"); }
            }
        }
        public string LayoutCheck()
        {
            StringBuilder o = new StringBuilder(); int bad = 0, n = 0, clipped = 0;
            for (int i = 0; i < pages.Length; i++)
            {
                nav.Selected = i; Application.DoEvents(); pages[i].Fit(); Application.DoEvents(); Stk inner = pages[i].Inner;
                if (inner.Width > pages[i].Width) { bad++; o.AppendLine("page " + i + " wider than window"); }
                foreach (Control c in All(inner))
                {
                    if (!c.Visible) continue; n++; Control p = c.Parent; if (p == null) continue;
                    if (c.Right > p.Width + 1 || c.Left < -1) { bad++; o.AppendLine("outside parent: " + c.GetType().Name + " '" + c.Text + "' page " + i); }
                    Btn b = c as Btn; if (b != null) { int need = TextRenderer.MeasureText(b.Text, Th.F(14, true), new Size(Math.Max(10, b.Width - Th.Dp(16)), 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height; if (need > b.Height - 2) { clipped++; o.AppendLine("button text taller than button: '" + b.Text + "' (" + need + " > " + b.Height + ") page " + i); } }
                    Tgl t = c as Tgl; if (t != null) { int need = Th.TextH(t.Text, Th.F(14), t.Width - Th.Dp(56), true); if (need > t.Height) { clipped++; o.AppendLine("toggle text clipped: " + t.Text); } }
                    Tile tl = c as Tile; if (tl != null) { int w = TextRenderer.MeasureText(tl.Name, Th.F(12, true)).Width; if (w > tl.Width - Th.Dp(6)) { clipped++; o.AppendLine("tile name wider than tile: " + tl.Name + " " + w + ">" + tl.Width); } }
                }
                // overlap of siblings in the same Stk/Row
                foreach (Control c in All(inner)) { if (!(c is Stk) && !(c is Row) && !(c is Grid) && !(c is Flow)) continue; List<Control> v = new List<Control>(); foreach (Control k in c.Controls) if (k.Visible && !(k is TextBox)) v.Add(k); for (int a = 0; a < v.Count; a++) for (int b2 = a + 1; b2 < v.Count; b2++) { Rectangle ra = v[a].Bounds, rb = v[b2].Bounds; ra.Inflate(-1, -1); rb.Inflate(-1, -1); if (ra.IntersectsWith(rb) && ra.Width > 2 && ra.Height > 2 && rb.Width > 2 && rb.Height > 2) { bad++; o.AppendLine("overlap: " + v[a].GetType().Name + " '" + v[a].Text + "' with " + v[b2].GetType().Name + " '" + v[b2].Text + "'"); } } }
            }
            var pr = System.Diagnostics.Process.GetCurrentProcess(); return "RESULT mem-with-ui-built ws=" + Math.Round(pr.WorkingSet64 / 1048576.0, 1) + "MB private=" + Math.Round(pr.PrivateMemorySize64 / 1048576.0, 1) + "MB\nRESULT layout scale=" + Th.Sc + " controls-checked=" + n + " overlaps/outside=" + bad + " text-clipped=" + clipped + " interactive=" + ControlCount + " tiles=" + tiles.Count + "\n" + o;
        }
        static IEnumerable<Control> All(Control c) { foreach (Control k in c.Controls) { yield return k; foreach (Control d in All(k)) yield return d; } }
    }
    static class Ext { public static System.Collections.IEnumerable Dummy; }
}
