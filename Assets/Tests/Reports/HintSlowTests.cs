using NUnit.Framework;

namespace Nyangjari.Tests
{
    // Full S09 property set (plan C2-h): 50 levels per size 5..9, 10 each of 10×10, 11×11 and 10×10 k=2.
    // Lives here, not in HintTests, for the same reason as GeneratorReport: assembly-filtered runs execute [Explicit] tests.
    // Run with run_tests(category_names=["Slow"]).
    public class HintSlowTests
    {
        [Test, Explicit("Full hint property set; minutes long"), Category("Slow")]
        public void XHintRaw_NeverMarksSolutionCell_Full() => HintTests.ForEachState(50, 10, HintTests.RawNeverMarksSolution);

        [Test, Explicit("Full hint property set; minutes long"), Category("Slow")]
        public void Steps_NeverEliminateSolutionCell_Full() => HintTests.ForEachState(50, 10, HintTests.StepsNeverEliminateSolution);
    }
}
