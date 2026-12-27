using System.Drawing;
using NUnit.Framework;
using WeifenLuo.WinFormsUI.Docking;

namespace PluginCore.Tests.UI
{
    [TestFixture]
    public class FluentDrawHelperTests
    {
        [Test]
        public void ClampRadiusKeepsValidRadius()
        {
            Assert.AreEqual(6, FluentDrawHelper.ClampRadius(100, 30, 6));
        }

        [TestCase(0)]
        [TestCase(-4)]
        public void ClampRadiusReturnsZeroForNonPositiveRadius(int radius)
        {
            Assert.AreEqual(0, FluentDrawHelper.ClampRadius(100, 30, radius));
        }

        [Test]
        public void ClampRadiusLimitsToHalfSmallestSide()
        {
            Assert.AreEqual(4, FluentDrawHelper.ClampRadius(8, 10, 6));
        }

        [Test]
        public void CreateRoundedRectWithZeroRadiusReturnsFourPointRectangle()
        {
            using var path = FluentDrawHelper.CreateRoundedRect(new Rectangle(0, 0, 100, 30), 0);
            Assert.AreEqual(4, path.PointCount);
        }

        [Test]
        public void CreateRoundedRectClampsRadiusForSmallRectangle()
        {
            using var path = FluentDrawHelper.CreateRoundedRect(new Rectangle(0, 0, 6, 4), 10);
            Assert.Greater(path.PointCount, 0);
        }

        [Test]
        public void CreateTopRoundedRectHandlesEmptyRectangle()
        {
            using var path = FluentDrawHelper.CreateTopRoundedRect(new Rectangle(0, 0, 0, 0), 6);
            Assert.NotNull(path);
            Assert.AreEqual(0, path.PointCount);
        }
    }
}
