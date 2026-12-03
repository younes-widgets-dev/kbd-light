using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Keyboard light control for ASUS TUF laptops that use the ASUS ACPI (ATKACPI) interface.
// Method follows the open-source g-helper project (seerge/g-helper, app/AsusACPI.cs). It only changes LED state and never writes firmware.
namespace KbdLight
{
    static class Atk
    {
        const uint CONTROL_CODE = 0x0022240C, DSTS = 0x53545344, DEVS = 0x53564544;
        public const uint TUF_KB_BRIGHTNESS = 0x00050021, TUF_KB = 0x00100056, TUF_KB2 = 0x0010005a, TUF_KB_STATE = 0x00100057;
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr CreateFile(string n, uint a, uint s, IntPtr sa, uint d, uint f, IntPtr t);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(IntPtr h, uint code, byte[] i, uint il, byte[] o, uint ol, ref uint ret, IntPtr ov);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        static IntPtr h = new IntPtr(-1);
        public static string Last = "";
        public static bool Open()
        {
            if (h != new IntPtr(-1) && h != IntPtr.Zero) return true;
            h = CreateFile(@"\\.\ATKACPI", 0xC0000000, 3, IntPtr.Zero, 3, 0x80, IntPtr.Zero);
            if (h == new IntPtr(-1)) { Last = "ASUS ATK interface not available (error " + Marshal.GetLastWin32Error() + ")"; return false; }
            return true;
        }
        public static void Close() { if (h != new IntPtr(-1)) { CloseHandle(h); h = new IntPtr(-1); } }
        public static byte[] Packet(uint method, byte[] args) { byte[] b = new byte[8 + args.Length]; BitConverter.GetBytes(method).CopyTo(b, 0); BitConverter.GetBytes((uint)args.Length).CopyTo(b, 4); Array.Copy(args, 0, b, 8, args.Length); return b; }
        static byte[] Call(uint method, byte[] args)
        {
            byte[] inb = Packet(method, args), o = new byte[16]; uint ret = 0;
            if (!Open()) return null;
            if (!DeviceIoControl(h, CONTROL_CODE, inb, (uint)inb.Length, o, (uint)o.Length, ref ret, IntPtr.Zero)) { Last = "ATK call failed (error " + Marshal.GetLastWin32Error() + ")"; return null; }
            return o;
        }
        public static int Get(uint dev) { byte[] a = new byte[8]; BitConverter.GetBytes(dev).CopyTo(a, 0); byte[] r = Call(DSTS, a); return r == null ? int.MinValue : BitConverter.ToInt32(r, 0) - 65536; }
        public static byte[] SetArgs(uint dev, byte[] p) { byte[] a = new byte[4 + p.Length]; BitConverter.GetBytes(dev).CopyTo(a, 0); p.CopyTo(a, 4); return a; }
        public static int Set(uint dev, byte[] p) { byte[] r = Call(DEVS, SetArgs(dev, p)); return r == null ? -1 : BitConverter.ToInt32(r, 0); }
        public static int Set(uint dev, int v) { return Set(dev, BitConverter.GetBytes((uint)v)); }
        public static byte[] RgbSetting(int mode, Color c, int speed) { return new byte[] { 0xb4, (byte)mode, c.R, c.G, c.B, (byte)speed }; }
        public static bool Brightness(int level) { return Set(TUF_KB_BRIGHTNESS, 0x80 | (level & 0x7F)) == 1; }
        public static bool Rgb(int mode, Color c, int speed)
        {
            byte[] s = RgbSetting(mode, c, speed); int r = Set(TUF_KB, s);
            if (r != 1) { s[0] = 0xb3; Set(TUF_KB2, s); s[0] = 0xb4; r = Set(TUF_KB2, s); }
            return r == 1;
        }
        public static int PowerState(bool boot, bool awake, bool sleep, bool shutdown)
        {
            int st = 0xbd; if (boot) st |= 0x03 << 16; if (awake) st |= 0x0C << 16; if (sleep) st |= 0x30 << 16; if (shutdown) st |= 0xC0 << 16; st |= 0x01 << 8; return st;
        }
        public static bool Power(bool boot, bool awake, bool sleep, bool shutdown)
        {
            int st = PowerState(boot, awake, sleep, shutdown); if (Set(TUF_KB_STATE, st) == 0) return Set(TUF_KB_STATE, st & ~(0x01 << 8)) == 1; return true;
        }
    }

    static class Cfg
    {
        public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KbdLight");
        static string F { get { return Path.Combine(Dir, "settings.ini"); } }
        public static Dictionary<string, string> D = new Dictionary<string, string>();
        public static void Load() { try { if (File.Exists(F)) foreach (string l in File.ReadAllLines(F)) { int i = l.IndexOf('='); if (i > 0) D[l.Substring(0, i)] = l.Substring(i + 1); } } catch { } }
        public static void Save() { try { Directory.CreateDirectory(Dir); List<string> o = new List<string>(); foreach (var kv in D) o.Add(kv.Key + "=" + kv.Value); File.WriteAllLines(F, o.ToArray()); } catch { } }
        public static int I(string k, int d) { string v; int x; return D.TryGetValue(k, out v) && int.TryParse(v, out x) ? x : d; }
        public static bool B(string k, bool d) { string v; return D.TryGetValue(k, out v) ? v == "1" : d; }
        public static void Set(string k, object v) { D[k] = v is bool ? ((bool)v ? "1" : "0") : v.ToString(); }
    }

    class MainForm : Form
    {
        Panel preview; Color color = Color.FromArgb(255, 0, 0); ComboBox mode, speed; TrackBar bright, r, g, b, swSpeed; Label status, hw; CheckBox cBoot, cAwake, cSleep, cShut, startup;
        System.Windows.Forms.Timer anim = new System.Windows.Forms.Timer(); int phase; string swMode = "";
        static readonly int[] ModeVal = { 0, 1, 2, 10 };
        static readonly int[] SpeedVal = { 0xe1, 0xeb, 0xf5 };
        public MainForm()
        {
            Text = "Keyboard Light (ASUS TUF)"; Width = 560; Height = 800; StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 9.5f); AutoScroll = true;
            int y = 10;
            Label w = new Label(); w.Text = "UNTESTED on your laptop model until you confirm the lights change. Nothing is sent until you press Apply."; w.Left = 12; w.Top = y; w.Width = 520; w.Height = 40; w.ForeColor = Color.DarkRed; Controls.Add(w); y += 46;
            hw = new Label(); hw.Left = 12; hw.Top = y; hw.Width = 520; hw.Height = 44; Controls.Add(hw);
            Button det = new Button(); det.Text = "Check my keyboard (read-only)"; det.Left = 12; det.Top = y + 46; det.Width = 230; det.Height = 30; det.Click += delegate { Detect(); }; Controls.Add(det); y += 86;

            Controls.Add(H("1. Colour (your keyboard has one zone, so one colour for all keys)", y)); y += 26;
            preview = new Panel(); preview.Left = 12; preview.Top = y; preview.Width = 70; preview.Height = 70; preview.BorderStyle = BorderStyle.FixedSingle; preview.BackColor = color; Controls.Add(preview);
            r = Sl(100, y, 255, 255); g = Sl(100, y + 22, 255, 0); b = Sl(100, y + 44, 255, 0);
            Label lr = new Label(); lr.Text = "R"; lr.Left = 88; lr.Top = y + 4; lr.Width = 14; Controls.Add(lr); Label lg = new Label(); lg.Text = "G"; lg.Left = 88; lg.Top = y + 26; lg.Width = 14; Controls.Add(lg); Label lb = new Label(); lb.Text = "B"; lb.Left = 88; lb.Top = y + 48; lb.Width = 14; Controls.Add(lb);
            y += 80; int x = 12; foreach (Color c in new Color[] { Color.Red, Color.OrangeRed, Color.Orange, Color.Yellow, Color.Lime, Color.Cyan, Color.DodgerBlue, Color.Blue, Color.Purple, Color.Magenta, Color.HotPink, Color.White })
            { Color cc = c; Button s = new Button(); s.BackColor = c; s.Left = x; s.Top = y; s.Width = 34; s.Height = 28; s.FlatStyle = FlatStyle.Flat; s.Click += delegate { r.Value = cc.R; g.Value = cc.G; b.Value = cc.B; }; Controls.Add(s); x += 38; }
            y += 40; Button pick = new Button(); pick.Text = "More colours..."; pick.Left = 12; pick.Top = y; pick.Width = 140; pick.Height = 28; pick.Click += delegate { using (ColorDialog d = new ColorDialog()) { d.Color = color; d.FullOpen = true; if (d.ShowDialog() == DialogResult.OK) { r.Value = d.Color.R; g.Value = d.Color.G; b.Value = d.Color.B; } } }; Controls.Add(pick); y += 40;

            Controls.Add(H("2. Effect (built into the keyboard)", y)); y += 26;
            mode = new ComboBox(); mode.DropDownStyle = ComboBoxStyle.DropDownList; mode.Items.AddRange(new object[] { "Static (solid colour)", "Breathing", "Colour cycle", "Strobe (flashing)" }); mode.SelectedIndex = 0; mode.Left = 12; mode.Top = y; mode.Width = 200; Controls.Add(mode);
            speed = new ComboBox(); speed.DropDownStyle = ComboBoxStyle.DropDownList; speed.Items.AddRange(new object[] { "Slow", "Normal", "Fast" }); speed.SelectedIndex = 1; speed.Left = 230; speed.Top = y; speed.Width = 120; Controls.Add(speed); y += 36;
            Controls.Add(H("3. Brightness (0 = off, 3 = full)", y)); y += 26;
            bright = new TrackBar(); bright.Minimum = 0; bright.Maximum = 3; bright.Value = 3; bright.Left = 12; bright.Top = y; bright.Width = 300; Controls.Add(bright); y += 50;

            Button apply = new Button(); apply.Text = "Apply"; apply.Left = 12; apply.Top = y; apply.Width = 140; apply.Height = 36; apply.Click += delegate { StopSw(); Apply(); }; Controls.Add(apply);
            Button reset = new Button(); reset.Text = "Reset (white, full)"; reset.Left = 162; reset.Top = y; reset.Width = 160; reset.Height = 36; reset.Click += delegate { StopSw(); r.Value = 255; g.Value = 255; b.Value = 255; mode.SelectedIndex = 0; bright.Value = 3; Apply(); }; Controls.Add(reset);
            Button off = new Button(); off.Text = "Lights off"; off.Left = 332; off.Top = y; off.Width = 120; off.Height = 36; off.Click += delegate { StopSw(); status.Text = Atk.Brightness(0) ? "Lights off." : "Failed: " + Atk.Last; }; Controls.Add(off); y += 46;
            status = new Label(); status.Left = 12; status.Top = y; status.Width = 520; status.Height = 40; Controls.Add(status); y += 46;

            Controls.Add(H("4. Extra animations (made by this app, experimental)", y)); y += 26;
            Label e = new Label(); e.Text = "The keyboard only has built-in effects above. These are drawn by the app by changing the colour many times a second, so they run only while this app is open."; e.Left = 12; e.Top = y; e.Width = 520; e.Height = 40; Controls.Add(e); y += 44;
            swSpeed = new TrackBar(); swSpeed.Minimum = 1; swSpeed.Maximum = 10; swSpeed.Value = 4; swSpeed.Left = 12; swSpeed.Top = y; swSpeed.Width = 220; Controls.Add(swSpeed); Label sl = new Label(); sl.Text = "speed"; sl.Left = 240; sl.Top = y + 8; Controls.Add(sl); y += 48;
            x = 12; foreach (string n in new string[] { "Rainbow", "Pulse", "Police", "Fire" }) { string nn = n; Button s = new Button(); s.Text = n; s.Left = x; s.Top = y; s.Width = 90; s.Height = 32; s.Click += delegate { StartSw(nn); }; Controls.Add(s); x += 96; }
            Button stop = new Button(); stop.Text = "Stop animation"; stop.Left = x; stop.Top = y; stop.Width = 130; stop.Height = 32; stop.Click += delegate { StopSw(); status.Text = "Animation stopped."; }; Controls.Add(stop); y += 46;

            Controls.Add(H("5. Keep the lights on when (power states)", y)); y += 26;
            cBoot = Cb("Starting up", 12, y, true); cAwake = Cb("Awake", 130, y, true); cSleep = Cb("Sleeping", 220, y, false); cShut = Cb("Shut down", 320, y, false); y += 30;
            Button pw = new Button(); pw.Text = "Apply power-state setting"; pw.Left = 12; pw.Top = y; pw.Width = 200; pw.Height = 30; pw.Click += delegate { status.Text = Atk.Power(cBoot.Checked, cAwake.Checked, cSleep.Checked, cShut.Checked) ? "Power-state setting sent." : "Failed: " + Atk.Last; }; Controls.Add(pw); y += 44;
            startup = new CheckBox(); startup.Text = "Apply my colour and effect when I sign in to Windows"; startup.Left = 12; startup.Top = y; startup.Width = 480; startup.Checked = Startup(); startup.Click += delegate { SetStartup(startup.Checked); Save(); }; Controls.Add(startup); y += 34;
            Label n2 = new Label(); n2.Text = "Armoury Crate / Aura Service can overwrite these lights while they run. If the colour does not change, close Armoury Crate and press Apply again."; n2.Left = 12; n2.Top = y; n2.Width = 520; n2.Height = 44; Controls.Add(n2);
            r.ValueChanged += delegate { Col(); }; g.ValueChanged += delegate { Col(); }; b.ValueChanged += delegate { Col(); };
            anim.Tick += delegate { Tick(); }; Load(); FormClosed += delegate { anim.Stop(); Atk.Close(); };
        }
        Label H(string t, int y) { Label l = new Label(); l.Text = t; l.Left = 12; l.Top = y; l.Width = 520; l.Font = new Font(Font, FontStyle.Bold); return l; }
        TrackBar Sl(int x, int y, int max, int v) { TrackBar t = new TrackBar(); t.Minimum = 0; t.Maximum = max; t.Value = v; t.Left = x; t.Top = y; t.Width = 300; t.Height = 22; t.TickStyle = TickStyle.None; Controls.Add(t); return t; }
        CheckBox Cb(string t, int x, int y, bool c) { CheckBox k = new CheckBox(); k.Text = t; k.Left = x; k.Top = y; k.Width = 100; k.Checked = c; Controls.Add(k); return k; }
        void Col() { color = Color.FromArgb(r.Value, g.Value, b.Value); preview.BackColor = color; }
        void Detect()
        {
            StringBuilder s = new StringBuilder();
            if (!Atk.Open()) { hw.Text = Atk.Last + ". Lights cannot be controlled from here."; return; }
            int br = Atk.Get(Atk.TUF_KB_BRIGHTNESS), kb = Atk.Get(Atk.TUF_KB), kb2 = Atk.Get(Atk.TUF_KB2), st = Atk.Get(Atk.TUF_KB_STATE);
            hw.Text = "Brightness register: " + (br >= 0 ? "supported, now " + (br & 0x7F) : "not supported") + ".  RGB register: " + (kb >= 0 ? "supported" : "not reported") + "/" + (kb2 >= 0 ? "alt supported" : "alt not reported") + ".  Power-state register: " + (st >= 0 ? "supported" : "not reported") + ".";
            if (br >= 0 && Cfg.I("origBright", -1) < 0) { Cfg.Set("origBright", br & 0x7F); Cfg.Save(); }
        }
        void Apply()
        {
            Col(); int sp = SpeedVal[speed.SelectedIndex]; int m = ModeVal[mode.SelectedIndex];
            bool a = Atk.Brightness(bright.Value); bool c = Atk.Rgb(m, color, sp);
            status.Text = (a && c) ? "Sent. Look at the keyboard: is it " + mode.Text + " in your colour?" : "Not confirmed by the laptop (" + (Atk.Last == "" ? "it replied 'not accepted'" : Atk.Last) + "). Brightness " + (a ? "OK" : "failed") + ", colour " + (c ? "OK" : "failed") + ".";
            Save();
        }
        void Save() { Cfg.Set("r", r.Value); Cfg.Set("g", g.Value); Cfg.Set("b", b.Value); Cfg.Set("mode", mode.SelectedIndex); Cfg.Set("speed", speed.SelectedIndex); Cfg.Set("bright", bright.Value); Cfg.Set("boot", cBoot.Checked); Cfg.Set("awake", cAwake.Checked); Cfg.Set("sleep", cSleep.Checked); Cfg.Set("shut", cShut.Checked); Cfg.Save(); }
        void Load() { Cfg.Load(); r.Value = Math.Min(255, Cfg.I("r", 255)); g.Value = Math.Min(255, Cfg.I("g", 0)); b.Value = Math.Min(255, Cfg.I("b", 0)); mode.SelectedIndex = Math.Max(0, Math.Min(3, Cfg.I("mode", 0))); speed.SelectedIndex = Math.Max(0, Math.Min(2, Cfg.I("speed", 1))); bright.Value = Math.Max(0, Math.Min(3, Cfg.I("bright", 3))); cBoot.Checked = Cfg.B("boot", true); cAwake.Checked = Cfg.B("awake", true); cSleep.Checked = Cfg.B("sleep", false); cShut.Checked = Cfg.B("shut", false); Col(); }
        // software animations
        void StartSw(string n) { swMode = n; phase = 0; Atk.Brightness(bright.Value); anim.Interval = 220 - swSpeed.Value * 18; anim.Start(); status.Text = "Animation: " + n + " (running while this app is open)."; }
        void StopSw() { anim.Stop(); swMode = ""; }
        void Tick()
        {
            phase++; Color c;
            if (swMode == "Rainbow") c = Hsv((phase * 6) % 360, 1, 1);
            else if (swMode == "Pulse") { double k = (Math.Sin(phase / 6.0) + 1) / 2; c = Color.FromArgb((int)(color.R * k), (int)(color.G * k), (int)(color.B * k)); }
            else if (swMode == "Police") c = (phase / 3) % 2 == 0 ? Color.Red : Color.Blue;
            else { Random rnd = new Random(phase); c = Color.FromArgb(255, 60 + rnd.Next(90), 0); }
            Atk.Rgb(0, c, 0xeb); preview.BackColor = c;
        }
        static Color Hsv(double h, double s, double v) { int hi = (int)(h / 60) % 6; double f = h / 60 - Math.Floor(h / 60); int vv = (int)(v * 255), p = (int)(v * (1 - s) * 255), q = (int)(v * (1 - f * s) * 255), t = (int)(v * (1 - (1 - f) * s) * 255); switch (hi) { case 0: return Color.FromArgb(vv, t, p); case 1: return Color.FromArgb(q, vv, p); case 2: return Color.FromArgb(p, vv, t); case 3: return Color.FromArgb(p, q, vv); case 4: return Color.FromArgb(t, p, vv); default: return Color.FromArgb(vv, p, q); } }
        static string Sch(string args) { try { var p = new System.Diagnostics.ProcessStartInfo("schtasks.exe", args); p.CreateNoWindow = true; p.UseShellExecute = false; p.RedirectStandardOutput = true; using (var q = System.Diagnostics.Process.Start(p)) { string o = q.StandardOutput.ReadToEnd(); q.WaitForExit(15000); return o + "|" + q.ExitCode; } } catch (Exception ex) { return "ERR " + ex.Message; } }
        static bool Startup() { return Sch("/query /tn KbdLight_Apply").EndsWith("|0"); }
        static void SetStartup(bool on) { if (on) Sch("/create /tn KbdLight_Apply /tr \"\\\"" + Application.ExecutablePath + "\\\" --apply\" /sc onlogon /rl highest /f"); else Sch("/delete /tn KbdLight_Apply /f"); }
        public static void ApplySaved() { Cfg.Load(); Thread.Sleep(8000); Color c = Color.FromArgb(Cfg.I("r", 255), Cfg.I("g", 0), Cfg.I("b", 0)); int sp = SpeedVal[Math.Max(0, Math.Min(2, Cfg.I("speed", 1)))], m = ModeVal[Math.Max(0, Math.Min(3, Cfg.I("mode", 0)))]; Atk.Brightness(Cfg.I("bright", 3)); Atk.Rgb(m, c, sp); Atk.Close(); }
    }

    static class Program
    {
        [STAThread] static void Main(string[] a)
        {
            if (a.Length > 0 && a[0] == "--apply") { MainForm.ApplySaved(); return; }
            if (a.Length > 0 && a[0] == "--selftest") { SelfTest(); return; }
            Application.EnableVisualStyles();
            if (a.Length > 1 && a[0] == "--shot") { MainForm f = new MainForm(); f.Height = 1000; f.Show(); Application.DoEvents(); Thread.Sleep(500); Application.DoEvents(); using (Bitmap bm = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bm, new Rectangle(0, 0, f.Width, f.Height)); bm.Save(a[1]); } return; }
            Application.Run(new MainForm());
        }
        static void SelfTest()
        {
            StringBuilder o = new StringBuilder();
            byte[] p = Atk.Packet(0x53564544, Atk.SetArgs(Atk.TUF_KB, Atk.RgbSetting(1, Color.FromArgb(1, 2, 3), 0xeb)));
            o.AppendLine("RESULT packet " + BitConverter.ToString(p));
            o.AppendLine("RESULT packet-expected=" + (BitConverter.ToString(p) == "44-45-56-53-0A-00-00-00-56-00-10-00-B4-01-01-02-03-EB"));
            o.AppendLine("RESULT power-state boot+awake=0x" + Atk.PowerState(true, true, false, false).ToString("X"));
            bool opened = Atk.Open(); o.AppendLine("RESULT atk-open=" + opened + " msg=" + Atk.Last);
            int d = Atk.Get(Atk.TUF_KB_BRIGHTNESS); o.AppendLine("RESULT get-no-hardware=" + (d == int.MinValue ? "handled" : d.ToString()));
            Cfg.Set("r", 12); Cfg.Save(); Cfg.D.Clear(); Cfg.Load(); o.AppendLine("RESULT settings-roundtrip=" + (Cfg.I("r", 0) == 12)); Cfg.Set("r", 255); Cfg.Save();
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "kbdlight-selftest.txt"), o.ToString());
        }
    }
}
