using NUnit.Framework;
using Unity.AppUI.Core;

namespace Unity.AppUI.Tests
{
    [TestFixture]
    [TestOf(typeof(AppUIManager))]
    class EditorOnlyDefineTests
    {
        [TestCase("", true, true, "APP_UI_EDITOR_ONLY")]
        [TestCase("FOO", true, true, "FOO;APP_UI_EDITOR_ONLY")]
        [TestCase("FOO;APP_UI_EDITOR_ONLY", true, false, "FOO;APP_UI_EDITOR_ONLY")]
        [TestCase("FOO;APP_UI_EDITOR_ONLY;BAR", false, true, "FOO;BAR")]
        [TestCase("FOO", false, false, "FOO")]
        [TestCase("", false, false, "")]
        [TestCase(null, false, false, null)]
        public void TryUpdateEditorOnlyDefine_ReturnsExpectedDefines(string defines, bool editorOnly, bool expectedChanged, string expected)
        {
            var changed = AppUIManager.TryUpdateEditorOnlyDefine(defines, editorOnly, out var result);
            Assert.AreEqual(expectedChanged, changed);
            Assert.AreEqual(expected, result);
        }

        [Test]
        public void TryUpdateEditorOnlyDefine_DoesNotChange_WhenOnlyOrderOrDuplicatesDiffer()
        {
            Assert.IsFalse(AppUIManager.TryUpdateEditorOnlyDefine("APP_UI_EDITOR_ONLY;FOO;FOO", true, out _));
        }
    }
}
