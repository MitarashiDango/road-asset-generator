using NUnit.Framework;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexExecutableTests
    {
        [Test]
        public void ExpectsRoadtexBelowTheFolderOfTheEditorAssemblyDefinition()
        {
            var path = RoadtexExecutable.WindowsPath();

            Assert.That(path, Does.EndWith("/Bin/win-x64/roadtex.exe"));
            Assert.That(
                path.Replace("/Bin/win-x64/roadtex.exe", "/MitarashiDango.RoadAssetGenerator.asmdef"),
                Does.Exist);
        }
    }
}
