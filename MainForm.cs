using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
namespace KbdLight
{
    partial class MainForm : Form
    {
        Panel preview; Color color = Color.FromArgb(255, 0, 0); ComboBox mode, speed; TrackBar bright, r, g, b, swSpeed; Label status, hw; CheckBox cBoot, cAwake, cSleep, cShut, startup;
        Panel P = new Panel();
        static readonly int[] ModeVal = { 0, 1, 2, 10 };
        static readonly int[] SpeedVal = { 0xe1, 0xeb, 0xf5 };
        public MainForm()
        {
            Text = "Keyboard Light (ASUS TUF)"; Width = 600; Height = 860; StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 9.5f); P.Dock = DockStyle.Fill; P.AutoScroll = true;
            int y = 10;
            Label w = new Label(); w.Text = "UNTESTED on your laptop model until you confirm the lights change. Nothing is sent until you press Apply."; w.Left = 12; w.Top = y; w.Width = 520; w.Height = 40; w.ForeColor = Color.DarkRed; P.Controls.Add(w); y += 46;
            hw = new Label(); hw.Left = 12; hw.Top = y; hw.Width = 520; hw.Height = 44; P.Controls.Add(hw);
            Button det = new Button(); det.Text = "Check my keyboard (read-only)"; det.Left = 12; det.Top = y + 46; det.Width = 230; det.Height = 30; det.Click += delegate { Detect(); }; P.Controls.Add(det); y += 86;

            P.Controls.Add(H("1. Colour (your keyboard has one zone, so one colour for all keys)", y)); y += 26;
            preview = new Panel(); preview.Left = 12; preview.Top = y; preview.Width = 70; preview.Height = 70; preview.BorderStyle = BorderStyle.FixedSingle; preview.BackColor = color; P.Controls.Add(preview);
            r = Sl(100, y, 255, 255); g = Sl(100, y + 22, 255, 0); b = Sl(100, y + 44, 255, 0);
            Label lr = new Label(); lr.Text = "R"; lr.Left = 88; lr.Top = y + 4; lr.Width = 14; P.Controls.Add(lr); Label lg = new Label(); lg.Text = "G"; lg.Left = 88; lg.Top = y + 26; lg.Width = 14; P.Controls.Add(lg); Label lb = new Label(); lb.Text = "B"; lb.Left = 88; lb.Top = y + 48; lb.Width = 14; P.Controls.Add(lb);
            y += 80; int x = 12; foreach (Color c in new Color[] { Color.Red, Color.OrangeRed, Color.Orange, Color.Yellow, Color.Lime, Color.Cyan, Color.DodgerBlue, Color.Blue, Color.Purple, Color.Magenta, Color.HotPink, Color.White })
            { Color cc = c; Button s = new Button(); s.BackColor = c; s.Left = x; s.Top = y; s.Width = 34; s.Height = 28; s.FlatStyle = FlatStyle.Flat; s.Click += delegate { r.Value = cc.R; g.Value = cc.G; b.Value = cc.B; }; P.Controls.Add(s); x += 38; }
            y += 40; Button pick = new Button(); pick.Text = "More colours..."; pick.Left = 12; pick.Top = y; pick.Width = 140; pick.Height = 28; pick.Click += delegate { using (ColorDialog d = new ColorDialog()) { d.Color = color; d.FullOpen = true; if (d.ShowDialog() == DialogResult.OK) { r.Value = d.Color.R; g.Value = d.Color.G; b.Value = d.Color.B; } } }; P.Controls.Add(pick); y += 40;

            P.Controls.Add(H("2. Effect (built into the keyboard)", y)); y += 26;
            mode = new ComboBox(); mode.DropDownStyle = ComboBoxStyle.DropDownList; mode.Items.AddRange(new object[] { "Static (solid colour)", "Breathing", "Colour cycle", "Strobe (flashing)" }); mode.SelectedIndex = 0; mode.Left = 12; mode.Top = y; mode.Width = 200; P.Controls.Add(mode);
            speed = new ComboBox(); speed.DropDownStyle = ComboBoxStyle.DropDownList; speed.Items.AddRange(new object[] { "Slow", "Normal", "Fast" }); speed.SelectedIndex = 1; speed.Left = 230; speed.Top = y; speed.Width = 120; P.Controls.Add(speed); y += 36;
            P.Controls.Add(H("3. Brightness (0 = off, 3 = full)", y)); y += 26;
            bright = new TrackBar(); bright.Minimum = 0; bright.Maximum = 3; bright.Value = 3; bright.Left = 12; bright.Top = y; bright.Width = 300; P.Controls.Add(bright); y += 50;

            Button apply = new Button(); apply.Text = "Apply"; apply.Left = 12; apply.Top = y; apply.Width = 140; apply.Height = 36; apply.Click += delegate { SetFx(""); Apply(); }; P.Controls.Add(apply);
            Button reset = new Button(); reset.Text = "Reset (white, full)"; reset.Left = 162; reset.Top = y; reset.Width = 160; reset.Height = 36; reset.Click += delegate { SetFx(""); r.Value = 255; g.Value = 255; b.Value = 255; mode.SelectedIndex = 0; bright.Value = 3; Apply(); }; P.Controls.Add(reset);
            Button off = new Button(); off.Text = "Lights off"; off.Left = 332; off.Top = y; off.Width = 120; off.Height = 36; off.Click += delegate { SetFx(""); status.Text = Atk.Brightness(0) ? "Lights off." : "Failed: " + Atk.Last; }; P.Controls.Add(off); y += 46;
            status = new Label(); status.Left = 12; status.Top = y; status.Width = 520; status.Height = 40; P.Controls.Add(status); y += 46;

            P.Controls.Add(H("4. Extra animations (made by this app, experimental)", y)); y += 26;
            Label e = new Label(); e.Text = "The keyboard only has built-in effects above. These are drawn by the app by changing the colour many times a second, so they run only while this app is open."; e.Left = 12; e.Top = y; e.Width = 520; e.Height = 40; P.Controls.Add(e); y += 44;
            swSpeed = new TrackBar(); swSpeed.Minimum = 1; swSpeed.Maximum = 10; swSpeed.Value = 4; swSpeed.Left = 12; swSpeed.Top = y; swSpeed.Width = 220; P.Controls.Add(swSpeed); Label sl = new Label(); sl.Text = "speed"; sl.Left = 240; sl.Top = y + 8; P.Controls.Add(sl); y += 48;
            x = 12; foreach (string n in new string[] { "Rainbow", "Pulse", "Police", "Fire" }) { string nn = n; Button s = new Button(); s.Text = n; s.Left = x; s.Top = y; s.Width = 90; s.Height = 32; s.Click += delegate { SetFx(nn); }; P.Controls.Add(s); x += 96; }
            Button stop = new Button(); stop.Text = "Stop animation"; stop.Left = x; stop.Top = y; stop.Width = 130; stop.Height = 32; stop.Click += delegate { SetFx(""); status.Text = "Animation stopped."; }; P.Controls.Add(stop); y += 46;

            P.Controls.Add(H("5. Keep the lights on when (power states)", y)); y += 26;
            cBoot = Cb("Starting up", 12, y, true); cAwake = Cb("Awake", 130, y, true); cSleep = Cb("Sleeping", 220, y, false); cShut = Cb("Shut down", 320, y, false); y += 30;
            Button pw = new Button(); pw.Text = "Apply power-state setting"; pw.Left = 12; pw.Top = y; pw.Width = 200; pw.Height = 30; pw.Click += delegate { status.Text = Atk.Power(cBoot.Checked, cAwake.Checked, cSleep.Checked, cShut.Checked) ? "Power-state setting sent." : "Failed: " + Atk.Last; }; P.Controls.Add(pw); y += 44;
            startup = new CheckBox(); startup.Text = "Apply my colour and effect when I sign in to Windows"; startup.Left = 12; startup.Top = y; startup.Width = 480; startup.Checked = Startup(); startup.Click += delegate { SetStartup(startup.Checked); Save(); }; P.Controls.Add(startup); y += 34;
            Label n2 = new Label(); n2.Text = "Armoury Crate / Aura Service can overwrite these lights while they run. If the colour does not change, close Armoury Crate and press Apply again."; n2.Left = 12; n2.Top = y; n2.Width = 520; n2.Height = 44; P.Controls.Add(n2);
            r.ValueChanged += delegate { Col(); }; g.ValueChanged += delegate { Col(); }; b.ValueChanged += delegate { Col(); };
            Load(); BuildTabs();
        }
        Label H(string t, int y) { Label l = new Label(); l.Text = t; l.Left = 12; l.Top = y; l.Width = 520; l.Font = new Font(Font, FontStyle.Bold); return l; }
        TrackBar Sl(int x, int y, int max, int v) { TrackBar t = new TrackBar(); t.Minimum = 0; t.Maximum = max; t.Value = v; t.Left = x; t.Top = y; t.Width = 300; t.Height = 22; t.TickStyle = TickStyle.None; P.Controls.Add(t); return t; }
        CheckBox Cb(string t, int x, int y, bool c) { CheckBox k = new CheckBox(); k.Text = t; k.Left = x; k.Top = y; k.Width = 100; k.Checked = c; P.Controls.Add(k); return k; }
        bool loading; void Col() { color = Color.FromArgb(r.Value, g.Value, b.Value); preview.BackColor = color; if (!loading) { Cfg.Set("r", color.R); Cfg.Set("g", color.G); Cfg.Set("b", color.B); Engine.Update(); } }
        void Detect()
        {
            StringBuilder s = new StringBuilder();
            if (!Atk.Open()) { hw.Text = Atk.Last + ". Lights cannot be controlled from here."; return; }
            int br = Atk.Get(Atk.TUF_KB_BRIGHTNESS), kb = Atk.Get(Atk.TUF_KB), kb2 = Atk.Get(Atk.TUF_KB2), st = Atk.Get(Atk.TUF_KB_STATE);
            hw.Text = "Brightness register: " + (br >= 0 ? "supported, now " + (br & 0x7F) : "not supported") + ".  RGB register: " + (kb >= 0 ? "supported" : "not reported") + "/" + (kb2 >= 0 ? "alt supported" : "alt not reported") + ".  Power-state register: " + (st >= 0 ? "supported" : "not reported") + ".";
            if (br >= 0 && Cfg.I("origBright", -1) < 0) { Cfg.Set("origBright", br & 0x7F); Cfg.Save(); }
        }
        public void Apply()
        {
            Col(); int sp = SpeedVal[speed.SelectedIndex]; int m = ModeVal[mode.SelectedIndex];
            bool a = Atk.Brightness(bright.Value); bool c = Atk.Rgb(m, color, sp);
            status.Text = (a && c) ? "Sent. Look at the keyboard: is it " + mode.Text + " in your colour?" : "Not confirmed by the laptop (" + (Atk.Last == "" ? "it replied 'not accepted'" : Atk.Last) + "). Brightness " + (a ? "OK" : "failed") + ", colour " + (c ? "OK" : "failed") + ".";
            Save();
        }
        void Save() { Cfg.Set("r", r.Value); Cfg.Set("g", g.Value); Cfg.Set("b", b.Value); Cfg.Set("mode", mode.SelectedIndex); Cfg.Set("speed", speed.SelectedIndex); Cfg.Set("bright", bright.Value); Cfg.Set("boot", cBoot.Checked); Cfg.Set("awake", cAwake.Checked); Cfg.Set("sleep", cSleep.Checked); Cfg.Set("shut", cShut.Checked); Cfg.Save(); }
        public void LoadUi() { loading = true; Load2(); loading = false; Col(); }
        void Load() { loading = true; Cfg.Load(); Load2(); loading = false; Col(); }
        void Load2() { r.Value = Math.Min(255, Cfg.I("r", 255)); g.Value = Math.Min(255, Cfg.I("g", 0)); b.Value = Math.Min(255, Cfg.I("b", 0)); mode.SelectedIndex = Math.Max(0, Math.Min(3, Cfg.I("mode", 0))); speed.SelectedIndex = Math.Max(0, Math.Min(2, Cfg.I("speed", 1))); bright.Value = Math.Max(0, Math.Min(3, Cfg.I("bright", 3))); cBoot.Checked = Cfg.B("boot", true); cAwake.Checked = Cfg.B("awake", true); cSleep.Checked = Cfg.B("sleep", false); cShut.Checked = Cfg.B("shut", false); }
        static string Sch(string args) { try { var p = new System.Diagnostics.ProcessStartInfo("schtasks.exe", args); p.CreateNoWindow = true; p.UseShellExecute = false; p.RedirectStandardOutput = true; using (var q = System.Diagnostics.Process.Start(p)) { string o = q.StandardOutput.ReadToEnd(); q.WaitForExit(15000); return o + "|" + q.ExitCode; } } catch (Exception ex) { return "ERR " + ex.Message; } }
        static bool Startup() { return Sch("/query /tn KbdLight_Apply").EndsWith("|0"); }
        static void SetStartup(bool on) { if (on) Sch("/create /tn KbdLight_Apply /tr \"\\\"" + Application.ExecutablePath + "\\\" --apply\" /sc onlogon /rl highest /f"); else Sch("/delete /tn KbdLight_Apply /f"); }
    }

}
