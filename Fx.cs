using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KbdLight
{
    // Immutable snapshot of settings, rebuilt from Cfg when anything changes. The engine thread only reads it.
    class Snap
    {
        public string Fx = ""; public int Speed = 5, Bright = 100, Curve = 0, Min = 0, TickMs = 100, MaxCps = 8, IdleMin = 0, NightCap = 40, SunMin = 10, TempLo = 45, TempHi = 90, Gain = 100, TypeDecay = 500;
        public int ImMode, ImSens = 25, ImDecay, AdRate = 3, AdSmooth = 40, AdBoost = 30; public int Int = 5, Rand = 30, Dir = 0, PalIdx = 11; public double Trans = 2; public Color[] PalCustom; public List<KeyValuePair<string, double>> Play = new List<KeyValuePair<string, double>>();
        public Color C1 = Color.Red, C2 = Color.White, Caps = Color.White; public bool Smooth = true, BatDim, NightOn, CapsInd, KeyFade = true; public int NightFrom = 22 * 60, NightTo = 7 * 60;
        public List<KeyValuePair<Color, double>> Keys = new List<KeyValuePair<Color, double>>();
        public static Color Hex(string s, Color d) { try { s = s.Trim().TrimStart('#'); if (s.Length == 6) return Color.FromArgb(int.Parse(s.Substring(0, 2), NumberStyles.HexNumber), int.Parse(s.Substring(2, 2), NumberStyles.HexNumber), int.Parse(s.Substring(4, 2), NumberStyles.HexNumber)); } catch { } return d; }
        public static List<KeyValuePair<Color, double>> ParseKeys(string t)
        {
            List<KeyValuePair<Color, double>> l = new List<KeyValuePair<Color, double>>();
            foreach (string line in (t ?? "").Split(new char[] { '|', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = line.Trim().Split(','); if (p.Length < 1 || p[0].Trim().Length == 0) continue; double sec = 1; if (p.Length > 1) double.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out sec);
                if (sec < 0.05) sec = 0.05; if (sec > 600) sec = 600; l.Add(new KeyValuePair<Color, double>(Hex(p[0], Color.Black), sec));
            }
            return l;
        }
        public static Snap Pull()
        {
            Snap s = new Snap();
            s.Fx = Cfg.S("fx", ""); s.Speed = Cfg.I("fxspeed", 5); s.Bright = Cfg.I("fxbright", 100); s.Curve = Cfg.I("fxcurve", 0); s.Min = Cfg.I("fxmin", 0); s.TickMs = Math.Max(40, Math.Min(1000, Cfg.I("tick", 100))); s.MaxCps = Math.Max(1, Math.Min(30, Cfg.I("maxcps", 8)));
            s.IdleMin = Cfg.I("idleoff", 0); s.NightCap = Cfg.I("nightcap", 40); s.SunMin = Math.Max(1, Cfg.I("sunmin", 10)); s.TempLo = Cfg.I("templo", 45); s.TempHi = Cfg.I("temphi", 90); s.Gain = Cfg.I("gain", 100); s.TypeDecay = Cfg.I("typedecay", 500);
            s.C1 = Color.FromArgb(Cfg.I("r", 255), Cfg.I("g", 0), Cfg.I("b", 0)); s.C2 = Color.FromArgb(Cfg.I("c2r", 0), Cfg.I("c2g", 120), Cfg.I("c2b", 255)); s.Caps = Color.FromArgb(Cfg.I("ccr", 255), Cfg.I("ccg", 255), Cfg.I("ccb", 255));
            s.Smooth = Cfg.B("smooth", true); s.BatDim = Cfg.B("batdim", false); s.NightOn = Cfg.B("nighton", false); s.CapsInd = Cfg.B("capsind", false); s.KeyFade = Cfg.B("keyfade", true);
            s.NightFrom = Cfg.I("nightfrom", 22 * 60); s.NightTo = Cfg.I("nightto", 7 * 60); s.Keys = ParseKeys(Cfg.S("keys", "#FF0000,1|#0000FF,1|#00FF00,1"));
            s.ImMode = Cfg.I("immode", 0); s.ImSens = Math.Max(1, Cfg.I("imsens", 25)); s.ImDecay = Cfg.I("imdecay", 0); s.AdRate = Math.Max(1, Math.Min(10, Cfg.I("adrate", 3))); s.AdSmooth = Cfg.I("adsmooth", 40); s.AdBoost = Cfg.I("adboost", 30); s.Int = Cfg.I("fxint", 5); s.Rand = Cfg.I("fxrand", 30); s.Dir = Cfg.I("fxdir", 0); s.PalIdx = Cfg.I("fxpal", 11); s.Trans = Cfg.I("fxtrans", 20) / 10.0; s.PalCustom = Fx2.ParsePal(Cfg.S("pal", "")); s.Play = Fx2.ParsePlay(Cfg.S("playlist", "Aurora,20|Ocean,20|Sunset,20"));
            return s;
        }
    }

    static class Src
    {
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MS m);
        [StructLayout(LayoutKind.Sequential)] struct MS { public uint len, load; public ulong a, b, c, d, e, f, g; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LII p);
        [StructLayout(LayoutKind.Sequential)] struct LII { public uint size, time; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int sw, int sh, int rop);
        [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr dc, int m);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        static Color scr = Color.Black, scrV = Color.Black; static long scrAt; public static string ScreenNote = ""; public static int ScreenCalls;
        // Low-rate screen sample: stretches the whole screen into 16x9 pixels (one GDI call), averages, picks a vivid colour.
        public static Color Screen(int fps, bool vibrant)
        {
            long now = Environment.TickCount; if (now - scrAt < 1000 / Math.Max(1, fps)) return vibrant ? scrV : scr; scrAt = now;
            try
            {
                int W = GetSystemMetrics(0), H = GetSystemMetrics(1); if (W <= 0 || H <= 0) { ScreenNote = "no screen"; return scr; }
                using (Bitmap bm = new Bitmap(16, 9)) { IntPtr sdc = GetDC(IntPtr.Zero); using (Graphics g = Graphics.FromImage(bm)) { IntPtr hdc = g.GetHdc(); SetStretchBltMode(hdc, 4); bool ok = StretchBlt(hdc, 0, 0, 16, 9, sdc, 0, 0, W, H, 0x00CC0020); g.ReleaseHdc(hdc); if (!ok) ScreenNote = "screen read failed"; } ReleaseDC(IntPtr.Zero, sdc);
                    double r = 0, gg = 0, b = 0, wsum = 0, vr = 0, vg = 0, vb = 0, vw = 0; for (int y = 0; y < 9; y++) for (int x = 0; x < 16; x++) { Color c = bm.GetPixel(x, y); double mx = Math.Max(c.R, Math.Max(c.G, c.B)), mn = Math.Min(c.R, Math.Min(c.G, c.B)); double sat = mx <= 0 ? 0 : (mx - mn) / mx; double w = 0.2 + sat * 1.5; r += c.R * w; gg += c.G * w; b += c.B * w; wsum += w; double wv = Math.Pow(sat * mx / 255.0, 2) + 0.001; vr += c.R * wv; vg += c.G * wv; vb += c.B * wv; vw += wv; }
                    scr = Color.FromArgb((int)(r / wsum), (int)(gg / wsum), (int)(b / wsum)); scrV = Color.FromArgb((int)(vr / vw), (int)(vg / vw), (int)(vb / vw)); ScreenCalls++; ScreenNote = ""; }
            }
            catch (Exception ex) { ScreenNote = ex.Message; }
            return vibrant ? scrV : scr;
        }
        public static long LastKeyTicks;
        static long pi, pk, pu; static double cpu; static long cpuAt;
        public static double Cpu() { long now = Environment.TickCount; if (now - cpuAt < 800) return cpu; long i, k, u; if (GetSystemTimes(out i, out k, out u)) { long di = i - pi, dt = (k - pk) + (u - pu); if (pi != 0 && dt > 0) cpu = Math.Max(0, Math.Min(1, 1.0 - (double)di / dt)); pi = i; pk = k; pu = u; } cpuAt = now; return cpu; }
        public static double Ram() { MS m = new MS(); m.len = (uint)Marshal.SizeOf(typeof(MS)); return GlobalMemoryStatusEx(ref m) ? m.load / 100.0 : 0; }
        static double temp = -1; static long tempAt;
        public static double TempC() { long now = Environment.TickCount; if (now - tempAt < 4000) return temp; tempAt = now; try { using (var s = new System.Management.ManagementObjectSearcher(@"root\wmi", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature")) foreach (System.Management.ManagementObject o in s.Get()) { temp = Convert.ToDouble(o["CurrentTemperature"]) / 10.0 - 273.15; break; } } catch { temp = -1; } return temp; }
        public static double Battery(out bool charging) { var p = SystemInformation.PowerStatus; charging = p.PowerLineStatus == PowerLineStatus.Online; float f = p.BatteryLifePercent; return f > 1 ? 1 : (f < 0 ? 1 : f); }
        static bool mic; static long micAt;
        public static bool MicInUse()
        {
            long now = Environment.TickCount; if (now - micAt < 2000) return mic; micAt = now; bool any = false;
            try
            {
                using (RegistryKey r = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone"))
                {
                    if (r != null) { any = Chk(r); foreach (string n in r.GetSubKeyNames()) { if (any) break; using (RegistryKey k = r.OpenSubKey(n)) { if (k == null) continue; if (n == "NonPackaged") { foreach (string m in k.GetSubKeyNames()) using (RegistryKey kk = k.OpenSubKey(m)) if (kk != null && Chk(kk)) { any = true; break; } } else if (Chk(k)) any = true; } } }
                }
            }
            catch { }
            mic = any; return mic;
        }
        static bool Chk(RegistryKey k) { object a = k.GetValue("LastUsedTimeStart"), b = k.GetValue("LastUsedTimeStop"); return a != null && b != null && Convert.ToInt64(a) > 0 && Convert.ToInt64(b) == 0; }
        public static double IdleSeconds() { LII l = new LII(); l.size = (uint)Marshal.SizeOf(typeof(LII)); if (!GetLastInputInfo(ref l)) return 0; return ((uint)Environment.TickCount - l.time) / 1000.0; }
        public static string ForegroundExe() { try { uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid); if (pid == 0) return ""; using (var p = System.Diagnostics.Process.GetProcessById((int)pid)) return p.ProcessName.ToLowerInvariant() + ".exe"; } catch { return ""; } }
        // audio peak via Windows Core Audio (default output device)
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDevEnum { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDeviceEnumerator { int EnumAudioEndpoints(int f, int s, out IntPtr d); int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDevice { int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMeter { int GetPeakValue(out float v); }
        static IMeter meter; static long meterAt; public static string AudioNote = "";
        public static double AudioPeak()
        {
            try
            {
                long now = Environment.TickCount;
                if (meter == null) { if (now - meterAt < 3000) return 0; meterAt = now; IMMDeviceEnumerator e = (IMMDeviceEnumerator)new MMDevEnum(); IMMDevice d; if (e.GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) { AudioNote = "no audio output device"; return 0; } Guid g = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"); object o; if (d.Activate(ref g, 23, IntPtr.Zero, out o) != 0) { AudioNote = "cannot read audio level"; return 0; } meter = (IMeter)o; AudioNote = "ok"; }
                float v; if (meter.GetPeakValue(out v) != 0) { meter = null; return 0; } return v;
            }
            catch (Exception ex) { meter = null; AudioNote = ex.Message; return 0; }
        }
    }

    static class Fx
    {
        static readonly string[] Names0 = { "Rainbow", "Pulse", "Heartbeat", "Candle", "Fire", "Aurora", "Lightning", "Police", "Sunrise", "Gradient", "Keyframes", "CPU load", "CPU temperature", "RAM use", "Battery level", "Typing", "Music (audio level)", "Mic in use", "Time of day", "Strobe soft" };
        static readonly string[] Help0 = {
            "Colours flow around the colour wheel.", "Fades your colour in and out smoothly.", "Two quick beats then a rest, like a heartbeat.", "Warm flickering candle light.", "Orange and red flames.", "Slow green, blue and purple waves.", "Dark with random white flashes.", "Red and blue alternating.", "Slowly warms from dark red to daylight white over the minutes you set.", "Moves smoothly between colour 1 and colour 2.", "Plays your own list of colours (Reactive tab).", "Green when the processor is idle, red when it is busy.", "Green when cool, red when hot (falls back to CPU load if the laptop hides its temperature).", "Green when memory is free, red when it is full.", "Red when the battery is low, green when full; slow pulse while charging.", "Dim until you type, then flashes with colour 2 and fades. Only the moment of a key press is used, never which key.", "Brightness and colour follow the sound playing on the laptop.", "Red pulse while any app uses the microphone.", "Warm in the morning, white at noon, orange in the evening, deep red at night.", "Soft on/off blink." };
        public static readonly string[] Hidden = { "Comet", "Meteor", "Wave", "Ripple", "Waterfall", "Rain", "Matrix", "Sonar", "Gradient sweep", "Twinkle", "Starry night", "Glitch", "Pendulum" };
        public static bool IsHidden(string n) { return Array.IndexOf(Hidden, n) >= 0; }
        public static string[] Visible { get { List<string> l = new List<string>(); foreach (string n in Names) if (!IsHidden(n)) l.Add(n); return l.ToArray(); } }
        public static readonly string[] Names = Cat(Names0, Fx2.Names); public static readonly string[] Help = Cat(Help0, Fx2.Help);
        static string[] Cat(string[] a, string[] b) { string[] r = new string[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }
        static Random rnd = new Random(); static double flashUntil, flashFrom; static double smoothAudio, smoothCand = 0.6; public static double EffStart;
        static double Cv(double x, int curve) { if (x < 0) x = 0; if (x > 1) x = 1; if (curve == 1) return x; if (curve == 2) return x * x * (3 - 2 * x) * (3 - 2 * x) * 0 + x * x * x * (x * (x * 6 - 15) + 10); return (1 - Math.Cos(Math.PI * x)) / 2; }
        public static Color Hsv(double h, double s, double v) { h = ((h % 360) + 360) % 360; int hi = (int)(h / 60) % 6; double f = h / 60 - Math.Floor(h / 60); int vv = (int)(v * 255), p = (int)(v * (1 - s) * 255), q = (int)(v * (1 - f * s) * 255), t = (int)(v * (1 - (1 - f) * s) * 255); switch (hi) { case 0: return Color.FromArgb(vv, t, p); case 1: return Color.FromArgb(q, vv, p); case 2: return Color.FromArgb(p, vv, t); case 3: return Color.FromArgb(p, q, vv); case 4: return Color.FromArgb(t, p, vv); default: return Color.FromArgb(vv, p, q); } }
        public static Color Lerp(Color a, Color b, double t) { if (t < 0) t = 0; if (t > 1) t = 1; return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
        public static Color Scale(Color c, double k) { if (k < 0) k = 0; if (k > 1) k = 1; return Color.FromArgb((int)(c.R * k), (int)(c.G * k), (int)(c.B * k)); }
        static Color Heat(double p) { return Hsv(120 * (1 - Math.Max(0, Math.Min(1, p))), 1, 1); }
        public static void NoteKey() { Src.LastKeyTicks = Environment.TickCount; }
        public static Color Eval(Snap s, string fx, double t)
        {
            double sp = s.Speed; double e = t - EffStart;
            switch (fx)
            {
                case "Rainbow": return Hsv(t * sp * 12, 1, 1);
                case "Pulse": { double ph = (t * sp * 0.15) % 1; double tri = 1 - Math.Abs(ph * 2 - 1); return Scale(s.C1, Cv(tri, s.Curve)); }
                case "Heartbeat": { double p = (t * (0.4 + sp * 0.1)) % 1; double k = Math.Exp(-Math.Pow((p - 0.08) / 0.035, 2)) + 0.7 * Math.Exp(-Math.Pow((p - 0.26) / 0.045, 2)); return Scale(s.C1, 0.08 + 0.92 * k); }
                case "Candle": { smoothCand += (0.45 + rnd.NextDouble() * 0.55 - smoothCand) * 0.25; return Scale(Color.FromArgb(255, 130, 25), smoothCand); }
                case "Fire": { double k = 0.5 + 0.5 * rnd.NextDouble(); return Color.FromArgb((int)(180 + 75 * k), (int)(30 + 90 * k * rnd.NextDouble()), 0); }
                case "Aurora": { double h = 150 + 70 * Math.Sin(t * sp * 0.04) + 30 * Math.Sin(t * sp * 0.11); double v = 0.65 + 0.35 * Math.Sin(t * sp * 0.07 + 1); return Hsv(h, 0.9, v); }
                case "Lightning": { if (t > flashUntil && rnd.NextDouble() < 0.004 * sp * Math.Max(1, s.TickMs) / 40.0) { flashFrom = t; flashUntil = t + 0.08 + rnd.NextDouble() * 0.25; } if (t < flashUntil) return Scale(Color.White, 0.5 + 0.5 * rnd.NextDouble()); return Scale(s.C1, 0.12); }
                case "Police": return ((int)(t * sp * 0.8)) % 2 == 0 ? Color.Red : Color.Blue;
                case "Sunrise": { double p = Math.Min(1, e / (s.SunMin * 60.0)); Color[] k = { Color.FromArgb(20, 0, 0), Color.FromArgb(255, 60, 0), Color.FromArgb(255, 170, 60), Color.FromArgb(255, 235, 210) }; double x = p * 3; int i = Math.Min(2, (int)x); return Lerp(k[i], k[i + 1], x - i); }
                case "Gradient": { double ph = (t * sp * 0.08) % 1; double tri = 1 - Math.Abs(ph * 2 - 1); return Lerp(s.C1, s.C2, Cv(tri, s.Curve)); }
                case "Keyframes":
                    {
                        if (s.Keys.Count == 0) return s.C1; double tot = 0; foreach (var k in s.Keys) tot += k.Value / Math.Max(0.1, sp / 5.0); double pos = t % tot, acc = 0;
                        for (int i = 0; i < s.Keys.Count; i++) { double d = s.Keys[i].Value / Math.Max(0.1, sp / 5.0); if (pos < acc + d) { if (!s.KeyFade) return s.Keys[i].Key; return Lerp(s.Keys[i].Key, s.Keys[(i + 1) % s.Keys.Count].Key, Cv((pos - acc) / d, s.Curve)); } acc += d; }
                        return s.Keys[0].Key;
                    }
                case "CPU load": return Heat(Src.Cpu());
                case "CPU temperature": { double c = Src.TempC(); if (c < 0) return Heat(Src.Cpu()); return Heat((c - s.TempLo) / Math.Max(5.0, s.TempHi - s.TempLo)); }
                case "RAM use": return Heat(Src.Ram());
                case "Battery level": { bool ch; double p = Src.Battery(out ch); Color c = Hsv(120 * p, 1, 1); if (ch) c = Scale(c, 0.55 + 0.45 * (Math.Sin(t * 2) + 1) / 2); return c; }
                case "Typing": { double age = ((uint)Environment.TickCount - (uint)Src.LastKeyTicks); double k = Src.LastKeyTicks == 0 ? 0 : Math.Exp(-age / Math.Max(80, s.TypeDecay)); return Lerp(Scale(s.C1, 0.12), s.C2, k); }
                case "Music (audio level)": { double pk = Math.Min(1, Src.AudioPeak() * s.Gain / 100.0 * 1.6); smoothAudio = pk > smoothAudio ? pk : smoothAudio * 0.82; return Scale(Lerp(s.C1, s.C2, smoothAudio), 0.12 + 0.88 * smoothAudio); }
                case "Mic in use": return Src.MicInUse() ? Scale(Color.Red, 0.55 + 0.45 * (Math.Sin(t * 5) + 1) / 2) : Scale(s.C1, 0.15);
                case "Time of day": { double h = DateTime.Now.TimeOfDay.TotalHours; Color[] c = { Color.FromArgb(40, 0, 20), Color.FromArgb(255, 150, 60), Color.FromArgb(220, 240, 255), Color.FromArgb(255, 120, 30), Color.FromArgb(40, 0, 20) }; double[] at = { 0, 7, 13, 19, 24 }; if (h >= 22) return Lerp(c[3], c[4], (h - 19) / 5.0 * 0 + (h - 22) / 2.0); for (int i = 0; i < 4; i++) if (h < at[i + 1]) return Lerp(c[i], c[i + 1], (h - at[i]) / (at[i + 1] - at[i])); return c[0]; }
                case "Strobe soft": return ((int)(t * sp * 0.6)) % 2 == 0 ? s.C1 : Scale(s.C1, 0.05);
            }
            if (Fx2.Has(fx)) return Fx2.Eval(s, fx, t);
            return s.C1;
        }
    }

    static class Engine
    {
        public static volatile Snap Live = new Snap(); static Thread th; static volatile bool run; static AutoResetEvent wake = new AutoResetEvent(false);
        public static string Error = ""; public static Color Current = Color.Black; public static int Sent; static long lastSend; static Color lastCol = Color.FromArgb(-1); static double fade, idleF = 1; static DateTime start = DateTime.Now; static int fails;
        public static bool Paused;
        public static Action<string> OnError;
        public static void Start() { if (run) return; run = true; th = new Thread(Loop); th.IsBackground = true; th.Priority = ThreadPriority.BelowNormal; th.Start(); }
        public static void Stop() { run = false; wake.Set(); }
        public static void Refresh() { Live = Snap.Pull(); fade = 0; Fx.EffStart = (DateTime.Now - start).TotalSeconds; lastCol = Color.FromArgb(-1); fails = 0; Error = ""; wake.Set(); }
        public static void Update() { Live = Snap.Pull(); wake.Set(); }
        public static bool Active { get { return Live.Fx != "" && !Paused; } }
        static void Loop()
        {
            while (run)
            {
                Snap s = Live;
                if (s.Fx == "" || Paused) { wake.WaitOne(1000); continue; }
                try
                {
                    double t = (DateTime.Now - start).TotalSeconds; Color c = Fx.Eval(s, s.Fx, t); c = Post(s, c); Send(s, c);
                }
                catch (Exception ex) { Error = ex.Message; }
                wake.WaitOne(s.TickMs);
            }
        }
        static Color Post(Snap s, Color c)
        {
            double k = s.Bright / 100.0;
            if (s.BatDim && SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline) k *= 0.5;
            if (s.NightOn) { int m = DateTime.Now.Hour * 60 + DateTime.Now.Minute; bool inN = s.NightFrom <= s.NightTo ? (m >= s.NightFrom && m < s.NightTo) : (m >= s.NightFrom || m < s.NightTo); if (inN) k *= s.NightCap / 100.0; }
            if (s.IdleMin > 0) { double target = Src.IdleSeconds() > s.IdleMin * 60 ? 0 : 1; idleF += (target - idleF) * 0.15; k *= idleF; }
            if (s.Smooth && fade < 1) { fade = Math.Min(1, fade + s.TickMs / 500.0); k *= fade; }
            if (s.Min > 0) k = Math.Max(k, s.Min / 100.0 * (s.Bright / 100.0));
            c = Fx.Scale(c, k);
            if (s.CapsInd && Control.IsKeyLocked(Keys.CapsLock)) c = s.Caps;
            return c;
        }
        static int Q(int v) { v = (v + 2) / 4 * 4; return v > 255 ? 255 : v; }
        static void Send(Snap s, Color c)
        {
            c = Color.FromArgb(Q(c.R), Q(c.G), Q(c.B)); Current = c;
            if (lastCol.ToArgb() != -1 && Math.Abs(c.R - lastCol.R) + Math.Abs(c.G - lastCol.G) + Math.Abs(c.B - lastCol.B) < 8) return;
            long now = Environment.TickCount; if (now - lastSend < 1000 / s.MaxCps) return;
            bool ok = Atk.Rgb(0, c, 0xeb); lastSend = now; Sent++;
            if (ok) { lastCol = c; fails = 0; } else if (++fails >= 6) { Error = "The laptop did not accept the colour (" + Atk.Last + "). Animations stopped."; Cfg.Set("fx", ""); Live = Snap.Pull(); if (OnError != null) OnError(Error); }
        }
    }
}
