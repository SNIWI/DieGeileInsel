using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace DynamicIsland
{
    /// <summary>
    /// Kleine Brücke zur Objective-C-Laufzeit (AppKit, IOBluetooth, CoreBluetooth, Vision …) ohne Zusatzpakete:
    /// objc_msgSend mit festen Signaturen, NSString/NSNumber/NSArray/NSDictionary/NSData und eigene Klassen für Delegates.
    /// </summary>
    public static unsafe class ObjC
    {
        const string Lib = "/usr/lib/libobjc.A.dylib";
        const string Sys = "/usr/lib/libSystem.dylib";

        [DllImport(Lib)] public static extern IntPtr objc_getClass(string name);
        [DllImport(Lib)] public static extern IntPtr sel_registerName(string name);
        [DllImport(Lib)] public static extern IntPtr objc_allocateClassPair(IntPtr superclass, string name, nint extraBytes);
        [DllImport(Lib)] public static extern void objc_registerClassPair(IntPtr cls);
        [DllImport(Lib)] public static extern bool class_addMethod(IntPtr cls, IntPtr sel, IntPtr imp, string types);
        [DllImport(Lib)] public static extern IntPtr objc_getProtocol(string name);
        [DllImport(Lib)] public static extern bool class_addProtocol(IntPtr cls, IntPtr protocol);
        [DllImport(Lib)] public static extern IntPtr objc_autoreleasePoolPush();
        [DllImport(Lib)] public static extern void objc_autoreleasePoolPop(IntPtr pool);

        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr r, IntPtr s);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr r, IntPtr s, IntPtr a);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr r, IntPtr s, IntPtr a, IntPtr b);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr r, IntPtr s, IntPtr a, IntPtr b, IntPtr c);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendL(IntPtr r, IntPtr s, long a);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendPL(IntPtr r, IntPtr s, IntPtr a, long b);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendD(IntPtr r, IntPtr s, double a);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendB(IntPtr r, IntPtr s, bool a);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendF(IntPtr r, IntPtr s, float a);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendPPP(IntPtr r, IntPtr s, IntPtr a, IntPtr b, IntPtr* c);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern int SendOpen(IntPtr r, IntPtr s, IntPtr* channel, ushort psm, IntPtr del);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern int SendWrite(IntPtr r, IntPtr s, byte* data, ushort len);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendArr(IntPtr r, IntPtr s, IntPtr* objs, nuint count);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendBytes(IntPtr r, IntPtr s, byte* bytes, nuint len);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern long SendRetL(IntPtr r, IntPtr s);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern long SendRetLP(IntPtr r, IntPtr s, IntPtr a);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern bool SendRetB(IntPtr r, IntPtr s);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern bool SendRetBPP(IntPtr r, IntPtr s, IntPtr a, IntPtr* err);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern double SendRetD(IntPtr r, IntPtr s);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern float SendRetF(IntPtr r, IntPtr s);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern Point2 SendRetPt(IntPtr r, IntPtr s);

        [StructLayout(LayoutKind.Sequential)] public struct Point2 { public double X, Y; }

        [DllImport(Sys)] static extern IntPtr dlopen(string path, int mode);

        static readonly Dictionary<string, IntPtr> sels = new Dictionary<string, IntPtr>();
        static readonly Dictionary<string, IntPtr> classes = new Dictionary<string, IntPtr>();
        static readonly HashSet<string> loaded = new HashSet<string>();

        public static IntPtr Sel(string name)
        {
            lock (sels)
            {
                if (!sels.TryGetValue(name, out var s)) sels[name] = s = sel_registerName(name);
                return s;
            }
        }

        public static IntPtr Cls(string name)
        {
            lock (classes)
            {
                if (!classes.TryGetValue(name, out var c) || c == IntPtr.Zero) classes[name] = c = objc_getClass(name);
                return c;
            }
        }

        /// <summary>System-Framework laden (z. B. "IOBluetooth"), damit seine Klassen bekannt sind.</summary>
        public static bool Load(string framework, bool privateFramework = false)
        {
            lock (loaded)
            {
                if (loaded.Contains(framework)) return true;
                string root = privateFramework ? "/System/Library/PrivateFrameworks/" : "/System/Library/Frameworks/";
                var h = dlopen(root + framework + ".framework/" + framework, 1);
                if (h == IntPtr.Zero) return false;
                loaded.Add(framework);
                return true;
            }
        }

        // ---------------- Kurzformen ----------------
        public static IntPtr Call(IntPtr r, string sel) => r == IntPtr.Zero ? IntPtr.Zero : Send(r, Sel(sel));
        public static IntPtr Call(IntPtr r, string sel, IntPtr a) => r == IntPtr.Zero ? IntPtr.Zero : Send(r, Sel(sel), a);
        public static IntPtr Call(IntPtr r, string sel, IntPtr a, IntPtr b) => r == IntPtr.Zero ? IntPtr.Zero : Send(r, Sel(sel), a, b);
        public static IntPtr Call(string cls, string sel) => Send(Cls(cls), Sel(sel));
        public static IntPtr Call(string cls, string sel, IntPtr a) => Send(Cls(cls), Sel(sel), a);
        public static long Long(IntPtr r, string sel) => r == IntPtr.Zero ? 0 : SendRetL(r, Sel(sel));
        public static bool Bool(IntPtr r, string sel) => r != IntPtr.Zero && SendRetB(r, Sel(sel));
        public static double Double(IntPtr r, string sel) => r == IntPtr.Zero ? 0 : SendRetD(r, Sel(sel));

        public static IntPtr New(string cls) => Call(Call(cls, "alloc"), "init");
        public static void Release(IntPtr o) { if (o != IntPtr.Zero) Send(o, Sel("release")); }
        public static IntPtr Retain(IntPtr o) => o == IntPtr.Zero ? o : Send(o, Sel("retain"));

        // ---------------- Foundation ----------------
        public static IntPtr Str(string s)
        {
            if (s == null) return IntPtr.Zero;
            var p = Marshal.StringToCoTaskMemUTF8(s);
            try { return Send(Cls("NSString"), Sel("stringWithUTF8String:"), p); }
            finally { Marshal.FreeCoTaskMem(p); }
        }

        public static string ToStr(IntPtr ns)
        {
            if (ns == IntPtr.Zero) return null;
            if (!IsKind(ns, "NSString"))
            {
                if (IsKind(ns, "NSNumber")) return ToStr(Call(ns, "stringValue"));
                return null;
            }
            var p = Send(ns, Sel("UTF8String"));
            return p == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(p);
        }

        public static bool IsKind(IntPtr obj, string cls) => obj != IntPtr.Zero && Cls(cls) != IntPtr.Zero && SendRetLP(obj, Sel("isKindOfClass:"), Cls(cls)) != 0;

        public static IntPtr Num(long v) => SendL(Cls("NSNumber"), Sel("numberWithLongLong:"), v);
        public static IntPtr NumD(double v) => SendD(Cls("NSNumber"), Sel("numberWithDouble:"), v);
        public static IntPtr NumB(bool v) => SendB(Cls("NSNumber"), Sel("numberWithBool:"), v);
        public static long NumLong(IntPtr n) => n == IntPtr.Zero ? 0 : SendRetL(n, Sel("longLongValue"));
        public static double NumDouble(IntPtr n) => n == IntPtr.Zero ? 0 : SendRetD(n, Sel("doubleValue"));

        public static long Count(IntPtr arr) => arr == IntPtr.Zero ? 0 : SendRetL(arr, Sel("count"));
        public static IntPtr At(IntPtr arr, long i) => SendL(arr, Sel("objectAtIndex:"), i);

        public static IEnumerable<IntPtr> Items(IntPtr arr)
        {
            long n = Count(arr);
            for (long i = 0; i < n; i++) yield return At(arr, i);
        }

        public static IntPtr Get(IntPtr dict, string key) => dict == IntPtr.Zero ? IntPtr.Zero : Send(dict, Sel("objectForKey:"), Str(key));

        public static IntPtr Array(params IntPtr[] items)
        {
            fixed (IntPtr* p = items) return SendArr(Cls("NSArray"), Sel("arrayWithObjects:count:"), p, (nuint)items.Length);
        }

        public static IntPtr Dict(params (string key, IntPtr value)[] pairs)
        {
            var d = Call("NSMutableDictionary", "dictionary");
            foreach (var (k, v) in pairs) Send(d, Sel("setObject:forKey:"), v, Str(k));
            return d;
        }

        public static byte[] Bytes(IntPtr nsdata)
        {
            if (nsdata == IntPtr.Zero) return null;
            long len = SendRetL(nsdata, Sel("length"));
            var p = Send(nsdata, Sel("bytes"));
            if (len <= 0 || p == IntPtr.Zero) return System.Array.Empty<byte>();
            var b = new byte[len];
            Marshal.Copy(p, b, 0, (int)len);
            return b;
        }

        public static IntPtr Data(byte[] b)
        {
            fixed (byte* p = b) return SendBytes(Cls("NSData"), Sel("dataWithBytes:length:"), p, (nuint)b.Length);
        }

        public static IntPtr FileUrl(string path) => Call("NSURL", "fileURLWithPath:", Str(path));

        /// <summary>Block mit Autorelease-Pool ausführen (nötig außerhalb des Haupt-Threads).</summary>
        public static T Pool<T>(Func<T> f)
        {
            var pool = objc_autoreleasePoolPush();
            try { return f(); }
            finally { objc_autoreleasePoolPop(pool); }
        }

        public static void Pool(Action f)
        {
            var pool = objc_autoreleasePoolPush();
            try { f(); }
            finally { objc_autoreleasePoolPop(pool); }
        }

        /// <summary>Eigene Objective-C-Klasse anlegen (für Delegates). Methoden: (Selektor, Funktionszeiger, Typ-Kodierung).</summary>
        public static IntPtr MakeClass(string name, string super, string[] protocols, params (string sel, IntPtr imp, string types)[] methods)
        {
            var existing = objc_getClass(name);
            if (existing != IntPtr.Zero) return existing;
            var cls = objc_allocateClassPair(Cls(super), name, 0);
            if (cls == IntPtr.Zero) return objc_getClass(name);
            foreach (var p in protocols ?? System.Array.Empty<string>())
            {
                var proto = objc_getProtocol(p);
                if (proto != IntPtr.Zero) class_addProtocol(cls, proto);
            }
            foreach (var (sel, imp, types) in methods) class_addMethod(cls, Sel(sel), imp, types);
            objc_registerClassPair(cls);
            return cls;
        }

        // ---------------- AppKit-Helfer ----------------
        public static IntPtr Workspace => Call("NSWorkspace", "sharedWorkspace");

        /// <summary>PNG-Bytes eines NSImage (für Avalonia-Bitmaps).</summary>
        public static byte[] PngOf(IntPtr nsImage, int size = 64)
        {
            if (nsImage == IntPtr.Zero) return null;
            return Pool(() =>
            {
                var tiff = Call(nsImage, "TIFFRepresentation");
                if (tiff == IntPtr.Zero) return null;
                var rep = Call("NSBitmapImageRep", "imageRepWithData:", tiff);
                if (rep == IntPtr.Zero) return null;
                var png = SendLP(rep, Sel("representationUsingType:properties:"), 4, Dict());   // NSBitmapImageFileTypePNG
                return Bytes(png);
            });
        }

        [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr SendLP(IntPtr r, IntPtr s, long a, IntPtr b);

        /// <summary>Symbol einer Datei oder App (NSWorkspace iconForFile:) als PNG.</summary>
        public static byte[] IconPng(string path)
        {
            if (string.IsNullOrEmpty(path) || !(File.Exists(path) || Directory.Exists(path))) return null;
            try
            {
                return Pool(() =>
                {
                    var img = Call(Workspace, "iconForFile:", Str(path));
                    if (img == IntPtr.Zero) return null;
                    // kleinere Größe setzen, damit die größte Darstellung nicht mitkommt
                    var sz = new Point2 { X = 128, Y = 128 };
                    SetSize(img, Sel("setSize:"), sz);
                    return PngOf(img);
                });
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }

        [DllImport(Lib, EntryPoint = "objc_msgSend")] static extern void SetSize(IntPtr r, IntPtr s, Point2 size);
    }
}
