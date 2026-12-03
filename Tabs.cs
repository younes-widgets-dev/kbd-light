using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace KbdLight
{
    partial class MainForm
    {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint tid);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string n);
        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr h, IntPtr a, IntPtr b);
        delegate IntPtr HookProc(int n, IntPtr w, IntPtr l);
        HookProc hookProc; IntPtr hook = IntPtr.Zero;
        NotifyIcon tray; public bool Quitting; ComboBox fxBox, profBox, curveBox; Label fxHelp, fxInfo; ListBox profList; TextBox keysBox, appMap, profName; System.Windows.Forms.Timer ui = new System.Windows.Forms.Timer();
        string curApp = "", mappedFrom = ""; int lastSched = -1; bool hotOn;
        static readonly string[] PK = { "r", "g", "b", "mode", "speed", "bright", "fx", "fxspeed", "fxbright", "fxcurve", "fxmin", "c2r", "c2g", "c2b", "keys", "sunmin", "templo", "temphi", "gain", "typedecay", "smooth", "keyfade" };

        Label Lb(Control p, string t, int x, int y, int w, int h) { Label l = new Label(); l.Text = t; l.Left = x; l.Top = y; l.Width = w; l.Height = h; p.Controls.Add(l); return l; }
        Label Hd(Control p, string t, int x, int y) { Label l = Lb(p, t, x, y, 540, 22); l.Font = new Font(Font, FontStyle.Bold); return l; }
        Button Bt(Control p, string t, int x, int y, int w, EventHandler h) { Button b = new Button(); b.Text = t; b.Left = x; b.Top = y; b.Width = w; b.Height = 30; b.Click += h; p.Controls.Add(b); return b; }
        TrackBar Sld(Control p, string label, string key, int min, int max, int def, int y)
        {
            Lb(p, label, 12, y + 4, 230, 22); TrackBar t = new TrackBar(); t.Minimum = min; t.Maximum = max; t.Left = 245; t.Top = y; t.Width = 240; t.Height = 30; t.TickStyle = TickStyle.None; t.Value = Math.Max(min, Math.Min(max, Cfg.I(key, def)));
            Label v = Lb(p, t.Value.ToString(), 490, y + 4, 60, 22); t.ValueChanged += delegate { v.Text = t.Value.ToString(); Cfg.Set(key, t.Value); Engine.Update(); Cfg.Save(); }; p.Controls.Add(t); return t;
        }
        CheckBox Chk(Control p, string label, string key, bool def, int y, int w)
        {
            CheckBox c = new CheckBox(); c.Text = label; c.Left = 12; c.Top = y; c.Width = w; c.Checked = Cfg.B(key, def); c.CheckedChanged += delegate { Cfg.Set(key, c.Checked); Engine.Update(); Cfg.Save(); AfterOpt(key); }; p.Controls.Add(c); return c;
        }
        void ColBtn(Control p, string text, int x, int y, string kr, string kg, string kb, Color def)
        {
            Panel sw = new Panel(); sw.Left = x + 150; sw.Top = y; sw.Width = 30; sw.Height = 26; sw.BorderStyle = BorderStyle.FixedSingle; sw.BackColor = Color.FromArgb(Cfg.I(kr, def.R), Cfg.I(kg, def.G), Cfg.I(kb, def.B)); p.Controls.Add(sw);
            Bt(p, text, x, y - 2, 145, delegate { using (ColorDialog d = new ColorDialog()) { d.Color = sw.BackColor; d.FullOpen = true; if (d.ShowDialog() == DialogResult.OK) { sw.BackColor = d.Color; Cfg.Set(kr, d.Color.R); Cfg.Set(kg, d.Color.G); Cfg.Set(kb, d.Color.B); Cfg.Save(); if (kr == "r") LoadUi(); Engine.Update(); } } });
        }
        public void SetFx(string name)
        {
            Cfg.Set("fx", name); Cfg.Save(); Engine.Refresh(); if (name != "") Engine.Paused = false;
            if (name != "") { Engine.Start(); if (Atk.Open()) Atk.Brightness(Cfg.I("bright", 3)); }
            if (name == "Typing") InstallHook(); else RemoveHook();
            if (fxBox != null) { int i = Array.IndexOf(Fx.Names, name); fxBox.SelectedIndexChanged -= FxPick; fxBox.SelectedIndex = i; fxBox.SelectedIndexChanged += FxPick; fxHelp.Text = i >= 0 ? Fx.Help[i] : "No app-made effect running."; }
            if (status != null) status.Text = name == "" ? "App-made effect stopped." : "Effect: " + name + " (runs while this app is open, also in the tray).";
        }
        void FxPick(object s, EventArgs e) { if (fxBox.SelectedIndex >= 0) SetFx(Fx.Names[fxBox.SelectedIndex]); }
        void InstallHook() { if (hook != IntPtr.Zero) return; hookProc = delegate (int n, IntPtr w, IntPtr l) { if (n >= 0 && (int)w == 0x100) Fx.NoteKey(); return CallNextHookEx(hook, n, w, l); }; hook = SetWindowsHookEx(13, hookProc, GetModuleHandle(null), 0); }
        void RemoveHook() { if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; } }
        void AfterOpt(string key) { if (key == "hotkeys") SetHotkeys(Cfg.B("hotkeys", true)); }

        void BuildTabs()
        {
            TabControl tc = new TabControl(); tc.Dock = DockStyle.Fill; TabPage basic = new TabPage("Basic"); basic.Controls.Add(P);
            TabPage fx = new TabPage("Effects"), re = new TabPage("Reactive"), pr = new TabPage("Profiles"), op = new TabPage("Options"); foreach (TabPage t in new TabPage[] { fx, re, pr, op }) t.AutoScroll = true;
            tc.TabPages.Add(basic); tc.TabPages.Add(fx); tc.TabPages.Add(re); tc.TabPages.Add(pr); tc.TabPages.Add(op); Controls.Add(tc);
            int y = 10;
            Lb(fx, "App-made effects: the app changes the colour many times per second. They run only while KbdLight is open (it can sit in the tray). UNTESTED on real hardware.", 12, y, 550, 40).ForeColor = Color.DarkRed; y += 46;
            Hd(fx, "Effect", 12, y); y += 24;
            fxBox = new ComboBox(); fxBox.DropDownStyle = ComboBoxStyle.DropDownList; fxBox.Items.AddRange(Fx.Names); fxBox.Left = 12; fxBox.Top = y; fxBox.Width = 240; fxBox.SelectedIndex = Math.Max(-1, Array.IndexOf(Fx.Names, Cfg.S("fx", ""))); fxBox.SelectedIndexChanged += FxPick; fx.Controls.Add(fxBox);
            Bt(fx, "Stop effect", 262, y - 2, 110, delegate { SetFx(""); }); Bt(fx, "Pause / resume", 380, y - 2, 130, delegate { Engine.Paused = !Engine.Paused; if (status != null) status.Text = Engine.Paused ? "Effect paused." : "Effect resumed."; }); y += 36;
            fxHelp = Lb(fx, fxBox.SelectedIndex >= 0 ? Fx.Help[fxBox.SelectedIndex] : "Pick an effect.", 12, y, 550, 40); y += 44;
            ColBtn(fx, "Colour 1...", 12, y, "r", "g", "b", Color.Red); ColBtn(fx, "Colour 2...", 250, y, "c2r", "c2g", "c2b", Color.FromArgb(0, 120, 255)); y += 40;
            Sld(fx, "Speed (1 slow - 10 fast)", "fxspeed", 1, 10, 5, y); y += 34;
            Lb(fx, "Fade curve", 12, y + 4, 230, 22); curveBox = new ComboBox(); curveBox.DropDownStyle = ComboBoxStyle.DropDownList; curveBox.Items.AddRange(new object[] { "Smooth (sine)", "Linear", "Soft ease" }); curveBox.SelectedIndex = Math.Max(0, Math.Min(2, Cfg.I("fxcurve", 0))); curveBox.Left = 245; curveBox.Top = y; curveBox.Width = 180; curveBox.SelectedIndexChanged += delegate { Cfg.Set("fxcurve", curveBox.SelectedIndex); Engine.Update(); Cfg.Save(); }; fx.Controls.Add(curveBox); y += 36;
            Sld(fx, "Brightness of effect (%)", "fxbright", 5, 100, 100, y); y += 34;
            Sld(fx, "Lowest brightness (% floor)", "fxmin", 0, 50, 0, y); y += 34;
            Sld(fx, "Sunrise length (minutes)", "sunmin", 1, 60, 10, y); y += 40;
            Hd(fx, "Smoothness and CPU use", 12, y); y += 26;
            Sld(fx, "Update every (ms)", "tick", 40, 500, 100, y); y += 34;
            Sld(fx, "Max changes per second", "maxcps", 1, 30, 8, y); y += 34;
            Chk(fx, "Fade in when an effect starts", "smooth", true, y, 400); y += 30;
            Lb(fx, "Lower numbers = smoother but more CPU. Colour changes smaller than a few steps are skipped, so a steady colour uses almost no CPU.", 12, y, 550, 40);

            y = 10;
            Lb(re, "Settings for the reactive effects. Pick the effect on the Effects tab.", 12, y, 550, 24); y += 30;
            Hd(re, "Music (audio level)", 12, y); y += 24; Sld(re, "Sensitivity (%)", "gain", 20, 400, 100, y); y += 34; fxInfo = Lb(re, "Reads only the loudness of the sound playing on this laptop. It records nothing.", 12, y, 550, 24); y += 34;
            Hd(re, "CPU temperature", 12, y); y += 24; Sld(re, "Cool at (°C)", "templo", 30, 70, 45, y); y += 34; Sld(re, "Hot at (°C)", "temphi", 60, 105, 90, y); y += 40;
            Hd(re, "Typing", 12, y); y += 24; Sld(re, "Fade-out time (ms)", "typedecay", 100, 3000, 500, y); y += 34; Lb(re, "Only the time of a key press is used. Which key is never read or stored.", 12, y, 550, 24); y += 40;
            Hd(re, "Keyframes (your own colour list)", 12, y); y += 24;
            Lb(re, "One line per step: #RRGGBB,seconds. Example: #FF0000,2", 12, y, 550, 22); y += 24;
            keysBox = new TextBox(); keysBox.Multiline = true; keysBox.Left = 12; keysBox.Top = y; keysBox.Width = 400; keysBox.Height = 110; keysBox.ScrollBars = ScrollBars.Vertical; keysBox.Text = Cfg.S("keys", "#FF0000,1|#0000FF,1|#00FF00,1").Replace("|", "\r\n"); re.Controls.Add(keysBox);
            Bt(re, "Save and play", 422, y, 130, delegate { Cfg.Set("keys", keysBox.Text.Replace("\r\n", "|").Replace("\n", "|")); Cfg.Save(); SetFx("Keyframes"); }); y += 120;
            Chk(re, "Fade between steps", "keyfade", true, y, 300);

            y = 10;
            Hd(pr, "Profiles (saved looks)", 12, y); y += 26;
            profList = new ListBox(); profList.Left = 12; profList.Top = y; profList.Width = 260; profList.Height = 110; pr.Controls.Add(profList); RefreshProfiles();
            profName = new TextBox(); profName.Left = 285; profName.Top = y; profName.Width = 160; pr.Controls.Add(profName);
            Bt(pr, "Save current as", 285, y + 30, 160, delegate { string n = profName.Text.Trim().Replace(",", " ").Replace("=", " "); if (n == "") return; SaveProfile(n); RefreshProfiles(); });
            Bt(pr, "Load selected", 285, y + 64, 160, delegate { if (profList.SelectedItem != null) ApplyProfile((string)profList.SelectedItem); });
            Bt(pr, "Delete selected", 455, y + 64, 110, delegate { if (profList.SelectedItem != null) { DeleteProfile((string)profList.SelectedItem); RefreshProfiles(); } }); y += 126;
            Hd(pr, "Different look for each program", 12, y); y += 24; Lb(pr, "One per line: program.exe=ProfileName. When that program is in front, the look changes; when you leave it, your previous look returns.", 12, y, 550, 40); y += 44;
            appMap = new TextBox(); appMap.Multiline = true; appMap.Left = 12; appMap.Top = y; appMap.Width = 400; appMap.Height = 80; appMap.Text = Cfg.S("appmap", "").Replace(";", "\r\n"); appMap.Leave += delegate { Cfg.Set("appmap", appMap.Text.Replace("\r\n", ";").Replace("\n", ";")); Cfg.Save(); }; pr.Controls.Add(appMap); y += 94;
            Hd(pr, "Schedule (switch profile at set times)", 12, y); y += 26;
            for (int i = 1; i <= 3; i++) { int ii = i; CheckBox c = new CheckBox(); c.Left = 12; c.Top = y; c.Width = 60; c.Text = "On"; c.Checked = Cfg.B("sch" + i + "on", false); c.CheckedChanged += delegate { Cfg.Set("sch" + ii + "on", c.Checked); Cfg.Save(); }; pr.Controls.Add(c);
                TextBox f = new TextBox(); f.Left = 80; f.Top = y; f.Width = 60; f.Text = Cfg.S("sch" + i + "from", "22:00"); f.Leave += delegate { Cfg.Set("sch" + ii + "from", f.Text); Cfg.Save(); }; pr.Controls.Add(f); Lb(pr, "to", 145, y + 3, 20, 20);
                TextBox t = new TextBox(); t.Left = 170; t.Top = y; t.Width = 60; t.Text = Cfg.S("sch" + i + "to", "07:00"); t.Leave += delegate { Cfg.Set("sch" + ii + "to", t.Text); Cfg.Save(); }; pr.Controls.Add(t); Lb(pr, "profile", 240, y + 3, 50, 20);
                TextBox pn = new TextBox(); pn.Left = 295; pn.Top = y; pn.Width = 150; pn.Text = Cfg.S("sch" + i + "prof", ""); pn.Leave += delegate { Cfg.Set("sch" + ii + "prof", pn.Text); Cfg.Save(); }; pr.Controls.Add(pn); y += 32; }
            Hd(pr, "Night dimming", 12, y + 6); y += 32; Chk(pr, "Cap brightness at night", "nighton", false, y, 300); y += 28;
            Sld(pr, "Night cap (%)", "nightcap", 5, 100, 40, y); y += 34;
            Sld(pr, "Starts (hour)", "nightfromh", 0, 23, 22, y).ValueChanged += delegate { Cfg.Set("nightfrom", Cfg.I("nightfromh", 22) * 60); Engine.Update(); }; y += 34;
            Sld(pr, "Ends (hour)", "nighttoh", 0, 23, 7, y).ValueChanged += delegate { Cfg.Set("nightto", Cfg.I("nighttoh", 7) * 60); Engine.Update(); };

            y = 10;
            Hd(op, "Hotkeys (Ctrl + Alt + ...)", 12, y); y += 24; Chk(op, "Turn hotkeys on", "hotkeys", true, y, 300); y += 26;
            Lb(op, "L = lights on/off,  Up / Down = brightness,  Right = next effect,  P = next profile", 12, y, 550, 24); y += 36;
            Hd(op, "Behaviour", 12, y); y += 24;
            Chk(op, "Closing the window keeps KbdLight in the tray", "closetotray", true, y, 450); y += 26;
            Chk(op, "Dim to half on battery", "batdim", false, y, 300); y += 26;
            Chk(op, "Caps Lock turns the lights to this colour", "capsind", false, y, 400); y += 28; ColBtn(op, "Caps colour...", 12, y, "ccr", "ccg", "ccb", Color.White); y += 40;
            Sld(op, "Switch off after idle (minutes, 0 = never)", "idleoff", 0, 60, 0, y); y += 40;
            Hd(op, "Armoury Crate (pause, not uninstall)", 12, y); y += 24;
            Label armSt = Lb(op, ArmCtl.Describe(), 12, y, 550, 22); y += 24;
            Lb(op, ArmCtl.Warning, 12, y, 550, 62).ForeColor = Color.DarkRed; y += 66;
            CheckBox strong = Chk(op, "Stronger: set to Disabled while paused (Manual is the default)", "armstrong", false, y, 520); y += 28;
            Bt(op, "Pause Armoury Crate", 12, y, 190, delegate { armSt.Text = ArmCtl.Paused ? "Already paused." : "Working..."; Application.DoEvents(); if (!ArmCtl.Paused) { ArmCtl.Exec(ArmCtl.PauseCmds(strong.Checked)); System.Threading.Thread.Sleep(1500); armSt.Text = ArmCtl.Describe(); } });
            Bt(op, "Resume Armoury Crate", 212, y, 190, delegate { armSt.Text = "Working..."; Application.DoEvents(); ArmCtl.Exec(ArmCtl.ResumeCmds()); System.Threading.Thread.Sleep(2500); armSt.Text = ArmCtl.Describe(); }); y += 44;
            Hd(op, "Reset", 12, y); y += 24;
            Bt(op, "Reset all KbdLight settings", 12, y, 220, delegate { if (MessageBox.Show("Reset every KbdLight setting and profile to default?", "KbdLight", MessageBoxButtons.OKCancel) == DialogResult.OK) { SetFx(""); Cfg.D.Clear(); Cfg.Save(); LoadUi(); Atk.Brightness(3); Atk.Rgb(0, Color.White, 0xeb); status.Text = "All settings reset. Lights set to white."; } });

            // tray
            tray = new NotifyIcon(); tray.Icon = MakeIcon(); tray.Text = "Keyboard Light"; tray.Visible = true; tray.DoubleClick += delegate { ShowMain(); };
            ContextMenuStrip cm = new ContextMenuStrip(); cm.Opening += delegate { BuildMenu(cm); }; tray.ContextMenuStrip = cm;
            Engine.OnError = delegate (string m) { try { BeginInvoke(new Action(delegate { if (status != null) status.Text = m; tray.ShowBalloonTip(5000, "Keyboard Light", m, ToolTipIcon.Warning); fxBox.SelectedIndex = -1; })); } catch { } };
            ui.Interval = 1500; ui.Tick += delegate { UiTick(); }; ui.Start();
            FormClosing += delegate (object s, FormClosingEventArgs e) { if (!Quitting && Cfg.B("closetotray", true) && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); Slim(); } };
            HandleCreated += delegate { SetHotkeys(Cfg.B("hotkeys", true)); };
            if (Cfg.S("fx", "") != "") { Engine.Start(); Engine.Refresh(); if (Cfg.S("fx", "") == "Typing") InstallHook(); }
        }
        static Icon MakeIcon() { using (Bitmap b = new Bitmap(32, 32)) { using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.Transparent); g.FillRectangle(new SolidBrush(Color.FromArgb(40, 40, 50)), 1, 8, 30, 18); Color[] c = { Color.Red, Color.Orange, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta }; for (int i = 0; i < 6; i++) g.FillRectangle(new SolidBrush(c[i]), 3 + i * 5, 12, 4, 10); } return Icon.FromHandle(b.GetHicon()); } }
        void ShowMain() { Show(); WindowState = FormWindowState.Normal; Activate(); }
        static void Slim() { try { SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1)); } catch { } }
        void BuildMenu(ContextMenuStrip m)
        {
            m.Items.Clear(); m.Items.Add("Open Keyboard Light", null, delegate { ShowMain(); });
            ToolStripMenuItem e = new ToolStripMenuItem("Effect"); e.DropDownItems.Add("None (hardware colour)", null, delegate { SetFx(""); Apply(); }); foreach (string n in Fx.Names) { string nn = n; ToolStripMenuItem it = new ToolStripMenuItem(n, null, delegate { SetFx(nn); }); it.Checked = Cfg.S("fx", "") == n; e.DropDownItems.Add(it); } m.Items.Add(e);
            ToolStripMenuItem br = new ToolStripMenuItem("Brightness"); foreach (int p in new int[] { 25, 50, 75, 100 }) { int pp = p; br.DropDownItems.Add(pp + "%", null, delegate { Cfg.Set("fxbright", pp); Cfg.Set("bright", Math.Max(1, pp / 33)); Cfg.Save(); Engine.Update(); Atk.Brightness(Math.Max(1, pp / 33)); }); } m.Items.Add(br);
            ToolStripMenuItem pf = new ToolStripMenuItem("Profiles"); foreach (string n in ProfileNames()) { string nn = n; pf.DropDownItems.Add(n, null, delegate { ApplyProfile(nn); }); } if (pf.DropDownItems.Count == 0) pf.DropDownItems.Add("(none saved)").Enabled = false; m.Items.Add(pf);
            m.Items.Add(Engine.Paused ? "Resume effect" : "Pause effect", null, delegate { Engine.Paused = !Engine.Paused; });
            m.Items.Add("Lights off", null, delegate { SetFx(""); Atk.Brightness(0); });
            m.Items.Add("Lights on (white)", null, delegate { SetFx(""); Atk.Brightness(3); Atk.Rgb(0, Color.White, 0xeb); });
            m.Items.Add(new ToolStripSeparator()); m.Items.Add("Exit", null, delegate { Quitting = true; Shutdown(); Application.Exit(); });
        }
        public void Shutdown() { try { ui.Stop(); Engine.Stop(); RemoveHook(); SetHotkeys(false); tray.Visible = false; Cfg.Save(); Atk.Close(); } catch { } }
        // ---- profiles
        List<string> ProfileNames() { List<string> l = new List<string>(); foreach (string n in Cfg.S("profiles", "").Split(',')) if (n != "" && n != "__prev") l.Add(n); return l; }
        void RefreshProfiles() { if (profList == null) return; profList.Items.Clear(); foreach (string n in ProfileNames()) profList.Items.Add(n); }
        public void SaveProfile(string n) { foreach (string k in PK) Cfg.Set("prof." + n + "." + k, Cfg.S(k, "")); List<string> l = new List<string>(Cfg.S("profiles", "").Split(',')); if (!l.Contains(n)) l.Add(n); l.RemoveAll(x => x == ""); Cfg.Set("profiles", string.Join(",", l.ToArray())); Cfg.Save(); }
        public void DeleteProfile(string n) { foreach (string k in PK) Cfg.D.Remove("prof." + n + "." + k); List<string> l = new List<string>(Cfg.S("profiles", "").Split(',')); l.Remove(n); Cfg.Set("profiles", string.Join(",", l.ToArray())); Cfg.Save(); }
        public bool ApplyProfile(string n)
        {
            if (!Cfg.D.ContainsKey("prof." + n + ".r") && !Cfg.D.ContainsKey("prof." + n + ".fx")) return false;
            foreach (string k in PK) { string v; if (Cfg.D.TryGetValue("prof." + n + "." + k, out v)) Cfg.Set(k, v); }
            Cfg.Save(); LoadUi(); string fx = Cfg.S("fx", ""); SetFx(fx); if (fx == "") Apply(); return true;
        }
        // ---- periodic: per-app profiles and schedule
        void UiTick()
        {
            try
            {
                if (tray != null) tray.Text = ("Keyboard Light" + (Engine.Active ? " - " + Cfg.S("fx", "") : "")).Substring(0, Math.Min(63, ("Keyboard Light" + (Engine.Active ? " - " + Cfg.S("fx", "") : "")).Length));
                string map = Cfg.S("appmap", ""); string exe = Src.ForegroundExe();
                if (map != "" && exe != "" && exe != "kbdlight.exe" && exe != curApp)
                {
                    curApp = exe; string prof = ""; foreach (string ln in map.Split(';')) { int i = ln.IndexOf('='); if (i > 0 && ln.Substring(0, i).Trim().ToLowerInvariant() == exe) prof = ln.Substring(i + 1).Trim(); }
                    if (prof != "") { if (mappedFrom == "") { SaveProfile("__prev"); mappedFrom = exe; } ApplyProfile(prof); }
                    else if (mappedFrom != "") { ApplyProfile("__prev"); mappedFrom = ""; }
                }
                int now = DateTime.Now.Hour * 60 + DateTime.Now.Minute; int hit = -1;
                for (int i = 1; i <= 3; i++) { if (!Cfg.B("sch" + i + "on", false)) continue; int a = Mins(Cfg.S("sch" + i + "from", "22:00")), b2 = Mins(Cfg.S("sch" + i + "to", "07:00")); bool inW = a <= b2 ? (now >= a && now < b2) : (now >= a || now < b2); if (inW) { hit = i; break; } }
                if (hit != lastSched) { lastSched = hit; if (hit > 0) ApplyProfile(Cfg.S("sch" + hit + "prof", "")); }
                if (fxInfo != null && Cfg.S("fx", "") == "Music (audio level)") fxInfo.Text = "Audio: " + Src.AudioNote;
            }
            catch { }
        }
        static int Mins(string s) { try { string[] p = s.Split(':'); return int.Parse(p[0]) * 60 + int.Parse(p[1]); } catch { return 0; } }
        // ---- hotkeys
        void SetHotkeys(bool on)
        {
            if (!IsHandleCreated) return; if (hotOn) { for (int i = 1; i <= 5; i++) UnregisterHotKey(Handle, i); hotOn = false; }
            if (on) { uint m = 3; RegisterHotKey(Handle, 1, m, 'L'); RegisterHotKey(Handle, 2, m, 0x26); RegisterHotKey(Handle, 3, m, 0x28); RegisterHotKey(Handle, 4, m, 0x27); RegisterHotKey(Handle, 5, m, 'P'); hotOn = true; }
        }
        bool lightsOff;
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x312)
            {
                int id = (int)m.WParam;
                if (id == 1) { lightsOff = !lightsOff; Engine.Paused = lightsOff; Atk.Brightness(lightsOff ? 0 : Cfg.I("bright", 3)); if (!lightsOff && Cfg.S("fx", "") == "") Apply(); }
                else if (id == 2 || id == 3) { int v = Cfg.I("fxbright", 100) + (id == 2 ? 10 : -10); v = Math.Max(5, Math.Min(100, v)); Cfg.Set("fxbright", v); int hw = Math.Max(0, Math.Min(3, (int)Math.Round(v / 33.0))); Cfg.Set("bright", hw); Cfg.Save(); Engine.Update(); Atk.Brightness(hw); }
                else if (id == 4) { int i = Array.IndexOf(Fx.Names, Cfg.S("fx", "")); SetFx(Fx.Names[(i + 1) % Fx.Names.Length]); }
                else if (id == 5) { List<string> l = ProfileNames(); if (l.Count > 0) { int i = l.IndexOf(Cfg.S("lastprof", "")); string n = l[(i + 1) % l.Count]; Cfg.Set("lastprof", n); ApplyProfile(n); } }
            }
            base.WndProc(ref m);
        }
        public void StartHidden() { ShowInTaskbar = false; Opacity = 0; WindowState = FormWindowState.Minimized; Show(); Hide(); Opacity = 1; ShowInTaskbar = true; Slim(); }
    }
}
