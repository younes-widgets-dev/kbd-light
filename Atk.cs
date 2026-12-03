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
        public static bool Brightness(int level) { if (Dry) { DryCalls++; return true; } return Set(TUF_KB_BRIGHTNESS, 0x80 | (level & 0x7F)) == 1; }
        public static int DryCalls; public static bool Dry = Environment.GetEnvironmentVariable("KBD_DRY") == "1";
        public static bool Rgb(int mode, Color c, int speed)
        {
            if (Dry) { DryCalls++; return true; }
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
        public static string S(string k, string d) { string v; lock (D) return D.TryGetValue(k, out v) ? v : d; }
        public static int I(string k, int d) { string v; int x; return D.TryGetValue(k, out v) && int.TryParse(v, out x) ? x : d; }
        public static bool B(string k, bool d) { string v; return D.TryGetValue(k, out v) ? v == "1" : d; }
        public static void Set(string k, object v) { lock (D) D[k] = v is bool ? ((bool)v ? "1" : "0") : v.ToString(); }
    }

}
