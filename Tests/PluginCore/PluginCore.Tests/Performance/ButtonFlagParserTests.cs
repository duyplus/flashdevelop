using FlashDevelop.Managers;
using NUnit.Framework;

namespace PluginCore.Tests.Performance
{
    [TestFixture]
    public class ButtonFlagParserTests
    {
        [Test]
        public void EmptyOrNullFlagsYieldEmptyArray()
        {
            Assert.AreEqual(0, ButtonManager.ParseFlags(null).Length);
            Assert.AreEqual(0, ButtonManager.ParseFlags("").Length);
        }

        [Test]
        public void ParsesMultipleActionsAndConditions()
        {
            var parsed = ButtonManager.ParseFlags("Enable:IsEditable+Check:IsEditable|IsActiveSyntax");
            Assert.AreEqual(3, parsed.Length);

            Assert.AreEqual(ButtonManager.FlagActionKind.Enable, parsed[0].Action);
            Assert.AreEqual(ButtonManager.FlagKind.IsEditable, parsed[0].Kind);
            Assert.IsFalse(parsed[0].Negated);

            Assert.AreEqual(ButtonManager.FlagActionKind.Check, parsed[1].Action);
            Assert.AreEqual(ButtonManager.FlagKind.IsEditable, parsed[1].Kind);

            Assert.AreEqual(ButtonManager.FlagActionKind.Check, parsed[2].Action);
            Assert.AreEqual(ButtonManager.FlagKind.IsActiveSyntax, parsed[2].Kind);
        }

        [Test]
        public void ParsesNegatedCondition()
        {
            var parsed = ButtonManager.ParseFlags("Enable:!IsModified");
            Assert.AreEqual(1, parsed.Length);
            Assert.AreEqual(ButtonManager.FlagKind.IsModified, parsed[0].Kind);
            Assert.IsTrue(parsed[0].Negated);
        }

        [Test]
        public void ParsesSyntaxArgument()
        {
            var parsed = ButtonManager.ParseFlags("Enable:SyntaxIs?AS3");
            Assert.AreEqual(1, parsed.Length);
            Assert.AreEqual(ButtonManager.FlagKind.SyntaxIs, parsed[0].Kind);
            Assert.AreEqual("AS3", parsed[0].Argument);
        }

        [Test]
        public void ParsesDistroArgument()
        {
            var parsed = ButtonManager.ParseFlags("Visible:DistroIs?FlashDevelop");
            Assert.AreEqual(1, parsed.Length);
            Assert.AreEqual(ButtonManager.FlagKind.DistroIs, parsed[0].Kind);
            Assert.AreEqual("FlashDevelop", parsed[0].Argument);
        }

        [Test]
        public void ParsesTracksBoolean()
        {
            var parsed = ButtonManager.ParseFlags("Check:TracksBoolean");
            Assert.AreEqual(1, parsed.Length);
            Assert.AreEqual(ButtonManager.FlagKind.TracksBoolean, parsed[0].Kind);
        }

        [Test]
        public void ParsesNestedActionPrefixAsCondition()
        {
            var parsed = ButtonManager.ParseFlags("Enable:IsEditable|Enable:HasSelection");
            Assert.AreEqual(2, parsed.Length);
            Assert.AreEqual(ButtonManager.FlagActionKind.Enable, parsed[0].Action);
            Assert.AreEqual(ButtonManager.FlagKind.IsEditable, parsed[0].Kind);
            Assert.AreEqual(ButtonManager.FlagActionKind.Enable, parsed[1].Action);
            Assert.AreEqual(ButtonManager.FlagKind.HasSelection, parsed[1].Kind);
        }

        [Test]
        public void ParsesCombinedNegatedConditions()
        {
            var parsed = ButtonManager.ParseFlags("Enable:IsEditable+Disable:!IsUntitled|!IsModified");
            Assert.AreEqual(3, parsed.Length);
            Assert.AreEqual(ButtonManager.FlagActionKind.Enable, parsed[0].Action);
            Assert.AreEqual(ButtonManager.FlagKind.IsEditable, parsed[0].Kind);
            Assert.AreEqual(ButtonManager.FlagActionKind.Disable, parsed[1].Action);
            Assert.AreEqual(ButtonManager.FlagKind.IsUntitled, parsed[1].Kind);
            Assert.IsTrue(parsed[1].Negated);
            Assert.AreEqual(ButtonManager.FlagActionKind.Disable, parsed[2].Action);
            Assert.AreEqual(ButtonManager.FlagKind.IsModified, parsed[2].Kind);
            Assert.IsTrue(parsed[2].Negated);
        }

        [Test]
        public void UnknownConditionsAreIgnoredSafely()
        {
            var parsed = ButtonManager.ParseFlags("Enable:SomeFutureCondition");
            Assert.AreEqual(1, parsed.Length);
            Assert.AreEqual(ButtonManager.FlagKind.Unknown, parsed[0].Kind);
        }

        [Test]
        public void ParsedFlagsAreCachedByString()
        {
            var first = ButtonManager.GetParsedFlags("Enable:IsEditable");
            var second = ButtonManager.GetParsedFlags("Enable:IsEditable");
            Assert.AreSame(first, second);
        }
    }
}
