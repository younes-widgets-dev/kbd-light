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
    class StatusProxy { public Action<string> On; string t = ""; public string Text { get { return t; } set { t = value; if (On != null) On(value); } } }

    partial class MainForm : Form
    {
        public static readonly string[] ModeNames = { "Static (solid colour)", "Breathing", "Colour cycle", "Strobe (flashing)" };
        static readonly int[] ModeVal = { 0, 1, 2, 10 };
        static readonly int[] SpeedVal = { 0xe1, 0xeb, 0xf5 };
        public StatusProxy status = new StatusProxy(); bool built, suppressBuild; Color lastSent = Color.Empty; bool livePending;
        System.Windows.Forms.Timer uiT = new System.Windows.Forms.Timer(), liveT = new System.Windows.Forms.Timer();
        Lbl titleL, statusL; Strip strip; Nav nav; Scr[] pages; int curPage;

        public static float ScaleNow(Control c)
        {
            string e = Environment.GetEnvironmentVariable("KBD_SCALE"); float f;
            if (!string.IsNullOrEmpty(e) && float.TryParse(e, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) && f >= 0.5f) return f;
            try { return Math.Max(1f, c.DeviceDpi / 96f); } catch { return 1f; }
        }
        public MainForm()
        {
            Th.Sc = ScaleNow(this); Text = "Keyboard Light (ASUS TUF)  |  إضاءة الكيبورد"; BackColor = Th.Bg; ForeColor = Th.Text; Font = new Font("Segoe UI", 9f); StartPosition = FormStartPosition.CenterScreen; Icon = MakeIcon();
            SetSize(); Cfg.Load(); status.On = delegate (string s) { if (statusL != null) { statusL.Text = s; statusL.Invalidate(); } };
            int lr = Cfg.I("lr", -1); if (lr >= 0) lastSent = Color.FromArgb(lr, Cfg.I("lg", 0), Cfg.I("lb", 0));
            BuildTray();
            VisibleChanged += delegate { if (Visible && !built && !suppressBuild) BuildUi(); Timers(); };
            Resize += delegate { Timers(); if (built) LayoutMain(); };
            DpiChanged += delegate (object s, DpiChangedEventArgs e) { if (!built) { Th.Sc = ScaleNow(this); return; } Th.Sc = ScaleNow(this); Th.ClearFonts(); RefreshUi(); };
            uiT.Interval = 120; uiT.Tick += delegate { if (strip != null) strip.Tick(); };
            liveT.Interval = 90; liveT.Tick += delegate { LiveTick(); };
        }
        void SetSize()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea; int w = Math.Min(Th.Dp(820), (int)(wa.Width * 0.95)), h = Math.Min(Th.Dp(900), (int)(wa.Height * 0.95));
            if (Environment.GetEnvironmentVariable("KBD_SCALE") != null) { w = Th.Dp(820); h = Th.Dp(900); }
            ClientSize = new Size(w, h); MinimumSize = new Size(Math.Min(Th.Dp(560), w), Math.Min(Th.Dp(560), h));
        }
        void Timers() { bool on = Visible && built && WindowState != FormWindowState.Minimized; uiT.Enabled = on; liveT.Enabled = on; }

        // ---- colour state
        public Color Cur() { return Color.FromArgb(Math.Min(255, Cfg.I("r", 255)), Math.Min(255, Cfg.I("g", 0)), Math.Min(255, Cfg.I("b", 0))); }
        public void StoreColor(Color c) { Cfg.Set("r", c.R); Cfg.Set("g", c.G); Cfg.Set("b", c.B); Engine.Update(); }
        void LiveTick()
        {
            if (!livePending) return; livePending = false; if (!Cfg.B("live", false) || Cfg.S("fx", "") != "" || Cfg.I("mode", 0) != 0) return;
            Color t = Cur(); Color from = lastSent.A == 0 ? t : lastSent; Fader.To(from, t, Math.Min(Cfg.I("fadems", 600), 250), 16, delegate (Color c) { return Atk.Rgb(0, c, 0xeb); }, delegate (Color c) { lastSent = c; });
        }
        public void Apply()
        {
            Color t = Cur(); int sp = SpeedVal[Math.Max(0, Math.Min(2, Cfg.I("speed", 1)))]; int mi = Math.Max(0, Math.Min(3, Cfg.I("mode", 0))); int m = ModeVal[mi];
            Fader.Cancel(); bool a = Atk.Brightness(Cfg.I("bright", 3)); int ms = Cfg.I("fadems", 600); int steps = Cfg.I("fadesteps", 60);
            bool fade = Cfg.B("fade", true) && m == 0 && lastSent.A != 0 && ms >= 30 && lastSent.ToArgb() != t.ToArgb();
            if (fade)
            {
                Fader.To(lastSent, t, ms, steps, delegate (Color c) { return Atk.Rgb(0, c, 0xeb); }, delegate (Color c) { lastSent = c; Cfg.Set("lr", c.R); Cfg.Set("lg", c.G); Cfg.Set("lb", c.B); Cfg.Save(); });
                status.Text = "Fading smoothly (" + Fader.LastSteps + " steps over " + ms + " ms). Look at the keyboard: is it " + ModeNames[mi] + " in your colour?";
            }
            else
            {
                bool c = Atk.Rgb(m, t, sp); if (c) { lastSent = t; Cfg.Set("lr", t.R); Cfg.Set("lg", t.G); Cfg.Set("lb", t.B); }
                status.Text = (a && c) ? "Sent. Look at the keyboard: is it " + ModeNames[mi] + " in your colour?" : "Not confirmed by the laptop (" + (Atk.Last == "" ? "it replied 'not accepted'" : Atk.Last) + "). Brightness " + (a ? "OK" : "failed") + ", colour " + (c ? "OK" : "failed") + ".";
            }
            Cfg.Save();
        }
        void Detect()
        {
            if (!Atk.Open()) { SetHw(Atk.Last + ". Lights cannot be controlled from here."); return; }
            int br = Atk.Get(Atk.TUF_KB_BRIGHTNESS), kb = Atk.Get(Atk.TUF_KB), kb2 = Atk.Get(Atk.TUF_KB2), st = Atk.Get(Atk.TUF_KB_STATE);
            SetHw("Brightness register: " + (br >= 0 ? "supported, now " + (br & 0x7F) : "not supported") + ".  RGB register: " + (kb >= 0 ? "supported" : "not reported") + "/" + (kb2 >= 0 ? "alt supported" : "alt not reported") + ".  Power-state register: " + (st >= 0 ? "supported" : "not reported") + ".");
            if (br >= 0 && Cfg.I("origBright", -1) < 0) { Cfg.Set("origBright", br & 0x7F); Cfg.Save(); }
        }
        static string Sch(string args) { try { var p = new System.Diagnostics.ProcessStartInfo("schtasks.exe", args); p.CreateNoWindow = true; p.UseShellExecute = false; p.RedirectStandardOutput = true; using (var q = System.Diagnostics.Process.Start(p)) { string o = q.StandardOutput.ReadToEnd(); q.WaitForExit(15000); return o + "|" + q.ExitCode; } } catch (Exception ex) { return "ERR " + ex.Message; } }
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", ApprKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        public static bool Startup() { try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("KbdLight") != null; } catch { return false; } }
        public static void SetStartup(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (on) k.SetValue("KbdLight", "\"" + Application.ExecutablePath + "\" --apply"); else k.DeleteValue("KbdLight", false); }
                if (on) using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ApprKey)) k.SetValue("KbdLight", new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
            }
            catch { }
            if (!on) Sch("/delete /tn KbdLight_Apply /f");
        }
        // Turn start-with-Windows on the first time the app runs (user can switch it off in Options). Also repairs a moved exe path.
        public static void InitStartup()
        {
            try { if (!Cfg.B("autostart_init", false)) { SetStartup(true); Cfg.Set("autostart_init", true); Cfg.Save(); } else if (Startup()) SetStartup(true); } catch { }
        }
        public void Save() { Cfg.Save(); }
    }
}
