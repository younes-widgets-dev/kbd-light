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
            Application.EnableVisualStyles(); Cfg.Load();
            if (a.Length > 1 && a[0] == "--shot") { MainForm f0 = new MainForm(); f0.Height = 1000; f0.Show(); Application.DoEvents(); Thread.Sleep(400); Application.DoEvents(); TabControl tc = null; foreach (Control c in f0.Controls) if (c is TabControl) tc = (TabControl)c; for (int i = 0; i < tc.TabPages.Count; i++) { tc.SelectedIndex = i; Application.DoEvents(); Thread.Sleep(300); Application.DoEvents(); using (Bitmap bm = new Bitmap(f0.Width, f0.Height)) { f0.DrawToBitmap(bm, new Rectangle(0, 0, f0.Width, f0.Height)); bm.Save(a[1] + "_" + i + ".png"); } } f0.Quitting = true; f0.Shutdown(); return; }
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
            foreach (string fx in Fx.Names) for (double t = 0; t < 60; t += 0.37) { Color c = Fx.Eval(s, fx, t); n++; if (c.R > 255 || c.G > 255 || c.B > 255) bad++; }
            o.AppendLine("RESULT effects-evaluated=" + n + " effects=" + Fx.Names.Length + " out-of-range=" + bad);
            Color r0 = Fx.Eval(s, "Rainbow", 0), r1 = Fx.Eval(s, "Rainbow", 3); o.AppendLine("RESULT rainbow-changes=" + (r0 != r1));
            Fx.EffStart = 0; Color a0 = Fx.Eval(s, "Sunrise", 0), a1 = Fx.Eval(s, "Sunrise", 1e6); o.AppendLine("RESULT sunrise start=" + a0.R + "," + a0.G + "," + a0.B + " end=" + a1.R + "," + a1.G + "," + a1.B);
            var k = Snap.ParseKeys("#FF0000,2|bad|#00FF00,1.5\n#0000ff"); o.AppendLine("RESULT keyframes-parsed=" + k.Count + " first=" + k[0].Key.R + " dur=" + k[0].Value);
            o.AppendLine("RESULT cpu-load=" + Src.Cpu().ToString("0.00") + " ram=" + Src.Ram().ToString("0.00") + " temp=" + Src.TempC().ToString("0.0") + " mic=" + Src.MicInUse() + " audio=" + Src.AudioPeak().ToString("0.00") + " audionote=" + Src.AudioNote);
            Cfg.Set("fx", "Rainbow"); Cfg.Set("tick", 100); Cfg.Set("maxcps", 8); Engine.Live = Snap.Pull(); Engine.Start(); Engine.Refresh();
            var proc = System.Diagnostics.Process.GetCurrentProcess(); double c0 = proc.TotalProcessorTime.TotalMilliseconds; Thread.Sleep(10000); proc.Refresh(); double c1 = proc.TotalProcessorTime.TotalMilliseconds;
            o.AppendLine("RESULT engine-10s dry-calls=" + Atk.DryCalls + " sent=" + Engine.Sent + " cpu-ms=" + (c1 - c0).ToString("0") + " cpu%=" + ((c1 - c0) / 100000.0 * 100).ToString("0.00"));
            Cfg.Set("fx", "Pulse"); Engine.Refresh(); int before = Engine.Sent; Thread.Sleep(3000); Engine.Stop();
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "kbdlight-selftest.txt"), o.ToString());
        }
    }
}
