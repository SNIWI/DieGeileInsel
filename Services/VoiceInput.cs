using System;
using System.Linq;
using System.Threading.Tasks;
using Windows.Media.SpeechRecognition;

namespace DynamicIsland
{
    /// <summary>
    /// Diktieren direkt in der Island über die Windows-Spracherkennung (ohne Zusatzpakete).
    /// Zeigt schon während des Sprechens, was erkannt wurde. Braucht in Windows
    /// „Datenschutz › Spracherkennung › Online-Spracherkennung“ – sonst meldet <see cref="Failed"/> „privacy“.
    /// Ereignisse kommen aus einem Hintergrund-Thread.
    /// </summary>
    public sealed class VoiceInput : IDisposable
    {
        SpeechRecognizer rec;
        string finalText = "";

        public bool Listening { get; private set; }
        /// <summary>Ganzer bisher erkannter Text (fertige Sätze + was gerade gesprochen wird).</summary>
        public event Action<string> Changed;
        /// <summary>Zuhören beendet (Stille, Stopp oder Fehler).</summary>
        public event Action Stopped;
        /// <summary>Start ging nicht: "privacy" (Online-Spracherkennung aus), "mic" (kein Mikrofon) oder die Fehlermeldung.</summary>
        public event Action<string> Failed;

        public async Task<bool> StartAsync(string startText = "")
        {
            await StopAsync();
            finalText = (startText ?? "").Trim();
            try
            {
                var de = SpeechRecognizer.SupportedTopicLanguages.FirstOrDefault(l => l.LanguageTag.StartsWith("de", StringComparison.OrdinalIgnoreCase));
                rec?.Dispose();
                rec = de != null ? new SpeechRecognizer(de) : new SpeechRecognizer();
                rec.Constraints.Add(new SpeechRecognitionTopicConstraint(SpeechRecognitionScenario.Dictation, "diktat"));
                var compiled = await rec.CompileConstraintsAsync();
                if (compiled.Status != SpeechRecognitionResultStatus.Success) { Failed?.Invoke(compiled.Status.ToString()); return false; }
                rec.ContinuousRecognitionSession.AutoStopSilenceTimeout = TimeSpan.FromSeconds(4);
                rec.HypothesisGenerated += (s, e) => Changed?.Invoke(Join(finalText, e.Hypothesis?.Text));
                rec.ContinuousRecognitionSession.ResultGenerated += (s, e) =>
                {
                    if (e.Result.Status == SpeechRecognitionResultStatus.Success && !string.IsNullOrWhiteSpace(e.Result.Text))
                        finalText = Join(finalText, e.Result.Text);
                    Changed?.Invoke(finalText);
                };
                rec.ContinuousRecognitionSession.Completed += (s, e) => { Listening = false; Stopped?.Invoke(); };
                await rec.ContinuousRecognitionSession.StartAsync();
                Listening = true;
                return true;
            }
            catch (Exception ex)
            {
                Listening = false;
                uint hr = (uint)ex.HResult;
                if (hr == 0x80045509) Failed?.Invoke("privacy");           // Online-Spracherkennung nicht erlaubt
                else if (hr == 0x8004503A || hr == 0x80070005) Failed?.Invoke("mic");   // kein Mikrofon / kein Zugriff
                else { Program.Log(ex); Failed?.Invoke(ex.Message); }
                return false;
            }
        }

        public async Task StopAsync()
        {
            if (rec == null || !Listening) { Listening = false; return; }
            try { await rec.ContinuousRecognitionSession.StopAsync(); } catch { }
            Listening = false;
        }

        static string Join(string a, string b) => string.IsNullOrWhiteSpace(b) ? a : string.IsNullOrWhiteSpace(a) ? b.Trim() : a.TrimEnd() + " " + b.Trim();

        public void Dispose()
        {
            try { rec?.Dispose(); } catch { }
            rec = null;
        }
    }
}
