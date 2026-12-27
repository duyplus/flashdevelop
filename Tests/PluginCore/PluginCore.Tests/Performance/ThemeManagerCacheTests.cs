using System.Drawing;
using FlashDevelop.Managers;
using NUnit.Framework;

namespace PluginCore.Tests.Performance
{
    [TestFixture]
    public class ThemeManagerCacheTests
    {
        [TearDown]
        public void TearDown()
        {
            ThemeManager.LoadThemeValues(new string[0]);
        }

        [Test]
        public void GetThemeColorReturnsParsedColorAndCachesIt()
        {
            ThemeManager.LoadThemeValues(new[] { "Test.BackColor=#112233" });
            var first = ThemeManager.GetThemeColor("Test.BackColor");
            var second = ThemeManager.GetThemeColor("Test.BackColor");
            Assert.AreEqual(Color.FromArgb(0x11, 0x22, 0x33), first);
            Assert.AreEqual(first, second);
        }

        [Test]
        public void ReloadingThemeInvalidatesColorCache()
        {
            ThemeManager.LoadThemeValues(new[] { "Test.BackColor=#112233" });
            Assert.AreEqual(Color.FromArgb(0x11, 0x22, 0x33), ThemeManager.GetThemeColor("Test.BackColor"));

            ThemeManager.LoadThemeValues(new[] { "Test.BackColor=#AABBCC" });
            Assert.AreEqual(Color.FromArgb(0xAA, 0xBB, 0xCC), ThemeManager.GetThemeColor("Test.BackColor"));
        }

        [Test]
        public void MissingKeyReturnsEmptyWithoutThrowing()
        {
            ThemeManager.LoadThemeValues(new[] { "Test.BackColor=#112233" });
            Assert.AreEqual(Color.Empty, ThemeManager.GetThemeColor("Test.DoesNotExist"));
            Assert.AreEqual(Color.Empty, ThemeManager.GetThemeColor("Test.DoesNotExist"));
        }

        [Test]
        public void RemovedKeyDoesNotKeepStaleColor()
        {
            ThemeManager.LoadThemeValues(new[] { "Test.ForeColor=#010203" });
            Assert.AreNotEqual(Color.Empty, ThemeManager.GetThemeColor("Test.ForeColor"));
            ThemeManager.LoadThemeValues(new[] { "Other.ForeColor=#040506" });
            Assert.AreEqual(Color.Empty, ThemeManager.GetThemeColor("Test.ForeColor"));
        }
    }
}
