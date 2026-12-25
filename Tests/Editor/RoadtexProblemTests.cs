using NUnit.Framework;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexProblemTests
    {
        [TestCase("\n")]
        [TestCase("\r\n")]
        public void ReadsOneProblemFromEachErrorLine(string lineEnding)
        {
            var standardError =
                "error: tileLengthMeters: must be greater than 0" + lineEnding +
                "error: lines: must contain 3 items (the number of lanes + 1), but contains 2" + lineEnding;

            var problems = RoadtexProblem.FromFailedRun(2, standardError);

            Assert.That(problems.Count, Is.EqualTo(2));
            Assert.That(problems[0].Location, Is.EqualTo("tileLengthMeters"));
            Assert.That(problems[0].Message, Is.EqualTo("must be greater than 0"));
            Assert.That(problems[1].Location, Is.EqualTo("lines"));
            Assert.That(
                problems[1].Message,
                Is.EqualTo("must contain 3 items (the number of lanes + 1), but contains 2"));
        }

        [Test]
        public void SplitsAnErrorLineAtTheFirstSeparatorAfterTheLocation()
        {
            var problems = RoadtexProblem.FromFailedRun(
                1, "error: surface.color.image.path: C:/Images/base.png: unsupported format\n");

            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.That(problems[0].Location, Is.EqualTo("surface.color.image.path"));
            Assert.That(problems[0].Message, Is.EqualTo("C:/Images/base.png: unsupported format"));
        }

        [Test]
        public void KeepsOutputThatHasNoErrorLineAsASingleProblem()
        {
            var problems = RoadtexProblem.FromFailedRun(
                2, "panic: runtime error: index out of range\n\ngoroutine 1 [running]:\n");

            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.That(problems[0].Location, Is.Empty);
            Assert.That(
                problems[0].Message,
                Is.EqualTo("panic: runtime error: index out of range\n\ngoroutine 1 [running]:"));
        }

        [Test]
        public void ReportsTheExitCodeWhenRoadtexPrintsNothing()
        {
            var problems = RoadtexProblem.FromFailedRun(3, string.Empty);

            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.That(problems[0].Location, Is.Empty);
            Assert.That(problems[0].Message, Is.EqualTo("roadtex exited with code 3"));
        }

        [TestCase("lanes[0].widthMeters", "must be at least 0.5", "lanes[0].widthMeters: must be at least 0.5")]
        [TestCase("", "roadtex exited with code 3", "roadtex exited with code 3")]
        public void IsDisplayedAsTheLocationFollowedByTheMessage(string location, string message, string expectedText)
        {
            Assert.That(new RoadtexProblem(location, message).ToString(), Is.EqualTo(expectedText));
        }
    }
}
