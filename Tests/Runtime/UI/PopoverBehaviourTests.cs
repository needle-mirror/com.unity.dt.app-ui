#if APPUI_UITF_PRESENT
using NUnit.Framework;
using Unity.AppUI.UI;
using UnityEngine.UIElements;
using Button = Unity.AppUI.UI.Button;

namespace Unity.AppUI.Tests.UI
{
    [TestFixture]
    [TestOf(typeof(Popover))]
    class PopoverBehaviourTests : UIComponentTests<Button>
    {
        [Test]
        public void Popover_PressOnModalBackdrop_WithPickStrategy_ShouldDismiss()
        {
            // With a modal backdrop, the popover's view fills the panel behind the popover, so a press that targets it
            // is outside the popover and must close it. The panel also closes popups when focus leaves it, so the
            // backdrop is made focusable here: the press focuses it and focus stays in the panel, which leaves the
            // outside-click check as the only thing that can close the popover.
            var anchor = MountElement(new Button { title = "Anchor" });
            var content = new VisualElement { style = { width = 100, height = 50 } };
            var popover = Popover.Build(anchor, content)
                .SetModalBackdrop(true)
                .SetOutsideClickDismiss(true)
                .SetOutsideClickStrategy(OutsideClickStrategy.Pick);
            var dismissed = false;
            popover.dismissed += (_, _) => dismissed = true;
            popover.Show();
            for (var i = 0; i < 10; i++)
                simulate.FrameUpdate();
            popover.view.focusable = true;

            Press(popover.view, PointOutside(content, anchor));
            for (var i = 0; i < 30; i++)
                simulate.FrameUpdate(0.05);

            Assert.IsTrue(dismissed, "A press on the modal backdrop is outside the popover and should close it.");
        }
    }
}
#endif
