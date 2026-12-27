using FlashDevelop.Utilities;
using NUnit.Framework;

namespace PluginCore.Tests.Performance
{
    [TestFixture]
    public class PluginFilterTests
    {
        [Test]
        public void DetectsPluginCoreReference()
        {
            Assert.IsTrue(PluginServices.ReferencesAssembly(new[] { "PluginCore", "System" }, "PluginCore"));
        }

        [Test]
        public void ReferenceMatchIsCaseInsensitive()
        {
            Assert.IsTrue(PluginServices.ReferencesAssembly(new[] { "plugincore" }, "PluginCore"));
            Assert.IsTrue(PluginServices.ReferencesAssembly(new[] { "PLUGINCORE" }, "pluginCore"));
        }

        [Test]
        public void IgnoresFrameworkOnlyReferences()
        {
            Assert.IsFalse(PluginServices.ReferencesAssembly(new[] { "mscorlib", "System.Runtime" }, "PluginCore"));
        }

        [Test]
        public void HandlesEmptyAndNullArrays()
        {
            Assert.IsFalse(PluginServices.ReferencesAssembly(new string[0], "PluginCore"));
            Assert.IsFalse(PluginServices.ReferencesAssembly(null, "PluginCore"));
        }
    }
}
