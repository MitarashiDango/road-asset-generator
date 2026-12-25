using NUnit.Framework;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexProcessTests
    {
        [TestCase("generate", "generate")]
        [TestCase("--out-dir=C:\\Out\\", "--out-dir=C:\\Out\\")]
        [TestCase("--out-dir=C:/Road Textures", "\"--out-dir=C:/Road Textures\"")]
        [TestCase("--out-dir=C:\\Road Textures\\", "\"--out-dir=C:\\Road Textures\\\\\"")]
        [TestCase("--name-prefix=a\"b", "\"--name-prefix=a\\\"b\"")]
        [TestCase("--name-prefix=a\\\"b", "\"--name-prefix=a\\\\\\\"b\"")]
        [TestCase("", "\"\"")]
        public void QuotesAnArgumentThatWindowsWouldOtherwiseSplitOrAlter(string argument, string expectedCommandLine)
        {
            Assert.That(RoadtexProcess.JoinArguments(new[] { argument }), Is.EqualTo(expectedCommandLine));
        }

        [Test]
        public void SeparatesArgumentsWithASpace()
        {
            Assert.That(
                RoadtexProcess.JoinArguments(new[] { "preset", "show", "four lane" }),
                Is.EqualTo("preset show \"four lane\""));
        }
    }
}
