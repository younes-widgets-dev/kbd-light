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
        NotifyIcon tray; public bool Quitting; System.Windows.Forms.Timer ui = new System.Windows.Forms.Timer();
        string curApp = "", mappedFrom = ""; int lastSched = -1; bool hotOn;
        static readonly string[] PK = { "r", "g", "b", "mode", "speed", "bright", "fx", "fxspeed", "fxbright", "fxcurve", "fxmin", "c2r", "c2g", "c2b", "keys", "sunmin", "templo", "temphi", "gain", "typedecay", "smooth", "keyfade", "fxint", "fxrand", "fxdir", "fxpal", "fxtrans", "playlist", "pal", "immode", "imsens", "imdecay", "adrate", "adsmooth", "adboost", "fade", "fadems", "fadesteps" };
        public void SetFx(string name)
        {
            Fader.Cancel(); Cfg.Set("fx", name); Cfg.Save(); Engine.Refresh(); if (name != "") Engine.Paused = false;
            if (name != "") { Engine.Start(); if (Atk.Open()) Atk.Brightness(Cfg.I("bright", 3)); }
            if (name == "Typing") InstallHook(); else RemoveHook();
            if (name != "") Cfg.Set("fxlast", name);
            if (status != null) status.Text = name == "" ? "App-made effect stopped." : "Effect: " + name + " (runs while this app is open, also in the tray).";
            if (built) { RefreshTiles(); UpdateOpts(); }
        }
        void InstallHook() { if (hook != IntPtr.Zero) return; hookProc = delegate (int n, IntPtr w, IntPtr l) { if (n >= 0 && (int)w == 0x100) Fx.NoteKey(); return CallNextHookEx(hook, n, w, l); }; hook = SetWindowsHookEx(13, hookProc, GetModuleHandle(null), 0); }
        void RemoveHook() { if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; } }
        void AfterOpt(string key) { if (key == "hotkeys") SetHotkeys(Cfg.B("hotkeys", true)); }
        void BuildTray()
        {
            tray = new NotifyIcon(); tray.Icon = MakeIcon(); tray.Text = "Keyboard Light"; tray.Visible = true; tray.DoubleClick += delegate { ShowMain(); };
            ContextMenuStrip cm = new ContextMenuStrip(); cm.Opening += delegate { BuildMenu(cm); }; tray.ContextMenuStrip = cm;
            Engine.OnError = delegate (string m) { try { BeginInvoke(new Action(delegate { if (status != null) status.Text = m; tray.ShowBalloonTip(5000, "Keyboard Light", m, ToolTipIcon.Warning); if (built) { RefreshTiles(); UpdateOpts(); } })); } catch { } };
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
            ToolStripMenuItem e = new ToolStripMenuItem("Effect"); e.DropDownItems.Add("None (hardware colour)", null, delegate { SetFx(""); Apply(); }); foreach (string n in Fx.Visible) { string nn = n; ToolStripMenuItem it = new ToolStripMenuItem(n, null, delegate { SetFx(nn); }); it.Checked = Cfg.S("fx", "") == n; e.DropDownItems.Add(it); } m.Items.Add(e);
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
        public void SaveProfile(string n) { foreach (string k in PK) Cfg.Set("prof." + n + "." + k, Cfg.S(k, "")); List<string> l = new List<string>(Cfg.S("profiles", "").Split(',')); if (!l.Contains(n)) l.Add(n); l.RemoveAll(x => x == ""); Cfg.Set("profiles", string.Join(",", l.ToArray())); Cfg.Save(); }
        public void DeleteProfile(string n) { foreach (string k in PK) Cfg.D.Remove("prof." + n + "." + k); List<string> l = new List<string>(Cfg.S("profiles", "").Split(',')); l.Remove(n); Cfg.Set("profiles", string.Join(",", l.ToArray())); Cfg.Save(); }
        public bool ApplyProfile(string n)
        {
            if (!Cfg.D.ContainsKey("prof." + n + ".r") && !Cfg.D.ContainsKey("prof." + n + ".fx")) return false;
            foreach (string k in PK) { string v; if (Cfg.D.TryGetValue("prof." + n + "." + k, out v)) Cfg.Set(k, v); }
            Cfg.Save(); RefreshUi(); string fx = Cfg.S("fx", ""); SetFx(fx); if (fx == "") Apply(); return true;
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
                else if (id == 4) { string[] vn = Fx.Visible; int i = Array.IndexOf(vn, Cfg.S("fx", "")); SetFx(vn[(i + 1) % vn.Length]); }
                else if (id == 5) { List<string> l = ProfileNames(); if (l.Count > 0) { int i = l.IndexOf(Cfg.S("lastprof", "")); string n = l[(i + 1) % l.Count]; Cfg.Set("lastprof", n); ApplyProfile(n); } }
            }
            base.WndProc(ref m);
        }
        public void StartHidden() { ShowInTaskbar = false; Opacity = 0; WindowState = FormWindowState.Minimized; suppressBuild = true; Show(); Hide(); suppressBuild = false; Opacity = 1; ShowInTaskbar = true; Slim(); }
    }
}
