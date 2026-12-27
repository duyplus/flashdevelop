using System.Text;
using FlashDevelop.Managers;
using NUnit.Framework;

namespace PluginCore.Tests.Performance
{
    [TestFixture]
    public class EncodingDisplayTests
    {
        [Test]
        public void Utf8NoBomMatchingCurrentCodePage()
        {
            var result = ButtonManager.FormatEncodingName(
                Encoding.UTF8.CodePage, false,
                Encoding.UTF8.CodePage, "utf-8", false);
            Assert.AreEqual("Unicode (utf-8)", result);
        }

        [Test]
        public void Utf8BomMatchingCurrentCodePage()
        {
            var result = ButtonManager.FormatEncodingName(
                Encoding.UTF8.CodePage, true,
                Encoding.UTF8.CodePage, "utf-8", true);
            Assert.AreEqual("Unicode (utf-8) (BOM)", result);
        }

        [Test]
        public void UserChangedEncodingUsesCurrentCodePageAndSaveBom()
        {
            var expected = ButtonManager.GetLabelAsPlainText("Label.UTF8", true, false);
            var result = ButtonManager.FormatEncodingName(
                Encoding.UTF8.CodePage, false,
                Encoding.Default.CodePage, "windows-1252", false);
            Assert.AreEqual(expected, result);

            var expectedBom = ButtonManager.GetLabelAsPlainText("Label.UTF8", true, true);
            var resultBom = ButtonManager.FormatEncodingName(
                Encoding.UTF8.CodePage, true,
                Encoding.Default.CodePage, "windows-1252", false);
            Assert.AreEqual(expectedBom, resultBom);
            Assert.AreNotEqual(result, resultBom);
        }

        [Test]
        public void UnknownFileCodePageFallsBackToCurrentEncoding()
        {
            var expected = ButtonManager.GetLabelAsPlainText("Label.UTF8", true, false);
            var result = ButtonManager.FormatEncodingName(
                Encoding.UTF8.CodePage, false,
                -1, string.Empty, false);
            Assert.AreEqual(expected, result);
        }

        [Test]
        public void OtherUnicodeCodePagesUseTheirOwnLabels()
        {
            Assert.AreEqual(
                ButtonManager.GetLabelAsPlainText("Label.BigEndian", true, true),
                ButtonManager.FormatEncodingName(Encoding.BigEndianUnicode.CodePage, true, -1, string.Empty, false));
            Assert.AreEqual(
                ButtonManager.GetLabelAsPlainText("Label.LittleEndian", true, false),
                ButtonManager.FormatEncodingName(Encoding.Unicode.CodePage, false, -1, string.Empty, false));
        }
    }
}
