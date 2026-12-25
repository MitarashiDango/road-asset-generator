using NUnit.Framework;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class TileFitTests
    {
        [Test]
        public void FitsALengthThatDividesTheTile()
        {
            Assert.That(TileFit.Fits(2.5f, 10f), Is.True);
        }

        [TestCase(3.333f)]
        [TestCase(2.0002f)]
        [TestCase(10.001f)]
        public void FitsALengthWhoseRepeatsDifferFromTheTileByOneMillimeter(float lengthMeters)
        {
            Assert.That(TileFit.Fits(lengthMeters, 10f), Is.True);
        }

        [TestCase(3.3329f)]
        [TestCase(2.0003f)]
        [TestCase(10.0015f)]
        public void DoesNotFitALengthWhoseRepeatsDifferFromTheTileByMoreThanOneMillimeter(float lengthMeters)
        {
            Assert.That(TileFit.Fits(lengthMeters, 10f), Is.False);
        }

        [Test]
        public void DoesNotFitALengthThatRepeatsTwoAndAHalfTimes()
        {
            Assert.That(TileFit.Fits(4f, 10f), Is.False);
        }

        [Test]
        public void FitsADashAndAGapThatDivideTheTileTogether()
        {
            Assert.That(TileFit.DashFits(3f, 2f, 10f), Is.True);
        }

        [Test]
        public void FitsADashAndAGapWhoseRepeatsFallOneMillimeterShortOfTheTile()
        {
            Assert.That(TileFit.DashFits(1.333f, 2f, 10f), Is.True);
        }

        [Test]
        public void DoesNotFitADashAndAGapThatDoNotDivideTheTileTogether()
        {
            Assert.That(TileFit.DashFits(3f, 4f, 10f), Is.False);
        }

        [TestCase(2.3f, 2.5f)]
        [TestCase(2.6f, 2.5f)]
        public void FindsTheLengthThatDividesTheTileByTheNearestNumberOfRepeats(float lengthMeters, float expected)
        {
            Assert.That(TileFit.NearestFittingLength(lengthMeters, 10f), Is.EqualTo(expected));
        }

        [Test]
        public void FindsTheTileLengthForALengthLongerThanTheTile()
        {
            Assert.That(TileFit.NearestFittingLength(15f, 10f), Is.EqualTo(10f));
        }

        [Test]
        public void FindsALengthThatFitsTheTileWhenTheResultIsNotExactInSinglePrecision()
        {
            var fitted = TileFit.NearestFittingLength(3.2f, 10f);

            Assert.That(TileFit.Fits(fitted, 10f), Is.True);
        }
    }
}
