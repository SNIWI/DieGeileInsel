using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace DynamicIsland
{
    // =====================================================================
    //  CoreAudio: Ausgabe-/Eingabegeräte, Lautstärke, Stumm, Standardgerät, Apps am Mikrofon
    // =====================================================================
    public static unsafe class CoreAudio
    {
        const string Lib = "/System/Library/Frameworks/CoreAudio.framework/CoreAudio";

        [StructLayout(LayoutKind.Sequential)]
        public struct Addr { public uint Selector, Scope, Element; }

        [DllImport(Lib)] static extern int AudioObjectGetPropertyDataSize(uint obj, ref Addr a, uint qs, IntPtr q, out uint size);
        [DllImport(Lib)] static extern int AudioObjectGetPropertyData(uint obj, ref Addr a, uint qs, IntPtr q, ref uint size, void* data);
        [DllImport(Lib)] static extern int AudioObjectSetPropertyData(uint obj, ref Addr a, uint qs, IntPtr q, uint size, void* data);
        [DllImport(Lib)] static extern bool AudioObjectHasProperty(uint obj, ref Addr a);

        public static uint FourCC(string s) => (uint)(s[0] << 24 | s[1] << 16 | s[2] << 8 | s[3]);

        const uint System = 1;
        static readonly uint Glob = FourCC("glob"), Out = FourCC("outp"), In = FourCC("inpt");

        static Addr A(string sel, uint scope, uint element = 0) => new Addr { Selector = FourCC(sel), Scope = scope, Element = element };

        public static uint[] Uints(uint obj, Addr a)
        {
            if (AudioObjectGetPropertyDataSize(obj, ref a, 0, IntPtr.Zero, out uint size) != 0 || size == 0) return System_Array();
            var r = new uint[size / 4];
            fixed (uint* p = r) { if (AudioObjectGetPropertyData(obj, ref a, 0, IntPtr.Zero, ref size, p) != 0) return System_Array(); }
            return r;
        }

        static uint[] System_Array() => new uint[0];

        public static uint Uint(uint obj, Addr a)
        {
            uint v = 0, size = 4;
            return AudioObjectGetPropertyData(obj, ref a, 0, IntPtr.Zero, ref size, &v) == 0 ? v : 0;
        }

        static bool SetUint(uint obj, Addr a, uint v) => AudioObjectSetPropertyData(obj, ref a, 0, IntPtr.Zero, 4, &v) == 0;

        static float? Float(uint obj, Addr a)
        {
            if (!AudioObjectHasProperty(obj, ref a)) return null;
            float v = 0; uint size = 4;
            return AudioObjectGetPropertyData(obj, ref a, 0, IntPtr.Zero, ref size, &v) == 0 ? v : null;
        }

        static bool SetFloat(uint obj, Addr a, float v) => AudioObjectHasProperty(obj, ref a) && AudioObjectSetPropertyData(obj, ref a, 0, IntPtr.Zero, 4, &v) == 0;

        static string CFStr(uint obj, Addr a)
        {
            IntPtr s = IntPtr.Zero; uint size = (uint)IntPtr.Size;
            if (AudioObjectGetPropertyData(obj, ref a, 0, IntPtr.Zero, ref size, &s) != 0 || s == IntPtr.Zero) return null;
            try { return ObjC.ToStr(s); } finally { CFRelease(s); }
        }

        [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")] public static extern void CFRelease(IntPtr cf);

        public sealed class Device { public uint Id; public string Name, Uid; public bool Output, Input; }

        public static List<Device> Devices()
        {
            var list = new List<Device>();
            try
            {
                foreach (var id in Uints(System, A("dev#", Glob)))
                {
                    var d = new Device { Id = id, Name = CFStr(id, A("lnam", Glob)) ?? "Gerät " + id, Uid = CFStr(id, A("uid ", Glob)) };
                    d.Output = HasStreams(id, Out);
                    d.Input = HasStreams(id, In);
                    list.Add(d);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        }

        static bool HasStreams(uint id, uint scope)
        {
            var a = A("stm#", scope);
            return AudioObjectGetPropertyDataSize(id, ref a, 0, IntPtr.Zero, out uint size) == 0 && size > 0;
        }

        public static uint DefaultOutput => Uint(System, A("dOut", Glob));
        public static uint DefaultInput => Uint(System, A("dIn ", Glob));
        public static bool SetDefault(uint id, bool input) => SetUint(System, A(input ? "dIn " : "dOut", Glob), id);

        /// <summary>Lautstärke 0…1: Hauptregler, sonst Mittel der Kanäle 1 und 2.</summary>
        public static float? Volume(uint dev, bool input)
        {
            uint scope = input ? In : Out;
            var main = Float(dev, A("volm", scope, 0));
            if (main.HasValue) return main;
            var l = Float(dev, A("volm", scope, 1)); var r = Float(dev, A("volm", scope, 2));
            if (l.HasValue && r.HasValue) return (l + r) / 2;
            return l ?? r;
        }

        public static void SetVolume(uint dev, bool input, float v)
        {
            uint scope = input ? In : Out;
            v = Math.Clamp(v, 0, 1);
            if (SetFloat(dev, A("volm", scope, 0), v)) return;
            SetFloat(dev, A("volm", scope, 1), v);
            SetFloat(dev, A("volm", scope, 2), v);
        }

        public static bool? Muted(uint dev, bool input)
        {
            var a = A("mute", input ? In : Out, 0);
            if (!AudioObjectHasProperty(dev, ref a)) return null;
            return Uint(dev, a) != 0;
        }

        public static void SetMuted(uint dev, bool input, bool on)
        {
            var a = A("mute", input ? In : Out, 0);
            if (AudioObjectHasProperty(dev, ref a)) SetUint(dev, a, on ? 1u : 0u);
        }

        /// <summary>Läuft ein Gerät gerade für irgendeine App (z. B. Mikrofon in Benutzung)?</summary>
        public static bool RunningSomewhere(uint dev) => Uint(dev, A("gone", Glob)) != 0;

        /// <summary>Prozesse, die gerade aufnehmen (ab macOS 14.2: Prozess-Objekte von CoreAudio). null = nicht verfügbar.</summary>
        public static List<int> PidsRecording()
        {
            try
            {
                var a = A("prs#", Glob);
                if (!AudioObjectHasProperty(System, ref a)) return null;
                var res = new List<int>();
                foreach (var p in Uints(System, a))
                    if (Uint(p, A("piri", Glob)) != 0) res.Add((int)Uint(p, A("ppid", Glob)));
                return res;
            }
            catch { return null; }
        }
    }

    // =====================================================================
    //  CoreMediaIO: Kamera in Benutzung
    // =====================================================================
    public static unsafe class CameraIO
    {
        const string Lib = "/System/Library/Frameworks/CoreMediaIO.framework/CoreMediaIO";
        [DllImport(Lib)] static extern int CMIOObjectGetPropertyDataSize(uint obj, ref CoreAudio.Addr a, uint qs, IntPtr q, out uint size);
        [DllImport(Lib)] static extern int CMIOObjectGetPropertyData(uint obj, ref CoreAudio.Addr a, uint qs, IntPtr q, uint size, out uint used, void* data);

        public static bool AnyRunning()
        {
            try
            {
                var a = new CoreAudio.Addr { Selector = CoreAudio.FourCC("dev#"), Scope = CoreAudio.FourCC("glob"), Element = 0 };
                if (CMIOObjectGetPropertyDataSize(1, ref a, 0, IntPtr.Zero, out uint size) != 0 || size == 0) return false;
                var ids = new uint[size / 4];
                fixed (uint* p = ids) { if (CMIOObjectGetPropertyData(1, ref a, 0, IntPtr.Zero, size, out _, p) != 0) return false; }
                foreach (var id in ids)
                {
                    var r = new CoreAudio.Addr { Selector = CoreAudio.FourCC("gone"), Scope = CoreAudio.FourCC("glob"), Element = 0 };
                    uint v = 0;
                    if (CMIOObjectGetPropertyData(id, ref r, 0, IntPtr.Zero, 4, out _, &v) == 0 && v != 0) return true;
                }
            }
            catch { }
            return false;
        }
    }

    // =====================================================================
    //  CoreGraphics: Maus, Tasten, Fensterliste, Bildschirme
    // =====================================================================
    public static unsafe class CG
    {
        const string Lib = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        [DllImport(Lib)] public static extern IntPtr CGEventCreate(IntPtr source);
        [DllImport(Lib)] public static extern ObjC.Point2 CGEventGetLocation(IntPtr ev);
        [DllImport(Lib)] public static extern bool CGEventSourceButtonState(int state, uint button);
        [DllImport(Lib)] public static extern ulong CGEventSourceFlagsState(int state);
        [DllImport(Lib)] public static extern IntPtr CGEventCreateKeyboardEvent(IntPtr source, ushort key, bool down);
        [DllImport(Lib)] public static extern void CGEventSetFlags(IntPtr ev, ulong flags);
        [DllImport(Lib)] public static extern void CGEventPost(uint tap, IntPtr ev);
        [DllImport(Lib)] public static extern IntPtr CGWindowListCopyWindowInfo(uint option, uint relativeTo);
        [DllImport(Lib)] public static extern uint CGMainDisplayID();
        [DllImport(Lib)] public static extern int CGGetActiveDisplayList(uint max, uint[] displays, out uint count);
        [DllImport(Lib)] public static extern bool CGDisplayIsBuiltin(uint display);
        [DllImport(Lib)] public static extern nuint CGDisplayPixelsWide(uint display);
        [DllImport(Lib)] public static extern nuint CGDisplayPixelsHigh(uint display);
        [DllImport(Lib)] public static extern bool CGPreflightScreenCaptureAccess();

        public const ulong FlagShift = 0x20000, FlagControl = 0x40000, FlagOption = 0x80000, FlagCommand = 0x100000, FlagCaps = 0x10000;

        public static ObjC.Point2 Mouse()
        {
            var e = CGEventCreate(IntPtr.Zero);
            if (e == IntPtr.Zero) return default;
            try { return CGEventGetLocation(e); } finally { CoreAudio.CFRelease(e); }
        }

        public static void Key(ushort code, ulong flags)
        {
            foreach (var down in new[] { true, false })
            {
                var e = CGEventCreateKeyboardEvent(IntPtr.Zero, code, down);
                if (e == IntPtr.Zero) return;
                CGEventSetFlags(e, flags);
                CGEventPost(0, e);
                CoreAudio.CFRelease(e);
            }
        }

        /// <summary>Windows-Tastencode → macOS-Tastencode (ANSI-Tastatur).</summary>
        public static ushort KeyCode(uint vk)
        {
            switch (vk)
            {
                case 0x0D: return 36; case 0x09: return 48; case 0x1B: return 53; case 0x20: return 49; case 0x08: return 51;
                case 0x25: return 123; case 0x27: return 124; case 0x26: return 126; case 0x28: return 125;
            }
            const string letters = "ASDFHGZXCV\0BQWERYT";
            char c = char.ToUpperInvariant((char)vk);
            int i = letters.IndexOf(c);
            if (i >= 0) return (ushort)i;
            return c switch
            {
                'O' => 31, 'U' => 32, 'I' => 34, 'P' => 35, 'L' => 37, 'J' => 38, 'K' => 40, 'N' => 45, 'M' => 46,
                '1' => 18, '2' => 19, '3' => 20, '4' => 21, '6' => 22, '5' => 23, '9' => 25, '7' => 26, '8' => 28, '0' => 29,
                _ => 0xFFFF,
            };
        }

        public sealed class Win { public long Number; public int Pid; public string Owner, Title; public double X, Y, W, H; public long Layer; }

        /// <summary>Sichtbare Fenster von vorn nach hinten (Titel nur mit Erlaubnis „Bildschirmaufnahme“).</summary>
        public static List<Win> Windows()
        {
            var list = new List<Win>();
            try
            {
                ObjC.Pool(() =>
                {
                    var arr = CGWindowListCopyWindowInfo(1 | 16, 0);   // nur sichtbare, ohne Schreibtisch
                    if (arr == IntPtr.Zero) return;
                    try
                    {
                        foreach (var d in ObjC.Items(arr))
                        {
                            var b = ObjC.Get(d, "kCGWindowBounds");
                            list.Add(new Win
                            {
                                Number = ObjC.NumLong(ObjC.Get(d, "kCGWindowNumber")),
                                Pid = (int)ObjC.NumLong(ObjC.Get(d, "kCGWindowOwnerPID")),
                                Owner = ObjC.ToStr(ObjC.Get(d, "kCGWindowOwnerName")) ?? "",
                                Title = ObjC.ToStr(ObjC.Get(d, "kCGWindowName")) ?? "",
                                Layer = ObjC.NumLong(ObjC.Get(d, "kCGWindowLayer")),
                                X = ObjC.NumDouble(ObjC.Get(b, "X")), Y = ObjC.NumDouble(ObjC.Get(b, "Y")),
                                W = ObjC.NumDouble(ObjC.Get(b, "Width")), H = ObjC.NumDouble(ObjC.Get(b, "Height")),
                            });
                        }
                    }
                    finally { CoreAudio.CFRelease(arr); }
                });
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        }
    }

    // =====================================================================
    //  Laufende Apps (NSWorkspace / NSRunningApplication)
    // =====================================================================
    public static class MacApps
    {
        public sealed class App { public int Pid; public string Name, BundleId, Path; }

        public static int FrontPid() => ObjC.Pool(() => (int)ObjC.Long(ObjC.Call(ObjC.Workspace, "frontmostApplication"), "processIdentifier"));

        public static List<App> Running()
        {
            var list = new List<App>();
            try
            {
                ObjC.Pool(() =>
                {
                    foreach (var a in ObjC.Items(ObjC.Call(ObjC.Workspace, "runningApplications")))
                    {
                        if (ObjC.Long(a, "activationPolicy") != 0) continue;   // nur normale Apps
                        list.Add(new App
                        {
                            Pid = (int)ObjC.Long(a, "processIdentifier"),
                            Name = ObjC.ToStr(ObjC.Call(a, "localizedName")) ?? "",
                            BundleId = ObjC.ToStr(ObjC.Call(a, "bundleIdentifier")) ?? "",
                            Path = ObjC.ToStr(ObjC.Call(ObjC.Call(a, "bundleURL"), "path")),
                        });
                    }
                });
            }
            catch (Exception ex) { Program.Log(ex); }
            return list;
        }

        public static string NameOfPid(int pid)
        {
            return ObjC.Pool(() =>
            {
                var a = ObjC.SendL(ObjC.Cls("NSRunningApplication"), ObjC.Sel("runningApplicationWithProcessIdentifier:"), pid);
                var n = ObjC.ToStr(ObjC.Call(a, "localizedName"));
                if (!string.IsNullOrEmpty(n)) return n;
                try { return System.Diagnostics.Process.GetProcessById(pid).ProcessName; } catch { return null; }
            });
        }

        public static bool Activate(int pid)
        {
            if (pid <= 0) return false;
            return ObjC.Pool(() =>
            {
                var a = ObjC.SendL(ObjC.Cls("NSRunningApplication"), ObjC.Sel("runningApplicationWithProcessIdentifier:"), pid);
                if (a == IntPtr.Zero) return false;
                ObjC.SendL(a, ObjC.Sel("activateWithOptions:"), 2);   // NSApplicationActivateIgnoringOtherApps
                return true;
            });
        }

        /// <summary>Pfad der App zu einer Bundle-ID oder einem Namen (null = nicht gefunden).</summary>
        public static string Find(string idOrName)
        {
            if (string.IsNullOrWhiteSpace(idOrName)) return null;
            try
            {
                if (idOrName.Contains('.') && !idOrName.Contains(' '))
                {
                    var p = ObjC.Pool(() => ObjC.ToStr(ObjC.Call(ObjC.Call(ObjC.Workspace, "URLForApplicationWithBundleIdentifier:", ObjC.Str(idOrName)), "path")));
                    if (!string.IsNullOrEmpty(p)) return p;
                }
                var run = Running().FirstOrDefault(a => string.Equals(a.Name, idOrName, StringComparison.OrdinalIgnoreCase) || string.Equals(a.BundleId, idOrName, StringComparison.OrdinalIgnoreCase));
                if (run?.Path != null) return run.Path;
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                foreach (var dir in new[] { "/Applications", "/System/Applications", "/System/Applications/Utilities", "/Applications/Utilities", Path.Combine(home, "Applications") })
                {
                    var f = Path.Combine(dir, idOrName + ".app");
                    if (Directory.Exists(f)) return f;
                }
            }
            catch { }
            return null;
        }

        public static string NameOfBundle(string bundleId)
        {
            var p = Find(bundleId);
            return p == null ? null : Path.GetFileNameWithoutExtension(p);
        }
    }

    // =====================================================================
    //  Rechner: CPU, Arbeitsspeicher (mach), Akku (pmset), Helligkeit (DisplayServices)
    // =====================================================================
    public static unsafe class MachStats
    {
        const string Sys = "/usr/lib/libSystem.dylib";
        [DllImport(Sys)] static extern uint mach_host_self();
        [DllImport(Sys)] static extern int host_statistics(uint host, int flavor, int* info, ref uint count);
        [DllImport(Sys)] static extern int host_statistics64(uint host, int flavor, int* info, ref uint count);
        [DllImport(Sys)] static extern int sysctlbyname(string name, void* oldp, ref nuint oldlen, IntPtr newp, nuint newlen);

        public static long SysctlLong(string name)
        {
            long v = 0; nuint len = 8;
            return sysctlbyname(name, &v, ref len, IntPtr.Zero, 0) == 0 ? v : 0;
        }

        /// <summary>CPU-Takte: (user+system+nice, gesamt).</summary>
        public static (long busy, long total) CpuTicks()
        {
            int* t = stackalloc int[4];
            uint count = 4;
            if (host_statistics(mach_host_self(), 3, t, ref count) != 0) return (0, 0);
            long user = (uint)t[0], sys = (uint)t[1], idle = (uint)t[2], nice = (uint)t[3];
            return (user + sys + nice, user + sys + idle + nice);
        }

        /// <summary>Belegter Speicher wie in der Aktivitätsanzeige (App + Gesperrt + Komprimiert), in Bytes.</summary>
        public static (double used, double total) Memory()
        {
            long total = SysctlLong("hw.memsize");
            long page = SysctlLong("hw.pagesize");
            if (page <= 0) page = 16384;
            int* v = stackalloc int[40];
            uint count = 38;
            if (host_statistics64(mach_host_self(), 4, v, ref count) != 0) return (0, total);
            byte* b = (byte*)v;
            uint wire = *(uint*)(b + 12);
            uint purgeable = *(uint*)(b + 88);
            uint compressor = *(uint*)(b + 128);
            uint internalPages = *(uint*)(b + 140);
            double used = ((double)internalPages - purgeable + wire + compressor) * page;
            return (Math.Max(0, used), total);
        }
    }

    public static class MacPower
    {
        static (int pct, bool ac, bool charging, bool has) last = (100, true, false, false);
        static DateTime at = DateTime.MinValue;
        static bool busy;

        /// <summary>Akku aus „pmset -g batt“ (im Hintergrund alle 20 s aufgefrischt).</summary>
        public static (int pct, bool ac, bool charging, bool has) Get()
        {
            if ((DateTime.Now - at).TotalSeconds > 20 && !busy)
            {
                busy = true;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var (ok, o) = await Proc.RunAsync("/usr/bin/pmset", "-g", "batt");
                        if (ok && o != null)
                        {
                            bool ac = o.Contains("'AC Power'");
                            var m = System.Text.RegularExpressions.Regex.Match(o, @"(\d+)%;\s*([a-zA-Z ]+);");
                            if (m.Success)
                            {
                                string st = m.Groups[2].Value.Trim().ToLowerInvariant();
                                last = (int.Parse(m.Groups[1].Value), ac, st == "charging" || st == "charged" || st == "finishing charge", true);
                            }
                            else last = (100, true, false, false);
                        }
                    }
                    catch { }
                    finally { at = DateTime.Now; busy = false; }
                });
            }
            return last;
        }
    }

    public static class DisplayServices
    {
        const string Lib = "/System/Library/PrivateFrameworks/DisplayServices.framework/DisplayServices";
        [DllImport(Lib)] static extern int DisplayServicesGetBrightness(uint display, out float brightness);
        [DllImport(Lib)] static extern int DisplayServicesSetBrightness(uint display, float brightness);
        static bool failed;

        public static float? Get(uint display)
        {
            if (failed) return null;
            try { return DisplayServicesGetBrightness(display, out float b) == 0 ? b : null; }
            catch { failed = true; return null; }
        }

        public static void Set(uint display, float v)
        {
            if (failed) return;
            try { DisplayServicesSetBrightness(display, Math.Clamp(v, 0, 1)); } catch { failed = true; }
        }

        public static uint BuiltIn()
        {
            try
            {
                var ids = new uint[16];
                if (CG.CGGetActiveDisplayList(16, ids, out uint n) != 0) return 0;
                for (int i = 0; i < n; i++) if (CG.CGDisplayIsBuiltin(ids[i])) return ids[i];
            }
            catch { }
            return 0;
        }
    }

    // =====================================================================
    //  Bluetooth: verbundene und gekoppelte Geräte mit Akku (system_profiler), Strom an/aus (IOBluetooth)
    // =====================================================================
    public static class MacBt
    {
        public sealed class Dev
        {
            public string Name, Address, Kind;
            public bool Connected;
            public int? Main, Left, Right, Case;
            public int? Battery => Main ?? (Left.HasValue && Right.HasValue ? Math.Min(Left.Value, Right.Value) : Left ?? Right);
            public bool IsAudio => Kind is "Headphones" or "Headset" or "Speaker" or "Lautsprecher" || (Name ?? "").IndexOf("AirPods", StringComparison.OrdinalIgnoreCase) >= 0 || (Name ?? "").IndexOf("Beats", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static List<Dev> devices = new List<Dev>();
        static bool? powered;
        static DateTime at = DateTime.MinValue;
        static Task running;
        public static event Action Updated;

        public static List<Dev> Devices { get { Refresh(); return devices; } }
        public static bool? Powered { get { Refresh(); return powered; } }

        /// <summary>Höchstens alle 4 Sekunden neu lesen (system_profiler braucht etwa eine Sekunde).</summary>
        public static Task Refresh(bool force = false)
        {
            if (running != null && !running.IsCompleted) return running;
            if (!force && (DateTime.Now - at).TotalSeconds < 4) return Task.CompletedTask;
            return running = Task.Run(ReadAsync);
        }

        static async Task ReadAsync()
        {
            try
            {
                var (ok, json) = await Proc.RunAsync("/usr/sbin/system_profiler", "SPBluetoothDataType", "-json", "-detailLevel", "basic");
                if (!ok || string.IsNullOrWhiteSpace(json)) return;
                var root = (JsonNode.Parse(json)?["SPBluetoothDataType"] as JsonArray)?.FirstOrDefault();
                if (root == null) return;
                var list = new List<Dev>();
                void Add(JsonNode arr, bool connected)
                {
                    foreach (var item in arr as JsonArray ?? new JsonArray())
                        foreach (var kv in item as JsonObject ?? new JsonObject())
                        {
                            var p = kv.Value as JsonObject;
                            list.Add(new Dev
                            {
                                Name = kv.Key, Connected = connected,
                                Address = p?["device_address"]?.ToString(),
                                Kind = p?["device_minorType"]?.ToString() ?? "",
                                Main = Pct(p?["device_batteryLevelMain"]), Left = Pct(p?["device_batteryLevelLeft"]),
                                Right = Pct(p?["device_batteryLevelRight"]), Case = Pct(p?["device_batteryLevelCase"]),
                            });
                        }
                }
                Add(root["device_connected"], true);
                Add(root["device_not_connected"], false);
                devices = list;
                string state = root["controller_properties"]?["controller_state"]?.ToString();
                powered = state == null ? null : state.Contains("on");
            }
            catch (Exception ex) { Program.Log(ex); }
            finally
            {
                at = DateTime.Now;
                Dispatcher.UIThread.Post(() => Updated?.Invoke());
            }
        }

        static int? Pct(JsonNode n)
        {
            var s = n?.ToString()?.Trim().TrimEnd('%').Trim();
            return int.TryParse(s, out int v) ? Math.Clamp(v, 0, 100) : null;
        }

        const string IOB = "/System/Library/Frameworks/IOBluetooth.framework/IOBluetooth";
        [DllImport(IOB)] static extern int IOBluetoothPreferenceGetControllerPowerState();
        [DllImport(IOB)] static extern void IOBluetoothPreferenceSetControllerPowerState(int state);

        public static bool? PowerState()
        {
            try { return IOBluetoothPreferenceGetControllerPowerState() != 0; } catch { return Powered; }
        }

        public static void SetPower(bool on)
        {
            try { IOBluetoothPreferenceSetControllerPowerState(on ? 1 : 0); } catch (Exception ex) { Program.Log(ex); }
            _ = Refresh(true);
        }
    }

    // =====================================================================
    //  Globale Tastenkürzel (Carbon RegisterEventHotKey – braucht keine Bedienungshilfen-Erlaubnis)
    // =====================================================================
    public static unsafe class CarbonHotkeys
    {
        const string Lib = "/System/Library/Frameworks/Carbon.framework/Carbon";
        [StructLayout(LayoutKind.Sequential)] struct EventTypeSpec { public uint Class, Kind; }
        [StructLayout(LayoutKind.Sequential)] struct HotKeyId { public uint Signature, Id; }

        [DllImport(Lib)] static extern IntPtr GetApplicationEventTarget();
        [DllImport(Lib)] static extern int InstallEventHandler(IntPtr target, IntPtr handler, uint n, EventTypeSpec* list, IntPtr user, out IntPtr handlerRef);
        [DllImport(Lib)] static extern int RegisterEventHotKey(uint keyCode, uint mods, HotKeyId id, IntPtr target, uint options, out IntPtr hotKeyRef);
        [DllImport(Lib)] static extern int UnregisterEventHotKey(IntPtr hotKeyRef);
        [DllImport(Lib)] static extern int GetEventParameter(IntPtr ev, uint name, uint type, IntPtr outType, nuint size, IntPtr outSize, HotKeyId* data);

        static bool installed;
        static readonly Dictionary<int, IntPtr> refs = new Dictionary<int, IntPtr>();
        public static Action<int> Pressed;

        /// <summary>Windows-Modifizierer (1 Alt, 2 Strg, 4 Umschalt, 8 Win) → Carbon (Option, Control, Shift, Command).</summary>
        static uint Mods(uint m) => ((m & 1) != 0 ? 0x800u : 0) | ((m & 2) != 0 ? 0x1000u : 0) | ((m & 4) != 0 ? 0x200u : 0) | ((m & 8) != 0 ? 0x100u : 0);

        public static bool Register(int id, uint mods, uint vk)
        {
            try
            {
                if (!installed)
                {
                    var spec = new EventTypeSpec { Class = CoreAudio.FourCC("keyb"), Kind = 5 };
                    delegate* unmanaged<IntPtr, IntPtr, IntPtr, int> h = &OnHotKey;
                    if (InstallEventHandler(GetApplicationEventTarget(), (IntPtr)h, 1, &spec, IntPtr.Zero, out _) != 0) return false;
                    installed = true;
                }
                ushort code = CG.KeyCode(vk);
                if (code == 0xFFFF) return false;
                Unregister(id);
                var hid = new HotKeyId { Signature = CoreAudio.FourCC("Insl"), Id = (uint)id };
                if (RegisterEventHotKey(code, Mods(mods & 0xF), hid, GetApplicationEventTarget(), 0, out IntPtr r) != 0) return false;
                refs[id] = r;
                return true;
            }
            catch (Exception ex) { Program.Log(ex); return false; }
        }

        public static void Unregister(int id)
        {
            if (refs.TryGetValue(id, out var r)) { try { UnregisterEventHotKey(r); } catch { } refs.Remove(id); }
        }

        [UnmanagedCallersOnly]
        static int OnHotKey(IntPtr next, IntPtr ev, IntPtr user)
        {
            try
            {
                HotKeyId hid;
                if (GetEventParameter(ev, CoreAudio.FourCC("----"), CoreAudio.FourCC("hkid"), IntPtr.Zero, (nuint)sizeof(HotKeyId), IntPtr.Zero, &hid) == 0)
                {
                    int id = (int)hid.Id;
                    Dispatcher.UIThread.Post(() => Pressed?.Invoke(id));
                }
            }
            catch { }
            return 0;
        }
    }

    // =====================================================================
    //  Bildschirm sperren, Ansagen, Pfade
    // =====================================================================
    public static class MacMisc
    {
        [DllImport("/System/Library/PrivateFrameworks/login.framework/Versions/Current/login")]
        static extern int SACLockScreenImmediate();

        public static bool Lock()
        {
            try { SACLockScreenImmediate(); return true; }
            catch
            {
                try { System.Diagnostics.Process.Start("/usr/bin/pmset", "displaysleepnow"); return true; } catch { return false; }
            }
        }

        /// <summary>Ablageort für Bildschirmfotos (Einstellung von „Bildschirmfoto“, sonst Schreibtisch).</summary>
        public static string ScreenshotFolder()
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("/usr/bin/defaults", "read com.apple.screencapture location") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                using var p = System.Diagnostics.Process.Start(psi);
                string o = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(2000);
                if (o.StartsWith("~")) o = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), o.TrimStart('~', '/'));
                if (Directory.Exists(o)) return o;
            }
            catch { }
            return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        }

        /// <summary>Programme aus Homebrew (Apple Silicon und Intel) auch finden, wenn die App über den Finder startet.</summary>
        public static void FixPath()
        {
            var path = Environment.GetEnvironmentVariable("PATH") ?? "/usr/bin:/bin:/usr/sbin:/sbin";
            foreach (var dir in new[] { "/usr/local/bin", "/opt/homebrew/bin" })
                if (!path.Split(':').Contains(dir)) path = dir + ":" + path;
            Environment.SetEnvironmentVariable("PATH", path);
        }
    }
}
