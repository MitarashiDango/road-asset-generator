using NUnit.Framework;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadConfigPresetTests
    {
        [Test]
        public void TheFourLanePresetSeparatesItsDoubleYellowLinesByAGapAsWideAsOneLine()
        {
            var center = RoadConfig.PresetFourLane().lines[2];

            Assert.That(center.strokes.Count, Is.EqualTo(2));
            Assert.That(center.strokes[0].widthMeters, Is.EqualTo(0.15f));
            Assert.That(center.strokes[1].widthMeters, Is.EqualTo(0.15f));
            Assert.That(center.spacingsMeters, Is.EqualTo(new[] { 0.30f }));
        }
    }
}
