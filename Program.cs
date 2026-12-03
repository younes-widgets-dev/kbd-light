using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
namespace KbdLight
{
    static class Program
    {
        [STAThread] static void Main(string[] a)
        {
            if (a.Length > 0 && a[0] == "--dummysvc") { System.ServiceProcess.ServiceBase.Run(new DummySvc()); return; }
            if (a.Length > 0 && a[0] == "--selftest") { Tests.Run(); return; }
            if (a.Length > 0 && a[0] == "--armtest") { Tests.Arm(); return; }
            bool created; Mutex mx = new Mutex(true, "KbdLight_Single", out created); EventWaitHandle ev = new EventWaitHandle(false, EventResetMode.AutoReset, "KbdLight_Show");
            if (!created) { try { ev.Set(); } catch { } return; }
            Application.EnableVisualStyles(); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += delegate (object so, ThreadExceptionEventArgs te) { try { MainForm.Dbg("THREAD EXCEPTION " + te.Exception); Directory.CreateDirectory(Cfg.Dir); File.AppendAllText(Path.Combine(Cfg.Dir, "crash.txt"), DateTime.Now + " " + te.Exception + "\n"); } catch { } }; Cfg.Load(); if (Fx.IsHidden(Cfg.S("fx", ""))) { Cfg.Set("fx", ""); Cfg.Save(); }
            if (a.Length > 1 && a[0] == "--shot")
            {
                Thread main = Thread.CurrentThread; string dbg = a[1] + "_dbg.txt"; MainForm.DbgFile = dbg;
                Thread wd = new Thread(delegate () { Thread.Sleep(45000); try { main.Abort(); } catch { } }); wd.IsBackground = true; wd.Start();
                try { MainForm f0 = new MainForm(); f0.ShotAll(a[1]); File.WriteAllText(a[1] + "_layout.txt", f0.LayoutCheck()); f0.Quitting = true; f0.Shutdown(); }
                catch (Exception ex) { try { File.AppendAllText(dbg, "EXCEPTION " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace + "\n"); } catch { } Thread.ResetAbort(); }
                return;
            }
            MainForm.InitStartup();
            bool apply = a.Length > 0 && a[0] == "--apply";
            if (apply && !Atk.Dry) Thread.Sleep(8000);
            MainForm f = new MainForm();
            Thread w = new Thread(delegate () { while (true) { ev.WaitOne(); try { f.BeginInvoke(new Action(delegate { f.Show(); f.WindowState = FormWindowState.Normal; f.Activate(); })); } catch { } } }); w.IsBackground = true; w.Start();
            if (apply) { f.StartHidden(); if (Cfg.S("fx", "") == "") { f.Apply(); } else { f.SetFx(Cfg.S("fx", "")); } if (Atk.Dry) new Thread(delegate () { while (true) { Thread.Sleep(3000); try { File.WriteAllText(Path.Combine(Cfg.Dir, "dry.txt"), Atk.DryCalls.ToString()); } catch { } } }) { IsBackground = true }.Start(); Application.Run(); }
            else Application.Run(f);
            GC.KeepAlive(mx);
        }
    }

    class DummySvc : System.ServiceProcess.ServiceBase { public DummySvc() { ServiceName = "ArmouryCrateServiceZzTest"; } }
    static class Tests
    {
        public static void Arm()
        {
            StringBuilder o = new StringBuilder(); Cfg.D.Clear();
            string exe = Application.ExecutablePath; string[] names = { "ArmouryCrateServiceZzTest", "LightingService" , "ATKWMIACPIIOZzTest" };
            foreach (string n in names) { Atk2("sc.exe", "create " + n + " binPath= \"" + exe + " --dummysvc\" start= auto"); }
            Atk2("sc.exe", "start ArmouryCrateServiceZzTest"); Thread.Sleep(2000);
            string pd = Path.Combine(Path.GetTempPath(), "ArmouryCrateZzProc.exe"); File.Copy(Environment.SystemDirectory + "\\PING.EXE", pd, true); var pr = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(pd, "-t 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false });
            Thread.Sleep(500);
            var found = ArmCtl.Find(); o.AppendLine("RESULT arm found=" + found.Count + " names=" + string.Join(",", found.ConvertAll(x => x.Name + ":start" + x.Start + ":running" + x.Running).ToArray()) + " atk-excluded=" + !ArmCtl.Match("ATKWMIACPIIOZzTest"));
            var cmds = ArmCtl.PauseCmds(false); o.AppendLine("RESULT arm pause-steps=" + cmds.Count); ArmCtl.Exec(cmds); Thread.Sleep(2500);
            string st = Q("ArmouryCrateServiceZzTest"), st2 = Q("ATKWMIACPIIOZzTest");
            o.AppendLine("RESULT arm after-pause " + st + " | atk-dummy-start=" + RegStart("ATKWMIACPIIOZzTest") + " procAlive=" + !pr.HasExited);
            var res = ArmCtl.ResumeCmds(); ArmCtl.Exec(res); Thread.Sleep(2500);
            o.AppendLine("RESULT arm after-resume " + Q("ArmouryCrateServiceZzTest") + " | lighting-start=" + RegStart("LightingService") + " paused=" + ArmCtl.Paused);
            { var pc = ArmCtl.PauseCmds(true); ArmCtl.Exec(pc); Thread.Sleep(2500); o.AppendLine("RESULT arm persist-pause " + Q("ArmouryCrateServiceZzTest") + " lighting-start=" + RegStart("LightingService") + " atk-dummy-start=" + RegStart("ATKWMIACPIIOZzTest")); ArmCtl.Exec(ArmCtl.ResumeCmds()); Thread.Sleep(2500); o.AppendLine("RESULT arm persist-resume " + Q("ArmouryCrateServiceZzTest") + " lighting-start=" + RegStart("LightingService") + " paused=" + ArmCtl.Paused); 
              var pc2 = ArmCtl.PauseCmds(false); ArmCtl.Exec(pc2); Thread.Sleep(2000); string stp = Q("ArmouryCrateServiceZzTest"); var ar = ArmCtl.AutoResume(); ArmCtl.Exec(ar); Thread.Sleep(2500); o.AppendLine("RESULT arm nonpersist-paused " + stp + " then auto-resume " + Q("ArmouryCrateServiceZzTest"));  o.AppendLine("RESULT arm auto-resume-steps-when-not-persist=" + ar.Count + " allowlist=" + string.Join(",", ArmCtl.Allow)); Cfg.Set("arm.paused", "0"); }
            foreach (string n in names) Atk2("sc.exe", "stop " + n); Thread.Sleep(1500); foreach (string n in names) Atk2("sc.exe", "delete " + n);
            try { pr.Kill(); } catch { }
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "kbdlight-arm.txt"), o.ToString());
        }
        static string Atk2(string f, string a) { try { var i = new System.Diagnostics.ProcessStartInfo(f, a); i.CreateNoWindow = true; i.UseShellExecute = false; i.RedirectStandardOutput = true; using (var q = System.Diagnostics.Process.Start(i)) { string s = q.StandardOutput.ReadToEnd(); q.WaitForExit(20000); return s; } } catch (Exception e) { return e.Message; } }
        static string Q(string n) { try { using (var c = new System.ServiceProcess.ServiceController(n)) return "state=" + c.Status + " start=" + RegStart(n); } catch (Exception e) { return "err " + e.Message; } }
        static int RegStart(string n) { return Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\" + n, "Start", -1)); }
        public static void Run()
        {
            StringBuilder o = new StringBuilder();
            byte[] p = Atk.Packet(0x53564544, Atk.SetArgs(Atk.TUF_KB, Atk.RgbSetting(1, Color.FromArgb(1, 2, 3), 0xeb)));
            o.AppendLine("RESULT packet-expected=" + (BitConverter.ToString(p) == "44-45-56-53-0A-00-00-00-56-00-10-00-B4-01-01-02-03-EB"));
            o.AppendLine("RESULT atk-open=" + Atk.Open() + " msg=" + Atk.Last);
            Cfg.D.Clear(); Cfg.Set("r", 12); Cfg.Save(); Cfg.D.Clear(); Cfg.Load(); o.AppendLine("RESULT settings-roundtrip=" + (Cfg.I("r", 0) == 12));
            Cfg.D.Clear(); Snap s = Snap.Pull(); int bad = 0, n = 0;
            foreach (string fx in Fx.Visible) for (double t = 0; t < 60; t += 0.37) { Color c = Fx.Eval(s, fx, t); n++; if (c.R > 255 || c.G > 255 || c.B > 255) bad++; }
            o.AppendLine("RESULT effects-evaluated=" + n + " effects=" + Fx.Visible.Length + " hidden-multizone=" + Fx.Hidden.Length + " out-of-range=" + bad);
            Color r0 = Fx.Eval(s, "Rainbow", 0), r1 = Fx.Eval(s, "Rainbow", 3); o.AppendLine("RESULT rainbow-changes=" + (r0 != r1));
            Fx.EffStart = 0; Color a0 = Fx.Eval(s, "Sunrise", 0), a1 = Fx.Eval(s, "Sunrise", 1e6); o.AppendLine("RESULT sunrise start=" + a0.R + "," + a0.G + "," + a0.B + " end=" + a1.R + "," + a1.G + "," + a1.B);
            var k = Snap.ParseKeys("#FF0000,2|bad|#00FF00,1.5\n#0000ff"); o.AppendLine("RESULT keyframes-parsed=" + k.Count + " first=" + k[0].Key.R + " dur=" + k[0].Value);
            o.AppendLine("RESULT cpu-load=" + Src.Cpu().ToString("0.00") + " ram=" + Src.Ram().ToString("0.00") + " temp=" + Src.TempC().ToString("0.0") + " mic=" + Src.MicInUse() + " audio=" + Src.AudioPeak().ToString("0.00") + " audionote=" + Src.AudioNote);
            { var miss = MainForm.MissingFromCatalogue(); o.AppendLine("RESULT catalogue effects=" + Fx.Visible.Length + " tiles=" + MainForm.Catalogue().Count + " missing-from-catalogue=" + miss.Count + " " + string.Join(",", miss.ToArray())); Cfg.D.Clear(); Snap s3 = Snap.Pull(); int nan = 0, flat = 0; foreach (string fx in Fx.Names) { Color lo = Color.White, hi = Color.Black; HashSet<int> seen = new HashSet<int>(); for (double t = 0; t < 120; t += 0.21) { Color c = Fx.Eval(s3, fx, t); seen.Add(c.ToArgb()); } if (seen.Count < 2 && fx != "Dark (Off)" && fx != "Adaptive Color" && fx != "AI Aura Lighting" && fx != "Immersion" && fx != "Music (audio level)" && fx != "Typing" && fx != "Mic in use" && fx != "Keyframes" && fx != "CPU load" && fx != "CPU temperature" && fx != "RAM use" && fx != "Time of day" && fx != "Smart" && fx != "Battery level") { flat++; o.AppendLine("RESULT flat-effect " + fx); } } o.AppendLine("RESULT effects-not-flat-failures=" + flat); }
            { Atk.DryCalls = 0; Color f0 = Color.Black, f1 = Color.FromArgb(200, 100, 50); int cnt = 0; Color lastc = f0; bool mono = true; var sw = System.Diagnostics.Stopwatch.StartNew(); Fader.To(f0, f1, 600, 60, delegate (Color c) { cnt++; if (c.R < lastc.R) mono = false; lastc = c; return true; }, null); Thread.Sleep(900); sw.Stop(); o.AppendLine("RESULT fader steps=" + cnt + " requested=60 final=" + lastc.R + "," + lastc.G + "," + lastc.B + " monotonic=" + mono + " ms-limit=600"); }
            { Color sc = Src.Screen(5, false); o.AppendLine("RESULT screen-sample color=" + sc.R + "," + sc.G + "," + sc.B + " calls=" + Src.ScreenCalls + " note=" + Src.ScreenNote); }
            { Cfg.D.Clear(); Cfg.Set("fxpal", 4); Snap s4 = Snap.Pull(); var pl = Fx2.ParsePlay("Aurora,5|Ocean,5|Bogus,3|Playlist,4"); o.AppendLine("RESULT playlist parsed=" + pl.Count + " (bogus and nested Playlist dropped)"); s4.Play = Fx2.ParsePlay("Aurora,5|Ocean,5"); Color p0 = Fx.Eval(s4, "Playlist", 1), p1 = Fx.Eval(s4, "Playlist", 7); o.AppendLine("RESULT playlist-evaluates=" + (p0 != p1)); }
            Cfg.Set("fx", "Rainbow"); Cfg.Set("tick", 100); Cfg.Set("maxcps", 8); Engine.Live = Snap.Pull(); Engine.Start(); Engine.Refresh();
            var proc = System.Diagnostics.Process.GetCurrentProcess(); double c0 = proc.TotalProcessorTime.TotalMilliseconds; Thread.Sleep(10000); proc.Refresh(); double c1 = proc.TotalProcessorTime.TotalMilliseconds;
            o.AppendLine("RESULT engine-10s dry-calls=" + Atk.DryCalls + " sent=" + Engine.Sent + " cpu-ms=" + (c1 - c0).ToString("0") + " cpu%=" + ((c1 - c0) / 100000.0 * 100).ToString("0.00"));
            Cfg.Set("fx", "Pulse"); Engine.Refresh(); int before = Engine.Sent; Thread.Sleep(3000); Engine.Stop();
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "kbdlight-selftest.txt"), o.ToString());
        }
    }
}
