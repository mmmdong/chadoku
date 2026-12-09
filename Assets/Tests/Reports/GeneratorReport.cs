using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Nyangjari.Core;
using Debug = UnityEngine.Debug;

namespace Nyangjari.Tests
{
    // Own assembly: Unity runs [Explicit] tests in assembly-filtered runs, so this keeps the minutes-long report out of
    // run_tests(assembly_names=["Nyangjari.Tests.EditMode"]). Run it by name, or with assembly_names=["Nyangjari.Tests.Reports"].
    public class GeneratorReport
    {
        // Gate R2 (plan §6): acceptance < 2% or > 5 s per level at 11×11 or 10×10 k=2 triggers the fallback ladder.
        [Test, Explicit("Gate R2 report; minutes long")]
        public void Throughput_Report()
        {
            const int Target = 20, Cap = 150;
            var rows = new[] { (7, 1, false), (8, 1, false), (9, 1, false), (10, 1, false), (10, 1, true), (11, 1, false), (11, 1, true), (10, 2, true) };
            var sb = new StringBuilder($"Generator throughput (repairIters {new GenOptions().repairIters}; target {Target}, cap {Cap} attempts)\n");
            sb.AppendLine("size k T6 | accepted/attempts | accept% | ms/level | score min/mean/max | levels using T1..T6 | R2");
            foreach (var (n, k, t6) in rows)
            {
                var opt = new GenOptions { allowT6 = t6 };
                var ok = new List<Level>();
                var attempts = 0;
                var sw = Stopwatch.StartNew();
                while (ok.Count < Target && attempts < Cap)
                    if (Generator.TryGenerate(n, k, Generator.Seed("report", n, k, 0, attempts++), opt, out var l)) ok.Add(l);
                sw.Stop();
                var pct = 100.0 * ok.Count / attempts;
                var ms = ok.Count > 0 ? sw.Elapsed.TotalMilliseconds / ok.Count : double.PositiveInfinity;
                var mix = string.Join(" ", Enumerable.Range(1, 6).Select(t => $"T{t}:{100 * ok.Count(x => x.tech.Contains($"T{t}:")) / System.Math.Max(1, ok.Count)}%"));
                var scores = ok.Count > 0 ? $"{ok.Min(x => x.score)}/{ok.Average(x => x.score):F0}/{ok.Max(x => x.score)}" : "-";
                var gated = n == 11 || k == 2;
                var r2 = !gated ? "" : pct < 2 || ms > 5000 ? "TRIGGER" : "ok";
                sb.AppendLine($"{n}x{n} k{k} {(t6 ? "T6" : "--")} | {ok.Count}/{attempts} | {pct:F1}% | {ms:F0} | {scores} | {mix} | {r2}");
            }
            Debug.Log(sb.ToString());
        }
    }
}
