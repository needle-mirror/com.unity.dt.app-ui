#if APPUI_UITF_PRESENT
using NUnit.Framework;
using Unity.AppUI.UI;
using UnityEngine.UIElements;
using TextField = Unity.AppUI.UI.TextField;

namespace Unity.AppUI.Tests.UI
{
    [TestFixture]
    [TestOf(typeof(TextField))]
    class TextFieldBehaviourTests : UIComponentTests<TextField>
    {
        static UnityEngine.UIElements.TextField InputFieldOf(TextField field) =>
            field.Q<UnityEngine.UIElements.TextField>(className: TextField.inputUssClassName);

        TextField MountTextField() => MountElement(new TextField { style = { width = 200 } });

        [Test]
        public void TextField_Click_ShouldFocusTheField()
        {
            var field = MountTextField();

            simulate.Click(field);
            simulate.FrameUpdate();

            Assert.IsTrue(field.ClassListContains(Styles.focusedUssClassName),
                "Clicking a TextField should focus it.");
        }

        [Test]
        public void TextField_TypingIntoInput_ShouldUpdateValueAndNotify()
        {
            var field = MountTextField();
            var notified = string.Empty;
            field.RegisterCallback<ChangingEvent<string>>(evt => notified = evt.newValue);

            InputFieldOf(field).value = "hello";

            Assert.AreEqual("hello", field.value, "Typing into the inner field should update the TextField value.");
            Assert.AreEqual("hello", notified, "Typing should report the value as changing through ChangingEvent<string>, since TextField only fires ChangeEvent<string> on commit.");
        }

        // com.unity.behavior listens for value changes on its Blackboard name field and rebuilds
        // the row on each one. The suffix label sent a ChangeEvent<string> on attach, the rebuilt
        // row attached a new field, and the Editor's QV job ran out its time limit in that loop.
        [Test]
        public void TextField_AttachedToPanel_ShouldNotReportAValueChange()
        {
            var field = new TextField { style = { width = 200 } };
            var changes = 0;
            field.RegisterValueChangedCallback(_ => changes++);

            MountElement(field);

            Assert.AreEqual(0, changes,
                "Attaching a TextField should not send a ChangeEvent<string> to its listeners. Its labels write their text on attach, and that is not the field's value changing.");
        }

        [Test]
        public void TextField_SettingSuffixOrPlaceholder_ShouldNotReportAValueChange()
        {
            var field = MountTextField();
            var changes = 0;
            field.RegisterValueChangedCallback(_ => changes++);

            field.suffix = "px";
            field.placeholder = "Width";
            simulate.FrameUpdate();

            Assert.AreEqual(0, changes,
                "The suffix and the placeholder are labels, so writing them should not report the field's value as changed.");
        }

        [Test]
        public void TextField_TextChangeInTrailingElement_ShouldNotReportAValueChange()
        {
            var unit = new Label("px");
            var field = MountElement(new TextField { style = { width = 200 }, trailingElement = unit });
            var changes = 0;
            field.RegisterValueChangedCallback(_ => changes++);

            unit.text = "em";
            simulate.FrameUpdate();

            Assert.AreEqual(0, changes,
                "A text element in the trailing slot sends its own ChangeEvent<string>, which should stop at the field.");
        }

        [Test]
        public void TextField_SettingValue_ShouldReportTheValueChangeOnce()
        {
            var field = MountTextField();
            var changes = 0;
            var reported = string.Empty;
            field.RegisterValueChangedCallback(evt =>
            {
                changes++;
                reported = evt.newValue;
            });

            field.value = "hello";
            simulate.FrameUpdate();

            Assert.AreEqual(1, changes, "Setting the value should still reach the field's listeners, exactly once.");
            Assert.AreEqual("hello", reported);
        }

        [Test]
        public void TextField_WhenDisabled_Click_ShouldNotFocus()
        {
            var field = MountTextField();
            field.SetEnabled(false);
            simulate.FrameUpdate();

            simulate.Click(field);
            simulate.FrameUpdate();

            Assert.IsFalse(field.ClassListContains(Styles.focusedUssClassName),
                "A disabled TextField should not accept focus from a click.");
        }
    }
}
#endif
