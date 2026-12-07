using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicIsland
{
    /// <summary>Texterkennung mit Apples Vision-Framework (VNRecognizeTextRequest) – offline, ohne Zusatzprogramme.</summary>
    public static unsafe class MacVision
    {
        public static string Recognize(string imageFile)
        {
            if (!ObjC.Load("Vision")) throw new Exception("Die Texterkennung von macOS (Vision) ist nicht verfügbar.");
            return ObjC.Pool(() =>
            {
                var handler = ObjC.Send(ObjC.Call("VNImageRequestHandler", "alloc"), ObjC.Sel("initWithURL:options:"), ObjC.FileUrl(imageFile), ObjC.Dict());
                var req = ObjC.New("VNRecognizeTextRequest");
                try
                {
                    ObjC.SendL(req, ObjC.Sel("setRecognitionLevel:"), 0);          // genau
                    ObjC.SendB(req, ObjC.Sel("setUsesLanguageCorrection:"), true);
                    ObjC.Send(req, ObjC.Sel("setRecognitionLanguages:"), ObjC.Array(ObjC.Str("de-DE"), ObjC.Str("en-US")));
                    IntPtr err = IntPtr.Zero;
                    if (!ObjC.SendRetBPP(handler, ObjC.Sel("performRequests:error:"), ObjC.Array(req), &err))
                        throw new Exception("Die Texterkennung ist fehlgeschlagen" + (err != IntPtr.Zero ? ": " + ObjC.ToStr(ObjC.Call(err, "localizedDescription")) : "."));
                    var lines = new List<string>();
                    foreach (var obs in ObjC.Items(ObjC.Call(req, "results")))
                    {
                        var top = ObjC.SendL(obs, ObjC.Sel("topCandidates:"), 1);
                        if (ObjC.Count(top) == 0) continue;
                        var s = ObjC.ToStr(ObjC.Call(ObjC.At(top, 0), "string"));
                        if (!string.IsNullOrWhiteSpace(s)) lines.Add(s);
                    }
                    return string.Join("\n", lines).Trim();
                }
                finally { ObjC.Release(req); ObjC.Release(handler); }
            });
        }
    }
}
